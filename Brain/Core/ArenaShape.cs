// ArenaShape: the floor as VBM draws it at one moment, as cells of 2y (4y in very big arenas).
//
// A spot learned early in a fight may be thin air later, when a part of the platform is gone.
// So every recording says which floor people stood on, a learned spot only counts on the floor it was learned on (DangerMap),
// and the radar asks the floor of this moment before it draws one.
using System.Globalization;
using BossMod;

namespace AfterimageBrain;

public sealed class ArenaShape
{
    public const float Alike = 0.9f; // shared share of two floors that makes them the same one (VBM's outlines differ by a cell)
    public readonly int Cell, X0, Z0, W, H, Count;
    public readonly float Cx, Cz;
    public readonly byte[] Bits;

    private ArenaShape(int cell, int x0, int z0, int w, int h, float cx, float cz, byte[] bits)
    {
        (Cell, X0, Z0, W, H, Cx, Cz, Bits) = (cell, x0, z0, w, h, cx, cz, bits);
        foreach (var b in bits)
            Count += System.Numerics.BitOperations.PopCount(b);
    }

    private bool Bit(int i, int j) => i >= 0 && j >= 0 && i < W && j < H && (Bits[(j * W + i) >> 3] >> ((j * W + i) & 7) & 1) != 0;
    public bool At(float x, float z) => Bit((int)MathF.Round(x / Cell) - X0, (int)MathF.Round(z / Cell) - Z0);

    public static ArenaShape? Of(WPos center, float radius, Func<WPos, bool> floor)
    {
        if (radius is not (> 1 and < 200))
            return null;
        var cell = radius > 41 ? 4 : 2;
        var r = MathF.Min(radius, 80) + 1;
        int x0 = (int)MathF.Floor((center.X - r) / cell), z0 = (int)MathF.Floor((center.Z - r) / cell);
        int w = (int)MathF.Ceiling((center.X + r) / cell) - x0 + 1, h = (int)MathF.Ceiling((center.Z + r) / cell) - z0 + 1;
        var bits = new byte[(w * h + 7) / 8];
        for (var j = 0; j < h; ++j)
            for (var i = 0; i < w; ++i)
                if (floor(new((x0 + i) * cell, (z0 + j) * cell)))
                    bits[(j * w + i) >> 3] |= (byte)(1 << ((j * w + i) & 7));
        var s = new ArenaShape(cell, x0, z0, w, h, center.X, center.Z, bits);
        return s.Count > 0 ? s : null;
    }

    public bool Equal(ArenaShape o) => ReferenceEquals(this, o) || (Cell, X0, Z0, W, H) == (o.Cell, o.X0, o.Z0, o.W, o.H) && Bits.AsSpan().SequenceEqual(o.Bits);

    // the same floor, give or take a tenth: whether a spot learned on one is worth anything on the other
    public bool Same(ArenaShape o)
    {
        if (ReferenceEquals(this, o))
            return true;
        if (Cell != o.Cell)
            return false;
        var both = 0;
        for (var j = 0; j < H; ++j)
            for (var i = 0; i < W; ++i)
                if (Bit(i, j) && o.Bit(i + X0 - o.X0, j + Z0 - o.Z0))
                    ++both;
        return both >= Alike * (Count + o.Count - both);
    }

    public string Save() => string.Create(CultureInfo.InvariantCulture, $"{Cell},{X0},{Z0},{W},{H},{Cx:0.0},{Cz:0.0},{Convert.ToHexString(Bits)}");

    public static ArenaShape? Load(string text)
    {
        var f = text.Split(',');
        var c = CultureInfo.InvariantCulture;
        if (f.Length != 8 || !int.TryParse(f[0], c, out var cell) || !int.TryParse(f[1], c, out var x0) || !int.TryParse(f[2], c, out var z0) || !int.TryParse(f[3], c, out var w) || !int.TryParse(f[4], c, out var h)
            || !float.TryParse(f[5], c, out var cx) || !float.TryParse(f[6], c, out var cz) || cell is < 1 or > 8 || w is < 1 or > 200 || h is < 1 or > 200 || f[7].Length != (w * h + 7) / 8 * 2)
            return null;
        try { return new(cell, x0, z0, w, h, cx, cz, Convert.FromHexString(f[7])); } catch (FormatException) { return null; }
    }

    // ---- the floor of a running fight: looked at again only when VBM swaps its outline, four times a second at most
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<BossModule, Eye> _eyes = [];
    private sealed class Eye { public ArenaBounds? Bounds; public WPos Center; public DateTime Next; public ArenaShape? Shape; }

    // The true outline, for the Afterimage window only (nothing here decides with it). One array per closed line:
    // [kind, x, z, x, z, ...], kind 0 = floor, 1 = a hole in the floor before it, 2 and 3 = the same for what broke off just now.
    public float[][] Rim { get; private set; } = [];

    private static void Lines(List<float[]> to, RelSimplifiedComplexPolygon? poly, WPos center, int kind)
    {
        foreach (var part in poly?.Parts ?? [])
        {
            void Add(ReadOnlySpan<WDir> line, int k)
            {
                float area = 0;
                for (var i = 0; i < line.Length; ++i)
                    area += line[i].Cross(line[(i + 1) % line.Length]) / 2;
                if (line.Length < 3 || line.Length > 2000 || MathF.Abs(area) < 3)
                    return; // slivers between two outlines of the same edge
                var a = new float[1 + 2 * line.Length];
                a[0] = k;
                for (var i = 0; i < line.Length; ++i)
                    (a[1 + 2 * i], a[2 + 2 * i]) = (center.X + line[i].X, center.Z + line[i].Z);
                to.Add(a);
            }
            var before = to.Count;
            Add(part.Exterior, kind);
            if (to.Count > before)
                foreach (var h in part.Holes)
                    Add(part.Interior(h), kind + 1);
        }
    }

    private static float[][] Outline(ArenaBounds now, WPos at, ArenaBounds? old, WPos oldAt)
    {
        List<float[]> res = [];
        try
        {
            if (now.ShapeSimplified.Parts.Count == 0)
                now.ScreenHalfSize = 150; // VBM works its outline out when the radar first draws it, by this same line
            Lines(res, now.ShapeSimplified, at, 0);
            if (old != null && (at - oldAt).Length() < 60)
            {
                var clip = new PolygonClipper(); // our own: VBM's belongs to its drawing
                Lines(res, clip.Difference(new(old.ShapeSimplified.Transform(oldAt - at, new(0, 1))), new(now.ShapeSimplified)), at, 2);
            }
        }
        catch { } // the window shows its mark instead
        return [.. res];
    }

    public static ArenaShape? Now(BossModule? m)
    {
        if (m == null)
            return null;
        var e = _eyes.GetValue(m, _ => new());
        var now = m.WorldState.CurrentTime;
        if (ReferenceEquals(e.Bounds, m.Bounds) && e.Center == m.Center || now < e.Next)
            return e.Shape;
        var (old, oldAt) = (e.Bounds, e.Center);
        (e.Bounds, e.Center, e.Next) = (m.Bounds, m.Center, now.AddSeconds(0.25));
        var s = Of(m.Center, m.Bounds.Radius, p => m.Bounds.Contains(p - m.Center));
        if (s != null && (e.Shape == null || !e.Shape.Equal(s)))
        {
            s.Rim = Outline(m.Bounds, m.Center, old, oldAt);
            e.Shape = s;
        }
        return e.Shape;
    }
}
