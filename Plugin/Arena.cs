using System.Runtime.CompilerServices;
using System.Numerics;

namespace Afterimage;

// The arena of the fight in 3D, everything VBM's radar knows on it: the floor in its true shape, danger by how soon it comes, the
// places where people got hurt before, everybody in the fight. It turns with the camera, so left is left. Parts of the floor
// that disappear in the fight fall apart here too.
public sealed partial class View
{
    // a point of the floor, around its middle. Tone 0 = floor, 1 = edge; Hang = how far it drips into the dark; Out = away from the floor
    private readonly record struct Bit(float X, float Z, float Up, float Light, float Size, float Beat, byte Tone, float Hang, Vector2 Out);
    private Ground? _shown;
    private Bit[] _bits = [], _lost = [];
    private (float Near, byte Kind)[] _heat = [];       // how close a floor point is to a learned spot: 1 = hurt people, 2 = did not
    private float[] _burn = [];                         // seconds until a floor point turns deadly
    private Radar? _burnOf;
    private bool _burnAny;
    private Vector2 _bitsAt, _lostAt;                   // the middle of them in the world (x, -z)
    private double _lostSince = -99, _spotsSince;
    private Vector2 _mid;
    private float _span = 40, _yaw, _pitch = -0.74f;
    private float[]? _heatOf;
    private float _lastIn = -1;

    public static int Sprinkled { get; private set; }   // for the checks

    private static Bit[] Sprinkle(List<(Vector2[] Line, bool Hole)> area, float span, bool edges)
    {
        var (lo, hi) = (new Vector2(float.MaxValue), new Vector2(float.MinValue));
        foreach (var (line, _) in area)
            foreach (var q in line)
                (lo, hi) = (Vector2.Min(lo, q), Vector2.Max(hi, q));
        var cell = span / 27;
        var dice = new Dice(5);
        var res = new List<Bit>(2400);
        for (var y = lo.Y + cell / 2; y < hi.Y; y += cell)
            for (var x = lo.X + cell / 2; x < hi.X; x += cell)
            {
                var q = new Vector2(x, y) + new Vector2(dice.Next() - 0.5f, dice.Next() - 0.5f) * cell;
                var (a, b, c) = (dice.Next(), dice.Next(), dice.Next());
                if (!Ground.Over(area, q))
                    continue;
                var at = q * (40 / span);
                var hill = 0.6f * Dice.Hills(at.X * 0.21f + 70, at.Y * 0.21f + 70) + 0.4f * Dice.Hills(at.X * 0.75f + 20, at.Y * 0.75f + 20);
                var light = 0.10f + 0.75f * MathF.Pow(Math.Clamp((hill - 0.30f) * 2.0f, 0, 1), 1.5f);
                res.Add(new(q.X, q.Y, 0.018f * span * hill * hill, a > 0.965f ? 1 : light, span * (0.0025f + 0.0050f * b * hill), c, 0, 0, default));
            }
        if (edges)
            foreach (var (line, _) in area)
                for (var i = 0; i < line.Length; ++i)
                {
                    var (a, b) = (line[i], line[(i + 1) % line.Length]);
                    var n = Math.Clamp((int)(Vector2.Distance(a, b) / (0.24f * cell)), 1, 300);
                    var d = Vector2.Normalize(b - a + new Vector2(1e-6f, 0));
                    var away = new Vector2(-d.Y, d.X);
                    var (one, two) = (Ground.Over(area, (a + b) / 2 + away * 0.02f * span), Ground.Over(area, (a + b) / 2 - away * 0.02f * span));
                    if (one == two)
                        continue; // floor on both sides: a seam
                    if (one)
                        away = -away;
                    for (var k = 0; k < n; ++k)
                        if (dice.Next() > 0.3f)
                        {
                            var q = Vector2.Lerp(a, b, (k + dice.Next()) / n);
                            res.Add(new(q.X, q.Y, 0, 0.55f + 0.45f * dice.Next(), span * 0.0045f, dice.Next(), 1, span * (0.02f + 0.16f * MathF.Pow(dice.Next(), 2.5f)), away));
                        }
                }
        return [.. res];
    }

    private void Build()
    {
        if (ReferenceEquals(_shown, sight.Ground))
            return;
        var (old, g) = (_shown, sight.Ground);
        (_shown, _heatOf, _burnOf) = (g, null, null);
        if (g == null)
        {
            (_bits, _lost) = ([], []);
            return;
        }
        var at = new Vector2(g.Cx, -g.Cz);
        var near = old != null && Vector2.Distance(_bitsAt, at) < 60;
        if (near && g.Fell.Count > 0) // floor a moment ago, not any more: it falls apart
            (_lost, _lostAt, _lostSince) = (Sprinkle(g.Fell, MathF.Max(g.Span, _span), true), at, _clock);
        if (!near)
            (_mid, _span, _lost) = (at, g.Span, []);
        (_bits, _bitsAt) = (Sprinkle(g.Floor, g.Span, true), at);
        Sprinkled = _bits.Length;
        Shore(g);
    }

    private double _clock; // runs on even when the motion is switched off: falling pieces are news, not decoration

    // false = no floor to show
    // from 'at' down to 'at + size', a little into the headline above it
    [MethodImpl(Warm.Hot)]
    private bool Arena(ref Paint p, Vector2 at, Vector2 size, bool hud = false)
    {
        Build();
        _small = hud;
        Lap("build");
        if (_shown is not { } g || _bits.Length == 0 || !sight.Solid && !hud)
            return false;
        Lap("before");
        Rehearse();
        Lap("rehearse");
        var slow = MathF.Min(1, _dt * 4);
        _mid += (new Vector2(g.Cx, -g.Cz) - _mid) * slow;
        _span += (g.Span - _span) * slow;
        // turned like the camera, seen from above; steeper during a pull: there it is a map first
        var follow = sight.Follow && sight.Radar != null;
        _yaw = Round(_yaw + Round((follow ? sight.Radar!.Camera : 0) - _yaw) * (follow ? MathF.Min(1, _dt * 14) : 1));
        _pitch = hud ? -1.0f : -0.80f + 0.06f * _lean.Y;
        var idle = hud ? 0 : 0.05f * Wave(0.21f) + 0.10f * _lean.X;
        var turn = Quaternion.Concatenate(Q(_yaw + idle, 0, 0), Q(0, _pitch, 0));
        // as big as fits, whichever way it is turned; on the top there must be room for somebody who stands at the edge
        _reach += (Reach(g) - _reach) * (_reach <= 0 ? 1 : slow);
        var fit = new Pose(default, turn, 6.6f / _span, default, 1);
        var (lo, hi) = (new Vector2(float.MaxValue), new Vector2(float.MinValue));
        if (follow)
            for (var i = 0; i < 24; ++i)
            {
                var (sin, cos) = MathF.SinCos(MathF.Tau * i / 24);
                var q = fit.On(new Vector3(sin, 0, cos) * _reach);
                (lo, hi) = (Vector2.Min(lo, q), Vector2.Max(hi, q));
            }
        var (lo1, hi1) = (new Vector2(float.MaxValue), new Vector2(float.MinValue));
        foreach (var (line, _) in g.Floor)
            foreach (var v in line)
            {
                var q = fit.On(new(v.X, 0, v.Y));
                (lo1, hi1) = (Vector2.Min(lo1, q), Vector2.Max(hi1, q));
            }
        // half the way from the circle it turns in to what it covers right now: it fills the window and hardly breathes when it turns
        (lo, hi) = follow ? (Vector2.Lerp(lo, lo1, 0.6f), Vector2.Lerp(hi, hi1, 0.6f)) : (lo1, hi1);
        lo.Y += (fit.On(new(0, 0.07f * _span, 0)) - fit.On(default)).Y;
        var focal = MathF.Min(size.X * (hud ? 0.96f : 0.90f) / (hi.X - lo.X), size.Y * 0.97f / (hi.Y - lo.Y)) * (0.92f + 0.08f * In);
        var px = focal * 6.6f / Pose.Far;     // pixels for the whole width of the floor
        var mid = at + size / 2 - (lo + hi) / 2 * focal;
        var pose = new Pose(default, turn, 6.6f / _span, mid, focal); // one unit = one yalm, 0,0,0 = _mid
        _last3D = pose;

        p.Glow(mid + new Vector2(0, 0.10f * px), new Vector2(0.85f, 0.55f) * px, _c.Haze, (hud ? 0.30f : 0.42f) * In);
        p.DL.PushClipRect(_pos, new(_pos.X + _size.X, at.Y + size.Y), true); // the list below stays clean
        Lap("fit");
        Heat();
        Hush(sight.Radar);
        Lap("heat");
        var c = _c;
        var painted = Have(_ground, (g, c), Scenes.FloorSize, Scenes.FloorSize, () => Scenes.Floor(c, g));
        Flow();
        Floor(ref p, pose, painted, hud);
        Lap("floor");
        if (sight.Radar is { } r)
        {
            GoodFloor(ref p, pose, r);
            Lap("good floor");
            Under(ref p, pose);
            Lap("under");
            Danger(ref p, pose, r);
            Lap("danger");
            Learned(ref p, pose);
            Signs(ref p, pose, r);
            Rings(ref p, pose, r);
            Escape(ref p, pose, r);
            Lap("rings, signs");
            Everybody(ref p, pose);
            Lap("people");
            Labels(ref p, pose, r);
            Lap("labels");
        }
        else
            Learned(ref p, pose);
        p.DL.PopClipRect();
        return true;
    }

    // where the time goes: only in the preview, built with PARTS
    public static readonly Dictionary<string, double> Parts = [];
    private static long _lap;
    [System.Diagnostics.Conditional("PARTS")]
    private static void Lap(string what)
    {
        var now = System.Diagnostics.Stopwatch.GetTimestamp();
        Parts[what] = Parts.GetValueOrDefault(what) + System.Diagnostics.Stopwatch.GetElapsedTime(_lap, now).TotalMilliseconds;
        _lap = System.Diagnostics.Stopwatch.GetTimestamp();
    }

    private float _reach;
    private Ground? _reachOf;
    private float _reachIs;
    private float Reach(Ground g)
    {
        if (ReferenceEquals(g, _reachOf))
            return _reachIs;
        (_reachOf, _reachIs) = (g, 1);
        foreach (var (line, hole) in g.Floor)
            if (!hole)
                foreach (var v in line)
                    _reachIs = MathF.Max(_reachIs, v.Length());
        return _reachIs;
    }

    // who is still on the way here, or fights somewhere else: out there they would be drawn beside the picture, and as giants once they come
    // near the eye it is seen with. So the floor's rim holds them, on the side they come from. For every direction: how far the floor goes
    private readonly float[] _rim = new float[64];
    private Ground? _rimOf;
    private Vector2 Hold(Vector2 at, float more, out float beyond)
    {
        beyond = 0;
        if (_shown is not { } g)
            return at;
        if (!ReferenceEquals(g, _rimOf))
        {
            _rimOf = g;
            Span<float> wide = stackalloc float[64];
            wide.Clear();
            foreach (var (line, hole) in g.Floor)
                if (!hole)
                    foreach (var v in line)
                        for (var i = 0; i < 64; ++i)
                            wide[i] = MathF.Max(wide[i], v.X * MathF.Sin(MathF.Tau * i / 64) + v.Y * MathF.Cos(MathF.Tau * i / 64));
            for (var i = 0; i < 64; ++i)
            {
                _rim[i] = 200;
                for (var k = -15; k <= 15; ++k)
                    _rim[i] = MathF.Min(_rim[i], wide[i + k & 63] / MathF.Cos(MathF.Tau * k / 64));
            }
        }
        var d = new Vector2(at.X - g.Cx, g.Cz - at.Y);
        var far = d.Length();
        if (far < 0.1f)
            return at;
        var turn = (MathF.Atan2(d.X, d.Y) / MathF.Tau * 64 + 64) % 64;
        var (n, part) = ((int)turn, turn - (int)turn);
        var most = _rim[n & 63] + (_rim[n + 1 & 63] - _rim[n & 63]) * part + more;
        if (far <= most)
            return at;
        beyond = far - most;
        d *= most / far;
        return new(g.Cx + d.X, g.Cz - d.Y);
    }

    private Vector3 On(float x, float z, float y) => new(x - _mid.X, y, -z - _mid.Y);

    // which points of the floor lie close to a learned spot, and which turn deadly soon; only when there is news
    [MethodImpl(Warm.Hot)]
    private void Heat()
    {
        if (!ReferenceEquals(_burnOf, sight.Radar) || _burn.Length != _bits.Length)
        {
            _burnOf = sight.Radar;
            if (_burn.Length != _bits.Length)
                _burn = new float[_bits.Length];
            _burnAny = _burnOf is { Heat.Length: > 0 };
            if (_burnAny)
                for (var i = 0; i < _bits.Length; ++i)
                    _burn[i] = _burnOf!.At(_bits[i].X + _bitsAt.X, -_bits[i].Z - _bitsAt.Y);
            Struck();
        }
        var s = sight.Scene;
        if (ReferenceEquals(_heatOf, s) && _heat.Length == _bits.Length || s == null)
        {
            if (s == null && _heatOf != null)
                (_heat, _heatOf) = (new (float, byte)[_bits.Length], null);
            return;
        }
        var same = _heatOf is { } o && o.Length == s.Length && o.AsSpan(5).SequenceEqual(s.AsSpan(5)) && _heat.Length == _bits.Length;
        if (s.Length >= 5 && (!same || s[4] > _lastIn + 1))
            _spotsSince = _clock; // another attack's spots: they flare up
        (_heatOf, _lastIn) = (s, s.Length > 4 ? s[4] : -1);
        if (same)
            return;
        _heat = new (float, byte)[_bits.Length];
        var r = 0.052f * _shown!.Span;
        for (var i = 0; i < _bits.Length; ++i)
        {
            var (x, z, best) = (_bits[i].X + _bitsAt.X, -_bits[i].Z - _bitsAt.Y, r * r);
            for (var n = 5; n + 2 < s.Length; n += 3)
            {
                var (dx, dz) = (s[n] - x, s[n + 1] - z);
                var d = dx * dx + dz * dz;
                if (d < best)
                    (best, _heat[i]) = (d, (1 - MathF.Sqrt(d) / r, (byte)(s[n + 2] > 0 ? 1 : 2)));
            }
        }
    }

    private float Pop => Ease(Math.Clamp((float)(_clock - _spotsSince) / 0.35f, 0, 1));
    private float Alarm => _lastIn is >= 0 and < 3 ? 0.5f + 0.5f * MathF.Sin((float)_clock * 9) : 0;

    [MethodImpl(Warm.Hot)]
    private void Floor(ref Paint p, in Pose pose, bool painted, bool hud)
    {
        var (t, pop, alarm) = ((float)_time, Pop, Alarm);
        var off = new Vector3(_bitsAt.X - _mid.X, 0, _bitsAt.Y - _mid.Y);
        if (_lost.Length > 0)
        {
            var age = (float)(_clock - _lostSince);
            if (age > 2.2f)
                _lost = [];
            var away = new Vector3(_lostAt.X - _mid.X, 0, _lostAt.Y - _mid.Y);
            using var o = new Spray(p, Math.Max(1, _lost.Length));
            foreach (ref readonly var b in _lost.AsSpan())
            {
                // every point lets go at its own moment
                var fall = MathF.Max(0, age - 0.7f * b.Beat);
                var at = pose.On(away + new Vector3(b.X, b.Up - 0.55f * _span * fall * fall, b.Z), out var scale);
                var w = MathF.Max(1, b.Size * scale * 1.2f);
                var c = _c.Lost.At((0.35f + 0.65f * b.Light) * Math.Clamp(1.5f - 1.1f * fall, 0, 1) * In);
                o.Add(at.X, at.Y, w, w + 26 * _k * fall, c, c & 0xFFFFFF);
            }
        }
        // the edge that looks at you drips into the dark; first, so the floor lies over it
        using (var o = new Spray(p, _bits.Length))
            foreach (ref readonly var b in _bits.AsSpan())
                if (b.Hang > 0 && pose.Turned(new(b.Out.X, 0, b.Out.Y)).Z < -0.10f)
                {
                    var at = pose.On(off + new Vector3(b.X, 0, b.Z), out var scale);
                    var h = b.Hang * scale * (hud ? 0.6f : 0.8f) * (1 + 0.25f * MathF.Sin(1.7f * t + 20 * b.Beat));
                    o.Add(at.X, at.Y + h, 1.2f * _k, h, 0, _c.Edge.At(0.30f * b.Light * In));
                }
        Water(ref p, pose, off, painted, hud);
        Runners(ref p, pose, off, hud);
        // the edge itself, one clean line: where the floor ends must be plain at a glance
        foreach (var (line, _) in _shown!.Floor)
        {
            var col = Col(Vector3.Lerp(_c.Edge.Mid, _c.Edge.Light, 0.25f), (hud ? 0.85f : 0.55f) * In);
            var was0 = pose.On(off + new Vector3(line[^1].X, 0, line[^1].Y));
            foreach (var q in line)
            {
                var at = pose.On(off + new Vector3(q.X, 0, q.Y));
                var d = at - was0;
                var w = new Vector2(-d.Y, d.X) * (0.7f * _k / MathF.Max(0.1f, d.Length()));
                p.Quad(was0 - w, at - w, at + w, was0 + w, col, col, col, col);
                was0 = at;
            }
        }
        var (moves, struck) = (_seaMost > 0.004f, _struckMost > 0.01f && _struck.Length == _bits.Length);
        var cool = MathF.Exp(-3.2f * _dt);
        _struckMost *= cool;
        using (var o = new Spray(p, _bits.Length))
            for (var i = 0; i < _bits.Length; ++i)
            {
                ref readonly var b = ref _bits[i];
                if (b.Tone == 1)
                    continue;
                var (near, kind) = _heat.Length == _bits.Length ? _heat[i] : default;
                var wave = 0.80f + 0.30f * Hum(0.32f * (40 / _span) * MathF.Sqrt(b.X * b.X + b.Z * b.Z) - 1.6f * t + 2 * b.Beat);
                var (light, up, ramp, big) = (b.Light * wave, b.Up, _c.Floor, 1f);
                var tall = 0f;
                if (_burnAny && _burn[i] < Radar.Never)
                {
                    // turns deadly: embers that rise, the sooner the wilder
                    var (hot, strong) = Urgent(_burn[i]);
                    var rise = (float)((_clock * (0.5 + 0.9 * b.Beat) + b.Beat * 7) % 1);
                    ramp = hot;
                    light = strong * (0.42f + 0.40f * b.Beat) * (1 - 0.5f * rise);
                    up = 0.055f * _span * strong * rise * b.Beat;
                    (big, tall) = (1.35f, b.Beat > 0.6f ? 5 * strong * _k : 0);
                }
                else if (kind != 0)
                {
                    light = light * (1 - 0.6f * pop) + pop * (kind == 1 ? (0.30f + 0.55f * near) * (1 + 0.35f * alarm) : 0.22f + 0.45f * near) * (0.6f + 0.6f * b.Light);
                    ramp = kind == 1 ? _c.Danger : _c.Safe;
                    if (kind == 1)
                        up += 0.045f * _span * near * near * pop * b.Beat * (1 + 0.5f * alarm);
                    big = 1.25f;
                }
                if (struck && _struck[i] > 0.02f)
                {
                    // here it has landed a moment ago: white hot, then embers
                    var s = _struck[i] *= cool;
                    if (ramp != _hot)
                        (ramp, light) = (_orange, MathF.Max(light, 0.95f * s * (0.55f + 0.45f * b.Beat)));
                    (big, up) = (big + 0.5f * s, up + 0.05f * _span * s * (1 - s) * b.Beat * 2);
                }
                if (moves)
                {
                    var h = Swell(b.X, b.Z);
                    (up, light) = (up + 0.026f * _span * h, light + 1.1f * MathF.Max(0, h) * (0.5f + b.Beat));
                }
                var at = pose.On(off + new Vector3(b.X, up, b.Z), out var scale);
                var w = MathF.Max(1, b.Size * scale * big);
                var c = ramp.At(light * In);
                o.Add(at.X, at.Y, w * 1.25f, w + tall, c, tall > 0 ? c & 0xFFFFFF : c);
            }
    }

    // the learned spots themselves: where it hurt, light shoots up; where it did not, a calm bright point
    private void Learned(ref Paint p, in Pose pose)
    {
        if (sight.Scene is not { Length: >= 8 } s)
            return;
        var (t, pop, alarm) = ((float)_time, Pop, Alarm);
        for (var n = 5; n + 2 < s.Length; n += 3)
        {
            var at = pose.On(On(s[n], s[n + 1], 0), out var scale);
            var bad = s[n + 2] > 0;
            p.Glow(at, new Vector2(1, 0.72f) * (bad ? 0.062f : 0.045f) * _span * scale * pop, (bad ? _c.Danger : _c.Safe).Mid, (bad ? 0.62f + 0.25f * alarm : s.Length > 29 ? 0.22f : 0.42f) * In, 10);
        }
        using var o = new Spray(p, 1 + (s.Length - 5) / 3 * 5);
        for (var n = 5; n + 2 < s.Length; n += 3)
        {
            var at = pose.On(On(s[n], s[n + 1], 0.01f * _span), out var scale);
            var u = 0.011f * _span * scale;
            if (s[n + 2] > 0)
                for (var k = 0; k < 5; ++k)
                {
                    var (a, b) = (Dice.Of(n, k), Dice.Of(k + 7, n));
                    var h = u * (2.2f + 5.5f * b * (0.75f + 0.25f * MathF.Sin(3 * t + 9 * a)) * (1 + 0.6f * alarm)) * pop;
                    var c = _c.Danger.At((0.55f + 0.4f * b) * In);
                    o.Add(at.X + (a - 0.5f) * 3.4f * u, at.Y + (b - 0.5f) * 1.6f * u, 1.5f * _k, h, c, c & 0xFFFFFF);
                }
            else
            {
                // a lot of them would be a meadow: small and quiet, the floor between them is what counts
                var many = s.Length > 5 + 3 * 8;
                var c = _c.Safe.At((many ? 0.34f : 0.55f + 0.10f * MathF.Sin(2 * t + n)) * pop * In);
                o.Add(at.X, at.Y + 0.5f * u, (many ? 1.1f : 2.6f) * u * pop, (many ? 0.8f : 0.7f) * u, c, c);
                if (!many)
                    o.Add(at.X, at.Y + 0.80f * u, 0.8f * u * pop, 1.6f * u, c, c);
            }
        }
    }
}
