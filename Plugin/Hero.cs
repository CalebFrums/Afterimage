using System.Numerics;

namespace Afterimage;

// The things made of points: the arena with everything Afterimage knows about it; the hooded one with your last bosses behind
// him when there is no fight; a small figure on every other page.
public sealed partial class View
{
    private static Quaternion Q(float yaw, float pitch, float roll) => Quaternion.CreateFromYawPitchRoll(yaw, pitch, roll);

    // the mark on his chest: a sharp A without its bar, and two echoes of it that fade
    private static Skin Stroke(int side, int k) => Skin.Limb(new(0, 2.6f - 1.5f * k, 0), new(2.1f * side, 0.1f - 1.5f * k, 0), 0.36f - 0.05f * k, 0.16f - 0.03f * k, k == 0 ? 1 : 0, k == 0 ? 1.5f : k == 1 ? 0.9f : 0.5f);

    // ---------------------------------------------------------------- the small figures on the other pages, about 6 units high
    private static readonly Lazy<Cloud> _mark = new(() => new(1700, 1.0f, Stroke(-1, 0), Stroke(1, 0), Stroke(-1, 1), Stroke(1, 1), Stroke(-1, 2), Stroke(1, 2)));
    // for what the page is: the list of what went wrong. One skin from the crown to the chin (height, half width, half depth, where
    // the middle lies), so the jaw belongs to the head; sockets, nose and teeth are left dark
    private static readonly (float Y, float W, float D, float Z)[] _bone =
    [
        (2.75f, 0.02f, 0.02f, 0.3f), (2.62f, 0.95f, 1.0f, 0.3f), (2.2f, 1.62f, 1.75f, 0.3f), (1.5f, 2.02f, 2.15f, 0.3f), (0.8f, 2.04f, 2.15f, 0.3f), (0.25f, 1.78f, 1.95f, 0.15f),
        (-0.15f, 1.72f, 1.75f, 0), (-0.55f, 1.80f, 1.6f, -0.1f), (-0.85f, 1.50f, 1.40f, -0.3f), (-1.2f, 1.22f, 1.20f, -0.45f), (-1.8f, 1.22f, 1.15f, -0.5f), (-2.15f, 1.12f, 1.0f, -0.55f), (-2.45f, 0.80f, 0.75f, -0.7f), (-2.58f, 0.02f, 0.02f, -0.8f),
    ];
    private static readonly Lazy<Cloud> _skull = new(() =>
    {
        (Vector3, Vector3, Vector3) Slice(float s)
        {
            var y = 2.75f - 5.33f * s;
            var i = 1;
            while (i < _bone.Length - 1 && _bone[i].Y > y)
                ++i;
            var (a, b) = (_bone[i - 1], _bone[i]);
            var t = Math.Clamp((a.Y - y) / (a.Y - b.Y), 0, 1);
            return (new(0, y, a.Z + (b.Z - a.Z) * t), new(a.W + (b.W - a.W) * t, 0, 0), new(0, 0, a.D + (b.D - a.D) * t));
        }
        float Bone(Vector3 p)
        {
            if (p.Z > -0.2f)
                return 0.55f;
            var (x, y) = (MathF.Abs(p.X), p.Y);
            var eye = new Vector2((x - 0.80f) / 0.64f, (y - 0.12f + 0.22f * (x - 0.8f)) / 0.58f).Length(); // they slant down to the outside: angry
            if (eye < 1)
                return 0;
            if (y is > -1.02f and < -0.38f && x < 0.06f + 0.42f * (-0.38f - y))
                return 0; // nose
            if (y is > -1.98f and < -1.12f && x < 1.0f)
                return 0; // the mouth: the teeth stand in it
            if (y is > -1.25f and < -0.72f && x > 0.85f)
                return 0.12f; // under the cheekbones
            return eye < 1.3f ? 2.4f : y is > -1.2f and < -0.3f ? 2.2f : y < -1.9f ? 1.9f : 1.25f;
        }
        var skins = new List<Skin> { new(Slice, 0, 1, Bone) };
        for (var i = 0; i < 6; ++i)
        {
            var x = (i - 2.5f) * 0.31f;
            var z = -0.5f - 1.16f * MathF.Sqrt(1 - x * x / 1.5f);
            skins.Add(Skin.Limb(new(x, -1.16f, z), new(x, -1.53f, z), 0.115f, 0.115f, 0, 5));
            skins.Add(Skin.Limb(new(x * 0.95f, -1.62f, z), new(x * 0.95f, -1.94f, z), 0.105f, 0.105f, 0, 4));
        }
        return new(3000, 0.8f, [.. skins]);
    });
    private static readonly Lazy<Cloud> _sword = new(() =>
    {
        Skin Tilted(Skin k) => k with { At = s => { var ((m, a, b), t) = (k.At(s), Q(0, 0, -0.62f)); return (Vector3.Transform(m, t), Vector3.Transform(a, t), Vector3.Transform(b, t)); } };
        return new(1000, 1.0f, Tilted(new(s => (new(0, -1.3f + 4.6f * s, 0), new(0.40f * MathF.Min(1, 5 * (1 - s)), 0, 0), new(0, 0, 0.13f)), 0, 1.1f)),
            Tilted(Skin.Limb(new(-1.25f, -1.4f, 0), new(1.25f, -1.4f, 0), 0.20f, 0.20f)), Tilted(Skin.Limb(new(0, -1.5f, 0), new(0, -2.9f, 0), 0.17f, 0.17f, 0, 0.6f)), Tilted(Skin.Ball(0, -3.1f, 0, 0.32f, 0.32f, 0.32f, 1, 1.6f)));
    });
    private static readonly Lazy<Cloud> _glass = new(() =>
    {
        (float, float) Waist(float s) { var y = 1.95f * (2 * s - 1); return (0.24f + 1.25f * MathF.Pow(MathF.Abs(y) / 1.95f, 1.5f), y); }
        return new(1300, 0.8f, Skin.Lathe(Waist, 0, 0.55f), Skin.Lathe(s => (1.75f, -2.35f + 0.3f * s)), Skin.Lathe(s => (1.75f * s, -2.05f)), Skin.Lathe(s => (1.75f, 2.05f + 0.3f * s)), Skin.Lathe(s => (1.75f * s, 2.35f)),
            Skin.Lathe(s => (1.25f * (1 - s), -1.9f + 1.0f * s), 1, 1.8f), Skin.Lathe(s => (0.62f * s, 0.5f + 0.55f * s), 1, 1.8f));
    });
    private static readonly Lazy<Cloud> _gear = new(() => new(1300, 0.8f, new Skin(s =>
    {
        var (sin, cos) = MathF.SinCos(MathF.Tau * s);
        var tooth = 0.24f * MathF.Tanh(3.2f * MathF.Cos(8 * MathF.Tau * s));
        return (new Vector3(cos, sin, 0) * (1.85f + tooth), new Vector3(cos, sin, 0) * (0.62f + tooth), new(0, 0, 0.45f));
    }), Skin.Ball(0, 0, 0, 0.55f, 0.55f, 0.55f, 1, 1.6f)));
    private static readonly Lazy<Cloud> _flag = new(() => new(1100, 0.9f, Skin.Limb(new(-1.9f, -3, 0), new(-1.9f, 3, 0), 0.13f, 0.13f),
        new Skin(s => (new(-1.8f + 4.2f * s, 1.45f - 0.25f * s, 0.42f * MathF.Sin(5.2f * s)), new(0, 1.25f * (1 - 0.55f * s * s), 0), new(0, 0, 0.07f)), 1, 1.3f)));

    private float Wave(float speed, float shift = 0) => MathF.Sin((float)_time * speed + shift);

    private void Emblem(ref Paint p, Lazy<Cloud> art, Vector2 mid, float px)
    {
        if (!sight.Solid)
            return;
        p.Glow(mid + new Vector2(0, 0.52f) * px, new Vector2(0.75f, 0.13f) * px, _c.Haze, 0.55f * In);
        var turn = Q((art == _skull ? 0.10f : 0.42f) + 0.25f * Wave(0.33f) + 0.30f * _lean.X + _scroll * 0.0016f, -0.14f - 0.12f * _lean.Y, 0);
        art.Value.Draw(ref p, new(default, turn, 1, mid, Pose.Far * px / 6), [_c.Boss, _c.Edge], In, (float)_time);
    }

    // ---------------------------------------------------------------- no fight: him, and the last bosses you met
    // one of the people on the plain: x to the right, z away from you, in metres
    private Vector2 Foot(float x, float z) => _pos + _size * new Vector2(0.5f + x * Scenes.Lens * Scenes.BackH / Scenes.BackW / z, Scenes.Skyline + Scenes.Eye * Scenes.Lens / z) - new Vector2(_lean.X * 7 * _k * (4 / z - 1), 0);

    // the last different bosses, newest first
    private List<PullLog.Pull> _last = [];
    private int _lastOf = -1;
    private List<PullLog.Pull> Last()
    {
        var pulls = sight.Pulls.Pulls;
        if (_lastOf != pulls.Count)
            (_last, _lastOf) = ([.. pulls.AsEnumerable().Reverse().DistinctBy(x => x.Name).Take(6)], pulls.Count);
        return _last;
    }

    // where they are, best places first. In a narrow window there is room for fewer
    private static readonly (float X, float Z)[] _wide = [(-1.75f, 4.7f), (1.78f, 4.8f), (-3.45f, 5.7f), (3.40f, 5.6f), (-1.62f, 8.4f), (1.70f, 8.7f)], _slim = [(-1.95f, 4.6f), (1.95f, 4.7f), (-2.05f, 8.8f), (2.10f, 9.0f)];
    private readonly List<(Vector2 A, Vector2 B)> _tagged = [];
    private float _saysAt;                      // where the words below begin, from the frame before

    private void Company(ref Paint p)
    {
        if (!_outside)
            return;
        Rain(ref p, false);
        var last = Last();
        var places = _size.X > 1.15f * _size.Y ? _wide : _slim;
        for (var i = Math.Min(places.Length, last.Count) - 1; i >= 0; --i)
        {
            var foot = Foot(places[i].X, places[i].Z);
            var s = Scenes.Lens * _size.Y / places[i].Z;
            p.Glow(foot, new Vector2(0.90f, 0.15f) * s, last[i].Won ? _c.Boss.Dark : _c.Boss.Mid, 0.50f * In, 16);
            Statue(ref p, last[i].Name, foot, 0.66f * s, -0.12f * places[i].X, last[i].Won);
        }
        var (at, metre) = (Foot(0, 3.0f), 1.06f * Scenes.Lens * _size.Y / 3.0f);
        p.Glow(at, new Vector2(0.95f, 0.13f) * metre, Vector3.Zero, 0.85f * In, 18);
        p.Glow(at + new Vector2(0, 0.02f * metre), new Vector2(0.80f, 0.10f) * metre, _c.Boss.Mid, (0.30f + 0.06f * Wave(1.9f)) * In, 18);
        Him(ref p, at, metre, 1);
        Rain(ref p, true);

        // names: the nearest first, and none over another or over him
        _tagged.Clear();
        _tagged.Add((at - new Vector2(0.36f, 1.9f) * metre, at + new Vector2(0.36f, 0.02f) * metre));
        for (var i = 0; i < Math.Min(places.Length, last.Count); ++i)
        {
            var (f, s) = (Foot(places[i].X, places[i].Z), Scenes.Lens * _size.Y / places[i].Z);
            _tagged.Add((f - new Vector2(0.55f, 1.3f) * s, f));
        }
        for (var i = 0; i < Math.Min(places.Length, last.Count); ++i)
        {
            var foot = Foot(places[i].X, places[i].Z);
            var how = last[i].Won ? "won" : last[i].BossLeft >= 0.995f ? "lost" : $"{Pct(last[i].BossLeft)} left";
            var name = _f.Fit(last[i].Name, 13 * _k, MathF.Min(0.25f * _size.X, 170 * _k));
            var w = MathF.Max(_f.Width(name, 13 * _k), _f.Width(how, 12 * _k)) / 2 + 7 * _k;
            // beside him, not behind him, and inside the window
            var (him0, him1) = (_tagged[0].A.X - w - 5 * _k, _tagged[0].B.X + w + 5 * _k);
            foot.X = places[i].X < 0 ? MathF.Min(foot.X, him0) : MathF.Max(foot.X, him1);
            foot.X = Math.Clamp(foot.X, _pos.X + w + 8 * _k, _pos.X + _size.X - w - 8 * _k);
            var (a, b) = (foot + new Vector2(-w, 7 * _k), foot + new Vector2(w, 42 * _k));
            var free = b.Y < (_saysAt > 0 ? _saysAt : _pos.Y + Top + 0.835f * (_size.Y - Top));
            foreach (var (x, y) in _tagged)
                free &= b.X + 4 * _k < x.X || a.X - 4 * _k > y.X || b.Y + 3 * _k < x.Y || a.Y - 3 * _k > y.Y;
            if (!free)
                continue;
            _tagged.Add((a, b));
            p.DL.AddRectFilled(a, b, Col(_c.SkyTop, 0.80f * In));
            p.DL.AddLine(a, new(b.X, a.Y), Col(last[i].Won ? _c.Line : _c.Accent, In), 1.2f * _k);
            Say(ref p, foot + new Vector2(-_f.Width(name, 13 * _k) / 2, 9 * _k), name, 13, _c.Ink, In);
            Say(ref p, foot + new Vector2(-_f.Width(how, 12 * _k) / 2, 24 * _k), how, 12, last[i].Won ? _c.Good : _c.Warn, In);
        }
    }
}
