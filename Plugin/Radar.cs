using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Globalization;
using System.Numerics;

namespace Afterimage;

// Everything VBM's radar shows at this moment, as Afterimage's Module\RadarFeed.cs hands it over (the layout is written there),
// plus the outlines of the zones. Read about 15 times a second. No Dalamud types: the preview and the checks use it too.
public sealed class Radar
{
    public enum Kind { Other, Aoe, SafeInside, Danger, Safe, Me, Enemy, Object, Marked, Mate, Vulnerable, Border, Floor, Trap, Go }
    [Flags] public enum Is { Me = 1, Dead = 2, Foe = 4, Boss = 8, Targetable = 16, MyTarget = 32, Focus = 64, Fighting = 128, Casting = 256, Alliance = 512 }
    public const float Never = 999;

    public readonly record struct Body(float X, float Z, float Turn, int Job, float Health, Is Who, float Ring, float CastLeft, float CastLong, int Slot, Kind Means, int Id, int Target, string Name, string Casts)
    {
        public bool Has(Is what) => (Who & what) != 0;
        public int Key => Has(Is.Foe) ? -1 - Id : Id;
    }
    // what somebody did last (Kind as in Afterimage's Module\Deeds.cs) and what hit them last, in seconds ago
    public readonly record struct Deed(float Ago, int Kind, uint Action, float HurtAgo, float Hurt)
    {
        public static readonly Deed None = new(99, 0, 0, 99, 0);
    }
    public readonly record struct Call(int What, float In, bool Mine);
    public readonly record struct Step(float In, string Name);
    // a place to be in. In = seconds (Never = nobody knows), You = it wants you, Here = you are in it
    public readonly record struct Goal(int What, float X, float Z, float R, float In, int Inside, int Need, int Most, bool You, bool Here)
    {
        public const int Stack = 1, Tower = 2, Spot = 3, Somebody = 4;
    }
    // one line around a zone
    public readonly record struct Edge(float Ax, float Az, float Bx, float Bz, int Of);

    public float Cx, Cz, R, Camera, Seconds = -1, Countdown = -1;
    public int Pulse;
    public float[] Tris = [], Heat = [], Arrows = [], Marks = [], Place = [];
    public (Kind Kind, bool Front, uint Col, float Secs)[] Zones = [];  // one a triangle; Secs = until it goes off, Never = not known
    public List<Edge> Edges = [];
    public List<Body> People = [];
    public List<Deed> Deeds = [];               // one for each of them
    public bool Told;                           // the feed says who does what (Guard v11)
    public List<(bool Risk, string Text)> Tips = [];
    public string[] All = [];
    public List<Call> Calls = [];
    public List<Step> Next = [];
    public List<Goal> Goals = [];
    public float[] Good = [], GoodRim = [];     // the floor that stays good when the next blow lands: triangles, and lines around it
    public float GoodIn, GoodShare = 1;
    public float Deadly = Never, SafeX = float.NaN, SafeZ = float.NaN, SafeFar, SafeFloor = 1;
    public bool WayOut => Deadly < Never && !float.IsNaN(SafeX);
    public Goal? Aim;                           // the place to be in that waits for you
    public Vector2? To;                         // where to go now: out of danger, or into that place
    public float Far;                           // yalms to it
    public bool Burning;                        // that place lies in something that burns: be there only when it counts

    public Body? Me { get { foreach (var b in People) if (b.Has(Is.Me)) return b; return null; } }
    public Body? Boss { get { foreach (var b in People) if (b.Has(Is.Boss)) return b; return null; } }

    // where in a place to stand: the nearest spot well inside, but not one that something else burns (a puddle under a stack)
    private Vector2 Inside(Goal a, Vector2 me)
    {
        var mid = new Vector2(a.X, a.Z);
        var d = me - mid;
        var best = mid + d * (MathF.Min(1, 0.6f * a.R / MathF.Max(0.1f, d.Length())));
        // on burning ground nobody waits; seconds unknown = it can come any moment
        var enough = MathF.Min(a.In, 3) - 0.25f;
        var lasts = At(best.X, best.Y);
        if (Heat.Length < 6 || lasts >= enough)
            return best;
        var way = float.MaxValue;
        for (var ring = 0; ring <= 4; ++ring)
            for (var k = 0; k < (ring == 0 ? 1 : 16); ++k)
            {
                var (s, c) = MathF.SinCos(MathF.Tau * k / 16);
                var p = mid + 0.2f * ring * a.R * new Vector2(s, c);
                // a little room on every side, or it is one step from burning
                var t = MathF.Min(At(p.X, p.Y), MathF.Min(MathF.Min(At(p.X + 0.5f, p.Y), At(p.X - 0.5f, p.Y)), MathF.Min(At(p.X, p.Y + 0.5f), At(p.X, p.Y - 0.5f))));
                var far = Vector2.Distance(p, me);
                var (good, was) = (t >= enough, lasts >= enough);
                if (good && !was || good == was && (good ? far < way : t > lasts + 0.05f || t > lasts - 0.05f && far < way))
                    (best, lasts, way) = (p, t, far);
            }
        Burning = lasts < enough;
        return best;
    }

    // seconds until a place turns deadly
    public float At(float x, float z)
    {
        if (Heat.Length < 6)
            return Never;
        var (i, j) = ((int)MathF.Round((x - Heat[0]) / Heat[2]), (int)MathF.Round((z - Heat[1]) / Heat[2]));
        return i < 0 || j < 0 || i >= (int)Heat[3] || j >= (int)Heat[4] ? Never : Heat[5 + j * (int)Heat[3] + i];
    }

    [MethodImpl(Warm.Hot)]
    public static Radar? Read(object[]? a)
    {
        const int body = 13;
        if (a is not [1, float[] { Length: >= 7 } head, float[] tris, int[] info, uint[] cols, float[] heat, float[] people, string[] said, string[] tips, string[] all, float[] arrows, float[] calls, float[] { Length: >= 5 } way, string[] next, float[] marks, float[] place, .. var more])
            return null;
        if (tris.Length != 6 * info.Length || cols.Length != info.Length || people.Length != body * said.Length || !float.IsFinite(head[0] + head[1] + head[2]))
            return null;
        if (heat.Length > 0 && (heat.Length < 6 || heat.Length != 5 + (int)heat[3] * (int)heat[4] || !(heat[2] > 0)))
            heat = [];
        var r = new Radar
        {
            Cx = head[0], Cz = head[1], R = head[2], Camera = float.IsFinite(head[3]) ? head[3] : 0, Seconds = head[4], Countdown = head[5], Pulse = (int)head[6], Tris = tris, Heat = heat, Arrows = arrows, Marks = marks, Place = place, All = all,
            Deadly = way[0], SafeX = way[1], SafeZ = way[2], SafeFar = way[3], SafeFloor = way[4],
        };
        const int deed = 5;
        var did = more is [_, _, float[] d, ..] && d.Length == deed * said.Length ? d : [];
        r.Told = more.Length > 2;
        for (var i = 0; i < said.Length; ++i)
        {
            var p = people.AsSpan(body * i, body);
            if (!float.IsFinite(p[0] + p[1] + p[2]))
                continue;
            var t = said[i].Split('\t');
            r.People.Add(new(p[0], p[1], p[2], (int)p[3], p[4], (Is)(int)p[5], p[6], p[7], p[8], (int)p[9], (Kind)(int)p[10], (int)p[11], (int)p[12], t[0], t.Length > 1 ? t[1] : ""));
            r.Deeds.Add(did.Length > 0 && float.IsFinite(did[deed * i] + did[deed * i + 2] + did[deed * i + 3] + did[deed * i + 4]) ? new(did[deed * i], (int)did[deed * i + 1], (uint)Math.Clamp(did[deed * i + 2], 0, 1e7f), did[deed * i + 3], did[deed * i + 4]) : Deed.None);
        }
        foreach (var t in tips)
            if (t.Length > 1)
                r.Tips.Add((t[0] == '1', t[1..]));
        for (var i = 0; i + 2 < calls.Length; i += 3)
            r.Calls.Add(new((int)calls[i], calls[i + 1], calls[i + 2] > 0));
        foreach (var n in next)
            if (n.Split('\t') is [var secs, var name, ..] && float.TryParse(secs, NumberStyles.Float, CultureInfo.InvariantCulture, out var s))
                r.Next.Add(new(s, name));
        if (more is [float[] goals, float[] stays, ..]) // Guard v11
        {
            for (var i = 0; i + 9 < goals.Length; i += 10)
                if (float.IsFinite(goals[i + 1] + goals[i + 2] + goals[i + 3]))
                    r.Goals.Add(new((int)goals[i], goals[i + 1], goals[i + 2], goals[i + 3], goals[i + 4], (int)goals[i + 5], (int)goals[i + 6], (int)goals[i + 7], goals[i + 8] > 0, goals[i + 9] > 0));
            r.Whither();
            r.Stays(stays);
        }
        else
            r.Whither();
        r.Zones = new (Kind, bool, uint, float)[info.Length];
        for (var i = 0; i < info.Length; ++i)
        {
            var kind = (Kind)(info[i] & 255);
            var secs = Never;
            if (kind is Kind.Aoe or Kind.Danger or Kind.Trap && (info[i] >> 8 & 255) == 0)
                secs = r.At((tris[6 * i] + tris[6 * i + 2] + tris[6 * i + 4]) / 3, (tris[6 * i + 1] + tris[6 * i + 3] + tris[6 * i + 5]) / 3);
            else if (kind == Kind.Go)
                secs = info[i] >> 16 is var g && g < r.Goals.Count ? r.Goals[g].You || r.Goals[g].Here ? MathF.Min(r.Goals[g].In, 60) : Never : Never; // Never = it does not need you
            r.Zones[i] = (kind, (info[i] >> 8 & 255) != 0, cols[i], secs);
        }
        r.Outline();
        return r;
    }

    // which place to go to: the one that comes first, then the nearest. Several spots at once are places for the whole party: which
    // one is yours only you know
    private void Whither()
    {
        if (Me is not { } me || me.Has(Is.Dead))
            return;
        var spots = 0;
        var here = false;
        foreach (var g in Goals)
        {
            spots += g.What >= Goal.Spot ? 1 : 0;
            here |= g.Here && g.You;
        }
        var best = float.MaxValue;
        foreach (var g in Goals)
        {
            if (here || !g.You || g.Here || g.What >= Goal.Spot && spots > 1 || g.In is > 12 and < Never)
                continue;
            var cost = 100 * MathF.Min(g.In, 13) + new Vector2(g.X - me.X, g.Z - me.Z).Length();
            if (cost < best)
                (best, Aim) = (cost, g);
        }
        if (WayOut)
        {
            (To, Far) = (new(SafeX, SafeZ), SafeFar);
            // the way out leads into one of them: then that is what it is about
            Aim = null;
            foreach (var g in Goals)
                if (g.You && !g.Here && new Vector2(g.X - SafeX, g.Z - SafeZ).Length() < g.R + 0.8f)
                    Aim = g;
        }
        else if (Aim is { } a)
        {
            var p = Inside(a, new(me.X, me.Z));
            (To, Far) = (p, Vector2.Distance(p, new(me.X, me.Z)));
        }
    }

    // the floor that stays good: marching squares over the map of distances to the danger, so its rim lies where the danger ends and not on
    // the lines of a grid. Rows of whole cells become one long strip
    [MethodImpl(Warm.Hot)]
    private void Stays(float[] f)
    {
        if (f.Length < 7 || !(f[2] > 0) || f[3] is not (> 1 and < 200) || f[4] is not (> 1 and < 200) || f.Length != 7 + (int)f[3] * (int)f[4])
            return;
        var (x0, z0, cell, w, h) = (f[0], f[1], f[2], (int)f[3], (int)f[4]);
        (GoodIn, GoodShare) = (f[5], f[6]);
        // a stack or a tower is shown as what it is
        if (GoodShare < 0.12f)
            foreach (var g in Goals)
                if (g.You && (int)MathF.Round((g.X - x0) / cell) is var gi && (int)MathF.Round((g.Z - z0) / cell) is var gj && gi >= 0 && gj >= 0 && gi < w && gj < h && f[7 + gj * w + gi] > 0)
                    return;
        // one row more on every side, so it reaches the rim of the floor
        float V(int i, int j)
        {
            var (ci, cj) = (Math.Clamp(i, 0, w - 1), Math.Clamp(j, 0, h - 1));
            var v = f[7 + cj * w + ci];
            if (ci == i && cj == j || v <= 0)
                return v;
            var (di, dj) = (Math.Clamp(2 * ci - i, 0, w - 1), Math.Clamp(2 * cj - j, 0, h - 1));
            return 2 * v - f[7 + dj * w + di];
        }
        // the same floor as at the last reading (it changes when the zones do, not 15 times a second): the same triangles. All but the
        // seconds and the share (numbers 5 and 6) must be the same to the last bit
        var now = MemoryMarshal.AsBytes(f.AsSpan());
        var was = MemoryMarshal.AsBytes(_field.AsSpan());
        if (now.Length == was.Length && now[..20].SequenceEqual(was[..20]) && now[28..].SequenceEqual(was[28..]))
        {
            (Good, GoodRim) = (_good, _goodRim);
            return;
        }
        (_tris, _rims) = (0, 0);
        Span<Vector2> poly = stackalloc Vector2[8];
        Span<float> v = stackalloc float[4];
        Span<Vector2> c = stackalloc Vector2[4];
        for (var j = -1; j < h; ++j)
        {
            var run = int.MinValue;
            void Flush(int end)
            {
                if (run == int.MinValue)
                    return;
                var (l, r, t, b) = (x0 + run * cell, x0 + end * cell, z0 + j * cell, z0 + (j + 1) * cell);
                Put(ref _tri, ref _tris, [l, t, r, t, r, b, l, t, r, b, l, b]);
                run = int.MinValue;
            }
            for (var i = -1; i < w; ++i)
            {
                (v[0], v[1], v[2], v[3]) = (V(i, j), V(i + 1, j), V(i + 1, j + 1), V(i, j + 1));
                var on = (v[0] > 0 ? 1 : 0) + (v[1] > 0 ? 1 : 0) + (v[2] > 0 ? 1 : 0) + (v[3] > 0 ? 1 : 0);
                if (on == 4)
                {
                    if (run == int.MinValue)
                        run = i;
                    continue;
                }
                Flush(i);
                if (on == 0)
                    continue;
                (c[0], c[1], c[2], c[3]) = (new(x0 + i * cell, z0 + j * cell), new(x0 + (i + 1) * cell, z0 + j * cell), new(x0 + (i + 1) * cell, z0 + (j + 1) * cell), new(x0 + i * cell, z0 + (j + 1) * cell));
                var n = 0;
                Vector2? left = null;
                Vector2? came = null;
                for (var k = 0; k < 4; ++k)
                {
                    var q = (k + 1) & 3;
                    if (v[k] > 0)
                        poly[n++] = c[k];
                    if (v[k] > 0 == v[q] > 0)
                        continue;
                    var cut = Vector2.Lerp(c[k], c[q], v[k] / (v[k] - v[q]));
                    poly[n++] = cut;
                    if (v[k] > 0)
                        left = cut;
                    else if (left is { } l0)
                    {
                        Put(ref _rim, ref _rims, [l0.X, l0.Y, cut.X, cut.Y]);
                        left = null;
                    }
                    else
                        came = cut;
                }
                if (left is { } l1 && came is { } c1)
                    Put(ref _rim, ref _rims, [l1.X, l1.Y, c1.X, c1.Y]);
                for (var k = 2; k < n; ++k)
                    Put(ref _tri, ref _tris, [poly[0].X, poly[0].Y, poly[k - 1].X, poly[k - 1].Y, poly[k].X, poly[k].Y]);
            }
            Flush(w);
        }
        (Good, GoodRim) = (_good, _goodRim) = (_tri.AsSpan(0, _tris).ToArray(), _rim.AsSpan(0, _rims).ToArray());
        if (_field.Length != f.Length)
            _field = new float[f.Length];
        f.CopyTo(_field, 0);
    }

    // What a reading is worked out in: arrays that stay, so that a reading leaves little behind for the collector (it was 23-45 KB each,
    // 15 times a second, with blocks of over 85 KB among them). One reader at a time: the window reads while it draws, and the preview
    // and the checks read on one thread too
    private static float[] _tri = new float[4096], _rim = new float[1024], _field = [], _good = [], _goodRim = [];
    private static int _tris, _rims;
    private static void Put(ref float[] to, ref int n, ReadOnlySpan<float> more)
    {
        if (n + more.Length > to.Length)
            Array.Resize(ref to, Math.Max(2 * to.Length, n + more.Length));
        more.CopyTo(to.AsSpan(n));
        n += more.Length;
    }

    // an edge that only one triangle has is the rim of its zone
    private struct Found
    {
        public long A, B;
        public int At, Times;   // At = three times its triangle, plus which of its sides
    }
    private static int[] _slot = [];
    private static Found[] _found = new Found[256];
    [MethodImpl(Warm.Hot)]
    private void Outline()
    {
        var n = 0;
        foreach (var z in Zones)
            if (!z.Front)
                ++n;
        if (n == 0)
            return;
        var size = 64;
        while (size < 6 * n)
            size *= 2;
        if (_slot.Length < size)
            _slot = new int[size];
        Array.Clear(_slot, 0, size);
        if (_found.Length < 3 * n)
            _found = new Found[Math.Max(3 * n, 2 * _found.Length)];
        var (found, count) = (_found, 0);
        long Key(float x, float z) => (long)MathF.Round((x - Cx) * 16) << 32 ^ (uint)(int)MathF.Round((z - Cz) * 16);
        for (var i = 0; i < Zones.Length; ++i)
        {
            if (Zones[i].Front)
                continue;
            for (var e = 0; e < 3; ++e)
            {
                var (o, q) = (6 * i + 2 * e, 6 * i + 2 * ((e + 1) % 3));
                var (a, b) = (Key(Tris[o], Tris[o + 1]), Key(Tris[q], Tris[q + 1]));
                if (a == b)
                    continue;
                if (a > b)
                    (a, b) = (b, a);
                var h = (int)((ulong)((a * 31 + b) * 0x5851F42D4C957F2D) >> 40) & size - 1;
                while (_slot[h] != 0 && (found[_slot[h] - 1].A != a || found[_slot[h] - 1].B != b || Zones[found[_slot[h] - 1].At / 3].Kind != Zones[i].Kind))
                    h = h + 1 & size - 1;
                if (_slot[h] == 0)
                {
                    found[count++] = new() { A = a, B = b, At = 3 * i + e, Times = 1 };
                    _slot[h] = count;
                }
                else
                    found[_slot[h] - 1].Times = 2;
            }
        }
        var lone = 0;
        for (var k = 0; k < count; ++k)
            lone += found[k].Times == 1 ? 1 : 0;
        Edges = new(lone);
        for (var k = 0; k < count; ++k)
        {
            if (found[k].Times != 1)
                continue;
            var (i, e) = (found[k].At / 3, found[k].At % 3);
            var (o, q) = (6 * i + 2 * e, 6 * i + 2 * ((e + 1) % 3));
            Edges.Add(new(Tris[o], Tris[o + 1], Tris[q], Tris[q + 1], i));
        }
    }
}
