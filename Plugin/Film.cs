using System.Numerics;

namespace Afterimage;

// Paints the still parts of the world once, on another thread, with everything a graphics card would do in a real game: tens of
// thousands of points, bloom, blur towards the edges, colours coming apart. The window then shows them as pictures, which costs
// next to nothing a frame. No Dalamud types here.
public sealed class Film(int w, int h)
{
    public readonly int W = w, H = h;
    private Vector3[] _c = new Vector3[w * h];
    private readonly float[] _body = new float[w * h];      // how much a pixel hides what is behind it

    // a small rectangle, x and y = the middle of its foot. solid = it hides what was painted before
    public void Dot(float x, float y, float wide, float tall, Vector3 col, float solid = 0)
    {
        float x0 = x - 0.5f * wide, x1 = x + 0.5f * wide, y0 = y - tall;
        int i0 = Math.Max(0, (int)MathF.Floor(x0)), i1 = Math.Min(W - 1, (int)MathF.Floor(x1)), j0 = Math.Max(0, (int)MathF.Floor(y0)), j1 = Math.Min(H - 1, (int)MathF.Floor(y));
        for (var j = j0; j <= j1; ++j)
        {
            var v = MathF.Min(y, j + 1) - MathF.Max(y0, j);
            for (var i = i0; i <= i1; ++i)
            {
                var a = v * (MathF.Min(x1, i + 1) - MathF.Max(x0, i));
                if (a <= 0)
                    continue;
                ref var c = ref _c[j * W + i];
                c = c * (1 - a * solid) + col * a;
            }
        }
    }

    // light that runs out upwards (or downwards: a negative length)
    public void Drip(float x, float y, float wide, float tall, Vector3 col)
    {
        var n = (int)MathF.Abs(tall);
        for (var k = 0; k < n; ++k)
        {
            var f = 1 - k / (float)n;
            Dot(x, tall > 0 ? y - k : y + k + 1, wide, 1, col * (f * f));
        }
    }

    public void Body(float x, float y, float r, float a)
    {
        for (var j = Math.Max(0, (int)(y - r)); j <= Math.Min(H - 1, (int)(y + r)); ++j)
            for (var i = Math.Max(0, (int)(x - r)); i <= Math.Min(W - 1, (int)(x + r)); ++i)
                _body[j * W + i] = MathF.Min(1, _body[j * W + i] + a);
    }

    // a box that hides everything behind it, from one colour at its top to another at its foot
    public void Fill(int x0, int y0, int x1, int y1, Vector3 top, Vector3 low)
    {
        for (var j = Math.Max(0, y0); j < Math.Min(H, y1); ++j)
            for (var i = Math.Max(0, x0); i < Math.Min(W, x1); ++i)
                (_c[j * W + i], _body[j * W + i]) = (Vector3.Lerp(top, low, (j - y0) / (float)Math.Max(1, y1 - y0)), 1);
    }

    // a row of pixels that hides what is behind it
    public void Cover(int x0, int y, int x1, float a)
    {
        for (var i = Math.Max(0, x0); i <= Math.Min(W - 1, x1); ++i)
            _body[y * W + i] = MathF.Max(_body[y * W + i], a);
    }

    public void Each(Func<float, float, Vector3, Vector3> f)
    {
        for (var j = 0; j < H; ++j)
            for (var i = 0; i < W; ++i)
                _c[j * W + i] = f(i + 0.5f, j + 0.5f, _c[j * W + i]);
    }

    // bright things light up what is around them
    public void Bloom(int reach, float much)
    {
        const int by = 4;
        var (w, h) = ((W + by - 1) / by, (H + by - 1) / by);
        var (a, b) = (new Vector3[w * h], new Vector3[w * h]);
        for (var j = 0; j < H; ++j)
            for (var i = 0; i < W; ++i)
                a[j / by * w + i / by] += _c[j * W + i] / (by * by);
        var r = Math.Max(1, reach / by / 2);
        for (var turn = 0; turn < 3; ++turn)
        {
            Slide(a, b, w, h, 1, w, r);
            Slide(b, a, h, w, w, 1, r);
        }
        for (var j = 0; j < H; ++j)
            for (var i = 0; i < W; ++i)
            {
                var (x, y) = (MathF.Max(0, (i + 0.5f) / by - 0.5f), MathF.Max(0, (j + 0.5f) / by - 0.5f));
                var (u, v) = (Math.Min(w - 1, (int)x), Math.Min(h - 1, (int)y));
                var (u1, v1) = (Math.Min(w - 1, u + 1), Math.Min(h - 1, v + 1));
                _c[j * W + i] += much * Vector3.Lerp(Vector3.Lerp(a[v * w + u], a[v * w + u1], x - u), Vector3.Lerp(a[v1 * w + u], a[v1 * w + u1], x - u), y - v);
            }
    }

    // the mean of 2r + 1 neighbours along every line
    private static void Slide(Vector3[] from, Vector3[] to, int n, int lines, int step, int next, int r)
    {
        for (var l = 0; l < lines; ++l)
        {
            var sum = Vector3.Zero;
            for (var k = -r; k <= r; ++k)
                sum += from[l * next + Math.Clamp(k, 0, n - 1) * step];
            for (var i = 0; i < n; ++i)
            {
                to[l * next + i * step] = sum / (2 * r + 1);
                sum += from[l * next + Math.Min(n - 1, i + r + 1) * step] - from[l * next + Math.Max(0, i - r) * step];
            }
        }
    }

    // a fast camera: sharp in the middle, drawn out towards the edges, where red and blue part as well
    public void Rush(float x, float y, float much, float apart)
    {
        var to = new Vector3[_c.Length];
        const int steps = 14;
        for (var j = 0; j < H; ++j)
            for (var i = 0; i < W; ++i)
            {
                var (dx, dy) = (i - x, j - y);
                var r = MathF.Sqrt(dx * dx / (W * W) + dy * dy / (H * H) * (dy > 0 ? 0.35f : 1)) * 2;
                var f = much * MathF.Pow(MathF.Max(0, r - 0.25f), 1.6f);
                var s = apart * r * r;
                var sum = Vector3.Zero;
                for (var k = 0; k < steps; ++k)
                {
                    var z = 1 - f * k / steps;
                    sum.X += At(x + dx * (z + s), y + dy * (z + s)).X;
                    var c = At(x + dx * z, y + dy * z);
                    (sum.Y, sum.Z) = (sum.Y + 0.6f * c.Y, sum.Z + 0.4f * c.Z);
                    c = At(x + dx * (z - s), y + dy * (z - s));
                    (sum.Y, sum.Z) = (sum.Y + 0.4f * c.Y, sum.Z + 0.6f * c.Z);
                }
                to[j * W + i] = sum / steps;
            }
        _c = to;
    }

    private Vector3 At(float x, float y) => _c[Math.Clamp((int)y, 0, H - 1) * W + Math.Clamp((int)x, 0, W - 1)];

    // see = 1: a picture without holes. Otherwise it only covers what is lit or solid
    public byte[] Develop(bool whole, float grain = 0)
    {
        var o = new byte[W * H * 4];
        var dice = new Dice(3);
        for (var n = 0; n < _c.Length; ++n)
        {
            var c = _c[n] * (1 + grain * (dice.Next() - 0.5f));
            c = new(1 - MathF.Exp(-1.25f * c.X), 1 - MathF.Exp(-1.25f * c.Y), 1 - MathF.Exp(-1.25f * c.Z));
            var a = whole ? 1 : MathF.Max(MathF.Min(1, _body[n]), MathF.Max(c.X, MathF.Max(c.Y, c.Z)));
            if (a > 0.002f)
                c /= a;
            (o[4 * n], o[4 * n + 1], o[4 * n + 2], o[4 * n + 3]) = (B(c.X), B(c.Y), B(c.Z), B(a));
        }
        return o;
        static byte B(float v) => (byte)(Math.Clamp(v, 0, 1) * 255 + 0.5f);
    }
}

// the pictures themselves
public static class Scenes
{
    public const int BackW = 832, BackH = 640, FloorSize = 512;
    public const float Eye = 1.55f, Skyline = 0.455f, Lens = 0.68f; // how high you stand on the plain; where the ground ends; how large a metre is one metre away

    // behind the lists and the fights: falling data and fog. Nothing in it wants to be looked at
    public static byte[] Void(Theme c)
    {
        var (f, d) = (new Film(BackW, BackH), new Dice(22));
        float w = f.W, h = f.H;
        f.Each((x, y, _) =>
        {
            var (u, v) = (x / w, y / h);
            var fog = Dice.Hills(u * 5 + 3, v * 3 + 8) * Dice.Hills(u * 2 + 9, v * 6);
            return c.SkyTop * 0.6f + c.Haze * (0.55f * fog * fog * (0.35f + MathF.Max(0, 1 - v / 0.5f))) + c.SkyLow * (0.5f * v);
        });
        for (var i = 0; i < 420; ++i)
        {
            var (a, b) = (d.Next(), d.Next());
            f.Drip(w * d.Next(), h * 0.62f * b * a, 0.8f + 2.4f * a * a * a, h * (0.05f + 0.40f * a * a), c.Rain * (0.03f + 0.22f * b * b));
        }
        for (var i = 0; i < 2600; ++i)
        {
            var (a, x, y) = (d.Next(), d.Next(), d.Next());
            var edge = MathF.Abs(2 * x - 1) + 0.7f * MathF.Abs(2 * y - 1);
            f.Dot(w * x, h * y, 1 + 2 * a * a, 1 + a, (a > 0.86f ? c.Side2 : c.Side1) * (0.35f * a * a * MathF.Max(0, edge - 0.55f)));
        }
        f.Bloom(26, 0.40f);
        f.Bloom(90, 0.12f);
        f.Each((x, y, q) => q * MathF.Min(1.25f, 0.30f + 2.2f * (q.X + q.Y + q.Z) / 3));
        return f.Develop(true, 0.16f);
    }

    // ---------------------------------------------------------------- the city at night: sky and wet ground, the moon, two rows of houses
    public const float MoonX = 0.5f, MoonY = 0.300f;            // where the moon hangs, as a share of the window
    public static byte[] World(Theme c)
    {
        var (f, d) = (new Film(BackW, BackH), new Dice(21));
        float w = f.W, h = f.H, sky = Skyline * h, s = Lens * h;
        f.Each((x, y, _) =>
        {
            var (u, v) = (x / w, y / h);
            if (y < sky)
            {
                // clouds, lit by the moon from behind
                var cloud = 0.6f * Dice.Hills(u * 4 + 3, v * 9 + 8) + 0.4f * Dice.Hills(u * 11 + 9, v * 22 + 4);
                var far = new Vector2((u - MoonX) * w / h, v - MoonY).Length();
                var lit = MathF.Exp(-far * far / 0.10f);
                var low = MathF.Pow(v / Skyline, 3);
                return c.SkyTop * 0.6f + c.Haze * (0.30f * cloud * cloud * (0.4f + low) + 0.16f * low) + c.Boss.Mid * (lit * (0.05f + 0.55f * MathF.Pow(cloud, 2.2f)) + 0.10f * low);
            }
            // plates of black stone, wet: they shine where the water stands
            var z = Eye * s / (y - sky + 1.5f);
            var a = (x - 0.5f * w) * z / s;
            var fine = MathF.Min(1, 7 / z);                             // far away the plates melt into each other
            var (pa, pz) = (a / 1.7f + 0.5f, z / 1.7f);
            var (ea, ez) = (MathF.Abs(pa - MathF.Round(pa)) * 1.7f, MathF.Abs(pz - MathF.Round(pz)) * 1.7f);
            var plate = Dice.Of((int)MathF.Floor(pa + 0.5f) + 60, (int)MathF.Floor(pz + 0.5f) + 9);
            var wet = 0.62f * Dice.Hills(a * 0.62f + 40, z * 0.55f + 7) + 0.38f * Dice.Hills(a * 2.3f + 11, z * 1.9f + 3);
            var pool = Math.Clamp((wet - 0.47f) * 9, 0, 1);
            var q = c.Floor.Dark * (0.20f + 0.35f * plate * fine + 0.35f * wet) + c.SkyTop;
            q += c.Haze * (0.03f + 0.22f * pool * MathF.Exp(-(y - sky) / (0.22f * h)));
            var seam = MathF.Min(ea, ez);
            if (seam < 0.022f + 0.004f * z)
                q *= 1 - 0.75f * fine;
            // some seams carry light
            if (Dice.Of((int)MathF.Round(pa) + 90, 4) > 0.62f && ea < 0.010f + 0.0035f * z || Dice.Of((int)MathF.Round(pz) + 50, 8) > 0.74f && ez < 0.008f + 0.004f * z)
                q += c.Edge.Mid * (0.55f * fine * (0.4f + 0.6f * Dice.Hills(a * 1.4f + 5, z * 1.4f)));
            // the way of the moon over the water, broken up
            var way = MathF.Exp(-MathF.Pow((x / w - MoonX) / 0.115f, 2)) * (0.25f + 0.75f * Dice.Hills(x * 0.02f + 3, y * 0.42f)) * MathF.Exp(-(y - sky) / (0.36f * h));
            return q + c.Boss.Mid * (way * (0.25f + 0.65f * pool)) + c.Boss.Light * (0.10f * way * way * pool);
        });
        for (var i = 0; i < 90; ++i) // a few stars, or what is left of them
            f.Dot(w * d.Next(), 0.8f * sky * d.Next(), 1, 1, c.Side1 * (0.7f * d.Next() * d.Next()));
        f.Bloom(24, 0.45f);
        // the words at the bottom need a dark ground
        f.Each((x, y, q) => q * (1 - 0.92f * Math.Clamp((y / h - 0.765f) / 0.085f, 0, 1)));
        return f.Develop(true, 0.14f);
    }

    public const int MoonSize = 420;
    public static byte[] Moon(Theme c)
    {
        var (f, d) = (new Film(MoonSize, MoonSize), new Dice(77));
        const float r = 0.36f * MoonSize, m = 0.5f * MoonSize;
        var sun = Vector3.Normalize(new(0.62f, 0.58f, -0.30f));
        f.Each((x, y, _) =>
        {
            // some lines of the signal are off
            var line = (int)(y / 5);
            var off = Dice.Of(line, 6) > 0.90f ? 16 * (Dice.Of(line, 7) - 0.5f) : 0;
            var (u, v) = ((x - m - off) / r, (m - y) / r);
            var q = u * u + v * v;
            if (q >= 1)
                return default;
            var n = new Vector3(u, v, -MathF.Sqrt(1 - q));
            var sea = 0.6f * Dice.Hills(u * 2.1f + 7, v * 2.1f + 3) + 0.4f * Dice.Hills(u * 6 + 20, v * 6 + 11);
            var pit = MathF.Pow(Dice.Hills(u * 13 + 2, v * 13 + 40), 3);
            var light = MathF.Pow(MathF.Max(0, Vector3.Dot(n, sun)), 1.15f);
            var b = (0.045f + 0.92f * light) * (0.12f + 1.25f * sea * sea * 1.35f) * (1 - 0.45f * pit) + 0.10f * MathF.Pow(q, 7);
            b *= (int)y % 4 == 0 ? 0.62f : 1;                           // it is a picture, too
            return Tone(c.Boss, Math.Clamp(b, 0, 1)) * (0.80f + 0.45f * d.Next());
        });
        for (var j = 0; j < MoonSize; ++j)
        {
            var half = r * r - (j - m) * (j - m);
            if (half > 0)
                f.Cover((int)(m - MathF.Sqrt(half)), j, (int)(m + MathF.Sqrt(half)), 1);
        }
        f.Bloom(70, 0.55f);
        return f.Develop(false, 0.05f);
    }

    public static byte[] Town(Theme c, int row)
    {
        var high = City.High[row];
        var (f, d) = (new Film(City.W, high), new Dice((uint)(41 + row)));
        var (dark, mist) = (row == 0 ? c.SkyLow * 0.8f + c.Haze * 0.07f : c.SkyTop * 0.7f, c.Haze * (row == 0 ? 0.32f : 0.15f) + c.Boss.Dark * (row == 0 ? 0.5f : 0.3f));
        foreach (var o in City.Rows[row])
        {
            var top = high - o.H;
            void Wall(int x0, int y0, int x1)
            {
                f.Fill(x0, y0, x1, high, dark, Vector3.Lerp(dark, mist, MathF.Min(1, o.H / (0.55f * high))));
                // the edge that sees the moon
                var inner = x0 + x1 < City.W ? x1 - 1 : x0;
                for (var y = y0; y < high; ++y)
                    f.Dot(inner + 0.5f, y + 1, 1, 1, c.Boss.Mid * ((row == 0 ? 0.20f : 0.42f) * (0.4f + 0.6f * d.Next()) * (1 - (y - y0) / (float)(high - y0))), 0);
                for (var x = x0; x < x1; ++x)
                    f.Dot(x + 0.5f, y0 + 1, 1, 1, c.Boss.Mid * ((row == 0 ? 0.16f : 0.34f) * d.Next()), 0);
            }
            var wide = o.W;
            if (o.Roof == 1) // a smaller block on top
                Wall(o.X + wide / 5, top - o.H / 9, o.X + wide - wide / 4);
            if (o.Roof == 3) // two pipes
                for (var k = 0; k < 2; ++k)
                    Wall(o.X + 4 + k * 9, top - 7 - 3 * k, o.X + 9 + k * 9);
            if (o.Roof == 4) // a slope
                for (var k = 0; k < wide; ++k)
                    f.Fill(o.X + k, top - k * o.H / (6 * wide), o.X + k + 1, high, dark, dark);
            Wall(o.X, top, o.X + wide);
            if (o.Roof == 2)
                f.Fill(o.X + wide / 2, top - (int)City.Mast(o), o.X + wide / 2 + 1, top, c.SkyLow + c.Haze * 0.35f, dark);
            var (cw, ch) = (o.CellW, o.CellH);
            for (var j = 1; j < o.H / ch - 1; ++j)
                for (var i = 0; i < (wide - 4) / cw; ++i)
                    if (City.Window(o, i, j) is var (bright, kind) && bright > 0)
                    {
                        var fade = 0.35f + 0.65f * MathF.Min(1, j * ch / (0.35f * o.H)); // the lower floors are in the mist
                        f.Dot(o.X + 2 + (i + 0.5f) * cw, high - j * ch, cw * 0.55f, ch * 0.55f, (kind == 1 ? c.Lost.Light * 0.75f + c.Lost.Mid * 0.25f : c.Side1) * (bright * fade * (row == 0 ? 0.42f : 0.75f)), 0.6f);
                    }
        }
        if (row == 1)
            foreach (var g in City.Signs)
            {
                var col = (g.Seed % 3) switch { 0 => c.Accent, 1 => c.Side1, _ => c.Side2 };
                f.Fill(g.X - 1, high - g.Y - g.H - 2, g.X + g.W + 1, high - g.Y + 2, c.SkyTop, c.SkyTop);
                for (var k = 0; k < g.H / g.W; ++k) // letters nobody can read
                    for (var y = 0; y < 7; ++y)
                        for (var x = 0; x < 4; ++x)
                            if (Dice.Of(g.Seed + 9 * k + x, 40 + y) > 0.42f)
                                f.Dot(g.X + 2 + x * 2, high - g.Y - g.H + k * (g.W + 1) + y + 3, 1.9f, 1, col * 1.5f, 1);
            }
        f.Bloom(12, row == 0 ? 0.35f : 0.55f);
        // mist rises between them
        f.Each((x, y, q) => Vector3.Lerp(q, mist * 0.8f, MathF.Pow(y / high, 5) * 0.75f));
        return f.Develop(false, 0.10f);
    }

    private static Vector3 Tone(Ramp r, float b) => b < 0.35f ? Vector3.Lerp(r.Dark, r.Mid, b / 0.35f) * (0.35f + b * 1.8f) : b < 0.8f ? Vector3.Lerp(r.Mid, r.Light, (b - 0.35f) / 0.45f) : Vector3.Lerp(r.Light, new(1.5f), MathF.Min(1, (b - 0.8f) * 1.5f));

    // the arena from above: north is up, the middle of the picture is the middle of the floor, FloorPart of it is the floor's span
    public const float FloorPart = 0.90f;
    public static byte[] Floor(Theme c, Ground g)
    {
        var (f, d) = (new Film(FloorSize, FloorSize), new Dice(31));
        var px = FloorPart * FloorSize / g.Span;            // pixels a yalm
        var on = new bool[FloorSize * FloorSize];
        for (var j = 0; j < FloorSize; ++j)
            for (var i = 0; i < FloorSize; ++i)
                on[j * FloorSize + i] = Afterimage.Ground.Over(g.Floor, new((i + 0.5f - FloorSize / 2) / px, (FloorSize / 2 - j - 0.5f) / px));
        var by = 40 / g.Span;
        f.Each((x, y, _) => on[(int)y * FloorSize + (int)x] ? c.Floor.Dark * 0.9f : default);
        for (var n = 0; n < 46000; ++n)
        {
            var (x, y) = (d.Next() * FloorSize, d.Next() * FloorSize);
            var (a, b) = (d.Next(), d.Next());
            if (!on[(int)y * FloorSize + (int)x])
                continue;
            var (u, v) = (x / px * by, y / px * by);
            var hill = 0.55f * Dice.Hills(u * 0.24f + 70, v * 0.24f + 70) + 0.45f * Dice.Hills(u * 0.95f + 20, v * 0.95f + 20);
            var light = MathF.Pow(Math.Clamp((hill - 0.31f) * 1.9f, 0, 1), 1.7f);
            f.Dot(x, y, 1 + 2.2f * a * hill, 0.8f + 1.5f * a * hill, a > 0.985f ? c.Edge.Light * 1.2f : Tone(c.Floor, light * (0.20f + 0.72f * b)) * 0.8f, 0.9f);
        }
        // a line every 5 yalms, so distances can be read
        for (var k = -20; k <= 20; ++k)
            for (var q = 0; q < FloorSize; q += 2)
                foreach (var (x, y) in new[] { (FloorSize / 2 + 5 * k * px, (float)q), (q, FloorSize / 2 + 5 * k * px) })
                    if (x > 0 && y > 0 && x < FloorSize && y < FloorSize && on[(int)y * FloorSize + (int)x] && d.Next() > 0.35f)
                        f.Dot(x, y, 1, 1, c.Edge.Mid * 0.30f);
        foreach (var (line, _) in g.Floor)
            for (var i = 0; i < line.Length; ++i)
            {
                var (a, b) = (line[i], line[(i + 1) % line.Length]);
                var steps = Math.Clamp((int)(Vector2.Distance(a, b) * px / 1.4f), 1, 2000);
                for (var k = 0; k < steps; ++k)
                {
                    var q = Vector2.Lerp(a, b, k / (float)steps) * px;
                    f.Dot(FloorSize / 2 + q.X + 1.4f * (d.Next() - 0.5f), FloorSize / 2 - q.Y + 1.4f * (d.Next() - 0.5f), 2, 2, c.Edge.Light * (0.5f + 0.7f * d.Next()));
                }
            }
        for (var j = 0; j < FloorSize; ++j)
            for (var i = 0; i < FloorSize; ++i)
                if (on[j * FloorSize + i])
                    f.Body(i + 0.5f, j + 0.5f, 0.4f, 0.90f);
        f.Bloom(22, 0.60f);
        return f.Develop(false, 0.12f);
    }
}
