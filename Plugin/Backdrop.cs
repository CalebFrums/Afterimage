using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Afterimage;

// The city on the first page, alive: a moon that is a bad signal, windows that go on and off, signs that flicker, traffic between the
// towers, mist, rain with its splashes, now and then lightning far away, and all of it once more in the wet ground. The painted
// part comes from Scenes (Film.cs); near and far move against each other when the mouse moves.
public sealed partial class View
{
    private readonly Pic _moonPic = new(), _far = new(), _close = new();
    private float _lit;                         // lightning, 0..1

    private float Horizon => _pos.Y + (Scenes.Skyline + 0.006f) * _size.Y;

    // a place of a row of houses on the screen: u from the left in its picture, v up from the ground
    private Vector2 InTown(int row, float u, float v) => new(_pos.X + _size.X * (-0.07f + 1.14f * u / City.W) - _lean.X * (row == 0 ? 4 : 11) * _k, Horizon + (row == 0 ? 0 : 2) * _k - v * Rise(row));
    private float Rise(int row) => (row == 0 ? 0.38f : 0.435f) * _size.Y / City.High[row];

    // true = all of it is there
    private bool World(ref Paint p, float cut)
    {
        var c = _c;
        var ready = Have(_plain, c, Scenes.BackW, Scenes.BackH, () => Scenes.World(c));
        ready &= Have(_moonPic, c, Scenes.MoonSize, Scenes.MoonSize, () => Scenes.Moon(c));
        ready &= Have(_far, c, City.W, City.High[0], () => Scenes.Town(c, 0));
        ready &= Have(_close, c, City.W, City.High[1], () => Scenes.Town(c, 1));
        if (!ready)
            return false;
        var t = (float)_time;
        Picture(ref p, _plain, cut, 1);
        p.DL.PushClipRect(_pos + Vector2.One, _pos + _size - Vector2.One, true);
        Storm(ref p, t);
        p.DL.PushClipRect(_pos, new(_pos.X + _size.X, Horizon), true);
        MoonUp(ref p, t);
        p.DL.PopClipRect();
        Beams(ref p, t);
        Houses(ref p, 0, _far, t);
        Traffic(ref p, t);
        for (var i = 0; i < 5; ++i) // mist drifts between the rows
        {
            var (a, b) = (Dice.Of(i, 501), Dice.Of(i, 502));
            var x = (a + t * (0.004f + 0.007f * b)) % 1.4f - 0.2f;
            p.Glow(new(_pos.X + x * _size.X - 7 * _k * _lean.X, Horizon - (0.03f + 0.07f * b) * _size.Y), new Vector2(0.24f, 0.055f + 0.03f * a) * _size, Vector3.Lerp(_c.Haze, _c.Boss.Mid, 0.35f), 0.17f, 16);
        }
        Houses(ref p, 1, _close, t);
        Mirror(ref p, t);
        Wet(ref p, t);
        p.DL.PopClipRect();
        return true;
    }

    private void Storm(ref Paint p, float t)
    {
        const float every = 13;
        var n = (int)(t / every);
        var into = t - n * every - 7 * Dice.Of(n, 511);
        _lit = !sight.Motion || into < 0 || into > 0.55f ? 0 : into < 0.07f ? 1 : into < 0.14f ? 0.15f : MathF.Max(0, 0.8f * (1 - (into - 0.14f) / 0.41f));
        if (_lit <= 0)
            return;
        var x = 0.08f + 0.26f * Dice.Of(n, 512);
        if (Dice.Of(n, 513) > 0.5f)
            x = 1 - x;
        var top = new Vector2(_pos.X + x * _size.X, _pos.Y);
        p.Glow(top + new Vector2(0, 0.12f * _size.Y), new Vector2(0.42f, 0.36f) * _size, _c.Side1, 0.22f * _lit, 20);
        // the bolt itself: only for a moment
        if (into > 0.20f)
            return;
        var at = top;
        var col = Col(_c.Edge.Light, 0.75f * _lit);
        for (var i = 0; i < 11; ++i)
        {
            var to = at + new Vector2((Dice.Of(n * 31 + i, 514) - 0.5f) * 0.055f * _size.X, 0.039f * _size.Y);
            p.DL.AddLine(at, to, col, (2.0f - 0.12f * i) * _k);
            if (i is 4 or 7)
                p.DL.AddLine(to, to + new Vector2((Dice.Of(n * 31 + i, 515) - 0.5f) * 0.12f * _size.X, 0.05f * _size.Y), Col(_c.Edge.Mid, 0.45f * _lit), _k);
            at = to;
        }
    }

    private void MoonUp(ref Paint p, float t)
    {
        var size = 0.80f * MathF.Min(_size.Y, 1.15f * _size.X);
        var mid = _pos + new Vector2(Scenes.MoonX * _size.X - 2.5f * _k * _lean.X, Scenes.MoonY * _size.Y + 0.006f * _size.Y * MathF.Sin(0.23f * t));
        p.Glow(mid, new Vector2(0.72f, 0.72f) * size, _c.Boss.Mid, 0.13f + 0.035f * MathF.Sin(0.9f * t), 24);
        // most of the time a thin slice of it is off; every few seconds it breaks up
        var tick = (int)(t * 13);
        var bad = sight.Motion && t % 6.3f > 5.85f;
        var slide = 1.25f * (0.09f * t % 1) - 0.12f;
        Span<(float To, float Off)> strips = stackalloc (float, float)[8];
        var m = 0;
        if (bad)
            for (var to = 0.10f; m < 7 && to < 0.95f; ++m)
            {
                to += 0.05f + 0.16f * Dice.Of(tick, 520 + m);
                strips[m] = (to, (Dice.Of(tick, 530 + m) - 0.5f) * (Dice.Of(tick, 540 + m) > 0.5f ? 0.13f : 0.01f));
            }
        else if (sight.Motion)
            (strips[0], strips[1], m) = ((slide, 0), (slide + 0.035f, 0.018f), 2);
        strips[m++] = (1, 0);
        var from = 0f;
        var (a, col) = (mid - new Vector2(size / 2), Col(Vector3.One * (0.92f + 0.08f * MathF.Sin(0.9f * t))));
        foreach (var (to, off) in strips[..m])
        {
            var end = Math.Clamp(to, 0, 1);
            if (end <= from)
                continue;
            p.DL.AddImage(_moonPic.Id, a + new Vector2(off, from) * size, a + new Vector2(1 + off, end) * size, new(0, from), new(1, end), col);
            from = end;
        }
        // marks of an instrument that turn round it
        using var o = new Spray(p, 76);
        for (var ring = 0; ring < 2; ++ring)
            for (var i = 0; i < 38; ++i)
            {
                var angle = MathF.Tau * i / 38 + (ring == 0 ? 0.035f : -0.055f) * t;
                var (s, c) = MathF.SinCos(angle);
                var open = MathF.Sin(2 * angle + 0.12f * t + 2 * ring);     // the rings have gaps that wander
                if (open < -0.15f)
                    continue;
                var r = (ring == 0 ? 0.415f : 0.455f) * size;
                var tone = Col(ring == 0 ? _c.Boss.Mid : _c.Edge.Mid, (ring == 0 ? 0.55f : 0.30f) * MathF.Min(1, 3 * (open + 0.15f)));
                o.Add(mid.X + c * r, mid.Y + s * r + _k, (i % 6 == 0 ? 3.4f : 1.6f) * _k, (i % 6 == 0 ? 3.4f : 1.6f) * _k, tone, tone);
            }
    }

    // two searchlights
    private void Beams(ref Paint p, float t)
    {
        foreach (var (u, speed, shift) in stackalloc[] { (0.17f, 0.21f, 0f), (0.86f, 0.17f, 2.4f) })
        {
            var foot = new Vector2(_pos.X + u * _size.X, Horizon);
            var angle = 0.42f * MathF.Sin(speed * t + shift) + (u < 0.5f ? 0.22f : -0.22f);
            var (s, c) = MathF.SinCos(angle);
            var (dir, side) = (new Vector2(s, -c), new Vector2(c, s));
            var end = foot + dir * 0.62f * _size.Y;
            var (full, none) = (Col(_c.Side1, 0.13f), Col(_c.Side1, 0));
            p.Quad(foot, foot, end + side * 0.045f * _size.Y, end, full, full, none, none);
            p.Quad(foot, foot, end, end - side * 0.045f * _size.Y, full, full, none, none);
        }
    }

    private void Houses(ref Paint p, int row, Pic pic, float t)
    {
        var (a, b) = (InTown(row, 0, City.High[row]), InTown(row, City.W, 0));
        p.DL.AddImage(pic.Id, a, b, Vector2.Zero, Vector2.One, Col(Vector3.One * MathF.Min(1, 0.90f + 0.10f * _lit)));
        var (rise, wide) = (Rise(row), 1.14f * _size.X / City.W);
        var lamps = City.Lamps[row];
        using (var o = new Spray(p, lamps.Length))
            for (var i = 0; i < lamps.Length; ++i)
            {
                ref readonly var l = ref lamps[i];
                float on;
                if (l.Kind == 2)
                    on = MathF.Pow(0.5f + 0.5f * MathF.Sin(2.2f * l.Speed * t + i), 6);
                else
                {
                    var step = l.Speed * 0.5f * t + 0.37f * i;
                    on = Dice.Of((int)step, 550 + i) > 0.45f ? 1 : 0;
                    if (l.Speed > 1.1f && on > 0)
                        on = Dice.Of((int)(t * 15), 600 + i) > 0.35f ? 1 : 0.2f;    // a tube that is about to go
                }
                if (on < 0.03f)
                    continue;
                var at = InTown(row, l.X, l.Y);
                var c = Col(l.Kind == 0 ? _c.Edge.Light : l.Kind == 1 ? _c.Lost.Light : _c.Accent, on * (row == 0 ? 0.55f : 0.85f));
                o.Add(at.X, at.Y, MathF.Max(1, l.W * wide), MathF.Max(1, l.H * rise), c, c);
            }
        if (row == 0)
            return;
        foreach (var g in City.Signs)
        {
            // some signs stutter, all of them light the mist around them
            var bad = Dice.Of(g.Seed, 9) > 0.6f && Dice.Of((int)(t * 12), g.Seed % 997) > 0.72f;
            var col = (g.Seed % 3) switch { 0 => _c.Accent, 1 => _c.Side1, _ => _c.Side2 };
            var (lo, hi) = (InTown(1, g.X - 1, g.Y - 1), InTown(1, g.X + g.W + 1, g.Y + g.H + 1));
            if (bad)
                p.DL.AddRectFilled(new(lo.X, hi.Y), new(hi.X, lo.Y), Col(_c.SkyTop, 0.80f));
            else
            {
                p.Glow((lo + hi) / 2, new Vector2(3.4f * (hi.X - lo.X), 0.85f * (lo.Y - hi.Y)), col, 0.15f + 0.03f * MathF.Sin(3 * t + g.Seed), 12);
                // a bright band runs down it
                var y = hi.Y + (lo.Y - hi.Y) * ((0.23f * t + Dice.Of(g.Seed, 10)) % 1);
                p.DL.AddRectFilled(new(lo.X, y), new(hi.X, y + 1.5f * _k), Col(_c.Ink, 0.28f));
            }
        }
    }

    private void Traffic(ref Paint p, float t)
    {
        for (var i = 0; i < 20; ++i)
        {
            var (a, b) = (Dice.Of(i, 561), Dice.Of(i, 562));
            var lane = i % 5;
            var way = lane % 2 == 0 ? 1 : -1;
            var go = (a + t * (0.018f + 0.022f * b) * (1 + 0.4f * lane)) % 1.2f - 0.1f;
            var x = _pos.X + _size.X * (way > 0 ? go : 1 - go);
            var y = Horizon - (0.060f + 0.047f * lane + 0.004f * MathF.Sin(i + 0.3f * t)) * _size.Y;
            var col = way > 0 ? _c.Accent : _c.Lost.Light;
            var len = (7 + 13 * b) * _k * way;
            p.Streak(new(x - len, y), new(x, y), 1.3f * _k, Col(col, 0), Col(col, 0.75f));
            p.DL.AddRectFilled(new Vector2(x - 0.8f * _k, y - 0.8f * _k), new Vector2(x + 0.8f * _k, y + 0.8f * _k), Col(Vector3.Lerp(col, Vector3.One, 0.5f)));
        }
    }

    // everything above the horizon once more in the water, upside down, in bands that slide
    private void Mirror(ref Paint p, float t)
    {
        const int bands = 15;
        var deep = 0.27f * _size.Y;
        // the moon first: a broken red way that comes towards you
        var (size, mx) = (0.80f * MathF.Min(_size.Y, 1.15f * _size.X), _pos.X + Scenes.MoonX * _size.X - 2.5f * _k * _lean.X);
        for (var j = 0; j < 22; ++j)
        {
            var f = j / 22f;
            var y = Horizon + f * 0.33f * _size.Y;
            var wide = (0.30f - 0.10f * f) * size * (0.55f + 0.45f * MathF.Sin(2.3f * j + 1.3f * t) * MathF.Sin(1.1f * j - 0.7f * t));
            var (full, none) = (Col(_c.Boss.Mid, 0.42f * (1 - f)), Col(_c.Boss.Mid, 0));
            var (h, x) = ((1.2f + 3.6f * f) * _k, mx + 5 * _k * MathF.Sin(1.6f * t + 2.2f * j) * (0.3f + f));
            p.Quad(new(x - wide, y), new(x, y), new(x, y + h), new(x - wide, y + h), none, full, full, none);
            p.Quad(new(x, y), new(x + wide, y), new(x + wide, y + h), new(x, y + h), full, none, none, full);
        }
        for (var row = 0; row < 2; ++row)
        {
            var pic = row == 0 ? _far : _close;
            var (x0, x1) = (InTown(row, 0, 0).X, InTown(row, City.W, 0).X);
            var share = MathF.Min(1, deep / (0.72f * City.High[row] * Rise(row)));
            for (var j = 0; j < bands; ++j)
            {
                var (a, b) = (j / (float)bands, (j + 1) / (float)bands);
                var slip = MathF.Sin(1.7f * t + 1.9f * j + row) * (0.4f + 3.2f * a) * _k;
                var col = Col(Vector3.One, 0.62f * MathF.Pow(1 - a, 1.2f));
                p.DL.AddImage(pic.Id, new(x0 + slip, Horizon + a * deep), new(x1 + slip, Horizon + b * deep), new(0, 1 - a * share), new(1, 1 - b * share), col);
            }
        }
    }

    private void Wet(ref Paint p, float t)
    {
        // light on the water, drops that hit it
        using (var o = new Spray(p, 130))
            for (var i = 0; i < 130; ++i)
            {
                var (a, b, w) = (Dice.Of(i, 51), Dice.Of(i, 52), Dice.Of(i, 53));
                var z = Scenes.Eye * Scenes.Lens / (0.02f + 0.30f * a);
                var at = Foot((2 * b - 1) * 1.05f * z, z);
                var beat = MathF.Max(0, MathF.Sin(t * (0.6f + 1.8f * w) + 40 * w));
                var red = MathF.Abs(at.X - _pos.X - 0.5f * _size.X) < 0.13f * _size.X;
                var c = (red ? _c.Boss : _c.Edge).At((0.20f + 0.60f * w) * beat * beat);
                o.Add(at.X, at.Y, (2.0f + 6.0f * a) * _k, _k, c, c);
            }
        if (!sight.Motion)
            return;
        for (var i = 0; i < 24; ++i)
        {
            var age = t * (1.5f + 0.7f * Dice.Of(i, 571)) + 3.7f * i;
            var n = (int)age;
            age -= n;
            if (age > 0.6f)
                continue;
            var (a, b) = (Dice.Of(n, 572 + i), Dice.Of(n, 612 + i));
            var z = Scenes.Eye * Scenes.Lens / (0.03f + 0.29f * a);
            var at = Foot((2 * b - 1) * 1.0f * z, z);
            var r = (0.03f + 0.20f * age) * Scenes.Lens * _size.Y / z;
            Ring(ref p, at, new(r, 0.30f * r), Col(_c.Edge.Mid, 0.55f * (1 - age / 0.6f)));
        }
    }

    private void Ring(ref Paint p, Vector2 at, Vector2 r, uint col)
    {
        Span<Vector2> q = stackalloc Vector2[10];
        for (var i = 0; i < q.Length; ++i)
        {
            var (s, c) = MathF.SinCos(MathF.Tau * i / q.Length);
            q[i] = at + new Vector2(c, s) * r;
        }
        p.DL.AddPolyline(ref q[0], q.Length, col, ImDrawFlags.Closed, _k);
    }

    // in front of everything: near = close to your eye
    private void Rain(ref Paint p, bool near)
    {
        if (!sight.Motion)
            return;
        var t = (float)_time;
        var lean = 0.05f + 0.13f * Wind(t);
        var n = near ? 26 : 80;
        for (var i = 0; i < n; ++i)
        {
            var (a, b, d) = (Dice.Of(i, near ? 581 : 582), Dice.Of(i, near ? 583 : 584), Dice.Of(i, near ? 585 : 586));
            var speed = near ? 1.9f + 0.8f * b : 1.1f + 0.5f * b;
            var go = (a + speed * t) % 1.15f;
            var lap = (int)(a + speed * t / 1.15f);
            var len = (near ? 0.060f + 0.05f * d : 0.025f + 0.03f * d) * _size.Y;
            var y = _pos.Y + go * (near ? 1.0f : 0.62f + 0.30f * d) * _size.Y;
            var x = _pos.X + ((Dice.Of(i + 97 * lap, 587) * 1.2f - 0.1f) * _size.X) + lean * go * _size.Y;
            var to = new Vector2(x, y);
            var col = Vector3.Lerp(_c.Rain, _c.Edge.Light, _lit);
            p.Streak(to - new Vector2(lean * len, len), to, (near ? 1.5f : 1) * _k, Col(col, 0), Col(col, (near ? 0.34f : 0.24f) + 0.3f * _lit));
        }
    }
}
