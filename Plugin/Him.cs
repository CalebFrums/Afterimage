using System.Numerics;
using System.Runtime.CompilerServices;
using Dalamud.Bindings.ImGui;

namespace Afterimage;

// The hooded one on the first page, alive. The seven painted parts of him (Bodies.cs) hang on
// joints like a puppet of paper, but every part is a net that bends: he breathes, shifts his weight, turns after your mouse, the
// coat flies in the wind of the rain, and every few seconds he does something: looks away, looks at his fist, cracks his knuckles.
public sealed partial class View
{
    private const float Turn = 7.0f;            // seconds from one thing he does to the next

    // how he stands in this picture; angles in radians, lengths in metres
    private struct Stance
    {
        public float Breath, Sway, Yaw, Nod, Look, Gust, Shake, FistR, FistL;
        public float Up0, Bend0, In0, Up1, Bend1, In1; // the two arms: away from the body, elbow, hand towards the middle
    }
    private Stance _he;

    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }

    // the wind that moves the coat and the rain, -1..1 and mostly to one side
    private float Wind(float t) => 0.45f + 0.35f * MathF.Sin(0.31f * t) + 0.25f * MathF.Sin(0.83f * t + 1) + 0.12f * MathF.Sin(2.1f * t + 4);

    private void Stand()
    {
        var t = (float)_time;
        ref var h = ref _he;
        var n = (int)(t / Turn);
        var u = t - n * Turn;
        var luck = Dice.Of(n, 901);
        var on = Smooth(0.8f, 1.7f, u) * (1 - Smooth(4.6f, 5.8f, u));   // slowly there, held, slowly back
        var (look, down, fr, fl, crack) = luck switch
        {
            < 0.20f => (-0.62f, 0f, 0f, 0f, 0f),
            < 0.40f => (0.62f, 0f, 0f, 0f, 0f),
            < 0.62f => (0.16f, 0.50f, 1f, 0f, 0f),
            < 0.76f => (-0.16f, 0.45f, 0f, 1f, 0f),
            < 0.92f => (0f, 0.35f, 1f, 1f, 1f),
            _ => (0f, -0.35f, 0f, 0f, 0f),                              // up at the sky
        };
        h.Breath = MathF.Sin(1.45f * t);
        h.Sway = 0.013f * MathF.Sin(0.52f * t);
        h.Yaw = 0.20f * _lean.X + 0.05f * MathF.Sin(0.29f * t) + 0.12f * look * on;
        h.Look = 0.42f * _lean.X + 0.07f * MathF.Sin(0.41f * t + 1) + look * on;
        h.Nod = 0.30f * _lean.Y + 0.05f * MathF.Sin(0.67f * t) + down * on;
        h.Gust = Wind(t);
        h.Shake = crack * on * MathF.Sin(38 * t) * Smooth(2.4f, 2.6f, u) * (1 - Smooth(3.0f, 3.2f, u));
        (h.FistR, h.FistL) = (fr * on, fl * on);
        var swing = 0.018f * MathF.Sin(0.52f * t + 0.6f);
        (h.Up0, h.Bend0, h.In0) = (0.03f + swing + 0.012f * h.Breath + 0.10f * h.FistR, 0.18f + 0.05f * h.Breath + (crack > 0 ? 1.55f : 2.05f) * h.FistR, 0.55f + (crack > 0 ? 0.72f : 0.10f) * h.FistR + 0.10f * h.Shake);
        (h.Up1, h.Bend1, h.In1) = (0.03f - swing + 0.012f * h.Breath + 0.10f * h.FistL, 0.18f + 0.05f * h.Breath + (crack > 0 ? 1.55f : 2.05f) * h.FistL, 0.55f + (crack > 0 ? 0.72f : 0.10f) * h.FistL - 0.10f * h.Shake);
    }

    // a place of the trunk, z towards you is minus
    private Vector2 Trunk(float x, float y, float z)
    {
        ref readonly var h = ref _he;
        var chest = MathF.Exp(-(y - 1.33f) * (y - 1.33f) * 21);
        var up = y / 1.7f;
        return new(x * (1 + 0.016f * h.Breath * chest) - z * MathF.Sin(h.Yaw) + h.Sway * up * MathF.Abs(up) + 0.35f * h.Sway * MathF.Exp(-(y - 0.95f) * (y - 0.95f) * 14), y + 0.0075f * h.Breath * Smooth(0.95f, 1.40f, y));
    }

    // where a place of a part is right now (metres, feet at 0). side = -1: the arm on the other side
    private Vector2 Bend(Bodies.Part part, float x, float y, int side)
    {
        ref readonly var h = ref _he;
        var t = (float)_time;
        static float Round(float x, float r) => MathF.Sqrt(MathF.Max(0, 1 - x * x / (r * r)));
        switch (part)
        {
            case Bodies.Part.Trunk:
                return Trunk(x, y, -0.10f * Round(x, 0.20f));
            case Bodies.Part.Collar:
                return Trunk(x, y, -0.09f * Round(x, 0.20f)) + new Vector2(0.004f * MathF.Sin(5.3f * t + 9 * x) * Smooth(1.50f, 1.62f, y), 0);
            case Bodies.Part.Head:
            {
                var (dx, dy) = (x, y - 1.575f);
                var neck = Smooth(-0.02f, 0.06f, dy);                   // the neck stays where the shoulders are
                var ball = Round(dx, 0.095f) * Round(dy - 0.13f, 0.17f);
                var to = Trunk(0, 1.575f, 0);
                return to + new Vector2(dx * (1 - 0.10f * MathF.Abs(h.Look) * neck) + (0.088f * ball + 0.012f) * MathF.Sin(h.Look) * neck - 0.05f * h.Look * dy, dy - 0.075f * ball * MathF.Sin(h.Nod) * neck - 0.010f * h.Nod * neck);
            }
            case Bodies.Part.Arm:
            case Bodies.Part.Fore:
            {
                var (up, bend, into) = side > 0 ? (h.Up0, h.Bend0, h.In0) : (h.Up1, h.Bend1, h.In1);
                var (s0, e0, h0) = (Bodies.Shoulder, Bodies.Elbow, Bodies.Hand);
                var arm = e0 - s0;
                var angle = MathF.Atan2(arm.X, -arm.Y) + up;
                var (sin, cos) = MathF.SinCos(angle);
                var along = new Vector2(sin, -cos);
                var root = s0 + new Vector2(0, 0.006f * h.Breath);
                var len = arm.Length();
                Vector2 res;
                if (part == Bodies.Part.Arm)
                {
                    var (u0, v) = (arm / len, new Vector2(x, y) - s0);
                    res = root + along * Vector2.Dot(v, u0) + new Vector2(cos, sin) * (v.X * -u0.Y + v.Y * u0.X);
                }
                else
                {
                    var fore = h0 - e0;
                    var f = fore.Length();
                    var (u0, v) = (fore / f, new Vector2(x, y) - e0);
                    var (sb, cb) = MathF.SinCos(bend);
                    var e = new Vector2(-sb * MathF.Sin(into) + 0.10f * cb, -cb);
                    var wide = Vector2.Normalize(new Vector2(-e.Y, e.X));
                    var near = 1 + 0.16f * MathF.Max(0, sb);             // what comes towards you is bigger
                    res = root + along * len + e * Vector2.Dot(v, u0) + wide * ((v.X * -u0.Y + v.Y * u0.X) * near);
                }
                return Trunk(side * res.X, res.Y, -0.02f - (part == Bodies.Part.Fore ? 0.10f * MathF.Sin(MathF.Min(bend, 1.57f)) : 0));
            }
            default:
            {
                var back = part == Bodies.Part.CoatBack;
                var s = Math.Clamp((1.25f - y) / 1.05f, 0, 1);
                var loose = MathF.Pow(s, 1.7f) * (back ? 1.45f : 1);
                var flow = 0.085f * h.Gust + 0.034f * MathF.Sin(2.3f * t - 4.2f * s + 3 * x + (back ? 1.3f : 0)) + 0.017f * MathF.Sin(4.1f * t - 8 * s + 9 * x);
                var at = Trunk(x * (1 + 0.16f * loose * MathF.Abs(h.Gust)), y, (back ? 0.13f : -0.13f) * Round(x, 0.40f));
                // the tips fly up with the wind
                return at + new Vector2(loose * flow, loose * (0.030f * MathF.Abs(h.Gust) * (1 + x * h.Gust * 2) + 0.016f * MathF.Sin(2.9f * t - 3 * s + 6 * x)));
            }
        }
    }

    // one part, as a net of nx times ny
    [MethodImpl(Warm.Hot)]
    private unsafe void Hang(ref Paint p, Bodies.Part part, int side, int nx, int ny, Vector2 foot, float metre, uint col)
    {
        ref readonly var cut = ref Bodies.Cuts[(int)part];
        p.DL.PrimReserve(6 * nx * ny, (nx + 1) * (ny + 1));
        var h = p.DL.Handle;
        var v = h->VtxWritePtr;
        var x = h->IdxWritePtr;
        var o = h->VtxCurrentIdx;
        for (var j = 0; j <= ny; ++j)
            for (var i = 0; i <= nx; ++i, ++v)
            {
                var (a, b) = (cut.W * i / (float)nx, cut.H * j / (float)ny);
                var at = Bend(part, cut.Left + a / Bodies.Tall, cut.Top - b / Bodies.Tall, side);
                (v->Pos, v->Uv, v->Col) = (foot + new Vector2(at.X, -at.Y) * metre, new Vector2(cut.X + a, cut.Y + b) / new Vector2(Bodies.W, Bodies.H), col);
            }
        for (var j = 0; j < ny; ++j)
            for (var i = 0; i < nx; ++i, x += 6)
            {
                var k = o + (uint)(j * (nx + 1) + i);
                (x[0], x[1], x[2], x[3], x[4], x[5]) = ((ushort)k, (ushort)(k + 1), (ushort)(k + nx + 2), (ushort)k, (ushort)(k + nx + 2), (ushort)(k + nx + 1));
            }
        h->VtxWritePtr = v;
        h->IdxWritePtr = x;
        h->VtxCurrentIdx = o + (uint)((nx + 1) * (ny + 1));
    }

    private void Whole(ref Paint p, Vector2 foot, float metre, uint col)
    {
        p.DL.PushTextureID(_cast.Id);
        Hang(ref p, Bodies.Part.CoatBack, 1, 9, 13, foot, metre, col);
        Hang(ref p, Bodies.Part.Trunk, 1, 6, 10, foot, metre, col);
        Hang(ref p, Bodies.Part.Head, 1, 7, 7, foot, metre, col);
        Hang(ref p, Bodies.Part.CoatFront, 1, 9, 13, foot, metre, col);
        Hang(ref p, Bodies.Part.Collar, 1, 6, 3, foot, metre, col);
        for (var side = -1; side < 2; side += 2)
        {
            Hang(ref p, Bodies.Part.Arm, side, 2, 4, foot, metre, col);
            Hang(ref p, Bodies.Part.Fore, side, 2, 5, foot, metre, col);
        }
        p.DL.PopTextureID();
    }

    // foot = where he stands on the screen, metre = pixels
    private void Him(ref Paint p, Vector2 foot, float metre, float bright)
    {
        var c = _c;
        if (!Have(_cast, c, Bodies.W, Bodies.H, () => Bodies.Print(c)))
            return;
        Stand();
        var t = (float)_time;
        // he comes through a door of light when you open the page
        var came = sight.Motion ? Smooth(0.25f, 0.70f, _pageAge) : 1;
        if (sight.Motion && _pageAge < 1.1f)
        {
            var open = MathF.Sin(MathF.PI * Math.Clamp(_pageAge / 1.1f, 0, 1));
            var (w, mid, full) = (0.42f * metre * open * open, Col(_c.Lost.Light, 0.75f * open), Col(_c.Lost.Mid, 0));
            var (a, b) = (foot - new Vector2(0, 2.15f * metre), foot);
            p.Quad(new(a.X - w, a.Y), a, b, new(b.X - w, b.Y), full, mid, mid, full);
            p.Quad(a, new(a.X + w, a.Y), new(b.X + w, b.Y), b, mid, full, full, mid);
        }
        var col = Col(Vector3.One * MathF.Min(1, bright), came);
        // his afterimages: where he was a moment ago, once in each colour of the headline
        if (came > 0.5f)
        {
            var drift = sight.Motion ? 0.012f * MathF.Sin(0.83f * t) + 0.05f * _lean.X : 0;
            for (var k = 2; k > 0; --k)
            {
                var fade = (k == 1 ? 0.42f : 0.20f) * (came - 0.5f) * 2;
                Whole(ref p, foot + new Vector2((-0.085f * k + drift) * metre, 0), metre, Col(_c.Split1, fade));
                Whole(ref p, foot + new Vector2((0.085f * k + drift) * metre, 0), metre, Col(_c.Split2, fade));
            }
        }
        // now and then he breaks up for a moment: strips of him jump aside
        var beat = t % 9.5f - 8.9f;
        var torn = sight.Motion && (beat > 0 && beat < 0.32f || _pageAge is > 0.3f and < 0.75f);
        if (!torn)
        {
            if (_tearX == 0)
                Whole(ref p, foot, metre, col);
            else
                Strips(ref p, foot, metre, col, [(_tearY - _tearH, 0), (_tearY + _tearH, 1.6f * _tearX), (float.MaxValue, 0)]);
        }
        else
        {
            var tick = (int)(t * 16);
            Span<(float To, float Off)> cuts = stackalloc (float, float)[8];
            var y = foot.Y - 2.0f * metre;
            for (var i = 0; i < 8; ++i)
            {
                y += (0.12f + 0.30f * Dice.Of(tick, 400 + i)) * metre;
                cuts[i] = (i == 7 ? float.MaxValue : y, (Dice.Of(tick, 420 + i) - 0.5f) * (Dice.Of(tick, 440 + i) > 0.5f ? 0.38f : 0.04f) * metre);
            }
            Strips(ref p, foot, metre, col, cuts);
        }
        if (came < 0.9f)
            return;
        Vector2 At(Vector2 m) => foot + new Vector2(m.X, -m.Y) * metre;
        // the light of the visor and of the mark on his chest; now and then the visor flickers
        var glow = 0.75f + 0.25f * MathF.Sin(1.9f * t);
        var shut = t % 4.7f > 4.58f;
        var away = MathF.Cos(MathF.Min(1.5f, 1.2f * MathF.Abs(_he.Look)));
        var visor = At(Bend(Bodies.Part.Head, 0, 1.702f, 1));
        p.Glow(visor, new Vector2(0.17f, 0.060f) * metre, _c.Boss.Mid, (shut ? 0.12f : 0.60f) * glow * (0.6f + 0.4f * away), 14);
        p.Glow(At(Trunk(0, 1.352f, -0.10f)), new Vector2(0.17f, 0.15f) * metre, _c.Boss.Mid, 0.30f * glow, 14);
        // power in a fist he looks at
        foreach (var (side, much) in stackalloc[] { (1, _he.FistR), (-1, _he.FistL) })
        {
            if (much < 0.5f)
                continue;
            var hand = At(Bend(Bodies.Part.Fore, Bodies.Hand.X, Bodies.Hand.Y, side));
            var k = (much - 0.5f) * 2;
            p.Glow(hand, new Vector2(0.24f, 0.24f) * metre * (0.9f + 0.1f * MathF.Sin(17 * t)), side > 0 ? _c.Split1 : _c.Split2, 0.42f * k, 14);
            using var o = new Spray(p, 10);
            for (var i = 0; i < 10; ++i)
            {
                var (a, b) = (Dice.Of(i, 460 + side), Dice.Of(i, 470 + side));
                var go = (a + (0.8f + b) * t) % 1;
                var (s, q) = MathF.SinCos(MathF.Tau * (b + 0.2f * t));
                var tone = Col(side > 0 ? _c.Split1 : _c.Split2, (0.5f + 0.5f * a) * k * (1 - go));
                o.Add(hand.X + q * (0.05f + 0.13f * go) * metre, hand.Y + s * 0.09f * go * metre - 0.10f * go * metre, (1 + a) * _k, (1.5f + 5 * b * go) * _k, tone, tone & 0xFFFFFF);
            }
        }
    }

    private void Strips(ref Paint p, Vector2 foot, float metre, uint col, ReadOnlySpan<(float To, float Off)> cuts)
    {
        var y = foot.Y - 2.2f * metre;
        foreach (var (to, off) in cuts)
        {
            var end = MathF.Min(to, foot.Y + 0.2f * metre);
            if (end <= y)
                continue;
            p.DL.PushClipRect(new(_pos.X, y), new(_pos.X + _size.X, end), true);
            Whole(ref p, foot + new Vector2(off, 0), metre, col);
            p.DL.PopClipRect();
            y = end;
        }
    }
}
