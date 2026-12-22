using System.Runtime.CompilerServices;
using System.Numerics;

namespace Afterimage;

// How everything walks, waits and strikes that is neither a person, nor a hound, nor a core in the air: what coils, crawls, flies, floats
// with two great hands, reaches out with many arms, or stalks on two legs. What they do is written down in Feats.cs. Feet that stand on
// the floor stay where they are: the legs are worked out backwards from them.
public static partial class Moves
{
    // a bone from a to b. What hangs on it was built downwards; 'front' = where its ridge looks
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Bone Along(Vector3 a, Vector3 b, Vector3 front)
    {
        var y = a - b;
        y = y.LengthSquared() < 1e-10f ? Vector3.UnitY : Vector3.Normalize(y);
        var z = -front;
        z -= y * Vector3.Dot(z, y);
        if (z.LengthSquared() < 1e-4f)
        {
            z = MathF.Abs(y.Z) < 0.9f ? Vector3.UnitZ : Vector3.UnitX;
            z -= y * Vector3.Dot(z, y);
        }
        z = Vector3.Normalize(z);
        var x = Vector3.Cross(y, z);
        return new(a, Quaternion.CreateFromRotationMatrix(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1)));
    }

    // two bones from a hip to a foot, the knee towards 'bend'
    [MethodImpl(Warm.Hot)]
    private static void Limb(Span<Bone> b, int upper, int lower, Vector3 hip, Vector3 foot, float a, float c, Vector3 bend, Vector3 front)
    {
        var d = foot - hip;
        var len = d.Length();
        d = len < 1e-4f ? -Vector3.UnitY : d / len;
        len = Math.Clamp(len, MathF.Abs(a - c) + 0.01f, a + c - 0.002f);
        var cos = Math.Clamp((a * a + len * len - c * c) / (2 * a * len), -1, 1);
        var side = bend - d * Vector3.Dot(bend, d);
        side = side.LengthSquared() < 1e-6f ? Vector3.UnitY : Vector3.Normalize(side);
        var knee = hip + d * (a * cos) + side * (a * MathF.Sqrt(1 - cos * cos));
        b[upper] = Along(hip, knee, front);
        b[lower] = Along(knee, hip + d * len, front);
    }

    private static void Rest(Span<Bone> b, in Bone on, params ReadOnlySpan<int> bones)
    {
        foreach (var i in bones)
            b[i] = on;
    }

    // the blow, the cast and the hit of a creature as the numbers of Feats.cs
    [MethodImpl(Warm.Hot)]
    private static void Doing(Puppet p, in Act a, Span<float> c)
    {
        Feats.Play(a.Down > 0.1f ? null : Feats.Find(p.Rig, a.Way), a.At, c);
        Casting(a.Style, a.Cast * (1 - a.Down), a.Charge, c);
        c[Feats.Rise] += 0.22f * a.Hurt;
        c[Feats.Fwd] -= 0.18f * a.Hurt;
        c[Feats.Nod] -= 0.30f * a.Hurt;
        c[Feats.Shake] += 0.6f * a.Hurt;
    }

    // ways to cast: rears up, draws itself together, roars, spreads itself out
    private static void Casting(int style, float cast, float charge, Span<float> c)
    {
        if (cast <= 0)
            return;
        switch (style % 4)
        {
            case 0: c[Feats.Rise] += 0.42f * cast; c[Feats.Open] += 0.55f * cast; c[Feats.Nod] += 0.25f * cast; break;
            case 1: c[Feats.Curl] += 0.8f * cast; c[Feats.Nod] -= 0.15f * cast; c[Feats.Shake] += (0.2f + 0.6f * charge) * cast; break;
            case 2: c[Feats.Jaw] += cast; c[Feats.Nod] += 0.35f * cast; c[Feats.Open] += 0.3f * cast; c[Feats.Shake] += 0.35f * charge * cast; break;
            default: c[Feats.High] += 0.16f * cast; c[Feats.Open] += 0.9f * cast; c[Feats.Left] += 0.55f * cast; c[Feats.Right] += 0.55f * cast; break;
        }
    }

    // ---------------------------------------------------------------- the long body on the floor: in a coil, or in waves behind it
    [MethodImpl(Warm.Hot)]
    private static void Trail(Span<Bone> b, ReadOnlySpan<int> bones, Vector3 at, float len, float thick, float coil, float t, float stride, float run, float turn, float lash)
    {
        var n = bones.Length;
        var way = 1.45f;
        for (var i = 0; i < n; ++i)
        {
            way += i == 0 ? 0 : 1.16f - 0.05f * i;
            var wave = (0.55f + 0.35f * run) * MathF.Sin(0.55f * stride * run + 0.8f * t * (1 - run) - 1.15f * i);
            var h = coil * (way + 0.07f * MathF.Sin(0.9f * t + i)) + (1 - coil) * wave + turn;
            // the last three of them can strike like a scorpion's
            var up = i < n - 3 || lash == 0 ? 0 : MathF.Abs(lash) * (lash > 0 ? 0.35f + 0.25f * (i - n + 3) : 0.95f + 0.85f * (i - n + 3));
            var (s, c) = MathF.SinCos(h);
            var (su, cu) = MathF.SinCos(up);
            var d = new Vector3(s * cu, su, c * cu);
            var to = at + d * len;
            if (up == 0)
                to.Y = thick * (1 - 0.72f * (i + 1f) / n);
            to = at + Vector3.Normalize(to - at) * len;
            b[bones[i]] = Along(at, to, up > 0.3f ? new Vector3(s, 0, c) * -1 : Vector3.UnitY);
            at = to;
        }
    }

    [MethodImpl(Warm.Hot)]
    private static void Serpent(Puppet p, in Act a, Span<Bone> b)
    {
        Span<float> c = stackalloc float[Feats.Count];
        Doing(p, a, c);
        var t = a.Time + 10 * p.Mood;
        var (run, down) = (a.Run * (1 - a.Down), a.Down);
        var tremble = 0.05f * MathF.Sin(34 * t) * c[Feats.Shake];
        var turn = c[Feats.Turn];
        var spin = Y(turn);
        // on the floor
        var low = p.Shin;
        var coil = (1 - run) * (1 - p.Droop) * (1 - 0.7f * down);
        var root = Vector3.Transform(new(c[Feats.Aside], 0, 0.22f), spin) + new Vector3(0, low + MathF.Max(0, c[Feats.High]), 0);
        Trail(b, [Puppet.LegL, Puppet.ShinL, Puppet.LegR, Puppet.ShinR, Puppet.Tail1, Puppet.Tail2, Puppet.Tail3], root, p.Thigh * (1 - 0.06f * c[Feats.Curl]), low, coil, t, a.Stride, run, turn, c[Feats.Tail]);
        // the neck: three pieces, each leaning a little farther forward
        var (fwd, rise, curl) = (c[Feats.Fwd], c[Feats.Rise], c[Feats.Curl]);
        var breath = 0.05f * MathF.Sin(1.3f * t);
        Span<float> lean = [Mix(-0.42f, 0.75f, p.Droop) - 0.35f * rise + 1.05f * fwd - 0.35f * curl + 0.45f * run + breath, Mix(0.10f, 1.10f, p.Droop) - 0.45f * rise + 0.95f * fwd + 0.50f * curl + 0.35f * run + 0.6f * breath, Mix(0.80f, 1.35f, p.Droop) - 0.85f * rise + 0.50f * fwd + 0.35f * curl + 0.25f * run];
        var side = 0.30f * MathF.Sin(0.7f * t) * (1 - run) * (1 - MathF.Min(1, MathF.Abs(fwd))) + 0.35f * run * MathF.Sin(0.55f * a.Stride + 0.9f);
        ReadOnlySpan<int> neck = [Puppet.Pelvis, Puppet.Chest, Puppet.Arm2L];
        var at = root;
        for (var i = 0; i < 3; ++i)
        {
            var f = Math.Clamp(Mix(lean[i], 1.52f, down), -1.2f, 1.75f);
            var yaw = turn + side * (i - 0.6f) + 0.45f * c[Feats.Look] * (i + 1) / 3 + 0.9f * down;
            var (s, co) = MathF.SinCos(f);
            var (sy, cy) = MathF.SinCos(yaw);
            var to = at + new Vector3(-s * sy + 0.5f * c[Feats.Roll] * (i + 1) / 3 + tremble, co, -s * cy) * p.Trunk;
            to.Y = MathF.Max(0.6f * low, to.Y);
            b[neck[i]] = Along(at, to, new Vector3(-co * sy, s, -co * cy));
            at = to;
        }
        b[Puppet.Head] = new(at, Then(Then(X(Mix(-0.18f, 0, p.Droop) + c[Feats.Nod] - 0.25f * fwd + 0.6f * breath), Z(0.9f * down)), Y(turn + 0.7f * c[Feats.Look] + 0.6f * side + 0.9f * down)));
        b[Puppet.Jaw] = b[Puppet.Head].Then(new(0, -0.05f, 0), X(-(0.10f + 0.65f * c[Feats.Jaw])));
        // two more necks, a hood, or wings
        var flap = 0.12f * MathF.Sin(1.2f * t) + 0.55f * c[Feats.Open] - 0.35f * run;
        var spot = b[Puppet.Chest].P;
        b[Puppet.WingL] = new(spot, Then(Then(X(-0.7f * fwd + 0.10f * MathF.Sin(1.1f * t)), Z(-0.12f + flap)), Y(turn + 0.4f * side)));
        b[Puppet.WingR] = new(spot, Then(Then(X(-0.5f * fwd + 0.10f * MathF.Sin(1.1f * t + 2)), Z(0.12f - flap)), Y(turn + 0.4f * side)));
        b[Puppet.Loose] = new(b[Puppet.Head].P, Y(0.8f * t));
        Rest(b, b[Puppet.Chest], Puppet.ArmL, Puppet.ForeL, Puppet.ArmR, Puppet.ForeR, Puppet.Tool, Puppet.Off, Puppet.Fore2L, Puppet.Arm2R, Puppet.Fore2R);
    }

    // ---------------------------------------------------------------- feet in a ring around a body, three on the floor at any time
    [MethodImpl(Warm.Hot)]
    private static void Feet(Puppet p, Span<Bone> b, in Bone body, ReadOnlySpan<(int U, int L)> left, ReadOnlySpan<(int U, int L)> right, float turn, float stride, float run, float veer, float wide, float fold, float thigh, float shin)
    {
        var n = left.Length;
        var q = Y(turn);
        var go = Vector3.Transform(new Vector3(-MathF.Sin(veer), 0, -MathF.Cos(veer)), q);
        for (var side = 0; side < 2; ++side)
        {
            var k = side == 0 ? 1 : -1;
            var legs = side == 0 ? left : right;
            for (var i = 0; i < n; ++i)
            {
                var f = n == 1 ? 0 : 2f * i / (n - 1) - 1;
                var out_ = Vector3.Transform(new Vector3(k * MathF.Cos(0.80f * f), 0, MathF.Sin(0.80f * f)), q);
                var hip = body.On(new(k * p.Wide * (1 - 0.18f * f * f), -0.02f, 0.70f * f * p.Trunk));
                var (s, c) = MathF.SinCos(stride + MathF.PI * ((i + side) % 2));
                var foot = new Vector3(body.P.X, 0, body.P.Z) + out_ * (p.Wide + p.Stance * wide) + go * (0.24f * run * s) + new Vector3(0, 0.02f + 0.22f * run * MathF.Max(0, c), 0);
                // dead: the legs are drawn up
                foot = Vector3.Lerp(foot, hip + out_ * (0.35f * p.Stance) + new Vector3(0, 0.55f * p.Stance, 0), fold);
                Limb(b, legs[i].U, legs[i].L, hip, foot, thigh, shin, Vector3.UnitY + 0.25f * out_, out_ + new Vector3(0, 0.3f, 0));
            }
        }
    }

    private static readonly (int U, int L)[] _threeL = [(Puppet.LegL, Puppet.ShinL), (Puppet.Arm2L, Puppet.Fore2L), (Puppet.ArmL, Puppet.ForeL)], _threeR = [(Puppet.LegR, Puppet.ShinR), (Puppet.Arm2R, Puppet.Fore2R), (Puppet.ArmR, Puppet.ForeR)],
        _fourL = [(Puppet.WingL, Puppet.Tool), .. _threeL], _fourR = [(Puppet.WingR, Puppet.Off), .. _threeR], _underL = [(Puppet.LegL, Puppet.ShinL), (Puppet.Arm2L, Puppet.Fore2L), (Puppet.WingL, Puppet.Tail1)], _underR = [(Puppet.LegR, Puppet.ShinR), (Puppet.Arm2R, Puppet.Fore2R), (Puppet.WingR, Puppet.Tail2)];

    [MethodImpl(Warm.Hot)]
    private static void Crawler(Puppet p, in Act a, Span<Bone> b)
    {
        Span<float> c = stackalloc float[Feats.Count];
        Doing(p, a, c);
        var t = a.Time + 10 * p.Mood;
        var (run, down) = (a.Run * (1 - a.Down), a.Down);
        var tremble = 0.03f * MathF.Sin(33 * t) * c[Feats.Shake];
        var turn = c[Feats.Turn];
        var high = MathF.Max(0.12f, p.Hip * (1 - 0.35f * c[Feats.Curl]) + c[Feats.High] + 0.015f * MathF.Sin(1.6f * t) + 0.03f * run * MathF.Abs(MathF.Cos(a.Stride)));
        var body = new Bone(Vector3.Transform(new Vector3(c[Feats.Aside] + tremble, 0, 0.10f - c[Feats.Fwd]), Y(turn)) + new Vector3(0, Mix(high, 0.45f * p.Hip, down), 0), Then(Then(X(0.55f * c[Feats.Rise] - 0.05f * run + 0.02f * MathF.Sin(1.1f * t)), Z(c[Feats.Roll] + 2.7f * down + 0.03f * MathF.Sin(a.Stride) * run)), Y(turn)));
        b[Puppet.Chest] = body;
        b[Puppet.Pelvis] = body.Then(new(0, 0, 0.55f * p.Trunk), Then(X(0.05f * MathF.Sin(1.3f * t) - 0.3f * c[Feats.Rise]), Y(0.10f * MathF.Sin(0.8f * t) + 0.12f * MathF.Sin(a.Stride) * run)));
        var wide = 1 + 0.28f * c[Feats.Open] + 0.5f * MathF.Max(0, -c[Feats.High]);
        var jump = MathF.Max(0, c[Feats.High] - 0.40f) * 1.6f;     // off the floor
        if (p.Pincers || p.Legs < 4)
        {
            Feet(p, b, body, _threeL.AsSpan(0, Math.Min(3, p.Legs)), _threeR.AsSpan(0, Math.Min(3, p.Legs)), turn, a.Stride, run, a.Veer, wide, MathF.Max(down, jump), p.Upper, p.Fore);
            foreach (var (upper, lower, k, x) in new[] { (Puppet.WingL, Puppet.Tool, 1, c[Feats.Left]), (Puppet.WingR, Puppet.Off, -1, c[Feats.Right]) })
            {
                var (up, hit) = (MathF.Max(0, x), MathF.Max(0, -x));
                var hip = new Vector3(k * 0.75f * p.Wide, 0.02f, -0.85f * p.Trunk);
                var to = new Vector3(k * (0.95f * p.Wide + 0.16f + 0.35f * c[Feats.Open] - 0.30f * hit + 0.05f * MathF.Sin(1.2f * t + k)), 0.10f + 0.70f * up + 0.05f * MathF.Sin(1.5f * t + 2 * k) - hit * (high - 0.10f), -p.Trunk - 0.62f * (p.Thigh + p.Shin) + 0.25f * up - 0.30f * hit);
                Limb(b, upper, lower, body.On(hip), body.On(to), p.Thigh, p.Shin, Vector3.UnitY + new Vector3(0.6f * k, 0, 0), Vector3.UnitY);
            }
        }
        else
        {
            Feet(p, b, body, _fourL, _fourR, turn, a.Stride, run, a.Veer, wide, MathF.Max(down, jump), p.Upper, p.Fore);
            foreach (var (upper, lower, k, x) in new[] { (Puppet.WingL, Puppet.Tool, 1, c[Feats.Left]), (Puppet.WingR, Puppet.Off, -1, c[Feats.Right]) })
                if (MathF.Abs(x) > 0.02f)
                {
                    // the first pair of its legs strikes
                    var foot = b[lower].On(new(0, -p.Fore, 0));
                    var to = body.On(x > 0 ? new Vector3(k * (p.Wide + 0.30f), 0.95f, -p.Trunk - 0.35f) : new Vector3(k * 0.18f, 0.10f - high, -p.Trunk - 0.80f));
                    Limb(b, upper, lower, b[upper].P, Vector3.Lerp(foot, to, MathF.Min(1, MathF.Abs(x))), p.Upper, p.Fore, Vector3.UnitY, Vector3.UnitY);
                }
        }
        b[Puppet.Head] = body.Then(new(0, p.HeadUp, -p.Trunk), Then(X(c[Feats.Nod] + 0.04f * MathF.Sin(1.9f * t)), Y(0.6f * c[Feats.Look] + 0.18f * MathF.Sin(0.6f * t) * (1 - run))));
        b[Puppet.Jaw] = b[Puppet.Head].Then(new(0, -0.04f, -0.05f), X(-(0.08f + 0.5f * c[Feats.Jaw])));
        // a tail that comes over the back
        var lash = c[Feats.Tail];
        var (back, bow) = (-2.05f - 0.55f * MathF.Max(0, lash) + 0.15f * MathF.Max(0, -lash), 0.62f + 0.05f * MathF.Sin(1.4f * t) - 0.18f * MathF.Max(0, lash) + 0.22f * MathF.Max(0, -lash));
        b[Puppet.Tail1] = b[Puppet.Pelvis].Then(new(0, 0.05f, 0.75f * p.Trunk), Then(X(back), Z(0.10f * MathF.Sin(1.1f * t))));
        b[Puppet.Tail2] = b[Puppet.Tail1].Then(new(0, -p.TailLong, 0), Then(X(-bow), Z(0.10f * MathF.Sin(1.1f * t - 0.7f))));
        b[Puppet.Tail3] = b[Puppet.Tail2].Then(new(0, -p.TailLong, 0), Then(X(-1.25f * bow), Z(0.08f * MathF.Sin(1.1f * t - 1.4f))));
        b[Puppet.Loose] = body.Then(new(0, 0.2f, 0), Y(0.9f * MathF.Sin(0.5f * t) - turn * 0.5f));   // a turret
    }

    // ---------------------------------------------------------------- in the air
    [MethodImpl(Warm.Hot)]
    private static void Flyer(Puppet p, in Act a, Span<Bone> b)
    {
        Span<float> c = stackalloc float[Feats.Count];
        Doing(p, a, c);
        var t = a.Time + 10 * p.Mood;
        var (run, down) = (a.Run * (1 - a.Down), a.Down);
        var beat = p.Stance * t;                                    // how fast it flaps
        var (s, co) = MathF.SinCos(beat);
        var glide = MathF.Min(1, 0.75f * run + MathF.Abs(c[Feats.Open]));
        var swing = 0.42f * (1 - 0.65f * glide) * (1 - down);
        var bob = -0.045f * co * swing / 0.42f * MathF.Min(1, 7 / p.Stance);
        var high = p.Hip + c[Feats.High] + bob + 0.05f * MathF.Sin(0.8f * t);
        var tremble = 0.05f * MathF.Sin(33 * t) * c[Feats.Shake];
        var body = new Bone(new(c[Feats.Aside] + tremble, Mix(MathF.Max(0.25f, high), 0.18f, down), 0.05f - c[Feats.Fwd]),
            Then(Then(X(Mix(p.Droop, 0, down) + 0.8f * c[Feats.Rise] - 0.28f * run - 0.3f * c[Feats.Curl]), Z(c[Feats.Roll] + 0.06f * MathF.Sin(0.7f * t) + 0.45f * a.Veer * run + 1.2f * down)), Y(c[Feats.Turn])));
        b[Puppet.Chest] = body;
        b[Puppet.Pelvis] = body.Then(new(0, 0, 0.35f), X(-0.10f - 0.10f * c[Feats.Curl] + 0.05f * s));
        b[Puppet.Head] = body.Then(new(0, p.HeadUp, -p.Trunk), Then(X(-0.75f * p.Droop + c[Feats.Nod] - 0.5f * c[Feats.Rise] + 0.20f * run), Y(0.7f * c[Feats.Look] + 0.22f * MathF.Sin(0.6f * t) * (1 - run))));
        b[Puppet.Jaw] = b[Puppet.Head].Then(new(0, -0.05f, -0.02f), X(-(0.10f + 0.6f * c[Feats.Jaw])));
        // wings of two pieces: the outer one is late
        var open = c[Feats.Open];
        var sweep = 0.12f + 0.35f * run + 1.0f * MathF.Max(0, -open) - 0.15f * MathF.Max(0, open);
        for (var i = 0; i < 2; ++i)
        {
            var k = i == 0 ? 1 : -1;
            var own = i == 0 ? c[Feats.Left] : c[Feats.Right];
            var (inner, outer) = i == 0 ? (Puppet.WingL, Puppet.Arm2L) : (Puppet.WingR, Puppet.Arm2R);
            var lift = 0.18f + swing * s + 0.45f * MathF.Max(0, open) + 0.7f * MathF.Max(0, own) - 0.6f * MathF.Max(0, -own) - 0.5f * down;
            b[inner] = body.Then(new(0.9f * k * p.Wide, 0.05f, -0.05f), Then(Z(k * lift), Y(-k * sweep)));
            b[outer] = b[inner].Then(new(k * p.Upper, 0, 0), Then(Z(k * (0.9f * swing * MathF.Sin(beat - 1.0f) - 0.10f - 0.25f * MathF.Max(0, open))), Y(-k * (0.15f + 0.7f * sweep))));
            var (leg, shin) = i == 0 ? (Puppet.LegL, Puppet.ShinL) : (Puppet.LegR, Puppet.ShinR);
            var grab = MathF.Abs(own) + MathF.Max(0, c[Feats.Rise]);
            b[leg] = b[Puppet.Pelvis].Then(new(0.55f * k * p.Wide, -0.06f, -0.12f), X(-0.55f - 0.5f * run + 1.1f * MathF.Min(1.2f, grab) + 0.08f * MathF.Sin(1.7f * t + k)));
            b[shin] = b[leg].Then(new(0, -p.Thigh, 0), X(0.65f + 0.4f * run - 0.3f * MathF.Min(1, grab)));
        }
        Tail(b, b[Puppet.Pelvis].Then(new(0, 0.02f, 0.22f), X(-1.45f - 0.20f * s * swing)), p.TailLong, t, -0.05f + 0.12f * c[Feats.Curl], 0.14f + 0.5f * MathF.Abs(c[Feats.Tail]));
        b[Puppet.Loose] = body.Then(default, Y(0.9f * t));
        Rest(b, body, Puppet.ArmL, Puppet.ForeL, Puppet.ArmR, Puppet.ForeR, Puppet.Fore2L, Puppet.Fore2R, Puppet.Tool, Puppet.Off);
    }

    // ---------------------------------------------------------------- a face in the air, and its two hands
    [MethodImpl(Warm.Hot)]
    private static void Idol(Puppet p, in Act a, Span<Bone> b)
    {
        Span<float> c = stackalloc float[Feats.Count];
        Doing(p, a, c);
        var t = a.Time + 10 * p.Mood;
        var (run, down) = (a.Run * (1 - a.Down), a.Down);
        var tremble = 0.05f * MathF.Sin(33 * t) * c[Feats.Shake];
        var high = Mix(p.Hip + c[Feats.High] + 0.06f * MathF.Sin(1.1f * t), 0.42f * p.Trunk + 0.05f, down);
        var body = new Bone(new(c[Feats.Aside] + tremble, high, 0.10f - c[Feats.Fwd]), Then(Then(X(c[Feats.Rise] - 0.14f * run + 0.05f * MathF.Sin(0.7f * t) - 0.9f * down), Z(c[Feats.Roll] + 0.04f * MathF.Sin(0.9f * t) + 0.4f * down)), Y(c[Feats.Turn])));
        b[Puppet.Chest] = b[Puppet.Pelvis] = body;
        b[Puppet.Head] = body.Then(new(0, p.HeadUp, 0), Then(X(c[Feats.Nod]), Y(0.5f * c[Feats.Look] + 0.14f * MathF.Sin(0.6f * t))));
        b[Puppet.Jaw] = b[Puppet.Head].Then(new(0, -0.55f * p.Trunk * c[Feats.Jaw] * 0.45f, 0), X(-0.22f * c[Feats.Jaw]));
        for (var i = 0; i < 2; ++i)
        {
            var k = i == 0 ? 1 : -1;
            var own = i == 0 ? c[Feats.Left] : c[Feats.Right];
            var (up, hit) = (MathF.Max(0, own), MathF.Max(0, -own));
            var open = c[Feats.Open];
            var clap = Math.Clamp(-open, 0, 1.1f);
            var at = new Vector3(k * (p.Wide + 0.32f * MathF.Max(0, open) - (p.Wide - 0.07f) * MathF.Min(1, clap) - 0.25f * hit * p.Wide), -0.26f + 0.06f * MathF.Sin(1.3f * t + 1.7f * i) + 0.85f * up + 0.20f * clap, -0.34f - 0.12f * hit - 0.16f * clap + 0.18f * up);
            var spot = body.On(at);
            // it comes down flat on the floor, wherever the face is
            spot.Y = Mix(MathF.Max(0.10f, spot.Y), 0.09f, MathF.Max(hit, down));
            var turn = Then(Then(X(0.35f + 0.75f * up - 0.35f * hit + 0.25f * MathF.Max(0, open)), Z(k * (0.35f + 1.15f * MathF.Min(1, clap) - 0.35f * hit))), Then(Y(k * (0.28f - 0.2f * hit)), body.Q));
            var hand = new Bone(spot, turn);
            var (palm, fingers, thumb) = i == 0 ? (Puppet.ArmL, Puppet.ForeL, Puppet.Arm2L) : (Puppet.ArmR, Puppet.ForeR, Puppet.Arm2R);
            b[palm] = hand;
            var fist = Math.Clamp(0.32f + 0.08f * MathF.Sin(1.6f * t + i) + 1.3f * MathF.Max(0, c[Feats.Curl]) - 0.35f * hit - 0.25f * up - 0.25f * clap, 0, 1.7f);
            b[fingers] = hand.Then(new(0, 0, -p.Fore), X(-fist));
            b[thumb] = hand.Then(new(-k * 0.72f * p.Fore, 0, -0.25f * p.Fore), Y(-k * (0.55f - 0.4f * fist)));
        }
        b[Puppet.Loose] = body.Then(default, Then(Y(0.5f * t), X(0.10f * MathF.Sin(0.5f * t))));
        b[Puppet.Off] = body.Then(default, Z(0.45f * t));           // a wheel behind it
        Rest(b, body, Puppet.WingL, Puppet.WingR, Puppet.LegL, Puppet.LegR, Puppet.ShinL, Puppet.ShinR, Puppet.Tool, Puppet.Fore2L, Puppet.Fore2R, Puppet.Tail1, Puppet.Tail2, Puppet.Tail3);
    }

    // ---------------------------------------------------------------- many arms around one body. Droop: 0 = they arch over the floor, 1 = they hang, 2 = they reach up
    private static readonly (int U, int L, float Yaw)[] _arms = [(Puppet.ArmL, Puppet.ForeL, 0.55f), (Puppet.ArmR, Puppet.ForeR, -0.55f), (Puppet.Arm2L, Puppet.Fore2L, 1.50f), (Puppet.Arm2R, Puppet.Fore2R, -1.50f), (Puppet.LegL, Puppet.ShinL, 2.50f), (Puppet.LegR, Puppet.ShinR, -2.50f)];

    [MethodImpl(Warm.Hot)]
    private static void Kraken(Puppet p, in Act a, Span<Bone> b)
    {
        Span<float> c = stackalloc float[Feats.Count];
        Doing(p, a, c);
        var t = a.Time + 10 * p.Mood;
        var (run, down) = (a.Run * (1 - a.Down), a.Down);
        var tremble = 0.04f * MathF.Sin(33 * t) * c[Feats.Shake];
        var pulse = MathF.Sin(1.5f * t);
        var float_ = p.Hovers ? 1 : 0;
        var high = Mix(MathF.Max(0.10f, p.Hip + (p.Hovers ? 1 : 0.6f) * c[Feats.High] + 0.05f * pulse * float_), 0.45f * p.Hip * (1 - float_) + 0.2f * float_, down);
        var body = new Bone(new(0.6f * c[Feats.Aside] + tremble, high, 0.05f - 0.8f * c[Feats.Fwd]), Then(Then(X(0.8f * c[Feats.Rise] - 0.22f * run + 0.03f * MathF.Sin(0.9f * t)), Z(c[Feats.Roll] + 0.04f * MathF.Sin(0.7f * t) + 0.8f * down)), Y(c[Feats.Turn])));
        b[Puppet.Chest] = body;
        b[Puppet.Pelvis] = new(new(body.P.X, 0, body.P.Z), Y(c[Feats.Turn]));     // roots, a pool: what stays on the floor
        b[Puppet.Head] = body.Then(new(0, p.HeadUp, 0), Then(Then(X(c[Feats.Nod] - 0.5f * c[Feats.Rise] + 0.05f * MathF.Sin(1.2f * t)), Z(0.05f * MathF.Sin(0.8f * t))), Y(0.6f * c[Feats.Look] + 0.20f * MathF.Sin(0.5f * t))));
        b[Puppet.Jaw] = b[Puppet.Head].Then(default, X(-(0.10f + 0.06f * pulse + 0.7f * c[Feats.Jaw])));
        var (e1, e2) = p.Droop < 1 ? (Mix(0.70f, -1.10f, p.Droop), Mix(-0.75f, -1.45f, p.Droop)) : (Mix(-1.10f, 0.30f, p.Droop - 1), Mix(-1.45f, 1.15f, p.Droop - 1));
        for (var i = 0; i < 6; ++i)
        {
            var (upper, lower, yaw) = _arms[i];
            var own = i == 0 ? c[Feats.Left] : i == 1 ? c[Feats.Right] : 0;
            var (up, hit) = (MathF.Max(0, own), MathF.Max(0, -own));
            var open = c[Feats.Open] - 0.6f * c[Feats.Curl];
            var a1 = e1 + 0.14f * MathF.Sin(1.1f * t + 1.9f * i) - 0.35f * open * (p.Droop is > 0.5f and < 1.5f ? -1 : 1) + 0.25f * run * MathF.Sin(a.Stride + 2 * i);
            var a2 = e2 + 0.24f * MathF.Sin(1.1f * t + 1.9f * i - 0.9f) + 0.30f * open;
            (a1, a2) = (Mix(Mix(a1, 1.35f, up), 0.10f, hit), Mix(Mix(a2, 1.75f, up), -0.30f, hit));
            (a1, a2) = (Mix(a1, -0.10f, down), Mix(a2, -0.15f, down));
            yaw = Mix(yaw, 0.12f * MathF.Sign(yaw), 0.8f * hit) + c[Feats.Turn] + 0.10f * MathF.Sin(0.9f * t + 2.3f * i) + 0.5f * run * MathF.Sign(yaw) * (3.1f - MathF.Abs(yaw)) * 0.5f;
            var out_ = new Vector3(-MathF.Sin(-yaw), 0, -MathF.Cos(yaw));
            var from = body.On(new(0, 0, 0)) + out_ * p.Wide;
            var (s1, c1) = MathF.SinCos(a1);
            var (s2, c2) = MathF.SinCos(a2);
            var mid = from + (out_ * c1 + Vector3.UnitY * s1) * p.Upper;
            mid.Y = MathF.Max(0.05f, mid.Y);
            var end = mid + (out_ * c2 + Vector3.UnitY * s2) * p.Fore;
            end.Y = MathF.Max(0.03f, end.Y);
            b[upper] = Along(from, mid, Vector3.UnitY * c1 - out_ * s1);
            b[lower] = Along(mid, end, Vector3.UnitY * c2 - out_ * s2);
        }
        b[Puppet.Loose] = body.Then(new(0, p.HeadUp, 0), Y(0.5f * t));
        Rest(b, body, Puppet.WingL, Puppet.WingR, Puppet.Tool, Puppet.Off, Puppet.Tail1, Puppet.Tail2, Puppet.Tail3);
    }

    // ---------------------------------------------------------------- two legs that bend the other way, a body across them, a tail
    [MethodImpl(Warm.Hot)]
    private static void Strider(Puppet p, in Act a, Span<Bone> b)
    {
        Span<float> c = stackalloc float[Feats.Count];
        Doing(p, a, c);
        var t = a.Time + 10 * p.Mood;
        var (run, down) = (a.Run * (1 - a.Down), a.Down);
        var turn = Y(c[Feats.Turn]);
        var tremble = 0.03f * MathF.Sin(33 * t) * c[Feats.Shake];
        var high = Mix(p.Hip * (1 - 0.28f * c[Feats.Curl]) + c[Feats.High] + 0.012f * MathF.Sin(1.5f * t) + 0.05f * run * MathF.Cos(2 * a.Stride), 0.30f, down);
        var body = new Bone(Vector3.Transform(new Vector3(c[Feats.Aside] + tremble + 0.03f * run * MathF.Sin(a.Stride), 0, 0.12f - c[Feats.Fwd]), turn) + new Vector3(0, high, 0),
            Then(Then(X(p.Droop + 0.7f * c[Feats.Rise] - 0.10f * run + 0.02f * MathF.Sin(1.2f * t)), Z(c[Feats.Roll] + 0.05f * run * MathF.Sin(a.Stride) + 1.35f * down)), turn));
        b[Puppet.Pelvis] = body;
        b[Puppet.Chest] = body.Then(new(0, 0, -0.5f * p.Trunk), Then(X(-0.25f * c[Feats.Rise]), Y(0.10f * MathF.Sin(0.7f * t) * (1 - run) + 0.35f * c[Feats.Look])));
        b[Puppet.Head] = b[Puppet.Chest].Then(new(0, p.HeadUp + 0.01f * MathF.Sin(1.5f * t) + 0.12f * MathF.Min(0, c[Feats.Nod]), -p.Stance - 0.10f * MathF.Max(0, c[Feats.Fwd])), Then(X(-p.Droop + c[Feats.Nod] - 0.45f * c[Feats.Rise] + 0.05f * run * MathF.Sin(2 * a.Stride)), Y(0.6f * c[Feats.Look] + 0.20f * MathF.Sin(0.6f * t) * (1 - run))));
        b[Puppet.Jaw] = b[Puppet.Head].Then(new(0, -0.06f, 0), X(-(0.08f + 0.75f * c[Feats.Jaw])));
        var go = Vector3.Transform(new Vector3(-MathF.Sin(a.Veer), 0, -MathF.Cos(a.Veer)), turn);
        for (var i = 0; i < 2; ++i)
        {
            var k = i == 0 ? 1 : -1;
            var own = i == 0 ? c[Feats.Left] : c[Feats.Right];
            var (thigh, shin, foot) = i == 0 ? (Puppet.LegL, Puppet.ShinL, Puppet.Arm2L) : (Puppet.LegR, Puppet.ShinR, Puppet.Arm2R);
            var hip = body.On(new(0.85f * k * p.Wide, -0.04f, 0.10f));
            var (s, co) = MathF.SinCos(a.Stride + (i == 0 ? 0 : MathF.PI));
            var toes = new Vector3(body.P.X, 0, body.P.Z) + Vector3.Transform(new Vector3(k * (p.Wide + 0.03f), 0.015f, 0.06f + (i == 0 ? -0.08f : 0.08f) * (1 - run) + 0.6f * MathF.Max(0, c[Feats.Fwd]) * (i == 0 ? 0 : 1)), turn)
                + go * (0.42f * run * s) + new Vector3(0, 0.26f * run * MathF.Max(0, co) + MathF.Max(0, c[Feats.High] - 0.1f), 0);
            toes += Vector3.Transform(new Vector3(0, 0.55f * MathF.Max(0, own), -0.42f * MathF.Max(0, own) - 0.35f * MathF.Max(0, -own)), turn);
            toes = Vector3.Lerp(toes, hip + new Vector3(0.5f * k, 0.10f, -0.35f), down);
            var tilt = 0.75f - 0.35f * run * s;                     // the long foot leans back
            var ankle = toes + Vector3.Transform(new Vector3(0, p.Fore * MathF.Cos(tilt), p.Fore * MathF.Sin(tilt)), turn);
            Limb(b, thigh, shin, hip, ankle, p.Thigh, p.Shin, Vector3.Transform(new Vector3(0, 0.2f, -1), turn), Vector3.Transform(new Vector3(0, 0.2f, -1), turn));
            b[foot] = Along(ankle, toes, Vector3.Transform(new Vector3(0, 0.3f, -1), turn));
            // small arms, or guns on its sides
            var (arm, fore, gun) = i == 0 ? (Puppet.ArmL, Puppet.ForeL, Puppet.WingL) : (Puppet.ArmR, Puppet.ForeR, Puppet.WingR);
            b[arm] = b[Puppet.Chest].Then(new(0.75f * k * p.Wide, -0.08f, -0.45f * p.Trunk), Then(Z(k * (0.15f + 0.6f * MathF.Max(0, c[Feats.Open]))), X(0.55f + 0.7f * MathF.Max(0, own) + 0.08f * MathF.Sin(1.8f * t + i))));
            b[fore] = b[arm].Then(new(0, -p.Upper, 0), X(0.9f - 0.4f * MathF.Max(0, own)));
            b[gun] = body.Then(new(1.25f * k * p.Wide, 0.10f, 0), Then(X(0.05f * MathF.Sin(1.1f * t + i) + 0.25f * c[Feats.Open]), Y(k * 0.10f * MathF.Sin(0.8f * t))));
        }
        Tail(b, body.Then(new(0, 0.02f, 0.75f * p.Trunk), X(-1.40f - 0.6f * p.Droop + 0.20f * c[Feats.Nod])), p.TailLong, t, 0.06f, 0.16f + 0.10f * run + 0.55f * MathF.Abs(c[Feats.Tail]));
        b[Puppet.Loose] = body.Then(default, Y(0.8f * MathF.Sin(0.4f * t)));
        Rest(b, b[Puppet.Chest], Puppet.Fore2L, Puppet.Fore2R, Puppet.Tool, Puppet.Off);
    }

    // ---------------------------------------------------------------- half a person: what the other half does
    private static readonly int[] _snake = [Puppet.LegL, Puppet.ShinL, Puppet.LegR, Puppet.ShinR, Puppet.Tail1, Puppet.Tail2, Puppet.Tail3];

    [MethodImpl(Warm.Hot)]
    private static void Half(Puppet p, in Act a, Span<Bone> b, float t, float run, float turn)
    {
        var down = a.Down;
        ref readonly var hips = ref b[Puppet.Pelvis];
        switch (p.Below)
        {
            case Below.Snake:
                // from the hips to the floor, then in a coil
                var foot = new Vector3(hips.P.X, p.Shin, hips.P.Z + 0.20f);
                b[Puppet.Loose] = Along(hips.On(new(0, 0, 0)), Vector3.Lerp(foot, hips.P + new Vector3(0, -0.02f, 0.3f), down), new(0, 0.2f, -1));
                Trail(b, _snake, foot, p.Thigh, p.Shin, (1 - run) * (1 - 0.6f * down), t, a.Stride, run, turn, 0);
                break;
            case Below.Spider:
            {
                var body = new Bone(new(hips.P.X, Mix(p.Hip - 0.10f, 0.25f, down), hips.P.Z + 0.12f), Then(Z(0.03f * MathF.Sin(a.Stride) * run), Y(turn)));
                b[Puppet.Loose] = body.Then(default, X(0.04f * MathF.Sin(1.3f * t)));
                Feet(p, b, body, _underL, _underR, turn, a.Stride, run, a.Veer, 1, down, p.Thigh, p.Shin);
                b[Puppet.Tail3] = body;
                break;
            }
            case Below.Horse:
            {
                var q = Y(turn);
                var rock = 0.07f * run * MathF.Sin(a.Stride);
                var body = new Bone(new(hips.P.X, Mix(p.Hip - 0.08f + 0.05f * run * MathF.Abs(MathF.Cos(a.Stride)), 0.24f, down), hips.P.Z + 0.06f), Then(Then(X(rock + 0.35f * a.Cast * (1 - down)), Z(1.2f * down)), q));
                b[Puppet.Loose] = body;
                for (var i = 0; i < 4; ++i)
                {
                    var (u, l) = i switch { 0 => (Puppet.LegL, Puppet.ShinL), 1 => (Puppet.LegR, Puppet.ShinR), 2 => (Puppet.Arm2L, Puppet.Fore2L), _ => (Puppet.Arm2R, Puppet.Fore2R) };
                    var (k, hind) = (i % 2 == 0 ? 1 : -1, i > 1);
                    var hip = body.On(new(0.13f * k, -0.10f, hind ? p.Stance : 0.04f));
                    var (s, c) = MathF.SinCos(a.Stride + (hind ? 2.4f : 0) + (k > 0 ? 0 : 0.7f));
                    var toes = new Vector3(hip.X + 0.02f * k, 0.01f, hip.Z) + Vector3.Transform(new Vector3(0, 0.30f * run * MathF.Max(0, c), -0.38f * run * s + (hind ? 0.06f : 0)), q);
                    if (!hind)
                        toes += new Vector3(0, 0.45f, -0.18f) * (a.Cast * (1 - down) * (k > 0 ? 1 : 0.6f));
                    toes = Vector3.Lerp(toes, hip + new Vector3(0.45f * k, 0.05f, 0.1f), down);
                    Limb(b, u, l, hip, toes, p.Thigh, p.Shin, Vector3.Transform(new Vector3(0, 0, hind ? 1 : -1), q), Vector3.Transform(new Vector3(0, 0.1f, -1), q));
                }
                Tail(b, body.Then(new(0, 0.06f, p.Stance + 0.16f), X(-0.55f - 0.6f * run)), 0.22f, t, 0.12f, 0.16f);
                break;
            }
        }
    }
}
