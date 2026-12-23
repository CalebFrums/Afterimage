using Dalamud.Bindings.ImGui;
using Dalamud.Configuration;
using Dalamud.Game.Command;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;

namespace Afterimage;

[Serializable]
public sealed class Settings : IPluginConfiguration
{
    public int Version { get; set; } = 1;
    public bool OpenAfterPull { get; set; }
    public bool Voice { get; set; } = true; // a comment after each boss pull, in this window only
    public int Mood { get; set; }            // which colours, see Theme.All
    public bool Solid { get; set; } = true;  // the 3D shapes
    public bool Motion { get; set; } = true; // they drift
    public bool Radar { get; set; } = true;  // the small radar opens by itself in a fight
    public bool RadarLocked { get; set; } = true;
    public bool Follow { get; set; } = true; // the map turns with the camera
    public bool Tags { get; set; } = true;   // the job under everybody of the party
}

// The window. The brain is a module for VBM (Brain folder), because it needs VBM's view of the fight every frame; the buttons are
// pressed by VBM's own rotation modules. This plugin reads what the brain leaves behind:
//   live     AppDomain data "Afterimage.Status" (Func<string>), four times a second while the window is open
//   arena    AppDomain data "Afterimage.Arena" and ".Scene": the floor and who stands where, for the 3D view
//   pulls    %APPDATA%\vbm\afterimage\pulls.tsv
//   radar    AppDomain data "Afterimage.Radar": everything VBM's radar draws, 15 times a second while a window shows a fight
//   pulse    AppDomain data "Afterimage.Pulse": is there a boss? Seven times a second, one number
// and writes one file: ratings.tsv, your good / bad. No window open = no work besides the pulse, and one file time every 3 seconds
// if you asked for the window to open after a pull.
public sealed class Plugin : IDalamudPlugin
{
    private const string Command = "/afterimage";

    [PluginService] public static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] public static ICommandManager Commands { get; private set; } = null!;
    [PluginService] public static IFramework Framework { get; private set; } = null!;
    [PluginService] public static ICondition Condition { get; private set; } = null!;
    [PluginService] public static ITextureProvider Textures { get; private set; } = null!;
    [PluginService] public static IPluginLog Log { get; private set; } = null!;
    [PluginService] public static IDataManager Data { get; private set; } = null!;

    public Settings Settings { get; }
    public PullLog Pulls { get; } = new(PullLog.LiveDir);

    private readonly WindowSystem _windows = new("Afterimage");
    private readonly Sight _sight;
    private readonly View _view;
    private readonly MainWindow _main;
    private readonly RadarWindow _radar;
    public Feeds Feeds { get; }
    public Letters Letters { get; } = new();
    public Changed Changed { get; } = new(Data);
    private DateTime _nextLook, _seen;
    private int _pulses;
    private long _nextPulse, _lastBoss = long.MinValue / 2;

    public Plugin()
    {
        var s = Settings = PluginInterface.GetPluginConfig() as Settings ?? new();
        _sight = new(Pulls) { Voice = s.Voice, OpenAfterPull = s.OpenAfterPull, Mood = s.Mood, Solid = s.Solid, Motion = s.Motion, Auto = s.Radar, Locked = s.RadarLocked, Follow = s.Follow, Tags = s.Tags, Save = Save, Rate = Rate, Upload = Upload };
        _view = new(_sight);
        Feeds = new(_sight, Pulls);
        _main = new(this, _sight, _view);
        _radar = new(this, _sight, _view);
        _sight.Module = ModuleSetup.State;
        _sight.PutModule = ModuleSetup.Put;
        ModuleSetup.Update();
        _windows.AddWindow(_main);
        _windows.AddWindow(_radar);
        _seen = Pulls.Written;
        Pulls.Begin();
        Commands.AddHandler(Command, new CommandInfo(OnCommand) { HelpMessage = "Open or close the Afterimage window. /afterimage radar: the radar in fights on or off. /afterimage move: free it to be moved, or lock it." });
        PluginInterface.UiBuilder.Draw += _windows.Draw;
        PluginInterface.UiBuilder.OpenMainUi += _main.Toggle;
        PluginInterface.UiBuilder.OpenConfigUi += _main.Toggle;
        Watch();
        // the first radar of a fight must not stand still: fonts and code are ready before
        if (s.Radar)
            Letters.Wake();
        Warm.Up(typeof(Plugin).Assembly, t => t.Namespace == nameof(Afterimage));
    }

    public void Dispose()
    {
        Framework.Update -= OnUpdate;
        PluginInterface.UiBuilder.Draw -= _windows.Draw;
        PluginInterface.UiBuilder.OpenMainUi -= _main.Toggle;
        PluginInterface.UiBuilder.OpenConfigUi -= _main.Toggle;
        _windows.RemoveAllWindows();
        _view.Dispose();
        Letters.Dispose();
        Commands.RemoveHandler(Command);
    }

    private void OnCommand(string _, string what)
    {
        switch (what.Trim().ToLowerInvariant())
        {
            case "radar": _sight.Auto = !_sight.Auto; Save(); break;
            case "move": _sight.Locked = !_sight.Locked; Save(); break;
            default: _main.Toggle(); break;
        }
    }

    private void Save()
    {
        var (s, o) = (Settings, _sight);
        (s.Voice, s.OpenAfterPull, s.Mood, s.Solid, s.Motion, s.Radar, s.RadarLocked, s.Follow, s.Tags) = (o.Voice, o.OpenAfterPull, o.Mood, o.Solid, o.Motion, o.Auto, o.Locked, o.Follow, o.Tags);
        PluginInterface.SavePluginConfig(s);
        Watch();
    }

    private void Rate(PullLog.Pull p, bool good)
    {
        try { Pulls.Rate(p, good); }
        catch (Exception ex) { Log.Warning($"rating not saved: {ex.Message}"); }
    }

    private static (ImTextureID, IDisposable) Upload(byte[] pixels, int w, int h)
    {
        var t = Textures.CreateFromRaw(RawImageSpecification.Rgba32(w, h), pixels, "Afterimage");
        return (t.Handle, t);
    }

    // the hook on every frame exists only while something is to open by itself
    private void Watch()
    {
        Framework.Update -= OnUpdate;
        if (Settings.OpenAfterPull || Settings.Radar)
            Framework.Update += OnUpdate;
        if (!Settings.Radar || !Settings.RadarLocked)
            _radar.IsOpen = Settings.Radar && !Settings.RadarLocked; // free = always there, so it can be put in its place; switched off = gone
    }

    private void OnUpdate(IFramework _)
    {
        var tick = Environment.TickCount64;
        if (Settings.Radar && Settings.RadarLocked && tick >= _nextPulse)
        {
            _nextPulse = tick + 140;
            if (++_pulses % 32 == 0)
                Feeds.Prepare();
            if (Feeds.Pulse() > 0)
                _lastBoss = tick;
            // not twice: the big window shows the same fight. It stays a moment after the end, to fade
            _radar.IsOpen = tick - _lastBoss < 1200 && !_main.ShowsFight;
        }
        if (!Settings.OpenAfterPull)
            return;
        var now = DateTime.UtcNow;
        if (now < _nextLook)
            return;
        _nextLook = now.AddSeconds(3);
        if (Condition[Dalamud.Game.ClientState.Conditions.ConditionFlag.InCombat] || Pulls.Written is var at && at == _seen)
            return;
        _seen = at;
        _main.IsOpen = true;
    }
}
