using System.Globalization;
using System.Numerics;

namespace Afterimage;

// What the VBM modules say about this moment, read once per answer (four times a second), not once per frame.
// No Dalamud types here.
public sealed class Live
{
    public sealed record Next(float In, string Name, float Size, bool Tank, float Sure);
    public sealed record Lesson(string Name, int Hurt, int Killed, int Pulls, bool Party);

    public static readonly Live Nothing = new();

    public bool There { get; private set; }             // the VBM module answers
    public string Boss { get; private set; } = "";      // "" = no boss in front of you
    public int Earlier { get; private set; }
    public bool Timeline { get; private set; }
    public bool Ready { get; private set; } = true;
    public int Seconds { get; private set; }            // 0 = not pulled yet
    public int Overs { get; private set; }
    public string Mood { get; private set; } = "";
    public string Why { get; private set; } = "";
    public List<Lesson> Lessons { get; } = [];
    public List<Next> Coming { get; } = [];

    public static Live Read(string? status)
    {
        var res = new Live { There = status != null };
        static int I(string s) => int.TryParse(s, CultureInfo.InvariantCulture, out var v) ? v : 0;
        static float F(string s) => float.TryParse(s, CultureInfo.InvariantCulture, out var v) ? v : 0;
        foreach (var f in Rows(status))
            switch (f)
            {
                case ["fight", _, _, _, _, _, _, ..]:
                    res.Boss = f[1].Length > 0 ? PullLog.Pretty(f[1]) : "";
                    (res.Earlier, res.Timeline, res.Ready, res.Seconds, res.Overs) = (I(f[2]), f[3] == "1", f[4] == "1", I(f[5]), I(f[6]));
                    break;
                case ["mind", _, _, ..]:
                    (res.Mood, res.Why) = (f[1], f[2]);
                    break;
                case ["lesson", _, _, _, _, _, ..]:
                    res.Lessons.Add(new(Named(f[1]), I(f[2]), I(f[3]), I(f[4]), f[5] == "1"));
                    break;
                case ["next", _, _, _, _, _, _, ..]:
                    res.Coming.Add(new(F(f[1]), Named(f[6]), F(f[2]), f[3] == "1", F(f[4])));
                    break;
            }
        return res;
    }

    // some attacks have no name in the game's own data; the module then gives a number
    public static string Named(string n) => n.Length == 0 || n[0] == '#' ? "Unnamed attack" : n;

    private static IEnumerable<string[]> Rows(string? text) => (text ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.TrimEnd('\r').Split('\t'));
}

// The floor of the fight as the VBM module hands it over: its true outline, in the game's own coordinates
public sealed class Ground
{
    public int Version { get; private init; }
    public float Cx { get; private init; }
    public float Cz { get; private init; }
    public float Span { get; private init; }                                    // its longer side, in yalms
    public List<(Vector2[] Line, bool Hole)> Floor { get; } = [];               // around Cx, Cz; y = north
    public List<(Vector2[] Line, bool Hole)> Fell { get; } = [];                // what broke off when this floor came

    // a: version, ..., [6] = centre x, [7] = centre z. rim: one array a line: kind (0 floor, 1 hole in it, 2 and 3 = what broke off), x, z, x, z, ...
    public static Ground? Read(object[]? a, float[][]? rim)
    {
        if (a is not [int v, _, _, _, _, _, float cx, float cz, ..] || rim == null)
            return null;
        List<(Vector2[], bool)> floor = [], fell = [];
        var (lo, hi) = (new Vector2(float.MaxValue), new Vector2(float.MinValue));
        foreach (var l in rim)
        {
            if (l.Length < 7 || l.Length % 2 == 0 || l[0] is not (0 or 1 or 2 or 3) || l.Any(x => !float.IsFinite(x)))
                continue;
            var line = new Vector2[l.Length / 2];
            for (var i = 0; i < line.Length; ++i)
                line[i] = new(l[1 + 2 * i] - cx, cz - l[2 + 2 * i]);
            (l[0] < 2 ? floor : fell).Add((line, l[0] % 2 == 1));
            if (l[0] == 0)
                foreach (var p in line)
                    (lo, hi) = (Vector2.Min(lo, p), Vector2.Max(hi, p));
        }
        if (floor.Count == 0 || floor[0].Item2)
            return null;
        // seen from the middle of what is there, which is not always the middle VBM counts from
        var mid = (lo + hi) / 2;
        foreach (var (line, _) in floor.Concat(fell))
            foreach (ref var p in line.AsSpan())
                p -= mid;
        var g = new Ground { Version = v, Cx = cx + mid.X, Cz = cz - mid.Y, Span = Math.Clamp(MathF.Max(hi.X - lo.X, hi.Y - lo.Y), 10, 200) };
        g.Floor.AddRange(floor);
        if (fell.Count > 0 && !fell[0].Item2)
            g.Fell.AddRange(fell);
        return g;
    }

    public static Ground? Round(float x, float z, float r)
    {
        var rim = new float[1 + 2 * 48];
        for (var i = 0; i < 48; ++i)
            (rim[1 + 2 * i], rim[2 + 2 * i]) = (x + r * MathF.Sin(MathF.Tau * i / 48), z + r * MathF.Cos(MathF.Tau * i / 48));
        return Read([-2, 0, 0, 0, 0, 0, x, z], [rim]);
    }

    // is a point on it? Holes, and pieces that only touch in a corner, come out right by counting the lines on one side
    public static bool Over(List<(Vector2[] Line, bool Hole)> area, Vector2 v)
    {
        var on = false;
        foreach (var (line, _) in area)
            for (int i = 0, j = line.Length - 1; i < line.Length; j = i++)
            {
                var (a, b) = (line[i], line[j]);
                if (a.Y > v.Y != b.Y > v.Y && v.X < a.X + (v.Y - a.Y) / (b.Y - a.Y) * (b.X - a.X))
                    on = !on;
            }
        return on;
    }
}

// an attack that hit people where VBM showed nothing, from Guard ("Afterimage.Repairs", Brain\Core\Repairs.cs): fight, action, name, hits, state
public sealed record Gap(string Fight, string Name, int Hits, string State)
{
    public bool Mended => State == "corrected";

    public static List<Gap> Read(string? table)
    {
        var res = new List<Gap>();
        foreach (var l in (table ?? "").Split('\n'))
            if (l.Split('\t') is { Length: >= 5 } f && int.TryParse(f[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out var n))
                res.Add(new(PullLog.Pretty(f[0]), f[2].Length > 0 ? f[2] : "an attack without a name", n, f[4]));
        return res;
    }
}
