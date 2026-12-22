using System.Runtime.CompilerServices;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Afterimage;

// Where to be: the counterpart of Zones.cs. The part of the floor that stays good when the next blow lands, and the towers, stacks
// and safe spots of the fight: filled with light, a ring that shows how many are in and how many are needed, a second ring that
// closes in on it as time runs out, chevrons that run inwards while it waits for you.
public sealed partial class View
{
    private static readonly Ramp _full = new(new(0.05f, 0.09f, 0.07f), new(0.22f, 0.40f, 0.30f), new(0.55f, 0.75f, 0.64f)); // it does not need you

    private Ramp ToneOf(in Radar.Goal g) => g.You || g.Here ? _c.Safe : _full;

    // under everything else: what is left of the floor
    [MethodImpl(Warm.Hot)]
    private void GoodFloor(ref Paint p, in Pose pose, Radar r)
    {
        var tris = r.Good;
        if (tris.Length == 0)
            return;
        var danger = r.Deadly < Radar.Never;
        var soon = Math.Clamp(1.25f - r.GoodIn / 10, 0.45f, 1);
        var strong = soon * (danger ? 0.85f + 0.25f * Fast : 0.62f) * In;
        var up = 0.003f * _span;
        var n = tris.Length / 6;
        for (var from = 0; from < n; from += 2000)
        {
            var many = 3 * Math.Min(2000, n - from);
            using var o = new Pen(p, many, many);
            for (var i = from; i < Math.Min(n, from + 2000); ++i)
            {
                Vector2 At(int k) => _last3D.On(On(tris[6 * i + 2 * k], tris[6 * i + 2 * k + 1], up));
                var col = Paint.Col(_c.Safe.Mid, 0.34f * strong);
                o.Tri(At(0), At(1), At(2), col);
            }
        }
        // its rim: a line and a low wall of light
        var tall = 0.040f * _span * soon * (danger ? 1.5f : 1);
        for (var i = 0; i + 3 < r.GoodRim.Length; i += 4)
        {
            var (a, b) = (On(r.GoodRim[i], r.GoodRim[i + 1], up), On(r.GoodRim[i + 2], r.GoodRim[i + 3], up));
            var (a0, b0) = (pose.On(a), pose.On(b));
            var (low, none) = (Paint.Col(_c.Safe.Mid, 0.42f * strong), Paint.Col(_c.Safe.Mid, 0));
            p.Quad(a0, b0, pose.On(b with { Y = tall }), pose.On(a with { Y = tall }), low, low, none, none);
            var d = b0 - a0;
            var w = new Vector2(-d.Y, d.X) * ((danger ? 1.4f : 1.0f) * _k / MathF.Max(0.5f, d.Length()));
            var line = Paint.Col(Vector3.Lerp(_c.Safe.Mid, _c.Safe.Light, 0.5f), 0.90f * strong);
            p.Quad(a0 - w, b0 - w, b0 + w, a0 + w, line, line, line, line);
        }
    }

    // over the zones: towers, stacks, spots. Their light is drawn with the zones (Radar.Kind.Go), here come the rings
    [MethodImpl(Warm.Hot)]
    private void Rings(ref Paint p, in Pose pose, Radar r)
    {
        foreach (var g in r.Goals)
        {
            var tone = ToneOf(g);
            var floor = On(g.X, g.Z, 0.006f * _span);
            var call = g.You && !g.Here;
            // one arc for everybody who is needed, lit when somebody is in
            var need = Math.Clamp(g.Need, 0, 12);
            if (need > 0)
            {
                var rr = MathF.Max(0.80f * g.R, g.R - 0.028f * _span);
                for (var i = 0; i < need; ++i)
                {
                    var on = i < g.Inside;
                    var (lo, hi) = (MathF.Tau * (i + 0.08f) / need, MathF.Tau * (i + 0.92f) / need);
                    Arc(ref p, pose, floor, rr, lo, hi, Math.Max(3, 28 / need), Col(on ? tone.Light : tone.Mid, (on ? 0.95f : 0.30f) * In), (on ? 3.4f : 1.6f) * _k);
                }
            }
            // time: a ring that closes in and touches it at the moment it goes off
            if (g.In is > 0.05f and < 5)
                Circle(ref p, pose, floor, g.R + 0.026f * _span * g.In, 40, Col(tone.Light, Math.Clamp(1.1f - g.In / 5, 0, 1) * 0.85f * In), 1.3f * _k);
            // it waits for you
            if (call)
                for (var i = 0; i < 6; ++i)
                {
                    var (sin, cos) = MathF.SinCos(MathF.Tau * (i + 0.5f) / 6);
                    var go = (float)(_clock * 1.5 % 1);
                    var h = 0.022f * _span;
                    for (var k = 0; k < 2; ++k)
                    {
                        var at = g.R + h * (3.6f - 1.9f * (k + go));
                        var fade = Col(tone.Light, (k == 0 ? 1 - go : go) * 0.9f * In);
                        Vector2 S(float far, float side) => _last3D.On(On(g.X + far * sin + side * cos, g.Z + far * cos - side * sin, 0.007f * _span));
                        var (tip, l, m, notch) = (S(at - 0.8f * h, 0), S(at + 0.5f * h, h), S(at + 0.5f * h, -h), S(at, 0));
                        p.DL.AddTriangleFilled(tip, l, notch, fade);
                        p.DL.AddTriangleFilled(tip, notch, m, fade);
                    }
                }
        }
    }

    private void Arc(ref Paint p, in Pose pose, Vector3 mid, float r, float from, float to, int n, uint col, float wide)
    {
        Vector2 At(float a) => _last3D.On(mid + new Vector3(MathF.Sin(a) * r, 0, MathF.Cos(a) * r));
        var was = At(from);
        for (var i = 1; i <= n; ++i)
        {
            var at = At(from + (to - from) * i / n);
            var d = at - was;
            var w = new Vector2(-d.Y, d.X) * (0.5f * wide / MathF.Max(0.1f, d.Length()));
            p.Quad(was - w, at - w, at + w, was + w, col, col, col, col);
            was = at;
        }
    }

    // last, over the people: what it is, how many are in, how long
    private void Labels(ref Paint p, in Pose pose, Radar r)
    {
        var shown = 0;
        Span<Vector4> taken = stackalloc Vector4[6]; // left, top, right, bottom of the ones already there
        foreach (var g in r.Goals)
        {
            if (!g.You && !g.Here || shown >= 6 || g.What == Radar.Goal.Somebody)
                continue;
            var at = pose.On(On(g.X, g.Z, 0), out var scale);
            var size = Math.Clamp(0.055f * _span * scale / _k, 13, 20);
            var name = g.What switch { Radar.Goal.Stack => "STACK", Radar.Goal.Tower => "TOWER", _ => "SAFE" };
            var many = g.Need == 0 ? "" : g.Inside >= g.Need ? $"{g.Inside} IN" : $"{g.Inside}/{g.Need}";
            var gap = many.Length > 0 ? 0.35f * size * _k : 0;
            var w = TagWidth(name, size) + gap + TagWidth(many, size);
            // under the ring, towards you: in the middle there are people
            var y = pose.On(On(g.X, g.Z, 0) + Down() * (g.R + 0.012f * _span)).Y + 2 * _k;
            var x = Math.Clamp(at.X - w / 2, _pos.X + 4 * _k, _pos.X + _size.X - w - 4 * _k);
            // two places side by side: the second name goes under the first
            for (var i = 0; i < shown; ++i)
                if (x - 4 * _k < taken[i].Z && x + w + 4 * _k > taken[i].X && y < taken[i].W && y + 1.15f * size * _k > taken[i].Y)
                    (y, i) = (taken[i].W + 2 * _k, -1);
            taken[shown++] = new(x - 4 * _k, y, x + w + 4 * _k, y + 1.15f * size * _k);
            p.DL.AddRectFilled(new Vector2(x - 4 * _k, y), new Vector2(x + w + 4 * _k, y + 1.15f * size * _k), Col(_c.SkyTop, 0.66f * In));
            Tag(ref p, new(x, y), name, size, _c.Good, In);
            if (many.Length > 0)
                Tag(ref p, new(x + TagWidth(name, size) + gap, y), many, size, g.Inside >= g.Need ? _c.Ink : _c.Warn, In);
        }
    }

    // the direction on the floor that points down on the screen
    private Vector3 Down()
    {
        var (sin, cos) = MathF.SinCos(_yaw);
        var a = new Vector3(sin, 0, cos);
        return _last3D.On(a * 5).Y > _last3D.On(-a * 5).Y ? a : -a;
    }
}
