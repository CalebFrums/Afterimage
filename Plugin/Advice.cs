using System.Globalization;

namespace Afterimage;

// The one thing to know right now, out of everything the radar says, in words short enough to read while you play. No drawing
// here, so it can be tested on recorded fights.
public sealed record Advice(Advice.How Much, string Text, string More, float Secs, bool Arrow)
{
    public enum How { Quiet, Note, Good, Watch, Act }

    public static readonly Advice None = new(How.Quiet, "", "", -1, false);
    private static string S(float v) => v.ToString("0.0", CultureInfo.InvariantCulture);
    private static string Whole(float v) => MathF.Ceiling(v).ToString("0", CultureInfo.InvariantCulture);

    public static Advice Of(Radar r)
    {
        if (r.Me is { } me && me.Has(Radar.Is.Dead))
            return new(How.Quiet, "DOWN", "", -1, false);

        // your own place, and orders that no safe place helps against: whichever comes first
        var place = Place(r);
        Advice? order = null;
        foreach (var c in r.Calls)
            if (c.What > 10 && c.In < 6 && (order == null || c.In < order.Secs))
                order = Order(c);
        if (order != null && (place == null || order.Secs <= place.Secs || place.Much < How.Act))
            return order;
        if (place != null)
            return place;

        foreach (var (risk, text) in r.Tips)
            if (risk)
                return new(How.Watch, Loud(text), "", Due(r), false);
        foreach (var c in r.Calls)
            if (c is { What: 1, Mine: true, In: < 8 })
                return new(How.Act, "TANKBUSTER ON YOU", "", Known(c.In), false);
        // you are where you should be: do not leave before it is over
        foreach (var g in r.Goals)
            if (g is { You: true, Here: true } && (g.In < 12 || g.What != Radar.Goal.Somebody && g.In >= Radar.Never))
                return new(How.Good, g.What switch { Radar.Goal.Stack => "HOLD THE STACK", Radar.Goal.Tower => "HOLD THE TOWER", _ => "STAY IN THE GREEN" }, g.Need > 0 ? g.Inside >= g.Need ? $"{g.Inside} in" : $"{g.Inside}/{g.Need}" : "", g.In < Radar.Never ? Known(g.In) : Due(r), false);
        // what the module says you are doing right: spread, stacked
        foreach (var (_, text) in r.Tips)
            return new(How.Good, Loud(text), "", Due(r), false);
        if (Hit(r) is { } h)
            return new(h.What == 1 ? How.Note : How.Watch, Name(h.What), "", Known(h.In), false);
        return r.Countdown > 0 ? new(How.Note, "PULL IN " + Whole(r.Countdown), "", -1, false) : None;
    }

    // a time of 0 means that the module does not know it
    private static float Known(float secs) => secs > 0.05f ? secs : -1;
    public static string Name(int what) => what switch { 1 => "TANKBUSTER", 2 => "RAIDWIDE", _ => "STACK" };
    public static Radar.Call? Hit(Radar r)
    {
        Radar.Call? hit = null;
        foreach (var c in r.Calls)
            if (c.What is >= 1 and <= 3 && c.In < 8 && (hit == null || c.In < hit.Value.In))
                hit = c;
        return hit;
    }
    private static float Due(Radar r) => Hit(r) is { What: not 1 } h ? Known(h.In) : -1;

    private static Advice? Place(Radar r)
    {
        // a tower, a stack or a safe spot that no zone tells about
        if (r is { WayOut: false, Aim: { } late, Burning: true } && late.In is > 1.5f and < Radar.Never)
            return new(How.Watch, Into(late), "it lies in a puddle: step in late" + Many(late), Known(late.In), false);
        if (r is { WayOut: false, Aim: { } a })
            return a.In >= Radar.Never ? new(How.Watch, Into(a), Yalms(r.Far) + Many(a), -1, true) : new(a.In - r.Far / 6 < 4 ? How.Act : How.Watch, Into(a), Yalms(r.Far) + Many(a), Known(a.In), true);
        if (r.Deadly >= 12)
            return null;
        if (r.WayOut)
        {
            var far = Yalms(r.SafeFar);
            // a second to notice, then the way itself at a run of 6 yalms a second
            var left = r.Deadly - r.SafeFar / 6;
            if (r.Aim is { } g)
                return new(left < 4 ? How.Act : How.Watch, Into(g), far + Many(g), Known(MathF.Min(r.Deadly, g.In)), true);
            // hardly any floor is good: it is not a place to leave but one to be in
            if (r.SafeFloor < 0.10f)
            {
                var stack = false;
                foreach (var c in r.Calls)
                    stack |= c.What == 3;
                return new(left < 4 ? How.Act : How.Watch, stack ? "STACK" : left < 4 ? "GET IN" : "GET IN SOON", far, Known(r.Deadly), true);
            }
            return left < 1.2f ? new(How.Act, "GET OUT NOW", far, Known(r.Deadly), true) : left < 4 ? new(How.Act, "GET OUT", far, Known(r.Deadly), true) : new(How.Watch, "MOVE SOON", far, Known(r.Deadly), true);
        }
        // nothing better anywhere: standing somewhere else would not help
        return r.Deadly > 6 ? null : r.SafeFloor <= 0 ? new(How.Watch, "HITS EVERYWHERE", "brace for it", Known(r.Deadly), false) : new(How.Act, "GET OUT", "no safe place in reach", Known(r.Deadly), false);
    }

    private static string Yalms(float far) => $"{Whole(far)} yalm{(far > 1 ? "s" : "")}";
    private static string Many(Radar.Goal g) => g.Need > 0 ? $", {g.Inside}/{g.Need} in" : "";
    private static string Into(Radar.Goal g) => g.What switch { Radar.Goal.Stack => "STACK", Radar.Goal.Tower => "SOAK THE TOWER", _ => "GET IN THE GREEN" };

    private static Advice Order(Radar.Call c)
    {
        var much = c.In < 3 ? How.Act : How.Watch;
        return c.What switch
        {
            11 => new(much, "STAND STILL", "", c.In, false),
            12 => new(much, "NO ACTIONS", "", c.In, false),
            13 => new(much, "STOP EVERYTHING", "", c.In, false),
            14 => new(much, "KEEP MOVING", "", c.In, false),
            15 => new(much, "KEEP MOVING", "or you freeze", c.In, false),
            16 => new(much, "YOUR STEPS ARE TURNED", "", c.In, false),
            20 => new(much, "LOOK AWAY", "", c.In, false),
            _ => None,
        };
    }

    // a module's own tip in the window's own voice
    private static readonly Dictionary<string, string> _loud = [];
    public static string Loud(string tip)
    {
        if (_loud.TryGetValue(tip, out var s))
            return s;
        if (_loud.Count > 300)
            _loud.Clear();
        return _loud[tip] = tip.Trim().TrimEnd('!', '.').ToUpperInvariant();
    }

    public string Clock => Secs is >= 0 and < 30 ? S(Secs) : "";
}
