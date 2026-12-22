using System.Diagnostics;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;

namespace Afterimage;

// The window behind /afterimage. View draws, Feeds asks the VBM modules.
public sealed class MainWindow : Window
{
    private readonly Plugin _plugin;
    private readonly Sight _sight;
    private readonly View _view;
    private bool _broken;
    public bool ShowsFight => IsOpen && _view.Page == 0 && _sight.Solid;

    public MainWindow(Plugin plugin, Sight sight, View view) : base("Afterimage###AfterimageView", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoCollapse)
    {
        (_plugin, _sight, _view) = (plugin, sight, view);
        _sight.Close = () => IsOpen = false;
        Size = new(780, 600);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new() { MinimumSize = new(520, 420), MaximumSize = new(1500, 1200) };
    }

    public override void OnOpen()
    {
        _broken = false;
        _plugin.Feeds.Again();
        _plugin.Letters.Wake();
    }

    public override void PreDraw()
    {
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
        {
            ImGui.TextUnformatted("Afterimage's window ran into an error (see /xllog). Close and open it to try again.");
            return;
        }
        var t = Stopwatch.GetTimestamp();
        try
        {
            _plugin.Feeds.Read(_view.Page == 0 && _sight.Solid, _view.Page == 2);
            if (_view.Page == 0)
                _plugin.Changed.Look(_sight);
            _plugin.Letters.With(f => _view.Draw(f, ImGuiHelpers.GlobalScale, ImGui.GetIO().DeltaTime));
        }
        catch (Exception ex)
        {
            _broken = true;
            Plugin.Log.Error(ex, "drawing the window");
        }
        _sight.Ms += (Stopwatch.GetElapsedTime(t).TotalMilliseconds - _sight.Ms) * 0.05;
    }
}
