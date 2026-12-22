using System.Numerics;

namespace Afterimage;

// Asks the VBM modules (delegates in AppDomain data, so neither side needs the other) and keeps the answers in Sight.
// Both windows ask through here; nothing is asked while neither is open, except Pulse, one number a few times a second.
public sealed class Feeds(Sight sight, PullLog pulls)
{
    private const string StatusKey = "Afterimage.Status", ArenaKey = "Afterimage.Arena", SceneKey = "Afterimage.Scene", RimKey = "Afterimage.Rim",
        RepairsKey = "Afterimage.Repairs", RadarKey = "Afterimage.Radar", PulseKey = "Afterimage.Pulse";
    private Guid _known;

    // The module's code is translated when it is first used, and the first radar of a fight is a lot of it: 159 ms once.
    // So it is translated before, on a thread that gives way to everything. Called seldom; does something once per version of the module.
    public void Prepare()
    {
        if (AppDomain.CurrentDomain.GetData(RadarKey) is not Delegate d || d.Method.Module.ModuleVersionId is var id && id == _known)
            return;
        _known = id;
        Warm.Up(d.Method.Module.Assembly);
    }

    private long _nextLive, _nextScene, _nextFiles, _nextGaps, _nextTrouble;

    public void Again() => (_nextLive, _nextScene, _nextFiles) = (0, 0, 0);
    public int Pulse() => Ask<int>(PulseKey);

    // arena = the floor of the fight is on the screen; gaps = the page that lists them is
    public void Read(bool arena, bool gaps)
    {
        var now = Environment.TickCount64;
        if (now >= _nextLive)
        {
            _nextLive = now + 250;
            sight.Live = Live.Read(Ask<string>(StatusKey));
        }
        if (now >= _nextFiles)
        {
            _nextFiles = now + 2000;
            pulls.Begin();
        }
        pulls.Refresh(false);
        if (gaps && now >= _nextGaps)
        {
            _nextGaps = now + 15000;
            sight.Gaps = Gap.Read(Ask<string>(RepairsKey));
        }
        if (!arena || now < _nextScene)
            return;
        _nextScene = now + 66; // the view glides between two answers
        sight.Radar = Radar.Read(Ask<object[]?>(RadarKey));
        if (sight.Live.Boss.Length == 0 && sight.Radar == null)
        {
            (sight.Ground, sight.Scene) = (null, null);
            return;
        }
        try
        {
            if (AppDomain.CurrentDomain.GetData(ArenaKey) is Func<int, object[]?> f && f(sight.Ground?.Version ?? -1) is { } a)
                sight.Ground = Ground.Read(a, (AppDomain.CurrentDomain.GetData(RimKey) as Func<int, float[][]?>)?.Invoke((int)a[0]));
        }
        catch (Exception ex)
        {
            Complain(ArenaKey, ex);
        }
        // no outline of the floor: a round one, as wide as VBM says
        if (sight.Radar is { R: > 0 } r && (sight.Ground == null || Vector2.Distance(new(sight.Ground.Cx, sight.Ground.Cz), new(r.Cx, r.Cz)) > 3 * r.R + 20))
            sight.Ground = Ground.Round(r.Cx, r.Cz, r.R);
        sight.Scene = Ask<float[]?>(SceneKey);
    }

    private T? Ask<T>(string key)
    {
        try
        {
            return AppDomain.CurrentDomain.GetData(key) is Func<T> f ? f() : default;
        }
        catch (Exception ex)
        {
            Complain(key, ex);
            return default;
        }
    }

    private void Complain(string key, Exception ex)
    {
        var now = Environment.TickCount64;
        if (now < _nextTrouble)
            return; // this is asked 15 times a second
        _nextTrouble = now + 10000;
        Plugin.Log.Warning($"{key}: {ex.Message}");
    }
}
