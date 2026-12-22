using System.Runtime.CompilerServices;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Afterimage;

// The floor lives: it is a sheet of water under the light. Steps leave rings on it, a blow that lands throws a wave
// from the very place it struck, a boss that casts draws the light of the grid towards itself. And the short effects of the fight:
// sparks, rings, shots. All of it is news about the fight, faint and gone within a second, and it lies UNDER the danger zones, your own
// mark and the way out: this is a radar, nothing here may cover what keeps you alive.
public sealed partial class View
{
    private const int Sea = 47, Knots = Sea * Sea;          // points of the water across, one step of the painted sheet = two of them
    private float[] _sea = new float[Knots], _seaWas = new float[Knots];
    private readonly bool[] _land = new bool[Knots];        // is there floor under that point
    private readonly Vector2[] _seaAt = new Vector2[Knots]; // where it is on the screen in this frame
    private float _seaWide = 44, _seaRest, _seaMost;        // yalms across; time not worked out yet; the highest wave
    private float[] _burnWas = [], _struck = [];            // seconds until a floor point turned deadly a moment ago; how hot it still is from a blow
    private float _struckMost;

    // a new floor: where is there any of it?
    private void Shore(Ground g)
    {
        _seaWide = g.Span / Scenes.FloorPart;
        Array.Clear(_sea);
        Array.Clear(_seaWas);
        _seaMost = 0;
        for (var j = 0; j < Sea; ++j)
            for (var i = 0; i < Sea; ++i)
                _land[j * Sea + i] = Ground.Over(g.Floor, Knot(i, j));
        foreach (ref var x in _runs.AsSpan())
            x = default;
    }

    // nearly a sine, for a fraction of its price
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float Hum(float x) { x *= 0.159155f; x -= MathF.Floor(x + 0.5f); return x * (8 - 16 * MathF.Abs(x)); }

    private Vector2 Knot(int i, int j) => new((i / (Sea - 1f) - 0.5f) * _seaWide, (0.5f - j / (Sea - 1f)) * _seaWide);

    // something touches the water: x, z in the world, how wide, how hard
    private void Drop(float x, float z, float r, float power)
    {
        if (!sight.Motion)
            return;
        var (cell, q) = (_seaWide / (Sea - 1), new Vector2(x - _bitsAt.X, -z - _bitsAt.Y));
        r = MathF.Max(r, 1.05f * cell);
        var (u, v) = (q.X / cell + (Sea - 1) / 2f, (Sea - 1) / 2f - q.Y / cell);
        var far = 1.6f * r / cell;
        for (var j = Math.Max(1, (int)(v - far)); j <= Math.Min(Sea - 2, (int)(v + far) + 1); ++j)
            for (var i = Math.Max(1, (int)(u - far)); i <= Math.Min(Sea - 2, (int)(u + far) + 1); ++i)
            {
                var d = ((i - u) * (i - u) + (j - v) * (j - v)) * cell * cell / (r * r);
                if (d < 2.6f)
                    _sea[j * Sea + i] = Math.Clamp(_sea[j * Sea + i] + power * (1 - d) * MathF.Exp(-d), -1.2f, 1.2f);
            }
        _seaMost = MathF.Max(_seaMost, MathF.Abs(power));
    }

    [MethodImpl(Warm.Hot)]
    private void Flow()
    {
        if (_seaMost < 0.004f || !sight.Motion)
            return;
        const float step = 1 / 60f, pull = 0.075f, fade = 0.972f;
        _seaRest = MathF.Min(_seaRest + _dt, 4 * step);
        for (; _seaRest >= step; _seaRest -= step)
        {
            var (now, was) = (_sea, _seaWas);
            var most = 0f;
            for (var j = 1; j < Sea - 1; ++j)
            {
                var o = j * Sea;
                var up = now.AsSpan(o - Sea, Sea);
                var mid = now.AsSpan(o, Sea);
                var low = now.AsSpan(o + Sea, Sea);
                var res = was.AsSpan(o, Sea);
                for (var i = 1; i < Sea - 1; ++i)
                {
                    var h = (2 * mid[i] - res[i] + pull * (up[i] + low[i] + mid[i - 1] + mid[i + 1] - 4 * mid[i])) * fade;
                    res[i] = h;
                    most = MathF.Max(most, MathF.Abs(h));
                }
            }
            (_sea, _seaWas, _seaMost) = (was, now, most);
        }
    }

    // how high the water stands there; q as in _bits
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private float Swell(float x, float y)
    {
        var (u, v) = ((x / _seaWide + 0.5f) * (Sea - 1), (0.5f - y / _seaWide) * (Sea - 1));
        if (!(u >= 0 && v >= 0 && u < Sea - 1 && v < Sea - 1))
            return 0;
        var (i, j) = ((int)u, (int)v);
        var (fu, fv, o) = (u - i, v - j, j * Sea + i);
        return (_sea[o] * (1 - fu) + _sea[o + 1] * fu) * (1 - fv) + (_sea[o + Sea] * (1 - fu) + _sea[o + Sea + 1] * fu) * fv;
    }

    // the places that were about to burn a moment ago and do not any more: there it has landed
    private void Struck()
    {
        if (_struck.Length != _bits.Length)
            (_struck, _burnWas) = (new float[_bits.Length], []);
        if (_burnWas.Length == _bits.Length && sight.Motion)
        {
            var (n, sum) = (0, Vector2.Zero);
            for (var i = 0; i < _bits.Length; ++i)
                if (_burnWas[i] < 0.5f && (!_burnAny || _burn[i] > _burnWas[i] + 1.2f))
                {
                    _struck[i] = 1;
                    // not every point throws a wave: a few of them make one front
                    if (_bits[i].Beat > 0.93f)
                        Drop(_bits[i].X + _bitsAt.X, -_bits[i].Z - _bitsAt.Y, 0.05f * _span, 0.42f);
                    (n, sum) = (n + 1, sum + new Vector2(_bits[i].X, _bits[i].Z));
                }
            if (n > 12)
                _struckMost = 1;
        }
        if (_burnWas.Length != _bits.Length)
            _burnWas = new float[_bits.Length];
        if (_burnAny)
            _burn.CopyTo(_burnWas, 0);
        else
            Array.Fill(_burnWas, Radar.Never);
    }

    // the painted floor as a sheet that moves, and the light on its waves
    [MethodImpl(Warm.Hot)]
    private unsafe void Water(ref Paint p, in Pose pose, Vector3 off, bool painted, bool hud)
    {
        var high = 0.026f * _span;
        var calm = _seaMost < 0.02f;
        var t = (float)_time;
        var room = calm ? 2 : 1;            // still water needs only the points of the sheet
        var (k0, k1, k2) = (Knot(0, 0), Knot(1, 0), Knot(0, 1));
        var corner = pose.Raw(off + new Vector3(k0.X, 0, k0.Y));
        var (right, down, up) = (pose.Raw(off + new Vector3(k1.X, 0, k1.Y)) - corner, pose.Raw(off + new Vector3(k2.X, 0, k2.Y)) - corner, pose.Raw(off + new Vector3(k0.X, high, k0.Y)) - corner);
        for (var j = 0; j < Sea; j += room)
        {
            var at = corner + j * down;
            var step = room * right;
            for (var i = 0; i < Sea; i += room, at += step)
                _seaAt[j * Sea + i] = pose.Flat(at + _sea[j * Sea + i] * up);
        }
        if (painted)
        {
            const int n = (Sea - 1) / 2;
            p.DL.PushTextureID(_ground.Id);
            p.DL.PrimReserve(6 * n * n, (n + 1) * (n + 1));
            var h = p.DL.Handle;
            var v = h->VtxWritePtr;
            var x = h->IdxWritePtr;
            var o = h->VtxCurrentIdx;
            for (var j = 0; j <= n; ++j)
                for (var i = 0; i <= n; ++i, ++v)
                {
                    // two slow swells of light that cross each other, and the waves on top
                    var (a, b) = (6.3f * i / n, 6.3f * j / n);
                    var glow = 0.80f + 0.11f * Hum(1.3f * a + 0.8f * b + 0.55f * t) + 0.09f * Hum(1.9f * b - 1.1f * a - 0.83f * t) + 0.9f * _sea[2 * j * Sea + 2 * i];
                    (v->Pos, v->Uv, v->Col) = (_seaAt[2 * j * Sea + 2 * i], new(i / (float)n, j / (float)n), Paint.Col(new Vector3(Math.Clamp(glow, 0.42f, 1)), In));
                }
            for (var j = 0; j < n; ++j)
                for (var i = 0; i < n; ++i, x += 6)
                {
                    var a = o + (uint)(j * (n + 1) + i);
                    (x[0], x[1], x[2], x[3], x[4], x[5]) = ((ushort)a, (ushort)(a + 1), (ushort)(a + n + 2), (ushort)a, (ushort)(a + n + 2), (ushort)(a + n + 1));
                }
            h->VtxWritePtr = v;
            h->IdxWritePtr = x;
            h->VtxCurrentIdx = o + (n + 1) * (n + 1);
            p.DL.PopTextureID();
        }
        if (calm)
            return;
        // crests: only where the water is up
        const int most = 700;
        using var pen = new Pen(p, 4 * most, 6 * most);
        var (none, strong) = (Paint.Col(Vector3.Lerp(_c.Edge.Mid, _c.Edge.Light, 0.25f), 0) & 0xFFFFFF, (hud ? 0.46f : 0.52f) * (1 - 0.45f * _hush) * In);
        uint Crest(int k) => _land[k] ? none | (uint)(255 * Math.Clamp((_sea[k] - 0.035f) * 1.9f, 0, 1) * strong) << 24 : none;
        for (var j = 0; j < Sea - 1; ++j)
            for (var i = 0; i < Sea - 1; ++i)
            {
                var o = j * Sea + i;
                if (_sea[o] < 0.035f && _sea[o + 1] < 0.035f && _sea[o + Sea] < 0.035f && _sea[o + Sea + 1] < 0.035f)
                    continue;
                var (a, b, c, d) = (Crest(o), Crest(o + 1), Crest(o + Sea + 1), Crest(o + Sea));
                if ((a | b | c | d) >> 24 != 0)
                    pen.Quad(_seaAt[o], _seaAt[o + 1], _seaAt[o + Sea + 1], _seaAt[o + Sea], a, b, c, d);
            }
    }

    // ---------------------------------------------------------------- light that runs along the lines of the floor
    private struct Run { public Vector2 From, To, Was; public float Along, Wait; public bool On, Tail; public int Turn; }
    private readonly Run[] _runs = new Run[12];
    private const float Grid = 5;           // the painted lines: every 5 yalms
    private int _runDice;

    private void Runners(ref Paint p, in Pose pose, Vector3 off, bool hud)
    {
        if (_shown is not { } g || !sight.Motion)
            return;
        // somebody big gathers strength: the light turns hot and runs to them
        Vector2? call = null;
        var charge = 0f;
        foreach (var w in _players.Values)
            if (w.Now.Has(Radar.Is.Boss) && w.Cast > 0.3f && w.Seen > _clock - 0.5)
                (call, charge) = (new(w.At.X - _bitsAt.X, -w.At.Y - _bitsAt.Y), w.Cast);
        var speed = (call != null ? 0.62f : 0.30f) * _span;
        var many = call != null ? _runs.Length : hud ? 7 : 9;
        var (cool, hot) = (_c.Edge, _c.Boss);
        var tone = Vector3.Lerp(cool.Light, Vector3.Lerp(hot.Mid, hot.Light, 0.5f), charge);
        var full = Col(tone, (hud ? 0.62f : 0.70f) * (1 - 0.60f * _hush) * In);
        using var pen = new Pen(p, 4 * 3 * _runs.Length, 6 * 3 * _runs.Length);
        for (var i = 0; i < many; ++i)
        {
            ref var x = ref _runs[i];
            if ((x.Wait -= _dt) > 0)
                continue;
            if (!x.On)
            {
                var half = (int)(g.Span / 2 / Grid) + 1;
                var at = new Vector2((int)MathF.Round((Dice.Of(++_runDice, 41) * 2 - 1) * half), (int)MathF.Round((Dice.Of(_runDice, 42) * 2 - 1) * half)) * Grid;
                x = new() { From = at, To = at, Was = at, Along = 1, On = Ground.Over(g.Floor, at + new Vector2(0.01f, 0.013f)), Turn = _runDice % 4 };
                if (!x.On)
                {
                    x.Wait = 0.15f;
                    continue;
                }
            }
            x.Along += _dt * speed / Grid;
            if (x.Along >= 1)
            {
                // the next crossing: straight on mostly, towards the one who calls if there is one
                var (best, pick) = (float.MaxValue, -1);
                for (var k = 0; k < 4; ++k)
                {
                    if (x.Tail && k == (x.Turn + 2) % 4)
                        continue;
                    var to = x.To + Way(k);
                    if (!Ground.Over(g.Floor, to + new Vector2(0.01f, 0.013f)) || !Ground.Over(g.Floor, x.To + 0.5f * Way(k) + new Vector2(0.01f, 0.013f)))
                        continue;
                    var cost = call is { } c ? Vector2.Distance(to, c) / Grid + 0.8f * Dice.Of(_runDice + k, i) : (k == x.Turn ? 0 : 0.7f) + Dice.Of(++_runDice, k);
                    if (cost < best)
                        (best, pick) = (cost, k);
                }
                if (pick < 0 || call is { } c2 && Vector2.Distance(x.To, c2) < 0.8f * Grid || Dice.Of(++_runDice, 43) > 0.93f)
                {
                    (x.On, x.Wait) = (false, 0.2f + 0.9f * Dice.Of(_runDice, 44));
                    continue;
                }
                (x.Was, x.From, x.To, x.Along, x.Tail, x.Turn) = (x.From, x.To, x.To + Way(pick), x.Along % 1, true, pick);
            }
            Vector2 S(Vector2 q) => _last3D.On(off + new Vector3(q.X, 0.002f * _span, q.Y));
            var head = Vector2.Lerp(x.From, x.To, x.Along);
            var (a0, a1) = (S(x.From), S(head));
            var mid = full & 0xFFFFFF | (uint)((full >> 24) * (1 - x.Along)) << 24;
            pen.Line(S(Vector2.Lerp(x.Was, x.From, x.Along)), a0, 1.3f * _k, full & 0xFFFFFF, mid);
            pen.Line(a0, a1, 1.6f * _k, mid, full);
            pen.Line(a1 - new Vector2(1.4f * _k, 0), a1 + new Vector2(1.4f * _k, 0), 2.8f * _k, full, full);
        }
    }

    private static Vector2 Way(int k) => k switch { 0 => new(Grid, 0), 1 => new(0, Grid), 2 => new(-Grid, 0), _ => new(0, -Grid) };

    // ---------------------------------------------------------------- sparks, rings, shots
    private struct Spark { public Vector3 At, Go; public double Born; public float Life, Size, Fall; public Ramp Tone; }
    private struct Hoop { public Vector2 At; public double Born; public float Life, From, To, Strong; public Ramp Tone; }
    private struct Shot { public Vector2 From, To; public float Up, UpTo; public double Born; public Ramp Tone; }
    private readonly Spark[] _sparks = new Spark[144];
    private readonly Hoop[] _hoops = new Hoop[14];
    private readonly Shot[] _shots = new Shot[10];
    private int _sparkAt, _hoopAt, _shotAt, _luckAt;
    private float Luck1 => Dice.Of(++_luckAt, 91);

    // up = how fast they rise (parts of the floor's width a second), out = how fast they fly apart
    private void Burst(Vector2 at, float high, int n, Ramp tone, float up, float out_, float life, float fall = 0, float wide = 0.012f)
    {
        if (!sight.Motion)
            return;
        for (var i = 0; i < n; ++i)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * Luck1);
            var (o, r) = (out_ * _span * (0.35f + 0.65f * Luck1), wide * _span * Luck1);
            _sparks[_sparkAt++ % _sparks.Length] = new() { At = new(at.X + sin * r, high * Luck1, at.Y + cos * r), Go = new(sin * o, up * _span * (0.4f + 0.6f * Luck1), cos * o), Born = _clock, Life = life * (0.6f + 0.4f * Luck1), Size = 0.8f + 0.9f * Luck1, Fall = fall * _span, Tone = tone };
        }
    }

    private void Hoop1(Vector2 at, float from, float to, float life, Ramp tone, float strong = 0.8f)
    {
        if (sight.Motion)
            _hoops[_hoopAt++ % _hoops.Length] = new() { At = at, Born = _clock, Life = life, From = from, To = to, Strong = strong, Tone = tone };
    }

    // Danger on the floor, or a place somebody has to be: everything that is only there to look good steps back at once, and comes again
    // slowly. 0 = nothing to see but the fight, 1 = there is something to read
    private float _hush;
    private Radar? _hushOf;
    private bool _hushOn;
    private void Hush(Radar? r)
    {
        if (!ReferenceEquals(r, _hushOf))
        {
            (_hushOf, _hushOn) = (r, r is { } x && (x.Heat.Length > 0 || x.Goals.Count > 0 || x.To != null));
            if (r != null && !_hushOn)
                foreach (ref readonly var z in r.Zones.AsSpan())
                    if (z.Kind is Radar.Kind.Aoe or Radar.Kind.Danger or Radar.Kind.Trap or Radar.Kind.Safe or Radar.Kind.SafeInside or Radar.Kind.Go)
                    {
                        _hushOn = true;
                        break;
                    }
        }
        _hush += ((_hushOn ? 1 : 0) - _hush) * MathF.Min(1, _dt * (_hushOn ? 12 : 2));
    }

    // what the blow of a boss leaves on the floor for less than a second: strokes in the grey of dust, never a shape that could be a zone
    private struct Scar { public Vector2 At; public float Turn, Size; public Feats.Mark Kind; public double Born; public int Seed; }
    private readonly Scar[] _scars = new Scar[6];
    private int _scarAt;

    [MethodImpl(Warm.Hot)]
    private void Scars(ref Paint p)
    {
        const float life = 0.85f;
        const int most = 6 * 14;
        using var pen = new Pen(p, 4 * most, 6 * most);
        foreach (ref readonly var s in _scars.AsSpan())
        {
            var f = (float)(_clock - s.Born) / life;
            if (s.Kind == Feats.Mark.None || f >= 1)
                continue;
            var turn = s.Turn;
            var at = s.At;
            var (sin, cos) = MathF.SinCos(turn);
            Vector2 S(float side, float ahead) => _last3D.On(On(at.X + sin * ahead + cos * side, at.Y + cos * ahead - sin * side, 0.003f * _span));
            var c = Paint.Col(Vector3.Lerp(_puff.Light, _puff.Mid, MathF.Min(1, 3 * f)), 0.62f * (1 - f) * (1 - f) * (1 - 0.60f * _hush) * In);
            var none = c & 0xFFFFFF;
            var (r, open) = (s.Size, Ease(MathF.Min(1, 5 * f)));
            switch (s.Kind)
            {
                case Feats.Mark.Claws:
                    for (var i = -1; i <= 1; ++i)
                    {
                        var (a, b, d) = (S(-0.75f * r + 0.10f * r * i, (0.35f + 0.38f * i) * r), S(-0.05f * r, (0.12f + 0.40f * i) * r), S(0.80f * r, (-0.18f + 0.36f * i) * r));
                        pen.Line(a, Vector2.Lerp(a, b, open), 1.4f * _k, none, c);
                        if (open > 0.5f)
                            pen.Line(b, Vector2.Lerp(b, d, 2 * open - 1), 2.0f * _k, c, none);
                    }
                    break;
                case Feats.Mark.Cracks:
                    for (var i = 0; i < 6; ++i)
                    {
                        var (a, b) = (MathF.Tau * (i + 0.7f * Dice.Of(s.Seed, i)) / 6, 0.9f * (Dice.Of(s.Seed, i + 9) - 0.5f));
                        var (r1, r2) = ((0.38f + 0.25f * Dice.Of(s.Seed, i + 20)) * r * open, (0.8f + 0.5f * Dice.Of(s.Seed, i + 30)) * r * open);
                        var (q0, q1, q2) = (S(0.08f * r * MathF.Sin(a), 0.08f * r * MathF.Cos(a)), S(r1 * MathF.Sin(a), r1 * MathF.Cos(a)), S(r2 * MathF.Sin(a + b), r2 * MathF.Cos(a + b)));
                        pen.Line(q0, q1, 2.0f * _k, c, c);
                        pen.Line(q1, q2, 1.3f * _k, c, none);
                    }
                    break;
                default: // light that shoots out on all sides
                    for (var i = 0; i < 12; ++i)
                    {
                        var (si, co) = MathF.SinCos(MathF.Tau * i / 12);
                        var (r1, r2) = ((0.6f + 0.9f * open) * r, (0.8f + 1.0f * open + 0.12f * (i % 2)) * r);
                        pen.Line(S(r1 * si, r1 * co), S(r2 * si, r2 * co), 1.5f * _k, none, c);
                    }
                    break;
            }
        }
    }

    // everything that lies on the floor and is not danger
    [MethodImpl(Warm.Hot)]
    private void Under(ref Paint p, in Pose pose)
    {
        // who casts stands in a ring that fills up with the cast: how far it is can be read off the floor
        foreach (var w in _players.Values)
        {
            if (w.Cast < 0.08f || w.Down > 0.5f || w.Body == null || w.Now.Has(Radar.Is.Alliance) || w.Seen < _clock - 0.5)
                continue;
            var foe = w.Now.Has(Radar.Is.Foe);
            var floor = On(w.At.X, w.At.Y, 0.003f * _span);
            var tone = foe ? _c.Lost : ToneOf(w.Now);
            var r = (foe ? MathF.Max(w.Now.Ring, 0.03f * _span) + 0.020f * _span : Box(w.Now) + 0.012f * _span) * (0.85f + 0.15f * w.Cast);
            var n = foe ? 36 : 18;
            var turn = (float)_time * (foe ? -0.5f : 0.9f);
            for (var i = 0; i < n; ++i)
            {
                var on = i < w.Charge * n;
                var (s, c) = MathF.SinCos(MathF.Tau * i / n + turn);
                var (s1, c1) = MathF.SinCos(MathF.Tau * (i + 0.62f) / n + turn);
                var len = (foe ? 0.016f : 0.008f) * _span * (on ? 1 : 0.45f);
                var col = Col(on ? Vector3.Lerp(tone.Mid, tone.Light, 0.5f) : tone.Mid, (on ? 0.72f : 0.25f) * w.Cast * In * (foe ? 1 : 0.7f));
                Vector2 S(float si, float co, float rr) => _last3D.On(floor + new Vector3(si, 0, co) * rr);
                p.Quad(S(s, c, r), S(s1, c1, r), S(s1, c1, r + len), S(s, c, r + len), col, col, col & 0xFFFFFF, col & 0xFFFFFF);
            }
        }
        Scars(ref p);
        foreach (ref readonly var h in _hoops.AsSpan())
        {
            var f = (float)(_clock - h.Born) / MathF.Max(0.01f, h.Life);
            if (h.Tone == null || f >= 1)
                continue;
            var r = h.From + (h.To - h.From) * Ease(f);
            Circle(ref p, pose, On(h.At.X, h.At.Y, 0.004f * _span), r, 40, Col(Vector3.Lerp(h.Tone.Light, h.Tone.Mid, f), h.Strong * (1 - 0.60f * _hush) * (1 - f) * (1 - f) * In), (2.6f - 1.6f * f) * _k);
        }
        using (var pen = new Pen(p, 4 * 2 * _shots.Length, 6 * 2 * _shots.Length))
            foreach (var s in _shots)
            {
                var f = (float)(_clock - s.Born) / 0.22f;
                if (s.Tone == null || f is < 0 or >= 1.35f)
                    continue;
                Vector2 At(float x) { x = Math.Clamp(x, 0, 1); var q = Vector2.Lerp(s.From, s.To, x); return _last3D.On(On(q.X, q.Y, s.Up + (s.UpTo - s.Up) * x)); }
                var (a, b) = (At(f - 0.42f), At(f));
                var c = Col(s.Tone.Light, 0.70f * In);
                pen.Line(a, b, 1.7f * _k, c & 0xFFFFFF, c);
                pen.Line(Vector2.Lerp(a, b, 0.55f), b, 3.4f * _k, c & 0xFFFFFF, Col(s.Tone.Mid, 0.30f * In));
            }
        using var o = new Spray(p, _sparks.Length);
        foreach (ref readonly var s in _sparks.AsSpan())
        {
            var age = (float)(_clock - s.Born);
            if (s.Tone == null || age >= s.Life)
                continue;
            var at = s.At + s.Go * age;
            at.Y = MathF.Max(0, at.Y - s.Fall * age * age);
            var q = pose.On(On(at.X, at.Z, at.Y));
            var f = 1 - age / s.Life;
            var c = s.Tone.At((0.30f + 0.60f * f) * MathF.Min(1, 3 * f) * (1 - 0.55f * _hush) * In);
            var size = s.Size * _k * (_small ? 1.25f : 1.6f);
            o.Add(q.X, q.Y, size, size * (1 + 1.4f * MathF.Abs(s.Go.Y) / (0.2f * _span)), c, c);
        }
    }
}
