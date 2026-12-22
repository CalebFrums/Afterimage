using System.Numerics;

namespace Afterimage;

// The people on the map: cyborgs put together at random from bodies, heads, clothes and weapons, moved by a skeleton. Hard-edged
// armour plates, black with neon seams and visors (round limbs and big heads look like ragdolls), drawn
// straight from numbers: no pictures, no memory to speak of. In metres, feet at 0, looking towards -Z, X to the right of the picture.
public readonly record struct Bone(Vector3 P, Quaternion Q)
{
    public Vector3 On(Vector3 v) => P + Vector3.Transform(v, Q);
    public Bone Then(Vector3 at, Quaternion q) => new(On(at), Quaternion.Concatenate(q, Q));
}

public enum Rig { Human, Beast, Machine, Critter, Serpent, Crawler, Flyer, Idol, Kraken, Strider }
public enum Below { Legs, Snake, Spider, Horse }    // what somebody with two arms stands on
public enum Shed { Dust, Embers, Feathers, Bolts, Drops } // what comes off a boss when it strikes
public enum Arm { Fists, SwordShield, Axe, Lance, Bow, Staff, Book, Daggers, Gun, Greatsword, Globe, Katana, Rapier, Gunblade, Chakrams, Scythe, Nouliths, Twins, Brush, Claws }
public enum Tone : byte { Plate, Neon, Suit, Chrome }  // armour, light, the dark stuff between the plates, bare metal

// strips of cloth around a bone: from a ring at the top to a ring at the bottom; angles: 0 = in front, a full turn = 1
public sealed record Cloth(byte Bone, float Y0, float R0, float Y1, float R1, float From, float To, int Strips, float Torn = 0.05f, float Stiff = 0, bool Hem = true);
public readonly record struct Grain(int Part, byte Bone, Vector3 At, Vector3 Look, float Light, float Size, bool Neon);

public sealed class Puppet
{
    public Rig Rig;
    public Arm Arm;
    public float Tall = 1.8f;               // to the top of the head
    public float Hip = 0.98f, Trunk = 0.50f, Wide = 0.19f, Upper = 0.29f, Fore = 0.27f, Thigh = 0.47f, Shin = 0.49f, HeadUp = 0.20f;
    public bool Hovers;                     // no legs to speak of
    public int Hands = 2;                   // 4: a second pair of arms
    public float Mood;                      // 0..1: how it stands about
    public float Reach;                     // how long its weapon is, from the hand
    public Below Below;                     // no legs of its own, but the body of something else
    public int Legs = 3;                    // pairs of legs, for what crawls
    public float Stance = 0.9f;             // how far from the middle its feet are, for what crawls
    public bool Pincers;                    // the first pair of limbs is raised, not walked on
    public float TailLong = 0.30f;          // one of the three pieces of its tail
    public float Droop;                     // 0 = holds itself up, 1 = lies along the ground, hangs down
    public Shed Shed;
    public string Model = "";               // which of the bosses it is
    public float Fit = 1;                   // drawn smaller when it is broad, so that no boss hides more of the floor than another
    public (int Bone, Vector3 At) Mouth = (Jaw, new(0, 0, -0.32f)); // where the glow of a cast gathers on a creature
    public Cloth[] Cloths = [];
    public Grain[] Grains = [];
    public int[] GrainAt = [];              // where the grains of every part begin
    public string Made = "";                // what it was put together from, for the tests

    // solid parts: flat faces over shared points. A face with no normal is a sheet, seen from both sides
    public readonly record struct Part(byte Bone, int P0, int P1, int F0, int F1, int E0, int E1, Vector3 Middle, float Size);
    public readonly record struct Face(int I0, int N, Vector3 Normal, Tone Tone, float Light);
    public readonly record struct Edge(int A, int B, int F, int G, bool Seam);
    public Vector3[] Points = [];
    public Part[] Parts = [];
    public Face[] Faces = [];
    public Edge[] Edges = [];
    public int[] Index = [];

    // bones
    public const int Pelvis = 0, Chest = 1, Head = 2, ArmL = 3, ForeL = 4, ArmR = 5, ForeR = 6, LegL = 7, ShinL = 8, LegR = 9, ShinR = 10, Tool = 11, Off = 12, WingL = 13, WingR = 14, Loose = 15,
        Arm2L = 16, Fore2L = 17, Arm2R = 18, Fore2R = 19, Tail1 = 20, Tail2 = 21, Tail3 = 22, Jaw = 23, Count = 24;

    // grains spread over all faces, in random order within a part: the first half of them is still all of it
    public void Sprinkle(int count, uint seed)
    {
        var dice = new Dice(seed | 1);
        var tris = new List<(int Part, Vector3 A, Vector3 B, Vector3 C, Vector3 Look, bool Neon, float To)>();
        float all = 0;
        for (var i = 0; i < Parts.Length; ++i)
            for (var f = Parts[i].F0; f < Parts[i].F1; ++f)
                for (var k = 2; k < Faces[f].N; ++k)
                {
                    var (a, b, c) = (Points[Index[Faces[f].I0]], Points[Index[Faces[f].I0 + k - 1]], Points[Index[Faces[f].I0 + k]]);
                    all += Vector3.Cross(b - a, c - a).Length();
                    tris.Add((i, a, b, c, Faces[f].Normal, Faces[f].Tone == Tone.Neon, all));
                }
        var res = new Grain[tris.Count == 0 ? 0 : count];
        for (var n = 0; n < res.Length; ++n)
        {
            var pick = dice.Next() * all;
            var (lo, hi) = (0, tris.Count - 1);
            while (lo < hi)
            {
                var mid = (lo + hi) / 2;
                if (tris[mid].To < pick) lo = mid + 1; else hi = mid;
            }
            var t = tris[lo];
            var (u, v) = (dice.Next(), dice.Next());
            if (u + v > 1)
                (u, v) = (1 - u, 1 - v);
            res[n] = new(t.Part, Parts[t.Part].Bone, t.A + (t.B - t.A) * u + (t.C - t.A) * v, t.Look, 0.35f + 0.9f * dice.Next() * dice.Next(), 0.5f + dice.Next(), t.Neon);
        }
        Grains = [.. res.OrderBy(g => g.Part)];
        GrainAt = new int[Parts.Length + 1];
        for (int b = 0, i = 0; b <= Parts.Length; ++b)
        {
            while (i < Grains.Length && Grains[i].Part < b)
                ++i;
            GrainAt[b] = i;
        }
    }
}

// puts the parts together
public sealed class Smith(uint seed)
{
    public Dice Dice = new(seed * 2 + 11);
    public readonly Puppet P = new();
    public readonly List<Cloth> Cloths = [];
    public readonly List<string> Made = [];
    private readonly List<Vector3> _points = [];
    private readonly List<Puppet.Part> _parts = [];
    private readonly List<Puppet.Face> _faces = [];
    private readonly List<Puppet.Edge> _edges = [];
    private readonly List<int> _index = [];

    // outlines of a cut through a part, x and z from -1 to 1; the first point is the ridge in front
    public static readonly Vector2[] Limb = [new(0, -1.15f), new(0.92f, -0.42f), new(0.78f, 0.72f), new(0, 0.95f), new(-0.78f, 0.72f), new(-0.92f, -0.42f)];
    public static readonly Vector2[] Box = [new(0.55f, -1), new(1, -0.45f), new(1, 0.5f), new(0.6f, 1), new(-0.6f, 1), new(-1, 0.5f), new(-1, -0.45f), new(-0.55f, -1)];
    public static readonly Vector2[] Rib = [new(0, -1.10f), new(0.70f, -0.88f), new(1, -0.10f), new(0.70f, 0.85f), new(-0.70f, 0.85f), new(-1, -0.10f), new(-0.70f, -0.88f)];
    public static readonly Vector2[] Blade = [new(0, -1), new(1, 0), new(0, 1), new(-1, 0)];
    public static readonly Vector2[] Five = [.. Enumerable.Range(0, 5).Select(i => { var (s, c) = MathF.SinCos(MathF.Tau * i / 5); return new Vector2(s, -c); })];
    public static readonly Vector2[] Eight = [.. Enumerable.Range(0, 8).Select(i => { var (s, c) = MathF.SinCos(MathF.Tau * (i + 0.5f) / 8); return new Vector2(s, -c); })];
    public static readonly Vector2[] Ten = [.. Enumerable.Range(0, 10).Select(i => { var (s, c) = MathF.SinCos(MathF.Tau * (i + 0.5f) / 10); return new Vector2(s, -c); })];

    public int Pick(int n) => Math.Min(n - 1, (int)(Dice.Next() * n));
    public bool Maybe(float p) => Dice.Next() < p;

    private int Face(Vector3 out_, Tone tone, float light, params ReadOnlySpan<int> at)
    {
        var (a, b, c) = (_points[at[0]], _points[at[1]], _points[at[2]]);
        var n = Vector3.Cross(b - a, c - a);
        if (n.LengthSquared() < 1e-14f && at.Length > 3)
            n = Vector3.Cross(c - a, _points[at[3]] - a);
        var flip = Vector3.Dot(n, out_) < 0;
        _faces.Add(new(_index.Count, at.Length, n.LengthSquared() < 1e-14f ? Vector3.Normalize(out_ + new Vector3(0, 1e-6f, 0)) : Vector3.Normalize(flip ? -n : n), tone, light));
        for (var i = 0; i < at.Length; ++i)
            _index.Add(at[flip ? at.Length - 1 - i : i]);
        return _faces.Count - 1;
    }

    // a closed part from ring to ring. rings: middle, half width, half depth. axis: which way the rings are stacked (null = Y).
    // seams: bits of the outline's points whose long edges glow; bands: bits of the rings that glow
    public void Tube(int bone, Vector2[] cut, (Vector3 Mid, float W, float D)[] rings, Tone tone = Tone.Plate, float light = 1, int seams = 0, int bands = 0, Quaternion? turn = null)
    {
        var (n, m, p0, f0, e0) = (cut.Length, rings.Length, _points.Count, _faces.Count, _edges.Count);
        var q = turn ?? Quaternion.Identity;
        foreach (var (mid, w, d) in rings)
            foreach (var c in cut)
                _points.Add(mid + Vector3.Transform(new(c.X * w, 0, c.Y * d), q));
        var side = new int[m - 1, n];
        for (var r = 0; r + 1 < m; ++r)
            for (var i = 0; i < n; ++i)
            {
                var j = (i + 1) % n;
                var (a, b, c, e) = (p0 + r * n + i, p0 + r * n + j, p0 + (r + 1) * n + j, p0 + (r + 1) * n + i);
                var mid = (_points[a] + _points[b] + _points[c] + _points[e]) / 4;
                side[r, i] = Face(mid - (rings[r].Mid + rings[r + 1].Mid) / 2, tone, light * (0.92f + 0.16f * Dice.Next()), a, b, c, e);
            }
        Span<int> cap = stackalloc int[n];
        for (var i = 0; i < n; ++i)
            cap[i] = p0 + i;
        var lo = Face(rings[0].Mid - rings[1].Mid, tone, light, cap);
        for (var i = 0; i < n; ++i)
            cap[i] = p0 + (m - 1) * n + i;
        var hi = Face(rings[m - 1].Mid - rings[m - 2].Mid, tone, light, cap);
        for (var r = 0; r < m; ++r)
            for (var i = 0; i < n; ++i)
            {
                _edges.Add(new(p0 + r * n + i, p0 + r * n + (i + 1) % n, r == 0 ? lo : side[r - 1, i], r == m - 1 ? hi : side[r, i], (bands >> r & 1) != 0));
                if (r + 1 < m)
                    _edges.Add(new(p0 + r * n + i, p0 + (r + 1) * n + i, side[r, (i + n - 1) % n], side[r, i], (seams >> i & 1) != 0));
            }
        End(bone, p0, f0, e0);
    }

    // while this is set, whatever is built is moved, turned and made larger with it: the same head on another neck
    public (Vector3 At, Quaternion Q, float S)? Place;

    private void End(int bone, int p0, int f0, int e0)
    {
        if (Place is { } m)
        {
            for (var i = p0; i < _points.Count; ++i)
                _points[i] = m.At + Vector3.Transform(_points[i] * m.S, m.Q);
            for (var i = f0; i < _faces.Count; ++i)
                if (_faces[i].Normal != default)
                    _faces[i] = _faces[i] with { Normal = Vector3.Transform(_faces[i].Normal, m.Q) };
        }
        var sum = Vector3.Zero;
        for (var i = p0; i < _points.Count; ++i)
            sum += _points[i];
        var far = 0f;
        for (var i = p0; i < _points.Count; ++i)
            far = MathF.Max(far, Vector3.Distance(_points[i], sum / (_points.Count - p0)));
        _parts.Add(new((byte)bone, p0, _points.Count, f0, _faces.Count, e0, _edges.Count, sum / (_points.Count - p0), far));
    }

    public void Both(int left, int right, Vector2[] cut, (Vector3 Mid, float W, float D)[] rings, Tone tone = Tone.Plate, float light = 1, int seams = 0, int bands = 0)
    {
        Tube(left, cut, rings, tone, light, seams, bands);
        // the other side is its mirror image, and so are its seams
        var n = cut.Length;
        var other = 0;
        for (var i = 0; i < n; ++i)
            if ((seams >> i & 1) != 0)
                for (var j = 0; j < n; ++j)
                    if (MathF.Abs(cut[j].X + cut[i].X) < 0.01f && MathF.Abs(cut[j].Y - cut[i].Y) < 0.01f)
                        other |= 1 << j;
        Tube(right, cut, [.. rings.Select(r => (r.Mid with { X = -r.Mid.X }, r.W, r.D))], tone, light, other, bands);
    }

    // a rod, a horn, a spike, a gem: five sides, from a to b
    public void B(int bone, Vector3 a, Vector3 b, float ra, float rb, Tone tone = Tone.Plate, float light = 1, Vector2[]? cut = null)
    {
        var d = b - a;
        var len = d.Length();
        var gem = len < 0.6f * (ra + rb);
        d = len > 1e-4f ? d / len : Vector3.UnitY;
        var turn = Between(Vector3.UnitY, d);
        if (gem)
            Tube(bone, cut ?? Eight, [(a - d * ra * 0.95f, 0.38f * ra, 0.38f * ra), (a - d * ra * 0.45f, 0.90f * ra, 0.90f * ra), (b + d * rb * 0.45f, 0.90f * rb, 0.90f * rb), (b + d * rb * 0.95f, 0.38f * rb, 0.38f * rb)], tone, light, 0, 0, turn);
        else
            Tube(bone, cut ?? Five, [(a, ra, ra), (b, rb, rb)], tone, light, 0, 0, turn);
    }

    public void Both(int left, int right, Vector3 a, Vector3 b, float ra, float rb, Tone tone = Tone.Plate, float light = 1)
    {
        B(left, a, b, ra, rb, tone, light);
        B(right, a with { X = -a.X }, b with { X = -b.X }, ra, rb, tone, light);
    }

    private static Quaternion Between(Vector3 a, Vector3 b)
    {
        var dot = Vector3.Dot(a, b);
        return dot < -0.9999f ? Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI) : Quaternion.Normalize(new(Vector3.Cross(a, b), 1 + dot));
    }

    // a sheet: wings, fins, collars. seams: bits of the sides that glow
    public void F(int bone, Tone tone, float light, int seams, params Vector3[] line)
    {
        var (p0, f0, e0) = (_points.Count, _faces.Count, _edges.Count);
        _points.AddRange(line);
        for (var i = 0; i < line.Length; ++i)
        {
            _index.Add(p0 + i);
            _edges.Add(new(p0 + i, p0 + (i + 1) % line.Length, f0, -1, (seams >> i & 1) != 0));
        }
        _faces.Add(new(_index.Count - line.Length, line.Length, default, tone, light));
        End(bone, p0, f0, e0);
    }

    public void Fins(int left, int right, Tone tone, float light, int seams, params Vector3[] line)
    {
        F(left, tone, light, seams, line);
        F(right, tone, light, seams, [.. line.Select(v => v with { X = -v.X })]);
    }

    // a band of light around the front of something: a visor
    public void Band(int bone, float y0, float y1, float w, float d, float z, float from, float to, int steps, float slant = 0, Tone tone = Tone.Neon, float light = 1.5f)
    {
        var (p0, f0, e0) = (_points.Count, _faces.Count, _edges.Count);
        for (var i = 0; i <= steps; ++i)
        {
            var (s, c) = MathF.SinCos(MathF.Tau * (from + (to - from) * i / steps));
            var up = slant * MathF.Abs(s);
            _points.Add(new(w * s, y0 + up, z - d * c));
            _points.Add(new(w * s, y1 + up, z - d * c));
        }
        for (var i = 0; i < steps; ++i)
        {
            var o = p0 + 2 * i;
            Face((_points[o] + _points[o + 3]) / 2 - new Vector3(0, (y0 + y1) / 2, z), tone, light, o, o + 1, o + 3, o + 2);
        }
        End(bone, p0, f0, e0);
    }

    public void Lose(Func<int, bool> bone)
    {
        // parts of these bones go; their points stay behind unused, a few bytes
        _parts.RemoveAll(x => bone(x.Bone));
    }

    public Puppet Done(int grains, uint seed)
    {
        (P.Points, P.Parts, P.Faces, P.Edges, P.Index, P.Cloths, P.Made) = ([.. _points], [.. _parts], [.. _faces], [.. _edges], [.. _index], [.. Cloths], string.Join(", ", Made));
        foreach (var x in P.Parts)
            if (x.Bone == Puppet.Tool)
                for (var i = x.P0; i < x.P1; ++i)
                    P.Reach = MathF.Max(P.Reach, P.Points[i].Y);
        P.Sprinkle(grains, seed);
        return P;
    }
}
