using System.Numerics;

namespace Afterimage;

// The city on the first page. Its houses are dealt
// once, so that what is painted (Scenes.Town) and what lives on top of it (Backdrop.cs) know the same windows, masts and signs.
public static class City
{
    public const int W = 1024;
    public static readonly int[] High = [230, 330];             // how high the picture of each row is: 0 = far away, 1 = near

    public readonly record struct House(int X, int W, int H, int Roof, int CellW, int CellH, float Lit, int Seed);
    // a sign on a wall: X, Y = its lower left corner, Y up from the ground
    public readonly record struct Sign(int X, int Y, int W, int H, int Seed);
    // a window or a lamp that is not the same all the time. Kind: 0 cold, 1 warm, 2 the red lamp on a mast
    public readonly record struct Lamp(float X, float Y, float W, float H, int Kind, float Speed);

    public static readonly House[][] Rows = [Deal(11, 0), Deal(12, 1)];
    public static readonly Sign[] Signs = [.. Rows[1].Where(h => h.W > 34 && h.H > 120 && Dice.Of(h.Seed, 5) > 0.35f).Select(h =>
        new Sign(h.X + (Dice.Of(h.Seed, 6) > 0.5f ? 5 : h.W - 15), (int)(h.H * (0.42f + 0.12f * Dice.Of(h.Seed, 7))), 10, (int)(h.H * (0.24f + 0.18f * Dice.Of(h.Seed, 8))), h.Seed))];
    public static readonly Lamp[][] Lamps = [Light(0, 46), Light(1, 56)];

    private static House[] Deal(int seed, int row)
    {
        var d = new Dice((uint)seed);
        var res = new List<House>();
        for (var x = -12f; x < W;)
        {
            var w = row == 0 ? 13 + 24 * d.Next() : 30 + 52 * d.Next();
            var side = MathF.Abs(2 * (x + w / 2) / W - 1);
            // tall at both sides, low in the middle: there he stands, and the moon
            var tall = row == 0 ? 0.24f + 0.62f * MathF.Pow(side, 0.9f) : 0.04f + 0.92f * MathF.Pow(MathF.Max(0, side - 0.20f) / 0.80f, 0.8f);
            var h = High[row] * 0.90f * tall * (0.56f + 0.44f * d.Next());
            if (h > 10 && (row == 0 || side > 0.33f))
                res.Add(new((int)x, (int)w, (int)h, d.Next() > 0.45f ? 1 + (int)(3.99f * d.Next()) : 0, row == 0 ? 4 : 7, row == 0 ? 5 : 9, 0.10f + 0.42f * d.Next() * d.Next(), (int)(100000 * d.Next())));
            x += w + (row == 0 ? 3 : 9) * (d.Next() - 0.45f);
        }
        return [.. res];
    }

    // does a window have light, and which: 0 = dark, else how bright
    public static (float Bright, int Kind) Window(in House h, int i, int j)
    {
        var floor = Dice.Of(h.Seed + 7 * j, 3);                     // whole floors are dark, others work through the night
        var luck = Dice.Of(h.Seed + 31 * i, 100 + j);
        if (luck > h.Lit * (floor > 0.8f ? 2.4f : floor < 0.3f ? 0.25f : 1))
            return default;
        return (0.35f + 0.65f * Dice.Of(h.Seed + 13 * i, 200 + j), Dice.Of(h.Seed + 5 * i, 300 + j) > 0.72f ? 1 : 0);
    }

    // where the masts are: the middle of the roof
    public static float Mast(in House h) => h.Roof == 2 ? 0.16f * h.H + 8 : 0;

    private static Lamp[] Light(int row, int n)
    {
        var d = new Dice((uint)(71 + row));
        var res = new List<Lamp>();
        foreach (var h in Rows[row])
            if (h.Roof == 2)
                res.Add(new(h.X + 0.5f * h.W, h.H + Mast(h), row == 0 ? 2 : 3, row == 0 ? 2 : 3, 2, 0.5f + 0.5f * d.Next()));
        for (var tries = 0; res.Count < n && tries < 20 * n; ++tries)
        {
            var h = Rows[row][(int)(d.Next() * 0.999f * Rows[row].Length)];
            var (i, j) = ((int)(d.Next() * ((h.W - 4) / h.CellW)), 1 + (int)(d.Next() * (h.H / h.CellH - 2)));
            if (h.H < 30 || i < 0 || j < 1)
                continue;
            res.Add(new(h.X + 2 + (i + 0.5f) * h.CellW, j * h.CellH, h.CellW * 0.55f, h.CellH * 0.55f, d.Next() > 0.6f ? 1 : 0, 0.15f + 1.6f * MathF.Pow(d.Next(), 3)));
        }
        return [.. res];
    }
}
