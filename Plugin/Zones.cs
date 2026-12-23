using System.Runtime.CompilerServices;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Afterimage;

// The danger on the floor: every zone VBM and BossMod Reborn's modules draw on their radars, coloured by how soon it goes off
// (theirs are all one colour), with walls of light around them, safe places in green, tethers and markers, the waymarks, where to
// stand on the boss, and the way out when your own place turns deadly.
public sealed partial class View
{
    // far, soon, now
    private static readonly Ramp _amber = new(new(0.20f, 0.10f, 0.00f), new(0.85f, 0.46f, 0.02f), new(1, 0.80f, 0.40f)), _orange = new(new(0.26f, 0.06f, 0.00f), new(1, 0.33f, 0.02f), new(1, 0.70f, 0.35f)),
        _hot = new(new(0.32f, 0.00f, 0.02f), new(1, 0.06f, 0.10f), new(1, 0.62f, 0.50f)), _pink = new(new(0.25f, 0.00f, 0.20f), new(1, 0.22f, 0.80f), new(1, 0.72f, 0.95f));
    private float _fast;
    private double _fastAt = -1;
    private float Fast // the same for everything in one frame
    {
        get
        {
            if (_fastAt != _clock)
                (_fastAt, _fast) = (_clock, 0.5f + 0.5f * MathF.Sin((float)_clock * 13));
            return _fast;
        }
    }

    private (Ramp Ramp, float Strong) Urgent(float secs) => secs switch
    {
        <= 1.5f => (_hot, 1.0f + 0.35f * Fast),
        <= 4 => (_hot, 0.85f),
        <= 9 => (_orange, 0.70f),
        < Radar.Never => (_amber, 0.55f),
        _ => (_orange, 0.62f),      // it is drawn, but nobody says when
    };

    private (Ramp Ramp, float Strong) ToneOf(in (Radar.Kind Kind, bool Front, uint Col, float Secs) z) => z.Kind switch
    {
        Radar.Kind.Aoe or Radar.Kind.Danger or Radar.Kind.Trap => Urgent(z.Secs),
        Radar.Kind.Safe or Radar.Kind.SafeInside => (_c.Safe, 0.80f),
        Radar.Kind.Go => z.Secs >= Radar.Never ? (_full, 0.45f) : (_c.Safe, 0.95f + (z.Secs < 5 ? 0.35f * Fast : 0.10f * Fast)),
        Radar.Kind.Me => (_c.You, 0.8f),
        Radar.Kind.Enemy => (_c.Boss, 0.8f),
        Radar.Kind.Marked => (_amber, 0.9f),
        Radar.Kind.Vulnerable => (_pink, 0.9f),
        _ => (_c.Edge, 0.6f),
    };

    [MethodImpl(Warm.Hot)]
    private void Danger(ref Paint p, in Pose pose, Radar r)
    {
        // the areas
        var n = r.Zones.Length;
        if (n > 0)
        {
            var up = 0.004f * _span;
            for (var from = 0; from < n; from += 2000)
                Fill(ref p, pose, r, from, Math.Min(n, from + 2000), up);
        }
        // walls of light around them
        if (r.Edges.Count > 0)
        {
            var tall = 0.050f * _span * (1 + 0.12f * Wave(3.1f));
            foreach (var e in r.Edges)
            {
                ref readonly var z = ref r.Zones[e.Of];
                if (z.Kind is Radar.Kind.Border or Radar.Kind.Floor)
                    continue;
                var (ramp, strong) = ToneOf(z);
                var (a, b) = (On(e.Ax, e.Az, 0), On(e.Bx, e.Bz, 0));
                var (a0, b0) = (pose.On(a), pose.On(b));
                var (a1, b1) = (pose.On(a with { Y = tall * strong }), pose.On(b with { Y = tall * strong }));
                var (low, none) = (Paint.Col(ramp.Mid, 0.34f * strong * In), Paint.Col(ramp.Mid, 0));
                p.Quad(a0, b0, b1, a1, low, low, none, none);
                var d = b0 - a0;
                var w = new Vector2(-d.Y, d.X) * ((z.Secs <= 4 ? 1.1f : 0.75f) * _k / MathF.Max(0.5f, d.Length()));
                var line = Paint.Col(Vector3.Lerp(ramp.Mid, ramp.Light, 0.55f), MathF.Min(1, 0.95f * strong) * In);
                p.Quad(a0 - w, b0 - w, b0 + w, a0 + w, line, line, line, line);
            }
        }
    }

    [MethodImpl(Warm.Hot)]
    private unsafe void Fill(ref Paint p, in Pose pose, Radar r, int from, int to, float up)
    {
        p.DL.PrimReserve(3 * (to - from), 3 * (to - from));
        var h = p.DL.Handle;
        var v = h->VtxWritePtr;
        var i = h->IdxWritePtr;
        var o = h->VtxCurrentIdx;
        var used = 0;
        var (was, wasCol) = ((Radar.Kind.Border, false, 0u, 0f), 0u); // one zone is many triangles: its colour is worked out once
        for (var k = from; k < to; ++k)
        {
            ref readonly var z = ref r.Zones[k];
            if (z.Kind is Radar.Kind.Border or Radar.Kind.Floor)
                continue;
            uint col;
            if (z == was)
                col = wasCol;
            else if (z.Kind is Radar.Kind.Other or Radar.Kind.Object or Radar.Kind.Mate)
                col = z.Front ? z.Col : z.Col & 0xFFFFFF | (uint)((z.Col >> 24) * 0.45f) << 24; // a colour of its own: keep it
            else
            {
                var (ramp, strong) = ToneOf(z);
                col = z.Front ? Paint.Col(Vector3.Lerp(ramp.Mid, ramp.Light, 0.35f), 0.95f * In) : Paint.Col(ramp.Mid, 0.30f * strong * In);
            }
            (was, wasCol) = (z, col);
            for (var c = 0; c < 3; ++c, ++v)
                (v->Pos, v->Uv, v->Col) = (pose.On(On(r.Tris[6 * k + 2 * c], r.Tris[6 * k + 2 * c + 1], z.Front ? 1.6f * up : up)), p.White, col);
            (i[0], i[1], i[2]) = ((ushort)(o + used), (ushort)(o + used + 1), (ushort)(o + used + 2));
            i += 3;
            used += 3;
        }
        h->VtxWritePtr = v;
        h->IdxWritePtr = i;
        h->VtxCurrentIdx += (uint)used;
        p.DL.PrimUnreserve(3 * (to - from) - used, 3 * (to - from) - used);
    }

    private static readonly Vector3[] _markCol = [new(1, 0.30f, 0.28f), new(1, 0.86f, 0.25f), new(0.30f, 0.72f, 1), new(0.80f, 0.40f, 1)];

    // what lies on the floor besides the zones
    [MethodImpl(Warm.Hot)]
    private void Signs(ref Paint p, in Pose pose, Radar r)
    {
        for (var i = 0; i + 3 < r.Marks.Length; i += 4)
        {
            var which = (int)r.Marks[i];
            var col = _markCol[which & 3];
            var floor = On(r.Marks[i + 1], r.Marks[i + 2], 0.004f * _span);
            var at = pose.On(floor, out var scale);
            if (!Ground.Over(_shown!.Floor, new Vector2(r.Marks[i + 1], -r.Marks[i + 2]) - _bitsAt))
                continue;
            Circle(ref p, pose, floor, 1.0f, 20, Col(col, 0.55f * In), 1.1f * _k);
            var text = "ABCD1234".Substring(which & 7, 1);
            var size = Math.Clamp(1.5f * scale, 11 * _k, 22 * _k);
            p.DL.AddText(_f.Label, size, at - new Vector2(Fonts.Width(_f.Label, size, text) / 2, 0.58f * size), Col(col, 0.75f * In), text);
        }
        // where to stand on the boss
        if (r.Place is [var bx, var bz, var turn, var ring, var what, var soon, var right, var mine])
        {
            var floor = On(bx, bz, 0.005f * _span);
            var reach = ring + mine + 3;
            Circle(ref p, pose, floor, reach, 72, Col(_c.Edge.Light, 0.20f * In), 1 * _k, 3);
            if ((int)what is 1 or 2)
            {
                var ok = right > 0;
                var col = Col(ok ? _c.Good : _c.Warn, (soon > 0 ? 0.90f : 0.35f) * In);
                foreach (var (lo, hi) in (int)what == 2 ? new[] { (0.75f, 1.25f) } : [(0.25f, 0.75f), (1.25f, 1.75f)])
                {
                    Span<Vector2> arc = stackalloc Vector2[13];
                    for (var i = 0; i < 13; ++i)
                    {
                        var a = turn + MathF.PI * (lo + 0.02f + (hi - lo - 0.04f) * i / 12);
                        arc[i] = pose.On(On(bx + reach * MathF.Sin(a), bz + reach * MathF.Cos(a), 0.006f * _span));
                    }
                    p.DL.AddPolyline(ref arc[0], 13, col, ImDrawFlags.None, (soon > 0 ? 3.2f : 2) * _k);
                }
            }
        }
        for (var i = 0; i + 4 < r.Arrows.Length; i += 5)
            Arrow(ref p, pose, Hold(new(r.Arrows[i], r.Arrows[i + 1]), 1, out _), Hold(new(r.Arrows[i + 2], r.Arrows[i + 3]), 1, out _), r.Arrows[i + 4] > 0 ? _hot : _c.Safe, 0.8f);
        // which way enemies look: their front is where the cleaves go
        foreach (var w in _players.Values)
            if (w.Now.Has(Radar.Is.Foe) && w.Now.Has(Radar.Is.Boss) && w.Seen > _clock - 0.5)
            {
                var (sin, cos) = MathF.SinCos(w.Turn);
                var (rr, h) = (w.Now.Ring, 0.028f * _span);
                var tip = pose.On(On(w.At.X + (rr + 1.5f * h) * sin, w.At.Y + (rr + 1.5f * h) * cos, 0.006f * _span));
                var (l, m) = (pose.On(On(w.At.X + rr * sin + h * cos, w.At.Y + rr * cos - h * sin, 0.006f * _span)), pose.On(On(w.At.X + rr * sin - h * cos, w.At.Y + rr * cos + h * sin, 0.006f * _span)));
                p.DL.AddTriangleFilled(tip, l, m, Col(Vector3.Lerp(_c.Boss.Mid, _c.Boss.Light, 0.3f), 0.9f * In));
            }
    }

    private void Circle(ref Paint p, in Pose pose, Vector3 mid, float r, int n, uint col, float wide, int gap = 0)
    {
        var was = pose.On(mid + new Vector3(0, 0, r));
        for (var i = 1; i <= n; ++i)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * i / n);
            var at = pose.On(mid + new Vector3(sin * r, 0, cos * r));
            if (gap == 0 || i % gap != 0)
            {
                var d = at - was;
                var w = new Vector2(-d.Y, d.X) * (0.5f * wide / MathF.Max(0.1f, d.Length()));
                p.Quad(was - w, at - w, at + w, was + w, col, col, col, col);
            }
            was = at;
        }
    }

    // chevrons that run from here to there
    private void Arrow(ref Paint p, in Pose pose, Vector2 a, Vector2 b, Ramp ramp, float strong)
    {
        var d = b - a;
        var len = d.Length();
        if (len < 0.3f)
            return;
        d /= len;
        var side = new Vector2(-d.Y, d.X);
        var (step, half) = (0.050f * _span, 0.017f * _span);
        var go = (float)(_clock * 2.4 % 1) * step;
        for (var s = go; s < len; s += step)
        {
            var c = a + d * s;
            var fade = MathF.Min(1, MathF.Min(s, len - s) / (0.8f * step) + 0.25f);
            var col = Col(Vector3.Lerp(ramp.Mid, ramp.Light, 0.5f), fade * strong * In);
            var (tip, l, r, notch) = (c + d * 0.9f * half, c - d * 0.5f * half + side * half, c - d * 0.5f * half - side * half, c + d * 0.1f * half);
            Vector2 S(Vector2 q) => Screen(q);
            var (t2, l2, r2, n2) = (S(tip), S(l), S(r), S(notch));
            p.DL.AddTriangleFilled(t2, l2, n2, col);
            p.DL.AddTriangleFilled(t2, n2, r2, col);
        }
    }
    private Pose _last3D;
    private Vector2 Screen(Vector2 q) => _last3D.On(On(q.X, q.Y, 0.007f * _span));

    // your own place turns deadly, or a tower or a stack waits for you: a beam of light on the nearest place that holds, and the way there
    private Vector2 _way;
    private float _wayOn;
    private void Escape(ref Paint p, in Pose pose, Radar r)
    {
        _wayOn += ((r.To != null ? 1 : 0) - _wayOn) * MathF.Min(1, _dt * 10);
        if (r.To is { } to)
        {
            _way = _wayOn < 0.15f || Vector2.Distance(_way, to) > 12 ? to : _way + (to - _way) * MathF.Min(1, _dt * 9);
        }
        if (_wayOn < 0.05f)
            return;
        var floor = On(_way.X, _way.Y, 0.006f * _span);
        var at = pose.On(floor, out var scale);
        var top = pose.On(floor with { Y = 0.42f * _span });
        var (w, on) = (0.036f * _span * scale, _wayOn * In);
        p.Glow(at, new Vector2(3.0f, 2.0f) * w, _c.Safe.Mid, 0.75f * on, 20);
        var (low, none) = (Col(_c.Safe.Mid, 0.42f * on), Col(_c.Safe.Mid, 0));
        p.Quad(at - new Vector2(w, 0), at + new Vector2(w, 0), top + new Vector2(w * 0.8f, 0), top - new Vector2(w * 0.8f, 0), low, low, none, none);
        var core = Col(_c.Safe.Light, 0.65f * on);
        p.Quad(at - new Vector2(0.22f * w, 0), at + new Vector2(0.22f * w, 0), top + new Vector2(0.15f * w, 0), top - new Vector2(0.15f * w, 0), core, core, none, none);
        var beat = (float)(_clock * 1.6 % 1);
        Circle(ref p, pose, floor, 0.036f * _span, 28, Col(_c.Safe.Light, on), 1.8f * _k);
        Circle(ref p, pose, floor, (0.036f + 0.05f * beat) * _span, 28, Col(_c.Safe.Light, (1 - beat) * 0.8f * on), 1.4f * _k);
        if (r.Me is { } me && r.To != null)
        {
            var from = _players.TryGetValue(me.Key, out var w1) ? w1.At : new(me.X, me.Z);
            Arrow(ref p, pose, from, _way, _c.Safe, on);
        }
    }
}
