using System.Numerics;

namespace Afterimage;

// The hooded one, sculpted from soft shapes that flow into each other (distances to a surface), in metres, feet at 0, looking at
// you (towards -Z). He is painted in parts, each a small picture; Him.cs hangs them on joints and moves them.
public static class Bodies
{
    public enum Part { CoatBack, Trunk, CoatFront, Arm, Fore, Head, Collar }

    // where a part is in the picture (left, top, size), and which place of the body its upper left corner is. Arms: the one at +x
    public readonly record struct Cut(int X, int Y, int W, int H, float Left, float Top);
    public const float Tall = 300;              // pixels a metre
    public const int W = 1024, H = 512;
    public static readonly Cut[] Cuts =
    [
        new(6, 6, 288, 450, -0.48f, 1.575f), new(610, 6, 160, 500, -0.267f, 1.615f), new(306, 6, 288, 450, -0.48f, 1.500f),
        new(784, 6, 90, 156, 0.085f, 1.555f), new(888, 6, 84, 166, 0.128f, 1.265f), new(784, 180, 100, 130, -0.167f, 1.875f), new(894, 190, 124, 90, -0.207f, 1.655f),
    ];
    // the joints of the arm at +x
    public static readonly Vector2 Shoulder = new(0.187f, 1.440f), Elbow = new(0.262f, 1.155f), Hand = new(0.258f, 0.880f);

    private static float Flow(float a, float b, float k) { var h = Math.Clamp(0.5f + 0.5f * (b - a) / k, 0, 1); return b + (a - b) * h - k * h * (1 - h); }
    private static float Limb(Vector3 p, Vector3 a, Vector3 b, float ra, float rb)
    {
        var (u, v) = (p - a, b - a);
        var t = Math.Clamp(Vector3.Dot(u, v) / v.LengthSquared(), 0, 1);
        return (u - v * t).Length() - (ra + (rb - ra) * t);
    }
    private static float Egg(Vector3 p, Vector3 r) { var k = (p / r).Length(); return k * (k - 1) / MathF.Max(1e-4f, (p / (r * r)).Length()); }
    private static float Step(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }

    // the opening of the hood, high and narrow, pointed at the top; and what looks out of it
    private static float Gap(Vector3 q) => Egg(q - new Vector3(0, 1.684f - 0.35f * q.X, -0.105f), new(0.074f, 0.106f, 0.115f));
    private static float Mask(Vector3 q) => Egg(q - new Vector3(0, 1.680f, 0.004f), new(0.070f, 0.098f, 0.070f));

    private static float Far(Part part, Vector3 p)
    {
        var q = new Vector3(MathF.Abs(p.X), p.Y, p.Z);
        const float big = 1.06f;
        switch (part)
        {
            case Part.Head:
            {
                // a deep hood that runs to a point and lies on the shoulders; inside it a smooth mask, far back
                var d = Flow(Egg(q - new Vector3(0, 1.700f, 0.010f), new(0.118f, 0.140f, 0.130f)), Egg(q - new Vector3(0, 1.800f, 0.030f), new(0.050f, 0.066f, 0.080f)), 0.050f);
                d = Flow(d, Limb(q, new(0, 1.50f, 0.02f), new(0.030f, 1.62f, 0.01f), 0.092f, 0.088f), 0.045f);
                d += 0.0028f * MathF.Sin(46 * q.X + 14 * p.Y) * Step(0.030f, 0.080f, q.X);                                  // folds of the cloth
                d = MathF.Max(d, -Gap(q));
                return MathF.Min(d, Mask(q));
            }
            case Part.Trunk:
            {
                var d = Flow(Egg(q - new Vector3(0, 1.330f, 0), new(0.180f * big, 0.175f, 0.118f)), Egg(q - new Vector3(0, 1.10f, 0), new(0.132f, 0.17f, 0.095f)), 0.07f);
                d = Flow(d, Egg(q - new Vector3(0.078f, 1.365f, -0.070f), new(0.088f, 0.070f, 0.052f)), 0.020f);            // chest
                d = Flow(d, Egg(q - new Vector3(0, 0.94f, 0.005f), new(0.150f, 0.11f, 0.105f)), 0.06f);
                d = Flow(d, Limb(q, new(0, 1.50f, 0.015f), new(0.165f * big, 1.445f, 0.01f), 0.055f, 0.068f), 0.05f);
                d = Flow(d, Limb(q, new(0, 1.48f, 0.01f), new(0, 1.60f, 0), 0.062f, 0.050f), 0.03f);
                d = MathF.Min(d, MathF.Max(Egg(q - new Vector3(0, 0.995f, 0), new(0.152f, 0.060f, 0.114f)), MathF.Abs(q.Y - 0.995f) - 0.024f)); // belt
                // legs, straps, boots
                d = Flow(d, Limb(q, new(0.082f, 0.92f, 0), new(0.118f, 0.50f, -0.015f), 0.086f, 0.058f), 0.04f);
                d = Flow(d, Limb(q, new(0.118f, 0.50f, -0.015f), new(0.142f, 0.10f, 0.01f), 0.060f, 0.046f), 0.03f);
                d = MathF.Min(d, MathF.Max(Limb(q, new(0.082f, 0.92f, 0), new(0.118f, 0.50f, -0.015f), 0.094f, 0.066f), MathF.Abs(q.Y - 0.735f + 0.15f * q.X) - 0.016f));
                d = MathF.Min(d, MathF.Max(Limb(q, new(0.118f, 0.50f, -0.015f), new(0.142f, 0.10f, 0.01f), 0.068f, 0.056f), MathF.Abs(q.Y - 0.385f) - 0.018f));
                d = Flow(d, Egg(q - new Vector3(0.118f, 0.51f, -0.055f), new(0.042f, 0.058f, 0.030f)), 0.012f);             // knee plates
                return Flow(d, Limb(q, new(0.142f, 0.050f, 0.02f), new(0.160f, 0.036f, -0.13f), 0.050f, 0.038f), 0.03f);
            }
            case Part.Arm:
            {
                var d = Limb(p, new(0.185f, 1.440f, 0.01f), new(0.262f, 1.155f, 0.02f), 0.066f, 0.047f);
                d = Flow(d, Egg(p - new Vector3(0.196f, 1.452f, 0.01f), new(0.078f, 0.062f, 0.080f)), 0.02f);
                return d + 0.0030f * MathF.Sin(52 * p.Y + 9 * p.X) * Step(1.42f, 1.30f, p.Y);                               // creases of the sleeve
            }
            case Part.Fore:
            {
                var d = Limb(p, new(0.262f, 1.155f, 0.02f), new(0.259f, 0.955f, 0), 0.049f, 0.036f);
                d = MathF.Min(d, MathF.Max(Limb(p, new(0.262f, 1.155f, 0.02f), new(0.259f, 0.955f, 0), 0.056f, 0.044f), MathF.Abs(p.Y - 1.015f) - 0.052f)); // bracer
                d = Flow(d, Egg(p - new Vector3(0.257f, 0.888f, -0.010f), new(0.040f, 0.046f, 0.046f)), 0.014f);            // fist
                for (var k = 0; k < 4; ++k)
                    d = Flow(d, Egg(p - new Vector3(0.232f + 0.0165f * k, 0.868f + 0.003f * k, -0.046f), new(0.010f, 0.022f, 0.014f)), 0.005f);
                return d;
            }
            case Part.Collar:
            {
                var d = MathF.Abs(MathF.Sqrt(p.X * p.X + (p.Z - 0.01f) * (p.Z - 0.01f)) - 0.108f - 0.30f * MathF.Max(0, p.Y - 1.49f)) - 0.008f;
                d = MathF.Max(d, MathF.Max(p.Y - 1.622f + 0.34f * MathF.Max(0, -p.Z), 1.435f - p.Y));
                return MathF.Max(MathF.Max(d, p.Z - 0.015f), 0.052f + 0.25f * MathF.Max(0, p.Y - 1.50f) - q.X);
            }
            default:
            {
                // the coat: a thin shell with folds, open at the front, torn at the hem
                var round = MathF.Atan2(p.X, p.Z);
                var s = Math.Clamp((1.45f - p.Y) / 1.27f, 0, 1);
                var folds = 0.024f * s * MathF.Sin(9 * round + 1.5f * MathF.Sin(3 * p.Y)) + 0.009f * s * MathF.Sin(23 * round + 5 * p.Y);
                var wide = 0.205f + 0.165f * MathF.Pow(s, 1.5f) + folds;
                var shell = MathF.Abs(MathF.Sqrt(p.X * p.X + p.Z * p.Z * 2.1f) - wide) * 0.72f - 0.008f;
                var hem = 0.17f + 0.12f * Dice.Hills(4 * round + 9, 3) + 0.12f * Dice.Hills(17 * round + 30, 5);
                shell = MathF.Max(shell, MathF.Max(p.Y - 1.45f, hem - p.Y));
                if (part == Part.CoatFront)
                    return MathF.Max(MathF.Max(shell, p.Z), 0.082f + 0.16f * s - q.X);
                // the half behind him, with the back of the collar
                var neck = MathF.Abs(MathF.Sqrt(p.X * p.X + (p.Z - 0.01f) * (p.Z - 0.01f)) - 0.112f - 0.30f * MathF.Max(0, p.Y - 1.49f)) - 0.008f;
                neck = MathF.Max(neck, MathF.Max(p.Y - 1.55f, 1.435f - p.Y));
                return MathF.Max(MathF.Min(shell, neck), -p.Z);
            }
        }
    }

    // what a place of him looks like: n = the way the surface looks there
    private static Vector3 Lit(Part part, Vector3 p, Vector3 n, Ramp a, Ramp hot)
    {
        var x = MathF.Abs(p.X);
        // a hard light from above and behind, on both sides; the legs are nearly black
        var edge = Math.Clamp(1 + n.Z, 0, 1);
        var top = MathF.Max(0, Vector3.Dot(n, Vector3.Normalize(new(-0.35f, 0.85f, -0.30f))));
        var side = MathF.Max(0, Vector3.Dot(n, Vector3.Normalize(new(0.85f, 0.25f, -0.42f))));
        var high = 0.30f + 0.85f * Step(0.45f, 1.50f, p.Y);
        var coat = part is Part.CoatFront or Part.CoatBack or Part.Arm or Part.Collar;
        var b = coat ? 0.030f + 0.95f * MathF.Pow(edge, 3.2f) + 0.55f * MathF.Pow(top, 3) + 0.20f * MathF.Pow(side, 6)
                     : 0.050f + 0.80f * MathF.Pow(edge, 3) + 0.62f * top * top + 0.30f * MathF.Pow(side, 5);
        if (part == Part.CoatBack)
            b *= 0.42f;                                                     // the inside, in his shadow
        if (part == Part.Head)
            b = 0.030f + 0.85f * MathF.Pow(edge, 3.4f) + 0.38f * MathF.Pow(top, 4) + 0.16f * MathF.Pow(side, 6);
        b *= 1.10f * high;
        var c = b < 0.35f ? Vector3.Lerp(a.Dark, a.Mid, b / 0.35f) * (0.10f + 2.5f * b) : Vector3.Lerp(a.Mid, a.Light, MathF.Min(1.2f, (b - 0.35f) / 0.55f));
        switch (part)
        {
            case Part.CoatFront:
            {
                // light in the seam along the opening
                var s = Math.Clamp((1.45f - p.Y) / 1.27f, 0, 1);
                var gap = x - (0.082f + 0.16f * s);
                if (gap < 0.0085f)
                    c = a.Light * (0.55f + 0.45f * Dice.Of((int)(p.Y * 90), 3)) + a.Mid * 0.5f;
                break;
            }
            case Part.Collar:
                if (x - 0.052f - 0.25f * MathF.Max(0, p.Y - 1.50f) < 0.007f)
                    c = a.Light * 0.8f + a.Mid * 0.4f;
                break;
            case Part.Trunk:
            {
                if (MathF.Abs(p.Y - 0.995f) < 0.026f && p.Z < 0)            // the belt and its buckle
                    c = x < 0.030f ? hot.Light * (MathF.Abs(p.Y - 0.995f) < 0.014f && x < 0.020f ? 0.25f : 1.1f) : c * 1.2f + a.Light * (MathF.Abs(MathF.Abs(p.Y - 0.995f) - 0.021f) < 0.004f ? 0.55f : 0.06f);
                // seams of the armour
                var seam = p.Y is > 1.04f and < 1.27f && (x < 0.0035f || MathF.Abs(p.Y - 1.205f + 0.6f * x) < 0.0035f || MathF.Abs(p.Y - 1.135f + 0.5f * x) < 0.0035f || MathF.Abs(p.Y - 1.070f + 0.4f * x) < 0.0035f);
                seam |= p.Y is > 1.27f and < 1.46f && MathF.Abs(p.Y - 1.292f + 0.10f * x) < 0.0035f;
                if (seam && p.Z < 0)
                    c = a.Mid * 0.55f;
                if (p.Y < 0.92f && p.Y > 0.10f && p.Z < 0 && (MathF.Abs(p.Y - 0.755f + 0.15f * x) < 0.004f || MathF.Abs(p.Y - 0.362f) < 0.004f))
                    c = a.Light * 0.55f;
                // the mark on his chest: a sharp A without its bar, and two echoes of it that fade
                for (var k = 0; k < 3 && p.Z < 0; ++k)
                    if (x < 0.052f && p.Y < 1.402f - 0.026f * k && MathF.Abs(p.Y - (1.402f - 0.026f * k - 1.15f * x)) < 0.0080f + 0.05f * (0.052f - x) - 0.0015f * k)
                        c = hot.Light * (k == 0 ? 2.0f : k == 1 ? 0.85f : 0.40f);
                break;
            }
            case Part.Arm:
                if (MathF.Abs(p.Y - 1.375f + 0.35f * (p.X - 0.2f)) < 0.004f || MathF.Abs(p.Y - 1.358f + 0.35f * (p.X - 0.2f)) < 0.003f)
                    c = a.Light * 0.7f;
                break;
            case Part.Fore:
                if (p.Z < 0.01f && p.Y is > 0.963f and < 1.067f && MathF.Abs((p.Y - 0.963f) % 0.026f - 0.013f) < 0.0032f)
                    c = a.Light * 0.95f;
                break;
            case Part.Head:
            {
                var q = new Vector3(x, p.Y, p.Z);
                if (Mask(q) < 0.006f)
                    c = a.Dark * (0.10f + 0.25f * top);                                                                     // nearly nothing in there
                else if (MathF.Abs(Gap(q)) < 0.0075f && p.Z < 0)
                    c = a.Light * (0.55f + 0.35f * top);                                                                    // the seam along the edge
                if (Visor(p.X, p.Y) && p.Z < 0.02f)
                    c = hot.Light * 2.8f;
                break;
            }
        }
        return c;
    }

    // one hard line of light from side to side, thinner towards its ends
    private static bool Visor(float x, float y) { x = MathF.Abs(x); return x < 0.060f && MathF.Abs(y - 1.703f - 0.05f * x) < 0.0085f - 0.060f * x; }

    // cold steel, so the two echoes behind him can be tinted (Him.cs)
    private static readonly Ramp _steel = new(new(0.030f, 0.045f, 0.055f), new(0.330f, 0.420f, 0.470f), new(0.900f, 0.970f, 1.000f));

    public static byte[] Print(Theme c)
    {
        var f = new Film(W, H);
        for (var i = 0; i < Cuts.Length; ++i)
            Print(f, Cuts[i], (Part)i, _steel, new(c.Boss.Dark, c.Boss.Mid, Vector3.Lerp(c.Boss.Mid, c.Boss.Light, 0.55f)));
        f.Bloom(12, 0.50f);
        return f.Develop(false, 0.08f);
    }

    private static void Print(Film f, Cut r, Part part, Ramp a, Ramp hot)
    {
        var dice = new Dice(41 + (uint)part);
        for (var j = 0; j < r.H; ++j)
            for (var i = 0; i < r.W; ++i)
            {
                var p = new Vector3(r.Left + (i + 0.5f) / Tall, r.Top - (j + 0.5f) / Tall, -0.45f);
                var hit = false;
                for (var k = 0; k < 44 && p.Z < 0.36f; ++k)
                {
                    var d = Far(part, p);
                    if (d < 0.0022f)
                    {
                        hit = true;
                        break;
                    }
                    p.Z += MathF.Max(0.003f, 0.9f * d);
                }
                if (!hit)
                    continue;
                const float e = 0.004f;
                var here = Far(part, p);
                var n = Vector3.Normalize(new(Far(part, p + new Vector3(e, 0, 0)) - here, Far(part, p + new Vector3(0, e, 0)) - here, Far(part, p + new Vector3(0, 0, e)) - here));
                // grains, some of them bright; every third line a little darker: he is a signal, too
                var g = dice.Next();
                var grain = (g > 0.965f ? 1.9f : 0.62f + 0.62f * g) * (j % 3 == 0 ? 0.80f : 1);
                var col = Lit(part, p, n, a, hot) * grain;
                f.Fill(r.X + i, r.Y + j, r.X + i + 1, r.Y + j + 1, col, col);
            }
    }
}
