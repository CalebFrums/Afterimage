using System.Diagnostics;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;

namespace Afterimage;

// The radar that is there while you play. Plugin.cs opens and closes it; locked, it takes no clicks and no keys.
public sealed class RadarWindow : Window
{
    private const ImGuiWindowFlags Bare = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoBringToFrontOnFocus;
    private readonly Plugin _plugin;
    private readonly Sight _sight;
    private readonly View _view;
    private bool _broken;
    public double Ms { get; private set; }

    public RadarWindow(Plugin plugin, Sight sight, View view) : base("Afterimage radar###AfterimageRadar", Bare)
    {
        (_plugin, _sight, _view) = (plugin, sight, view);
        (RespectCloseHotkey, DisableWindowSounds) = (false, true);
        Size = new(400, 470);
        SizeCondition = ImGuiCond.FirstUseEver;
        PositionCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new() { MinimumSize = new(260, 300), MaximumSize = new(1100, 1200) };
    }

    public override void OnOpen()
    {
        _broken = false;
        _plugin.Feeds.Again();
        _plugin.Letters.Wake();
    }

    public override void PreDraw()
    {
        // the first time: on the right, a little above the middle
        var screen = ImGui.GetMainViewport();
        Position = screen.Pos + new Vector2(screen.Size.X * 0.985f - 400 * ImGuiHelpers.GlobalScale, screen.Size.Y * 0.20f);
        Flags = _sight.Locked ? Bare | ImGuiWindowFlags.NoInputs : Bare;
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        ImGui.PushStyleColor(ImGuiCol.ResizeGrip, 0u);
    }

    public override void PostDraw()
    {
        ImGui.PopStyleColor();
        ImGui.PopStyleVar(2);
    }

    public override void Draw()
    {
        if (_broken)
            return;
        var t = Stopwatch.GetTimestamp();
        try
        {
            _plugin.Feeds.Read(true, false);
            _plugin.Changed.Look(_sight);
            _plugin.Letters.With(f => _view.DrawRadar(f, ImGuiHelpers.GlobalScale, ImGui.GetIO().DeltaTime));
        }
        catch (Exception ex)
        {
            _broken = true; // until the next fight
            Plugin.Log.Error(ex, "drawing the radar");
        }
        Ms += (Stopwatch.GetElapsedTime(t).TotalMilliseconds - Ms) * 0.05;
        _sight.RadarMs = Ms;
    }
}
