using System.Numerics;

namespace Afterimage;

// The bosses that never were people: on four legs, on none, on many, in the air, with one face and two hands, with too many arms, on two
// legs that bend the other way, and things that should not move at all. How each kind of body moves is in Moves.cs and Gaits.cs
public static partial class Wardrobe
{
    // ---------------------------------------------------------------- on four legs
    // w, h: how broad and high the body is; leg: how long the legs, thick: how thick; up, far: where the head is, from the shoulders
    private static void Quad(Smith r, float w = 1, float h = 1, float leg = 1, float thick = 1, bool hoof = false, float up = 0.36f, float far = 0.40f, float long_ = 0.92f, float hump = 0, Tone back = Tone.Plate, bool neck = true)
    {
        var p = r.P;
        (p.Rig, p.Trunk, p.Upper, p.Fore, p.Thigh, p.Shin, p.Wide, p.Tall) = (Rig.Beast, long_, 0.44f * leg, 0.46f * leg, 0.44f * leg, 0.46f * leg, 0.145f * w, 1.55f);
        p.Hip = 0.88f * leg;
        (p.HeadUp, p.Stance) = (MathF.Max(0.202f, up), MathF.Max(0.902f, 0.5f + far));
        Log(r, Puppet.Pelvis, Smith.Rib, back, 1.1f, 1, 2, (0.17f, 0.02f, 0.070f * w, 0.080f * h), (0.03f, 0.02f, 0.155f * w, 0.155f * h), (-0.20f, 0.01f, 0.135f * w, 0.135f * h));
        Log(r, Puppet.Pelvis, Smith.Limb, Tone.Suit, 1, 0, 0, (-0.16f, 0.01f, 0.115f * w, 0.115f * h), (0.40f - long_, 0.01f, 0.125f * w, 0.130f * h));
        Log(r, Puppet.Chest, Smith.Rib, back, 1.2f, 1 | 1 << 2 | 1 << 5, 0, (0.46f, 0, 0.125f * w, 0.130f * h), (0.22f, 0.4f * hump, 0.190f * w, 0.205f * h + 0.5f * hump), (-0.02f, 0.5f * hump, 0.185f * w, 0.200f * h + 0.6f * hump), (-0.17f, 0.05f, 0.100f * w, 0.115f * h));
        if (neck)
            Neck(r, Puppet.Chest, V(0, 0.08f, -0.06f), V(0, up - 0.01f, -far), 0.110f * w, 0.135f * h, 0.066f * w, 0.080f * h);
        for (var i = 0; i < 2; ++i)
        {
            var (ul, ur, ll, lr, a, b) = i == 0 ? (Puppet.ArmL, Puppet.ArmR, Puppet.ForeL, Puppet.ForeR, p.Upper, p.Fore) : (Puppet.LegL, Puppet.LegR, Puppet.ShinL, Puppet.ShinR, p.Thigh, p.Shin);
            if (hoof)
            {
                Hoof(r, ul, ll, a, b, 0.075f * thick);
                Hoof(r, ur, lr, a, b, 0.075f * thick);
                continue;
            }
            var t = thick;
            r.Both(ul, ur, Smith.Limb, [(V(0.01f, 0.09f, 0.01f), 0.062f * t, 0.085f * t), (V(0.02f, -0.05f), 0.086f * t, 0.122f * t), (V(0, -a + 0.01f), 0.043f * t, 0.053f * t)], back, 1.2f, 2);
            r.Both(ll, lr, Smith.Limb, [(V(0, 0.035f), 0.040f * t, 0.052f * t), (V(0, -0.32f * b), 0.046f * t, 0.055f * t), (V(0, -b + 0.05f), 0.032f * t, 0.038f * t)], Tone.Chrome, 1, 0, 1);
            r.Both(ll, lr, Smith.Box, [(V(0, -b + 0.07f, -0.010f), 0.038f * t, 0.048f * t), (V(0, -b + 0.005f, -0.040f), 0.058f * t, 0.090f * t)], Tone.Suit, 1.3f);
            for (var k = -1; k <= 1; ++k)
                r.Both(ll, lr, V(0.034f * k * t, -b + 0.022f, -0.10f), V(0.044f * k * t, -b + 0.004f, -0.10f - 0.10f * t), 0.014f * t, 0.002f, Tone.Neon, 1.2f);
        }
    }

    private static void ThreeHeads(Smith r)
    {
        Quad(r, 1.35f, 1.15f, 1, 1.15f, up: 0.42f, far: 0.44f);
        Muzzled(r, Muzzle.Wolf, 1.08f);
        foreach (var k in new[] { 1, -1 })
        {
            Neck(r, Puppet.Chest, V(0.12f * k, 0.06f, -0.04f), V(0.12f * k, 0.22f, -0.32f), 0.085f, 0.10f, 0.064f, 0.075f);
            Muzzled(r, Muzzle.Wolf, 0.98f, V(0.27f * k, 0.22f, -0.30f), Puppet.Chest, yaw: -0.62f * k);
        }
        Ridge(r, Puppet.Chest, 4, 0.42f, 0, 0.20f, 0.24f, 0.24f, 0.14f);
        Tail(r, 0.34f, 0.070f, 0.9f);
    }

    private static void Unicorn(Smith r)
    {
        Quad(r, 0.95f, 1.05f, 1.12f, 1.0f, true, 0.52f, 0.42f);
        Muzzled(r, Muzzle.Horse, 1.05f);
        Spike(r, H, 0.030f, Tone.Neon, 1.8f, V(0, 0.13f, -0.08f), V(0, 0.36f, -0.26f), V(0, 0.62f, -0.44f));
        // a mane and a tail of light
        for (var i = 0; i < 6; ++i)
            r.F(C, i % 2 == 0 ? Tone.Neon : Tone.Plate, 1.1f, 1, V(0, 0.18f + 0.075f * i, 0.02f - 0.075f * i), V(0, 0.24f + 0.080f * i, 0.24f - 0.050f * i), V(0, 0.27f + 0.075f * i, -0.06f - 0.075f * i));
        Tail(r, 0.31f, 0.060f, 1.3f);
        r.F(Puppet.Tail2, Tone.Neon, 1, 0, V(0, 0, -0.03f), V(0.07f, -0.24f, 0), V(0.02f, -0.46f, 0), V(-0.07f, -0.24f, 0));
    }

    private static void Boar(Smith r)
    {
        Quad(r, 1.55f, 1.35f, 0.78f, 1.0f, true, 0.14f, 0.42f, 0.86f, 0.10f);
        Muzzled(r, Muzzle.Boar, 1.25f);
        for (var i = 0; i < 8; ++i)
            r.F(i < 5 ? C : Hips, i % 2 == 0 ? Tone.Neon : Tone.Plate, 1.2f, 1, V(0, 0.28f - 0.012f * i, (i < 5 ? 0 : -0.62f) - 0.08f + 0.10f * i), V(0, 0.52f - 0.020f * i, (i < 5 ? 0 : -0.62f) + 0.06f + 0.10f * i), V(0, 0.27f - 0.012f * i, (i < 5 ? 0 : -0.62f) + 0.03f + 0.10f * i));
        Tail(r, 0.16f, 0.028f, 1);
    }

    private static void Bull(Smith r)
    {
        Quad(r, 1.55f, 1.40f, 0.92f, 1.15f, true, 0.20f, 0.42f, 0.92f, 0.12f);
        Muzzled(r, Muzzle.Bull, 1.25f);
        Neck(r, C, V(0, 0.16f, 0), V(0, 0.22f, -0.40f), 0.19f, 0.22f, 0.11f, 0.12f, Tone.Plate, 1.3f, 1);
        r.Fins(C, C, Tone.Neon, 1.3f, 0, V(0.20f, 0.20f, 0.02f), V(0.27f, 0.02f, 0.10f), V(0.25f, -0.16f, 0.16f), V(0.23f, 0, 0.06f));
        Tail(r, 0.32f, 0.030f, 1);
    }

    private static void Lion(Smith r)
    {
        Quad(r, 1.15f, 1.10f, 0.96f, 1.20f, up: 0.34f, far: 0.40f);
        Muzzled(r, Muzzle.Cat, 1.20f);
        Mane(r, H, 1.25f, V(0, 0, 0.08f));
        Tail(r, 0.36f, 0.032f, 1);
        r.B(Puppet.Tail3, V(0, -0.42f), V(0, -0.44f), 0.070f, 0.060f, Tone.Neon, 1.2f);
    }

    private static void Panther(Smith r)
    {
        Quad(r, 0.90f, 0.88f, 0.92f, 1.0f, up: 0.20f, far: 0.46f, long_: 1.05f);
        Muzzled(r, Muzzle.Cat, 1.12f);
        // two long whips from the shoulders, stripes of light on its sides
        foreach (var k in new[] { 1, -1 })
        {
            Spike(r, C, 0.032f, Tone.Chrome, 1.3f, V(0.10f * k, 0.14f, 0.08f), V(0.34f * k, 0.52f, 0.16f), V(0.54f * k, 0.72f, -0.10f));
            r.F(C, Tone.Neon, 1.5f, 0, V(0.54f * k, 0.68f, -0.08f), V(0.64f * k, 0.80f, -0.14f), V(0.60f * k, 0.86f, -0.34f), V(0.50f * k, 0.76f, -0.20f));
            for (var i = 0; i < 3; ++i)
                r.F(C, Tone.Neon, 1.1f, 0, V(0.158f * k, 0.10f, 0.08f + 0.13f * i), V(0.178f * k, 0, 0.14f + 0.13f * i), V(0.155f * k, -0.10f, 0.12f + 0.13f * i), V(0.170f * k, 0, 0.11f + 0.13f * i));
        }
        Tail(r, 0.42f, 0.050f, 1.1f);
    }

    private static void Bear(Smith r)
    {
        Quad(r, 1.75f, 1.45f, 0.86f, 1.75f, up: 0.24f, far: 0.42f, long_: 0.86f, hump: 0.10f);
        Muzzled(r, Muzzle.Bear, 1.30f);
        for (var i = 0; i < 4; ++i)
            r.Fins(C, C, Tone.Plate, 1.5f, 1, V(0.08f, 0.33f, 0.32f - 0.10f * i), V(0.20f, 0.52f, 0.46f - 0.10f * i), V(0.18f, 0.26f, 0.24f - 0.10f * i));
        r.F(C, Tone.Neon, 1.6f, 0, V(-0.05f, 0.10f, -0.22f), V(0.05f, 0.10f, -0.22f), V(0.14f, 0.20f, -0.20f), V(0, -0.02f, -0.21f), V(-0.14f, 0.20f, -0.20f));
        r.B(Hips, V(0, 0.10f, 0.18f), V(0, 0.11f, 0.20f), 0.060f, 0.055f, Tone.Plate, 1.4f);
    }

    private static void Stag(Smith r)
    {
        Quad(r, 0.92f, 1.0f, 1.18f, 0.88f, true, 0.60f, 0.36f);
        Muzzled(r, Muzzle.Horse, 0.95f);
        Antlers(r, H, 1.05f, V(0, 0.12f, 0));
        for (var i = 0; i < 3; ++i)
            r.F(C, i == 1 ? Tone.Neon : Tone.Plate, 1.3f, 1, V(-0.08f + 0.01f * i, 0.18f - 0.09f * i, -0.18f), V(0.08f - 0.01f * i, 0.18f - 0.09f * i, -0.18f), V(0, -0.10f - 0.09f * i, -0.24f));
        Tail(r, 0.10f, 0.050f, 1.2f);
        // it carries lights in its antlers
        foreach (var (x, y) in new[] { (0.30f, 0.80f), (0.54f, 0.58f), (0.42f, 0.24f) })
            r.Both(H, H, V(x, y + 0.12f, -0.04f), V(x, y + 0.125f, -0.04f), 0.032f, 0.032f, Tone.Neon, 1.8f);
    }

    private static void Crocodile(Smith r)
    {
        Quad(r, 1.55f, 0.95f, 0.46f, 1.10f, up: 0.10f, far: 0.40f, long_: 1.10f, neck: false);
        Neck(r, C, V(0, 0.03f, 0), V(0, 0.05f, -0.42f), 0.20f, 0.14f, 0.13f, 0.09f, Tone.Plate, 1.2f);
        r.P.HeadUp = 0.202f;
        Muzzled(r, Muzzle.Crocodile, 1.25f, V(0, -0.12f, 0));
        for (var i = 0; i < 6; ++i)
            r.Fins(i < 3 ? C : Hips, i < 3 ? C : Hips, i % 2 == 0 ? Tone.Neon : Tone.Plate, 1.2f, 1, V(0.05f, 0.14f, (i < 3 ? 0 : -0.70f) + 0.16f * i - 0.04f), V(0.09f, 0.30f, (i < 3 ? 0 : -0.70f) + 0.16f * i + 0.10f), V(0.06f, 0.13f, (i < 3 ? 0 : -0.70f) + 0.16f * i + 0.10f));
        Tail(r, 0.40f, 0.120f, 1.1f);
        r.F(Puppet.Tail1, Tone.Plate, 1.4f, 1, V(0, 0, -0.10f), V(0, -0.20f, -0.26f), V(0, -0.36f, -0.08f));
        r.F(Puppet.Tail2, Tone.Neon, 1.1f, 1, V(0, 0, -0.08f), V(0, -0.20f, -0.22f), V(0, -0.36f, -0.05f));
    }

    private static void Tortoise(Smith r)
    {
        Quad(r, 1.6f, 0.90f, 0.62f, 1.85f, up: 0.12f, far: 0.52f, long_: 0.74f, neck: false);
        Neck(r, C, V(0, 0.02f, 0), V(0, 0.18f, -0.52f), 0.10f, 0.11f, 0.075f, 0.08f, Tone.Suit, 1.5f);
        Muzzled(r, Muzzle.Snake, 1.15f);
        // the house on its back, with a rock garden
        r.Tube(C, Smith.Ten, [(V(0, -0.06f, 0.36f), 0.56f, 0.66f), (V(0, 0.04f, 0.36f), 0.58f, 0.68f), (V(0, 0.32f, 0.36f), 0.44f, 0.52f), (V(0, 0.52f, 0.36f), 0.20f, 0.25f)], Tone.Plate, 1.3f, 0x3FF & 0x155, 2);
        foreach (var (x, z, h, w, neon) in new[] { (0f, 0.36f, 0.50f, 0.13f, true), (0.22f, 0.20f, 0.28f, 0.10f, false), (-0.24f, 0.28f, 0.34f, 0.11f, false), (0.18f, 0.60f, 0.32f, 0.10f, true), (-0.16f, 0.62f, 0.24f, 0.09f, false) })
            r.Tube(C, Smith.Five, [(V(x, 0.34f, z), w, w), (V(1.15f * x, 0.42f + 0.6f * h, z), 0.7f * w, 0.7f * w), (V(1.2f * x, 0.42f + h, z + 0.02f), 0.01f, 0.01f)], neon ? Tone.Neon : Tone.Chrome, neon ? 1 : 1.3f);
        Tail(r, 0.16f, 0.060f, 1.2f);
    }

    private static void Rhino(Smith r)
    {
        Quad(r, 1.75f, 1.45f, 0.80f, 1.55f, true, 0.18f, 0.44f, 0.94f, 0.06f);
        Muzzled(r, Muzzle.Rhino, 1.35f);
        // plates of armour over shoulders and hips
        for (var i = 0; i < 2; ++i)
        {
            var bone = i == 0 ? C : Hips;
            r.Fins(bone, bone, Tone.Plate, 1.6f, 1 << 1 | 1 << 2, V(0.02f, 0.33f - 0.09f * i, i == 0 ? -0.10f : -0.16f), V(0.02f, 0.34f - 0.09f * i, i == 0 ? 0.34f : 0.14f), V(0.34f - 0.04f * i, 0.02f, i == 0 ? 0.30f : 0.12f), V(0.34f - 0.04f * i, -0.04f, i == 0 ? 0 : -0.14f));
        }
        Neck(r, C, V(0, 0.10f, 0), V(0, 0.20f, -0.40f), 0.20f, 0.22f, 0.14f, 0.15f, Tone.Plate, 1.3f, 0, 2);
        Tail(r, 0.18f, 0.030f, 1);
    }

    private static void Chimera(Smith r)
    {
        Quad(r, 1.35f, 1.20f, 0.98f, 1.25f, up: 0.34f, far: 0.44f);
        Muzzled(r, Muzzle.Cat, 1.20f);
        Mane(r, H, 1.10f, V(0, 0, 0.08f));
        // a goat out of its back, a snake for a tail
        Neck(r, C, V(0.02f, 0.10f, 0.30f), V(0.20f, 0.62f, 0.10f), 0.10f, 0.11f, 0.065f, 0.075f);
        Muzzled(r, Muzzle.Goat, 1.0f, V(0.20f, 0.64f, 0.06f), C, yaw: -0.35f);
        Skins(r, 0.90f);
        Tail(r, 0.36f, 0.075f, 1.1f);
        r.Lose(b => b == Puppet.Tail3);
        r.Tube(Puppet.Tail3, Smith.Limb, [(V(0, 0), 0.050f, 0.050f), (V(0, -0.20f), 0.044f, 0.044f), (V(0, -0.28f), 0.080f, 0.055f), (V(0, -0.46f), 0.020f, 0.020f)], Tone.Plate, 1.4f, 1);
        r.Both(Puppet.Tail3, Puppet.Tail3, V(0.045f, -0.32f, -0.045f), V(0.046f, -0.33f, -0.046f), 0.020f, 0.018f, Tone.Neon, 2.2f);
    }

    private static void Mammoth(Smith r)
    {
        Quad(r, 1.80f, 1.65f, 1.02f, 1.95f, true, 0.40f, 0.36f, 0.86f, 0.14f);
        Muzzled(r, Muzzle.Elephant, 1.10f);
        // long hair down its sides
        for (var i = 0; i < 6; ++i)
            r.Fins(i < 4 ? C : Hips, i < 4 ? C : Hips, i % 3 == 1 ? Tone.Neon : Tone.Plate, i % 3 == 1 ? 0.7f : 1.4f, 1, V(0.32f, 0.10f, (i < 4 ? 0 : -0.52f) - 0.14f + 0.15f * i), V(0.38f, -0.46f + 0.04f * (i % 2), (i < 4 ? 0 : -0.52f) - 0.04f + 0.15f * i), V(0.32f, 0.08f, (i < 4 ? 0 : -0.52f) + 0.03f + 0.15f * i));
        r.B(H, V(0, 0.22f, 0.02f), V(0, 0.42f, 0.10f), 0.120f, 0.010f, Tone.Plate, 1.5f, Smith.Blade);
        Tail(r, 0.20f, 0.034f, 1);
    }

    private static void Fox(Smith r)
    {
        Quad(r, 0.88f, 0.92f, 1.02f, 0.90f, up: 0.34f, far: 0.40f);
        Muzzled(r, Muzzle.Wolf, 0.98f);
        r.Fins(H, H, Tone.Neon, 1.2f, 0, V(0.05f, 0.09f, 0.02f), V(0.15f, 0.40f, 0.06f), V(0.11f, 0.05f, 0.06f));
        // tails: a fan of them
        for (var i = 0; i < 7; ++i)
        {
            var a = 0.34f * (i - 3);
            var (s, c) = MathF.SinCos(a);
            Vector3 P(float far, float side) => V(far * s + side * c, 0.10f + far * c - side * s, 0.16f + 0.35f * far + 0.008f * i);
            r.F(Hips, i % 2 == 0 ? Tone.Plate : Tone.Neon, i % 2 == 0 ? 1.5f : 0.9f, 1 << 2 | 1 << 3, P(0, -0.02f), P(0.38f, -0.085f), P(0.74f, -0.075f), P(0.98f, 0), P(0.74f, 0.075f), P(0.38f, 0.085f), P(0, 0.02f));
        }
        Tail(r, 0.34f, 0.060f, 1);
    }

    private static void Dragon(Smith r)
    {
        Quad(r, 1.35f, 1.15f, 0.88f, 1.25f, up: 0.62f, far: 0.52f, neck: false);
        Neck(r, C, V(0, 0.06f, -0.02f), V(0, 0.38f, -0.24f), 0.13f, 0.15f, 0.10f, 0.11f, Tone.Plate, 1.2f, 1);
        Neck(r, C, V(0, 0.36f, -0.22f), V(0, 0.62f, -0.52f), 0.10f, 0.11f, 0.075f, 0.085f, Tone.Chrome, 1.1f, 1);
        Muzzled(r, Muzzle.Dragon, 1.12f);
        Skins(r, 1.35f);
        Ridge(r, C, 5, 0.42f, -0.02f, 0.18f, 0.24f, 0.18f, 0.12f);
        Tail(r, 0.42f, 0.095f, 1.1f);
        r.F(Puppet.Tail3, Tone.Neon, 1.2f, 0, V(0, -0.34f), V(0.14f, -0.44f, 0), V(0, -0.72f), V(-0.14f, -0.44f, 0));
    }

    private static void Ram(Smith r)
    {
        Quad(r, 1.50f, 1.40f, 0.92f, 1.0f, true, 0.30f, 0.40f, 0.82f, 0.04f);
        Muzzled(r, Muzzle.Goat, 1.45f);
        // fleece of plates
        for (var i = 0; i < 9; ++i)
        {
            var bone = i < 6 ? C : Hips;
            var z = i < 6 ? 0.02f + 0.20f * (i / 3) : 0.02f;
            var k = i % 3 - 1;
            r.B(bone, V(0.17f * k, 0.24f - 0.10f * Math.Abs(k), z), V(0.175f * k, 0.25f - 0.10f * Math.Abs(k), z), 0.110f, 0.110f, i % 4 == 0 ? Tone.Chrome : Tone.Plate, 1.5f, Smith.Five);
        }
        Tail(r, 0.10f, 0.050f, 1.2f);
    }

    private static void Porcupine(Smith r)
    {
        Quad(r, 1.35f, 1.10f, 0.62f, 1.0f, up: 0.10f, far: 0.40f, long_: 0.78f);
        Muzzled(r, Muzzle.Bear, 0.90f, V(0, -0.06f, 0));
        for (var i = 0; i < 26; ++i)
        {
            var row = i / 5;
            var (s, c) = MathF.SinCos(0.42f * (i % 5 - 2) + 0.10f * (row % 2));
            var bone = row < 3 ? C : Hips;
            var z = row < 3 ? 0.06f + 0.16f * row : 0.16f * (row - 3) - 0.14f;
            var far = 0.62f + 0.10f * (row % 3);
            r.B(bone, V(0.15f * s, 0.15f * c, z), V(far * s, far * c, z + 0.26f + 0.05f * row), 0.024f, 0.002f, i % 3 == 0 ? Tone.Neon : Tone.Chrome, 1.3f, Smith.Blade);
        }
        Tail(r, 0.12f, 0.050f, 1.2f);
    }

    // ---------------------------------------------------------------- without feet
    private static void Snake(Smith r, float thick, float neck, float trail, float droop, float wn, float hn, Tone odd = Tone.Chrome, int seams = 1)
    {
        var p = r.P;
        (p.Rig, p.Shin, p.Trunk, p.Thigh, p.Droop, p.Tall) = (Rig.Serpent, thick, neck, trail, droop, 1.7f);
        ReadOnlySpan<int> bones = [Hips, C, Puppet.Arm2L];
        for (var i = 0; i < 3; ++i)
        {
            var (a, b) = (thick * (1.05f - 0.12f * i), thick * (0.93f - 0.12f * i));
            r.Tube(bones[i], Smith.Limb, [(V(0, 0.04f), wn * a, hn * a), (V(0, -0.5f * neck), wn * (a + b) / 2 * 1.06f, hn * (a + b) / 2 * 1.06f), (V(0, -neck - 0.01f), wn * b, hn * b)], i % 2 == 0 ? Tone.Plate : odd, 1.25f, seams);
        }
    }

    private static void Cobra(Smith r)
    {
        Snake(r, 0.13f, 0.40f, 0.36f, 0, 0.95f, 0.90f);
        SnakeBody(r, 0.13f, Tone.Plate, false);
        Muzzled(r, Muzzle.Snake, 1.30f);
        // the hood, with a sign on it
        foreach (var (bone, k) in new[] { (Puppet.Arm2L, 1), (Puppet.Arm2L, -1) })
        {
            r.F(bone, Tone.Plate, 1.3f, 1 << 1 | 1 << 2 | 1 << 3, V(0.05f * k, 0.18f, 0.02f), V(0.24f * k, 0.05f, 0.06f), V(0.38f * k, -0.20f, 0.02f), V(0.26f * k, -0.40f, 0), V(0.05f * k, -0.42f, 0));
            r.F(bone, Tone.Neon, 1.6f, 0, V(0.10f * k, -0.10f, -0.04f), V(0.22f * k, -0.04f, -0.01f), V(0.28f * k, -0.20f, -0.03f), V(0.15f * k, -0.30f, -0.05f));
        }
        for (var i = 0; i < 4; ++i)
            r.F(i < 2 ? Hips : C, Tone.Neon, 1.0f, 0, V(-0.08f, -0.06f - 0.18f * (i % 2), -0.135f), V(0.08f, -0.06f - 0.18f * (i % 2), -0.135f), V(0.08f, -0.09f - 0.18f * (i % 2), -0.138f), V(-0.08f, -0.09f - 0.18f * (i % 2), -0.138f));
    }

    private static void SeaSerpent(Smith r)
    {
        Snake(r, 0.13f, 0.48f, 0.38f, 0, 0.80f, 1.0f);
        SnakeBody(r, 0.13f, Tone.Plate, true);
        Muzzled(r, Muzzle.Dragon, 1.15f);
        ReadOnlySpan<int> neck = [Hips, C, Puppet.Arm2L];
        for (var i = 0; i < 3; ++i)
            r.F(neck[i], i % 2 == 0 ? Tone.Neon : Tone.Plate, 1.1f, 3, V(0, 0, 0.10f), V(0, -0.12f, 0.34f), V(0, -0.26f, 0.22f), V(0, -0.36f, 0.32f), V(0, -0.46f, 0.08f));
        foreach (var k in new[] { 1, -1 })
            for (var i = 0; i < 3; ++i)
                r.F(H, i == 1 ? Tone.Neon : Tone.Plate, 1.3f, 1, V(0.09f * k, 0.02f, 0.02f), V((0.34f - 0.04f * i) * k, 0.24f - 0.20f * i, 0.22f), V(0.09f * k, -0.03f, 0.06f));
    }

    private static void Wyrm(Smith r)
    {
        Snake(r, 0.15f, 0.44f, 0.36f, 0, 1.0f, 1.0f, Tone.Suit);
        SnakeBody(r, 0.15f, Tone.Plate, false);
        Muzzled(r, Muzzle.Dragon, 1.35f);
        Horns(r, H, 0.050f, Tone.Neon, 1.1f, V(0.09f, 0.12f, -0.02f), V(0.26f, 0.26f, 0.02f), V(0.34f, 0.50f, -0.12f));
        foreach (var (bone, k) in new[] { (Puppet.WingL, 1), (Puppet.WingR, -1) })
            for (var i = 0; i < 2; ++i)
                r.F(bone, i == 0 ? Tone.Plate : Tone.Neon, i == 0 ? 1.4f : 0.9f, 7, V(0.08f * k, 0.04f, 0.05f), V((0.60f - 0.10f * i) * k, 0.56f - 0.36f * i, 0.20f), V((0.52f - 0.06f * i) * k, 0.20f - 0.22f * i, 0.16f), V((0.30f - 0.05f * i) * k, 0.02f - 0.10f * i, 0.10f));
        for (var i = 0; i < 6; ++i)
            r.B(i < 2 ? Hips : i < 4 ? C : Puppet.Arm2L, V(0, -0.06f - 0.22f * (i % 2), 0.12f), V(0, 0.02f - 0.22f * (i % 2), 0.32f), 0.046f, 0.002f, i % 2 == 0 ? Tone.Neon : Tone.Chrome, 1.3f, Smith.Blade);
    }

    private static void Centipede(Smith r)
    {
        Snake(r, 0.11f, 0.38f, 0.36f, 0.10f, 1.35f, 0.75f);
        SnakeBody(r, 0.11f, Tone.Plate, false);
        Log(r, H, Smith.Eight, Tone.Plate, 1.4f, 0, 0, (0.08f, 0, 0.09f, 0.06f), (-0.04f, 0.01f, 0.16f, 0.09f), (-0.18f, 0, 0.09f, 0.05f));
        r.Fins(H, H, Tone.Neon, 2.4f, 0, V(0.04f, 0.07f, -0.17f), V(0.14f, 0.075f, -0.07f), V(0.13f, 0.04f, -0.09f), V(0.05f, 0.03f, -0.18f));
        Horns(r, H, 0.040f, Tone.Neon, 1.4f, V(0.10f, -0.03f, -0.12f), V(0.24f, -0.06f, -0.26f), V(0.08f, -0.09f, -0.42f));
        Horns(r, H, 0.012f, Tone.Chrome, 1.6f, V(0.05f, 0.07f, -0.14f), V(0.22f, 0.32f, -0.28f), V(0.44f, 0.30f, -0.12f));
        // a pair of legs on every piece, two on those that stand up
        foreach (var bone in new[] { Hips, C, Puppet.Arm2L, Puppet.LegL, Puppet.ShinL, Puppet.LegR, Puppet.ShinR, Puppet.Tail1, Puppet.Tail2 })
        {
            var up = bone is Hips or C or Puppet.Arm2L;
            for (var i = 0; i < 2; ++i)
                Horns(r, bone, 0.022f, i == 0 ? Tone.Neon : Tone.Chrome, 1.2f, V(0.10f, -0.08f - 0.17f * i, 0), V(0.30f, -0.05f - 0.17f * i, up ? -0.06f : -0.08f), V(0.40f, -0.12f - 0.17f * i, up ? -0.20f : 0.09f));
        }
    }

    private static void Eel(Smith r)
    {
        Snake(r, 0.12f, 0.44f, 0.40f, 0.05f, 0.75f, 1.05f, Tone.Plate, 0);
        SnakeBody(r, 0.12f, Tone.Plate, false);
        Muzzled(r, Muzzle.Crocodile, 0.95f);
        // one long ribbon of light down its back, sparks between the rods on its neck
        foreach (var bone in new[] { Hips, C, Puppet.Arm2L })
        {
            r.F(bone, Tone.Neon, 1.2f, 0, V(0, 0.02f, 0.11f), V(0, -0.10f, 0.26f), V(0, -0.22f, 0.18f), V(0, -0.34f, 0.27f), V(0, -0.45f, 0.10f));
            r.Both(bone, bone, V(0.08f, -0.20f, 0.02f), V(0.26f, -0.12f, 0.12f), 0.020f, 0.014f, Tone.Chrome, 1.5f);
            r.Both(bone, bone, V(0.26f, -0.12f, 0.12f), V(0.262f, -0.118f, 0.122f), 0.036f, 0.036f, Tone.Neon, 1.9f);
        }
        foreach (var bone in new[] { Puppet.LegL, Puppet.ShinL, Puppet.LegR, Puppet.ShinR, Puppet.Tail1 })
            r.F(bone, Tone.Neon, 1, 0, V(0, 0, -0.08f), V(0, -0.12f, -0.20f), V(0, -0.24f, -0.13f), V(0, -0.40f, -0.07f));
    }

    private static void BoneSnake(Smith r)
    {
        var p = r.P;
        (p.Rig, p.Shin, p.Trunk, p.Thigh, p.Tall) = (Rig.Serpent, 0.10f, 0.42f, 0.36f, 1.7f);
        Muzzled(r, Muzzle.Skull, 1.45f);
        Horns(r, H, 0.040f, Tone.Chrome, 1.5f, V(0.14f, 0.16f, 0.02f), V(0.30f, 0.30f, 0.16f), V(0.34f, 0.50f, 0.10f));
        var at = 0;
        foreach (var bone in new[] { Hips, C, Puppet.Arm2L, Puppet.LegL, Puppet.ShinL, Puppet.LegR, Puppet.ShinR, Puppet.Tail1, Puppet.Tail2, Puppet.Tail3 })
        {
            var (len, up) = (at < 3 ? 0.42f : 0.36f, at < 3);
            var s = at < 3 ? 1 : 1 - 0.10f * (at - 3);
            r.B(bone, V(0, 0), V(0, -len), 0.036f * s, 0.032f * s, Tone.Chrome, 1.3f);
            for (var i = 0; i < 3; ++i)
            {
                // ribs that close in front of it
                var y = -0.06f - 0.13f * i;
                var z = up ? -1 : 1;
                foreach (var k in new[] { 1, -1 })
                    r.F(bone, i == 1 ? Tone.Neon : Tone.Chrome, i == 1 ? 1.0f : 1.6f, 0, V(0.02f * k, y, -0.02f * z), V(0.17f * k * s, y - 0.02f, 0.02f * z), V(0.15f * k * s, y - 0.05f, 0.14f * z * s), V(0.03f * k, y - 0.07f, 0.17f * z * s), V(0.12f * k * s, y - 0.09f, 0.10f * z * s), V(0.13f * k * s, y - 0.06f, 0.01f * z));
                r.B(bone, V(0, y, 0.03f * -z), V(0, y + 0.04f, 0.13f * -z * s), 0.022f, 0.003f, Tone.Chrome, 1.5f, Smith.Blade);
            }
            ++at;
        }
    }

    private static void Hydra(Smith r)
    {
        Snake(r, 0.16f, 0.42f, 0.36f, 0, 1.0f, 1.0f);
        SnakeBody(r, 0.16f, Tone.Plate, false);
        Muzzled(r, Muzzle.Dragon, 1.10f);
        foreach (var (bone, k) in new[] { (Puppet.WingL, 1), (Puppet.WingR, -1) })
        {
            // two more necks, and a head on each
            Vector3[] line = [V(0.04f * k, -0.06f, 0), V(0.30f * k, 0.16f, 0.04f), V(0.42f * k, 0.44f, -0.02f), V(0.44f * k, 0.62f, -0.16f)];
            for (var i = 0; i < 3; ++i)
                r.B(bone, line[i], line[i + 1], 0.098f - 0.012f * i, 0.088f - 0.012f * i, i % 2 == 0 ? Tone.Plate : Tone.Chrome, 1.2f, Smith.Limb);
            Muzzled(r, Muzzle.Dragon, 0.95f, V(0.44f * k, 0.64f, -0.18f), bone, yaw: -0.25f * k);
        }
        for (var i = 0; i < 3; ++i)
            r.F(Hips, Tone.Neon, 1.1f, 0, V(-0.10f, -0.04f - 0.13f * i, -0.165f), V(0.10f, -0.04f - 0.13f * i, -0.165f), V(0.09f, -0.08f - 0.13f * i, -0.168f), V(-0.09f, -0.08f - 0.13f * i, -0.168f));
    }

    private static void SandWorm(Smith r)
    {
        Snake(r, 0.20f, 0.42f, 0.34f, 0.12f, 1.05f, 1.05f, Tone.Suit);
        SnakeBody(r, 0.20f, Tone.Plate, false);
        foreach (var bone in new[] { Hips, C, Puppet.Arm2L })
            r.Tube(bone, Smith.Ten, [(V(0, -0.06f), 0.235f, 0.235f), (V(0, -0.13f), 0.245f, 0.245f), (V(0, -0.20f), 0.205f, 0.205f)], Tone.Plate, 1.4f, 0, 2);
        // all of the head is mouth: a round of teeth and four flaps
        Log(r, H, Smith.Ten, Tone.Plate, 1.2f, 0, 4, (0.12f, 0, 0.15f, 0.15f), (-0.02f, 0, 0.21f, 0.21f), (-0.16f, 0, 0.24f, 0.24f));
        Log(r, H, Smith.Ten, Tone.Neon, 1.3f, 0, 0, (-0.155f, 0, 0.17f, 0.17f), (-0.175f, 0, 0.13f, 0.13f));
        for (var i = 0; i < 10; ++i)
        {
            var (s, c) = MathF.SinCos(MathF.Tau * i / 10);
            r.B(H, V(0.20f * s, 0.20f * c, -0.16f), V(0.10f * s, 0.10f * c, -0.30f), 0.030f, 0.002f, Tone.Chrome, 1.7f);
        }
        for (var i = 0; i < 5; ++i)
        {
            var (s, c) = MathF.SinCos(MathF.Tau * (i + 0.5f) / 5);
            var (o, n) = (V(s, c), V(c, -s));
            r.F(i is 1 or 2 or 3 ? Puppet.Jaw : H, Tone.Plate, 1.5f, 1 << 1 | 1 << 2, 0.20f * o - 0.10f * n + V(0, 0, -0.12f), 0.46f * o - 0.10f * n + V(0, 0, -0.28f), 0.60f * o + V(0, 0, -0.42f), 0.46f * o + 0.10f * n + V(0, 0, -0.28f), 0.20f * o + 0.10f * n + V(0, 0, -0.12f));
        }
    }

    // ---------------------------------------------------------------- on many legs
    private static void Many(Smith r, float hip, float trunk, float wide, float stance, float upper, float fore, int legs, float thick, bool pincers = false, float thigh = 0.42f, float shin = 0.42f, Tone tone = Tone.Plate)
    {
        var p = r.P;
        (p.Rig, p.Hip, p.Trunk, p.Wide, p.Stance, p.Upper, p.Fore, p.Legs, p.Pincers, p.Thigh, p.Shin, p.HeadUp, p.Tall) = (Rig.Crawler, hip, trunk, wide, stance, upper, fore, legs, pincers, thigh, shin, 0, 1.3f);
        (int U, int L)[] all = [(Puppet.LegL, Puppet.ShinL), (Puppet.LegR, Puppet.ShinR), (Puppet.Arm2L, Puppet.Fore2L), (Puppet.Arm2R, Puppet.Fore2R), (Puppet.ArmL, Puppet.ForeL), (Puppet.ArmR, Puppet.ForeR), (Puppet.WingL, Puppet.Tool), (Puppet.WingR, Puppet.Off)];
        for (var i = 0; i < 2 * Math.Min(legs, pincers ? 3 : 4); ++i)
            Leg(r, all[i].U, all[i].L, upper, fore, thick, tone);
    }

    private static void ManyEyes(Smith r, int n, float x, float y, float z, float size)
    {
        for (var i = 0; i < n; ++i)
            r.Both(H, H, V(x * (0.35f + 0.65f * i / n), y + 0.030f * (i % 2), z + 0.02f * i), V(x * (0.35f + 0.65f * i / n), y + 0.030f * (i % 2) + 0.004f, z + 0.02f * i - 0.006f), size * (1 - 0.15f * i), size * (0.9f - 0.15f * i), Tone.Neon, 2.3f);
    }

    private static void Spider(Smith r)
    {
        Many(r, 0.46f, 0.24f, 0.17f, 0.72f, 0.60f, 0.86f, 4, 0.046f);
        Log(r, C, Smith.Eight, Tone.Plate, 1.2f, 0, 0, (-0.26f, 0, 0.13f, 0.10f), (-0.02f, 0.02f, 0.21f, 0.15f), (0.22f, 0.02f, 0.10f, 0.08f));
        Log(r, Hips, Smith.Eight, Tone.Plate, 1.35f, 0, 0, (0.02f, 0.06f, 0.10f, 0.10f), (0.24f, 0.18f, 0.31f, 0.27f), (0.50f, 0.20f, 0.32f, 0.27f), (0.76f, 0.10f, 0.08f, 0.07f));
        r.F(Hips, Tone.Neon, 1.6f, 0, V(-0.13f, 0.47f, 0.24f), V(0.13f, 0.47f, 0.24f), V(0, 0.49f, 0.38f));
        r.F(Hips, Tone.Neon, 1.6f, 0, V(-0.13f, 0.47f, 0.54f), V(0.13f, 0.47f, 0.54f), V(0, 0.49f, 0.40f));
        Log(r, H, Smith.Eight, Tone.Plate, 1.4f, 0, 0, (0.04f, 0, 0.10f, 0.08f), (-0.08f, 0.02f, 0.15f, 0.12f), (-0.18f, 0, 0.09f, 0.07f));
        ManyEyes(r, 4, 0.12f, 0.055f, -0.19f, 0.030f);
        r.Both(Puppet.Jaw, Puppet.Jaw, V(0.05f, 0, -0.10f), V(0.08f, -0.08f, -0.22f), 0.040f, 0.030f, Tone.Chrome, 1.3f);
        r.Both(Puppet.Jaw, Puppet.Jaw, V(0.08f, -0.08f, -0.22f), V(0.04f, -0.24f, -0.24f), 0.026f, 0.002f, Tone.Neon, 1.5f);
    }

    // a claw that opens, at the end of a raised limb
    private static void Pincer(Smith r, float s, float arm = 0.052f)
    {
        var p = r.P;
        foreach (var (u, l, k) in new[] { (Puppet.WingL, Puppet.Tool, 1), (Puppet.WingR, Puppet.Off, -1) })
        {
            r.Tube(u, Smith.Limb, [(V(0, 0.02f), arm, arm), (V(0, -0.5f * p.Thigh), 1.15f * arm, 1.25f * arm), (V(0, -p.Thigh), 0.85f * arm, 0.90f * arm)], Tone.Plate, 1.3f, 1);
            r.B(l, V(0, 0), V(0, -0.002f), 1.1f * arm, 1.1f * arm, Tone.Neon, 1.2f);
            r.Tube(l, Smith.Box, [(V(0, 0), 0.8f * arm, 0.8f * arm), (V(0, -0.45f * p.Shin), 0.150f * s, 0.095f * s), (V(0, -0.75f * p.Shin), 0.140f * s, 0.085f * s)], Tone.Plate, 1.4f, 0, 2);
            r.F(l, Tone.Neon, 1.3f, 0, V(0.13f * s, -0.70f * p.Shin, 0), V(0.18f * s, -0.70f * p.Shin - 0.18f * s, 0), V(0.04f * s, -0.70f * p.Shin - 0.42f * s, 0), V(0.05f * s, -0.70f * p.Shin - 0.16f * s, 0), V(0.01f * s, -0.70f * p.Shin, 0));
            r.F(l, Tone.Chrome, 1.5f, 0, V(-0.13f * s, -0.70f * p.Shin, 0), V(-0.20f * s, -0.70f * p.Shin - 0.18f * s, 0), V(-0.08f * s, -0.70f * p.Shin - 0.44f * s, 0), V(-0.08f * s, -0.70f * p.Shin - 0.16f * s, 0), V(-0.03f * s, -0.70f * p.Shin, 0));
        }
    }

    private static void Scorpion(Smith r)
    {
        Many(r, 0.34f, 0.30f, 0.18f, 0.60f, 0.46f, 0.62f, 3, 0.040f, true, 0.40f, 0.40f);
        for (var i = 0; i < 4; ++i)
            Log(r, C, Smith.Box, i % 2 == 0 ? Tone.Plate : Tone.Chrome, 1.3f, 0, 1, (0.26f - 0.15f * i, 0.01f, 0.20f - 0.015f * Math.Abs(i - 1), 0.105f), (0.13f - 0.15f * i, 0.02f, 0.22f - 0.015f * Math.Abs(i - 1), 0.120f));
        Log(r, Hips, Smith.Box, Tone.Plate, 1.3f, 0, 1, (0.02f, 0.01f, 0.18f, 0.11f), (0.24f, 0.02f, 0.10f, 0.08f));
        ManyEyes(r, 3, 0.08f, 0.085f, -0.03f, 0.028f);
        r.Both(H, H, V(0.05f, -0.01f, -0.03f), V(0.03f, -0.03f, -0.16f), 0.034f, 0.006f, Tone.Chrome, 1.4f);
        Pincer(r, 1.15f);
        r.P.TailLong = 0.46f;
        r.Tube(Puppet.Tail1, Smith.Limb, [(V(0, 0.02f), 0.080f, 0.080f), (V(0, -0.23f), 0.090f, 0.090f), (V(0, -0.45f), 0.062f, 0.062f)], Tone.Plate, 1.3f, 1 << 3, 2);
        r.Tube(Puppet.Tail2, Smith.Limb, [(V(0, 0), 0.066f, 0.066f), (V(0, -0.23f), 0.078f, 0.078f), (V(0, -0.45f), 0.052f, 0.052f)], Tone.Plate, 1.4f, 1 << 3, 2);
        r.Tube(Puppet.Tail3, Smith.Limb, [(V(0, 0), 0.052f, 0.052f), (V(0, -0.16f), 0.100f, 0.100f), (V(0, -0.28f), 0.050f, 0.050f)], Tone.Plate, 1.5f, 0, 2);
        r.B(Puppet.Tail3, V(0, -0.26f, 0), V(0, -0.52f, 0.10f), 0.046f, 0.002f, Tone.Neon, 1.6f);
    }

    private static void Crab(Smith r)
    {
        Many(r, 0.42f, 0.20f, 0.34f, 0.52f, 0.46f, 0.66f, 3, 0.050f, true, 0.46f, 0.44f);
        r.Tube(C, Smith.Ten, [(V(0, -0.10f, 0.02f), 0.36f, 0.24f), (V(0, 0.02f, 0.02f), 0.54f, 0.36f), (V(0, 0.16f, 0.04f), 0.44f, 0.30f), (V(0, 0.25f, 0.06f), 0.18f, 0.13f)], Tone.Plate, 1.35f, 0, 2);
        for (var i = 0; i < 5; ++i)
            r.B(C, V(0.17f * (i - 2), 0.16f, 0.02f), V(0.22f * (i - 2), 0.40f - 0.04f * Math.Abs(i - 2), 0.12f), 0.040f, 0.003f, i % 2 == 0 ? Tone.Neon : Tone.Chrome, 1.3f);
        r.Both(H, H, V(0.09f, 0.04f, -0.10f), V(0.13f, 0.26f, -0.16f), 0.018f, 0.016f, Tone.Chrome, 1.5f);
        r.Both(H, H, V(0.13f, 0.27f, -0.16f), V(0.13f, 0.275f, -0.162f), 0.044f, 0.044f, Tone.Neon, 2.2f);
        Pincer(r, 1.55f, 0.062f);
    }

    private static void Beetle(Smith r)
    {
        Many(r, 0.42f, 0.30f, 0.26f, 0.50f, 0.44f, 0.62f, 3, 0.050f);
        r.P.Pincers = false;
        // wing cases with a seam of light, a horn like a crane
        r.Tube(C, Smith.Ten, [(V(0, -0.12f, 0.30f), 0.26f, 0.40f), (V(0, 0.02f, 0.30f), 0.42f, 0.56f), (V(0, 0.20f, 0.32f), 0.36f, 0.48f), (V(0, 0.34f, 0.34f), 0.14f, 0.24f)], Tone.Plate, 1.35f, 1 << 2 | 1 << 7, 2);
        r.F(C, Tone.Neon, 1.6f, 0, V(-0.012f, 0.36f, 0.12f), V(0.012f, 0.36f, 0.12f), V(0.016f, 0.22f, 0.80f), V(-0.016f, 0.22f, 0.80f));
        Log(r, C, Smith.Eight, Tone.Chrome, 1.2f, 0, 2, (-0.10f, 0.06f, 0.30f, 0.20f), (-0.28f, 0.03f, 0.20f, 0.14f));
        Log(r, H, Smith.Box, Tone.Plate, 1.4f, 0, 0, (0.03f, 0.02f, 0.13f, 0.10f), (-0.14f, 0, 0.08f, 0.06f));
        Spike(r, H, 0.075f, Tone.Plate, 1.5f, V(0, 0.05f, -0.08f), V(0, 0.18f, -0.36f), V(0, 0.46f, -0.58f), V(0, 0.76f, -0.56f));
        foreach (var k in new[] { 1, -1 })
            r.B(H, V(0, 0.50f, -0.58f), V(0.16f * k, 0.70f, -0.62f), 0.034f, 0.003f, Tone.Neon, 1.4f);
        Spike(r, C, 0.060f, Tone.Chrome, 1.4f, V(0, 0.26f, -0.10f), V(0, 0.52f, -0.22f), V(0, 0.60f, -0.44f));
        r.Both(H, H, V(0.10f, 0.05f, -0.08f), V(0.12f, 0.055f, -0.09f), 0.036f, 0.032f, Tone.Neon, 2.2f);
    }

    private static void Mantis(Smith r)
    {
        Many(r, 0.58f, 0.24f, 0.10f, 0.60f, 0.52f, 0.76f, 2, 0.036f, true, 0.52f, 0.62f);
        // a long body that stands up in front
        Log(r, C, Smith.Limb, Tone.Plate, 1.2f, 1, 0, (0.30f, 0, 0.09f, 0.09f), (0.02f, 0.03f, 0.12f, 0.12f), (-0.20f, 0.12f, 0.08f, 0.09f));
        Neck(r, C, V(0, 0.08f, -0.18f), V(0, 0.62f, -0.30f), 0.075f, 0.080f, 0.050f, 0.055f, Tone.Plate, 1.4f, 1);
        r.P.HeadUp = 0.66f;
        Log(r, Hips, Smith.Limb, Tone.Plate, 1.3f, 1, 0, (0, 0, 0.10f, 0.10f), (0.26f, 0.05f, 0.16f, 0.15f), (0.58f, 0.12f, 0.12f, 0.11f), (0.86f, 0.24f, 0.01f, 0.01f));
        r.Fins(Hips, Hips, Tone.Neon, 0.8f, 1, V(0.03f, 0.16f, -0.06f), V(0.30f, 0.30f, 0.34f), V(0.34f, 0.24f, 0.72f), V(0.10f, 0.20f, 0.60f));
        r.Tube(H, Smith.Five, [(V(0, -0.14f, -0.10f), 0.018f, 0.020f), (V(0, 0, -0.03f), 0.110f, 0.080f), (V(0, 0.09f, 0), 0.150f, 0.066f), (V(0, 0.12f, 0.01f), 0.060f, 0.030f)], Tone.Plate, 1.4f);
        r.Both(H, H, V(0.125f, 0.06f, -0.04f), V(0.160f, 0.10f, -0.02f), 0.058f, 0.046f, Tone.Neon, 2.2f);
        Horns(r, H, 0.010f, Tone.Chrome, 1.6f, V(0.03f, 0.11f, -0.01f), V(0.14f, 0.40f, -0.12f), V(0.34f, 0.50f, 0.08f));
        foreach (var (u, l) in new[] { (Puppet.WingL, Puppet.Tool), (Puppet.WingR, Puppet.Off) })
        {
            r.Tube(u, Smith.Blade, [(V(0, 0), 0.036f, 0.044f), (V(0, -0.26f), 0.050f, 0.075f), (V(0, -0.52f), 0.034f, 0.040f)], Tone.Plate, 1.4f, 1);
            r.F(l, Tone.Neon, 1.3f, 0, V(0, 0.02f, -0.05f), V(0, -0.30f, -0.10f), V(0, -0.86f, 0.04f), V(0, -0.40f, 0.09f), V(0, -0.02f, 0.05f));
            for (var i = 0; i < 4; ++i)
                r.F(l, Tone.Chrome, 1.5f, 0, V(0, -0.10f - 0.12f * i, 0.06f), V(0, -0.18f - 0.12f * i, 0.17f), V(0, -0.18f - 0.12f * i, 0.07f));
        }
    }

    private static void Ant(Smith r)
    {
        Many(r, 0.48f, 0.26f, 0.12f, 0.62f, 0.50f, 0.74f, 3, 0.036f);
        Log(r, C, Smith.Eight, Tone.Plate, 1.2f, 0, 0, (0.18f, 0, 0.06f, 0.06f), (0, 0.03f, 0.14f, 0.13f), (-0.20f, 0.02f, 0.07f, 0.07f));
        // the back part is as large as all the rest
        Log(r, Hips, Smith.Ten, Tone.Plate, 1.35f, 0, 2 | 4 | 8, (0.04f, 0.04f, 0.07f, 0.07f), (0.22f, 0.16f, 0.24f, 0.22f), (0.46f, 0.24f, 0.31f, 0.28f), (0.72f, 0.24f, 0.24f, 0.22f), (0.96f, 0.16f, 0.03f, 0.03f));
        r.Tube(H, Smith.Box, [(V(0, -0.10f, -0.14f), 0.07f, 0.05f), (V(0, 0.02f, -0.06f), 0.16f, 0.10f), (V(0, 0.14f, -0.02f), 0.13f, 0.08f)], Tone.Plate, 1.4f);
        r.Both(H, H, V(0.13f, 0.06f, -0.12f), V(0.145f, 0.07f, -0.125f), 0.046f, 0.040f, Tone.Neon, 2.2f);
        Horns(r, H, 0.040f, Tone.Chrome, 1.5f, V(0.07f, -0.08f, -0.14f), V(0.18f, -0.14f, -0.30f), V(0.02f, -0.18f, -0.42f));
        Horns(r, H, 0.014f, Tone.Neon, 1.2f, V(0.05f, 0.13f, -0.08f), V(0.20f, 0.34f, -0.14f), V(0.30f, 0.24f, -0.40f));
        for (var i = 0; i < 3; ++i)
            r.F(H, i == 1 ? Tone.Neon : Tone.Chrome, 1.5f, 0, V(0.06f * (i - 1) - 0.025f, 0.14f, 0), V(0.09f * (i - 1), 0.32f - 0.05f * Math.Abs(i - 1), 0.03f), V(0.06f * (i - 1) + 0.025f, 0.14f, 0));
    }

    private static void Tick(Smith r)
    {
        Many(r, 0.44f, 0.26f, 0.22f, 0.54f, 0.44f, 0.60f, 4, 0.038f);
        r.Tube(C, Smith.Ten, [(V(0, -0.14f, 0.10f), 0.26f, 0.30f), (V(0, 0.06f, 0.12f), 0.44f, 0.50f), (V(0, 0.36f, 0.14f), 0.42f, 0.46f), (V(0, 0.60f, 0.14f), 0.20f, 0.22f)], Tone.Neon, 0.65f, 0x155, 0);
        r.Tube(C, Smith.Ten, [(V(0, 0.44f, 0.14f), 0.40f, 0.44f), (V(0, 0.56f, 0.14f), 0.30f, 0.33f), (V(0, 0.66f, 0.14f), 0.14f, 0.16f)], Tone.Plate, 1.4f, 0, 1);
        r.Tube(C, Smith.Ten, [(V(0, -0.12f, 0.08f), 0.32f, 0.34f), (V(0, 0.02f, 0.10f), 0.45f, 0.51f)], Tone.Plate, 1.4f, 0, 2);
        Log(r, H, Smith.Box, Tone.Plate, 1.5f, 0, 0, (0.06f, 0, 0.12f, 0.09f), (-0.14f, -0.03f, 0.06f, 0.05f));
        Spike(r, H, 0.034f, Tone.Chrome, 1.5f, V(0, -0.03f, -0.12f), V(0, -0.10f, -0.30f), V(0, -0.20f, -0.40f));
        r.Both(H, H, V(0.08f, 0.07f, -0.06f), V(0.085f, 0.075f, -0.07f), 0.028f, 0.024f, Tone.Neon, 2.3f);
    }

    private static void Tank(Smith r)
    {
        Many(r, 0.50f, 0.28f, 0.28f, 0.50f, 0.46f, 0.70f, 3, 0.062f, tone: Tone.Chrome);
        r.Tube(C, Smith.Box, [(V(0, -0.14f, 0), 0.24f, 0.32f), (V(0, -0.02f, 0), 0.38f, 0.48f), (V(0, 0.10f, 0.02f), 0.32f, 0.40f)], Tone.Plate, 1.3f, 0, 2);
        r.Fins(C, C, Tone.Neon, 1.2f, 0, V(0.20f, -0.05f, -0.46f), V(0.32f, -0.05f, -0.34f), V(0.32f, -0.01f, -0.34f), V(0.20f, -0.01f, -0.47f));
        // the turret looks about on its own
        r.Tube(Puppet.Loose, Smith.Eight, [(V(0, -0.10f, 0.02f), 0.24f, 0.26f), (V(0, 0.04f, 0.02f), 0.27f, 0.30f), (V(0, 0.18f, 0.04f), 0.16f, 0.18f)], Tone.Plate, 1.45f, 0, 2);
        foreach (var k in new[] { 1, -1 })
        {
            r.Place = (V(0.09f * k, 0, 0), Quaternion.Identity, 1);
            Log(r, Puppet.Loose, Smith.Eight, Tone.Chrome, 1.3f, 0, 0, (-0.20f, 0.04f, 0.055f, 0.055f), (-0.74f, 0.06f, 0.044f, 0.044f));
            Log(r, Puppet.Loose, Smith.Eight, Tone.Plate, 1.5f, 0, 2, (-0.72f, 0.06f, 0.062f, 0.062f), (-0.84f, 0.06f, 0.062f, 0.062f));
            r.B(Puppet.Loose, V(0, 0.06f, -0.84f), V(0, 0.06f, -0.85f), 0.040f, 0.034f, Tone.Neon, 2);
            r.Place = null;
        }
        r.B(Puppet.Loose, V(0, 0.18f, -0.06f), V(0, 0.19f, -0.07f), 0.065f, 0.060f, Tone.Neon, 1.9f);
        r.B(Puppet.Loose, V(0.12f, 0.16f, 0.14f), V(0.16f, 0.56f, 0.18f), 0.010f, 0.006f, Tone.Chrome, 1.5f);
    }

    private static void Hermit(Smith r)
    {
        Many(r, 0.32f, 0.24f, 0.18f, 0.54f, 0.40f, 0.54f, 3, 0.044f, true, 0.38f, 0.38f);
        Log(r, C, Smith.Box, Tone.Chrome, 1.3f, 0, 0, (0.20f, 0.02f, 0.18f, 0.12f), (-0.26f, 0.02f, 0.14f, 0.10f));
        // it lives in a tower with a light on top
        for (var i = 0; i < 4; ++i)
        {
            var (a, b) = (0.38f - 0.075f * i, 0.32f - 0.075f * i);
            r.Tube(C, Smith.Eight, [(V(0.03f * i, 0.02f + 0.24f * i, 0.24f + 0.03f * i), a, a), (V(0.03f * i, 0.18f + 0.24f * i, 0.25f + 0.03f * i), a * 1.02f, a * 1.02f), (V(0.03f * i + 0.02f, 0.26f + 0.24f * i, 0.26f + 0.03f * i), b * 0.8f, b * 0.8f)], i % 2 == 0 ? Tone.Plate : Tone.Chrome, 1.35f, 0, 2);
        }
        r.B(C, V(0.12f, 1.04f, 0.36f), V(0.12f, 1.05f, 0.36f), 0.075f, 0.075f, Tone.Neon, 2);
        r.Both(H, H, V(0.05f, 0.04f, -0.02f), V(0.09f, 0.22f, -0.12f), 0.016f, 0.014f, Tone.Chrome, 1.5f);
        r.Both(H, H, V(0.09f, 0.23f, -0.12f), V(0.09f, 0.232f, -0.122f), 0.036f, 0.036f, Tone.Neon, 2.2f);
        Pincer(r, 1.10f);
    }

    private static void Lobster(Smith r)
    {
        Many(r, 0.42f, 0.34f, 0.16f, 0.52f, 0.42f, 0.62f, 3, 0.034f, true, 0.44f, 0.44f);
        Log(r, C, Smith.Limb, Tone.Plate, 1.3f, 1, 0, (0.30f, 0.03f, 0.16f, 0.15f), (0, 0.05f, 0.20f, 0.18f), (-0.30f, 0.05f, 0.12f, 0.12f), (-0.50f, 0.10f, 0.01f, 0.01f));
        for (var i = 0; i < 4; ++i)
            Log(r, Hips, Smith.Box, i % 2 == 0 ? Tone.Chrome : Tone.Plate, 1.3f, 0, 1, (0.10f + 0.15f * i, 0.03f - 0.05f * i, 0.17f - 0.022f * i, 0.13f - 0.018f * i), (0.24f + 0.15f * i, 0 - 0.05f * i, 0.15f - 0.022f * i, 0.11f - 0.018f * i));
        for (var i = -2; i <= 2; ++i)
            r.F(Hips, i % 2 == 0 ? Tone.Neon : Tone.Plate, 1.2f, 1, V(0.03f * i, -0.18f, 0.66f), V(0.13f * i - 0.05f, -0.16f, 0.92f), V(0.13f * i + 0.05f, -0.16f, 0.92f));
        Horns(r, H, 0.016f, Tone.Neon, 1.3f, V(0.05f, 0.10f, -0.06f), V(0.30f, 0.52f, 0.04f), V(0.62f, 0.62f, 0.42f));
        r.Both(H, H, V(0.08f, 0.13f, -0.06f), V(0.09f, 0.14f, -0.07f), 0.034f, 0.032f, Tone.Neon, 2.2f);
        Pincer(r, 1.10f, 0.044f);
        r.Lose(b => b is Puppet.Tail1 or Puppet.Tail2 or Puppet.Tail3);
    }

    private static void Harvester(Smith r)
    {
        // a small head on very long legs, and what it pulls up with
        Many(r, 1.02f, 0.18f, 0.16f, 0.66f, 0.66f, 1.10f, 3, 0.044f, tone: Tone.Chrome);
        r.Tube(C, Smith.Eight, [(V(0, -0.16f), 0.12f, 0.12f), (V(0, 0), 0.30f, 0.30f), (V(0, 0.14f), 0.24f, 0.24f), (V(0, 0.28f), 0.08f, 0.08f)], Tone.Plate, 1.35f, 0, 2);
        r.B(C, V(0, -0.17f), V(0, -0.175f), 0.090f, 0.090f, Tone.Neon, 1.8f);
        for (var i = 0; i < 5; ++i)
        {
            var (s, c) = MathF.SinCos(MathF.Tau * i / 5);
            Spike(r, C, 0.022f, i % 2 == 0 ? Tone.Neon : Tone.Suit, 1.4f, V(0.09f * s, -0.14f, 0.09f * c), V(0.18f * s, -0.38f, 0.18f * c), V(0.10f * s, -0.60f, 0.10f * c), V(0.16f * s, -0.76f, 0.16f * c));
        }
        Log(r, H, Smith.Eight, Tone.Chrome, 1.4f, 0, 2, (0, 0.03f, 0.12f, 0.12f), (-0.12f, 0.03f, 0.10f, 0.10f));
        r.B(H, V(0, 0.03f, -0.12f), V(0, 0.03f, -0.13f), 0.080f, 0.066f, Tone.Neon, 2.4f);
        r.Both(C, C, V(0.12f, 0.20f, 0.04f), V(0.30f, 0.60f, 0.10f), 0.014f, 0.006f, Tone.Chrome, 1.5f);
    }

    // ---------------------------------------------------------------- in the air
    private static void Fly(Smith r, float hip, float trunk, float wide, float inner, float outer, float beat, float droop, float up = 0.10f, float thigh = 0.22f, float tail = 0.30f)
    {
        var p = r.P;
        (p.Rig, p.Hovers, p.Hip, p.Trunk, p.Wide, p.Upper, p.Fore, p.Stance, p.Droop, p.HeadUp, p.Thigh, p.TailLong, p.Tall) = (Rig.Flyer, true, hip, trunk, wide, inner, outer, beat, droop, up, thigh, tail, 1.6f);
    }

    private static void Talons(Smith r, float s)
    {
        var p = r.P;
        r.Both(Puppet.LegL, Puppet.LegR, Smith.Limb, [(V(0, 0.04f), 0.050f * s, 0.066f * s), (V(0, -0.05f), 0.060f * s, 0.080f * s), (V(0, -p.Thigh), 0.030f * s, 0.036f * s)], Tone.Plate, 1.3f, 2);
        r.Both(Puppet.ShinL, Puppet.ShinR, Smith.Limb, [(V(0, 0), 0.030f * s, 0.034f * s), (V(0, -0.20f * s), 0.022f * s, 0.026f * s)], Tone.Chrome, 1.2f);
        for (var i = -1; i <= 1; ++i)
            r.Both(Puppet.ShinL, Puppet.ShinR, V(0.01f * i, -0.19f * s), V(0.055f * i * s, -0.33f * s, -0.07f * s), 0.018f * s, 0.002f, Tone.Neon, 1.4f);
    }

    private static void Wyvern(Smith r)
    {
        Fly(r, 1.00f, 0.44f, 0.12f, 0.46f, 0.66f, 4.2f, 0.84f, 0.18f, tail: 0.38f);
        Log(r, C, Smith.Rib, Tone.Plate, 1.2f, 1, 0, (0.28f, 0, 0.09f, 0.10f), (0.02f, 0, 0.16f, 0.17f), (-0.18f, 0.04f, 0.10f, 0.11f));
        Neck(r, C, V(0, 0.03f, -0.14f), V(0, 0.18f, -0.44f), 0.085f, 0.095f, 0.060f, 0.070f, Tone.Chrome, 1.2f, 1);
        Log(r, Hips, Smith.Rib, Tone.Plate, 1.2f, 1, 0, (-0.10f, 0, 0.09f, 0.10f), (0.08f, 0.01f, 0.10f, 0.10f), (0.26f, 0.02f, 0.05f, 0.05f));
        Muzzled(r, Muzzle.Dragon, 1.05f);
        Sails(r, 0.62f);
        Talons(r, 1.15f);
        Tail(r, 0.38f, 0.062f, 1.1f);
    }

    private static void Bat(Smith r)
    {
        Fly(r, 1.05f, 0.20f, 0.13f, 0.42f, 0.70f, 7.5f, 1.02f, 0.10f, 0.16f);
        Log(r, C, Smith.Limb, Tone.Plate, 1.3f, 1, 0, (0.42f, 0, 0.05f, 0.05f), (0.10f, 0, 0.16f, 0.15f), (-0.12f, 0.02f, 0.11f, 0.11f));
        Muzzled(r, Muzzle.Cat, 1.05f);
        r.Fins(H, H, Tone.Plate, 1.6f, 1 | 2, V(0.03f, 0.12f, 0.02f), V(0.16f, 0.54f, 0.06f), V(0.24f, 0.22f, 0.08f), V(0.12f, 0.05f, 0.06f));
        r.Fins(H, H, Tone.Neon, 1.1f, 0, V(0.07f, 0.14f, 0.01f), V(0.155f, 0.42f, 0.04f), V(0.18f, 0.20f, 0.06f));
        Sails(r, 0.66f, 1.1f, 4);
        Talons(r, 0.90f);
    }

    private static void Phoenix(Smith r)
    {
        Fly(r, 1.08f, 0.40f, 0.12f, 0.42f, 0.74f, 4.6f, 0.88f, 0.16f, tail: 0.40f);
        Log(r, C, Smith.Limb, Tone.Plate, 1.3f, 1, 0, (0.34f, 0, 0.07f, 0.07f), (0.04f, -0.01f, 0.15f, 0.16f), (-0.18f, 0.03f, 0.09f, 0.10f));
        Neck(r, C, V(0, 0.02f, -0.14f), V(0, 0.18f, -0.40f), 0.075f, 0.085f, 0.055f, 0.060f, Tone.Plate, 1.4f, 1);
        Muzzled(r, Muzzle.Bird, 1.05f);
        for (var i = 0; i < 4; ++i)
            r.B(H, V(0, 0.10f, 0.02f), V(0.05f * (i % 2 * 2 - 1) * (i / 2), 0.40f - 0.07f * i, 0.20f + 0.09f * i), 0.022f, 0.003f, Tone.Neon, 1.6f, Smith.Blade);
        Pinions(r, 0.56f, Tone.Neon, 6);
        Talons(r, 1.0f);
        // a tail of flames
        for (var i = -2; i <= 2; ++i)
        {
            r.F(Puppet.Tail1, i % 2 == 0 ? Tone.Neon : Tone.Plate, 1.2f, 1, V(0.02f * i, 0.02f), V(0.12f * i - 0.05f, -0.42f), V(0.17f * i, -0.86f - 0.10f * (2 - Math.Abs(i))), V(0.12f * i + 0.05f, -0.42f));
            if (i % 2 == 0)
                r.B(Puppet.Tail1, V(0.17f * i, -0.88f - 0.10f * (2 - Math.Abs(i))), V(0.17f * i, -0.885f - 0.10f * (2 - Math.Abs(i))), 0.042f, 0.042f, Tone.Chrome, 1.9f);
        }
    }

    private static void Harpy(Smith r)
    {
        Fly(r, 1.10f, 0.22f, 0.12f, 0.40f, 0.70f, 5.4f, 1.20f, 0.08f, 0.26f, 0.22f);
        Log(r, C, Smith.Rib, Tone.Plate, 1.3f, 1, 0, (0.30f, 0, 0.09f, 0.08f), (0.10f, 0, 0.10f, 0.09f), (-0.10f, 0.02f, 0.15f, 0.11f), (-0.18f, 0.01f, 0.07f, 0.06f));
        // a face with a mask, hair that streams
        r.Place = (V(0, 0.04f, -0.02f), Quaternion.Identity, 1.05f);
        Skull(r, 1.05f, Tone.Chrome, 1.4f);
        Glare(r, 1.05f);
        r.Place = null;
        for (var i = 0; i < 5; ++i)
            r.F(H, i % 2 == 0 ? Tone.Neon : Tone.Plate, 1.2f, 1, V(0.02f * (i - 2), 0.14f, 0), V(0.13f * (i - 2), 0.34f - 0.05f * Math.Abs(i - 2), 0.26f), V(0.05f * (i - 2), 0.07f, 0.08f));
        Pinions(r, 0.52f);
        Talons(r, 1.35f);
        r.Cloths.Add(new(Hips, 0.05f, 0.10f, -0.22f, 0.19f, 0, 1, 8, 0.25f, 0.4f));
        Tail(r, 0.20f, 0.030f, 1.2f);
    }

    private static void Moth(Smith r)
    {
        Fly(r, 1.05f, 0.24f, 0.09f, 0.44f, 0.62f, 9, 1.15f, 0.08f, 0.12f);
        Log(r, C, Smith.Eight, Tone.Plate, 1.4f, 0, 0, (0.12f, 0, 0.10f, 0.10f), (-0.04f, 0.01f, 0.15f, 0.14f), (-0.20f, 0.02f, 0.08f, 0.08f));
        Log(r, Hips, Smith.Eight, Tone.Chrome, 1.2f, 0, 2 | 4, (-0.20f, 0, 0.10f, 0.10f), (0, 0, 0.12f, 0.12f), (0.18f, 0, 0.09f, 0.09f), (0.40f, 0, 0.01f, 0.01f));
        r.B(H, V(0, 0.02f, -0.04f), V(0, 0.025f, -0.045f), 0.095f, 0.090f, Tone.Plate, 1.5f);
        r.Both(H, H, V(0.070f, 0.03f, -0.09f), V(0.085f, 0.035f, -0.10f), 0.046f, 0.040f, Tone.Neon, 2.2f);
        foreach (var k in new[] { 1, -1 })
            r.F(H, Tone.Chrome, 1.7f, 0, V(0.03f * k, 0.09f, -0.04f), V(0.20f * k, 0.36f, -0.12f), V(0.42f * k, 0.44f, -0.06f), V(0.24f * k, 0.24f, -0.02f));
        foreach (var (inner, outer, k) in new[] { (Puppet.WingL, Puppet.Arm2L, 1), (Puppet.WingR, Puppet.Arm2R, -1) })
        {
            // broad wings with an eye on each of them
            r.F(inner, Tone.Plate, 1.2f, 1 | 1 << 2, V(0, 0, -0.04f), V(0.44f * k, 0, -0.18f), V(0.44f * k, 0, 0.40f), V(0.10f * k, 0, 0.30f));
            r.F(inner, Tone.Plate, 1.5f, 1 << 1 | 1 << 2 | 1 << 3, V(0.04f * k, -0.02f, 0.14f), V(0.40f * k, -0.02f, 0.36f), V(0.44f * k, -0.02f, 0.70f), V(0.22f * k, -0.02f, 0.84f), V(0.06f * k, -0.02f, 0.52f));
            r.F(outer, Tone.Plate, 1.3f, 1 | 1 << 1 | 1 << 2, V(0, 0, -0.18f), V(0.52f * k, 0, -0.24f), V(0.62f * k, 0, 0.06f), V(0.36f * k, 0, 0.40f), V(0, 0, 0.40f));
            Wheel(r, outer, V(0.20f * k, 0.012f, 0.06f), 0.10f, 0.15f, 8, 0.08f, 1, 0, flat: true, light: 1.7f);
            r.B(outer, V(0.20f * k, 0.014f, 0.06f), V(0.20f * k, 0.016f, 0.06f), 0.052f, 0.052f, Tone.Neon, 2);
            r.F(inner, Tone.Neon, 1.3f, 0, V(0.22f * k, 0, 0.56f), V(0.31f * k, 0, 0.62f), V(0.27f * k, 0, 0.74f), V(0.18f * k, 0, 0.68f));
        }
    }

    private static void Manta(Smith r)
    {
        Fly(r, 1.00f, 0.42f, 0.18f, 0.44f, 0.52f, 2.6f, 1.08f, 0, tail: 0.40f);
        Log(r, C, Smith.Box, Tone.Plate, 1.3f, 0, 0, (0.52f, 0, 0.05f, 0.04f), (0.10f, 0.01f, 0.24f, 0.10f), (-0.24f, 0, 0.21f, 0.08f), (-0.40f, -0.01f, 0.15f, 0.04f));
        foreach (var (inner, outer, k) in new[] { (Puppet.WingL, Puppet.Arm2L, 1), (Puppet.WingR, Puppet.Arm2R, -1) })
        {
            r.F(inner, Tone.Plate, 1.2f, 1 | 1 << 2, V(-0.04f * k, 0, -0.30f), V(0.44f * k, 0, -0.10f), V(0.44f * k, 0, 0.32f), V(-0.06f * k, 0, 0.52f));
            r.F(outer, Tone.Plate, 1.4f, 1 | 1 << 1, V(0, 0, -0.10f), V(0.52f * k, 0, 0.26f), V(0, 0, 0.32f));
            r.F(inner, Tone.Neon, 1.1f, 0, V(0.02f * k, 0.012f, -0.18f), V(0.42f * k, 0.012f, -0.01f), V(0.42f * k, 0.012f, 0.03f), V(0.02f * k, 0.012f, -0.12f));
            r.F(outer, Tone.Neon, 1.1f, 0, V(0, 0.012f, 0), V(0.40f * k, 0.012f, 0.22f), V(0, 0.012f, 0.04f));
            // the two flaps beside its mouth
            r.F(H, Tone.Chrome, 1.4f, 1, V(0.10f * k, 0, 0), V(0.22f * k, 0.02f, -0.24f), V(0.14f * k, -0.04f, -0.34f), V(0.08f * k, -0.03f, -0.10f));
            r.B(H, V(0.19f * k, 0.03f, 0.04f), V(0.20f * k, 0.035f, 0.04f), 0.034f, 0.032f, Tone.Neon, 2.4f);
        }
        for (var i = 0; i < 3; ++i)
            r.F(C, Tone.Neon, 1.5f, 0, V(-0.07f, 0.115f, -0.12f + 0.15f * i), V(0, 0.12f, -0.18f + 0.15f * i), V(0.07f, 0.115f, -0.12f + 0.15f * i), V(0, 0.12f, -0.14f + 0.15f * i));
        // gills on the belly, for it is what one sees of it
        for (var i = 0; i < 4; ++i)
            r.Fins(C, C, Tone.Neon, 1.6f, 0, V(0.045f, -0.105f, -0.16f + 0.085f * i), V(0.17f, -0.080f, -0.19f + 0.085f * i), V(0.17f, -0.080f, -0.165f + 0.085f * i), V(0.045f, -0.105f, -0.135f + 0.085f * i));
        Tail(r, 0.40f, 0.034f, 1.2f);
    }

    private static void Wasp(Smith r)
    {
        Fly(r, 1.10f, 0.26f, 0.10f, 0.40f, 0.44f, 30, 0.85f, 0.05f, 0.20f);
        Log(r, C, Smith.Eight, Tone.Plate, 1.4f, 0, 0, (0.18f, 0, 0.05f, 0.05f), (-0.02f, 0.01f, 0.15f, 0.15f), (-0.20f, 0.01f, 0.08f, 0.08f));
        // rings of light, and the sting
        for (var i = 0; i < 4; ++i)
            r.Tube(Hips, Smith.Eight, [(V(0, 0.02f - 0.15f * i, -0.10f + 0.07f * i), 0.115f + 0.03f * MathF.Sin(0.9f * i), 0.115f + 0.03f * MathF.Sin(0.9f * i)), (V(0, -0.12f - 0.15f * i, -0.04f + 0.07f * i), 0.125f - 0.022f * i, 0.125f - 0.022f * i)], i % 2 == 0 ? Tone.Plate : Tone.Neon, i % 2 == 0 ? 1.4f : 0.9f);
        r.B(Hips, V(0, -0.58f, 0.16f), V(0, -0.92f, 0.02f), 0.050f, 0.002f, Tone.Neon, 1.8f);
        r.Tube(H, Smith.Five, [(V(0, -0.12f, -0.10f), 0.03f, 0.03f), (V(0, 0.01f, -0.04f), 0.11f, 0.09f), (V(0, 0.10f, 0), 0.09f, 0.07f)], Tone.Plate, 1.5f);
        r.Both(H, H, V(0.085f, 0.04f, -0.07f), V(0.105f, 0.06f, -0.06f), 0.056f, 0.046f, Tone.Neon, 2);
        Horns(r, H, 0.012f, Tone.Chrome, 1.6f, V(0.03f, 0.10f, -0.03f), V(0.12f, 0.28f, -0.12f), V(0.22f, 0.24f, -0.26f));
        foreach (var (inner, outer, k) in new[] { (Puppet.WingL, Puppet.Arm2L, 1), (Puppet.WingR, Puppet.Arm2R, -1) })
        {
            r.F(inner, Tone.Neon, 0.5f, 1 | 1 << 2, V(0, 0, -0.03f), V(0.40f * k, 0, -0.10f), V(0.40f * k, 0, 0.12f), V(0.04f * k, 0, 0.06f));
            r.F(outer, Tone.Neon, 0.6f, 1 | 1 << 1 | 1 << 2, V(0, 0, -0.10f), V(0.36f * k, 0, -0.08f), V(0.44f * k, 0, 0.04f), V(0.30f * k, 0, 0.16f), V(0, 0, 0.12f));
            r.F(inner, Tone.Neon, 0.45f, 1 << 1 | 1 << 2, V(0.02f * k, -0.03f, 0.06f), V(0.32f * k, -0.03f, 0.18f), V(0.42f * k, -0.03f, 0.40f), V(0.14f * k, -0.03f, 0.26f));
            var (leg, shin) = k > 0 ? (Puppet.LegL, Puppet.ShinL) : (Puppet.LegR, Puppet.ShinR);
            r.B(leg, V(0, 0.02f), V(0, -0.20f), 0.026f, 0.018f, Tone.Plate, 1.5f, Smith.Blade);
            Spike(r, shin, 0.018f, Tone.Chrome, 1.4f, V(0, 0), V(0, -0.22f, 0.04f), V(0, -0.34f, -0.04f));
        }
    }

    private static void WingedEye(Smith r)
    {
        Fly(r, 1.12f, 0.10f, 0.22f, 0.36f, 0.62f, 5.0f, 1.12f, 0, tail: 0.24f);
        // an eye as large as a man, and lids
        r.B(C, V(0, 0, 0), V(0, 0.004f, 0), 0.340f, 0.340f, Tone.Plate, 1.2f, Smith.Ten);
        Log(r, H, Smith.Ten, Tone.Chrome, 1.5f, 0, 2, (-0.12f, 0, 0.27f, 0.27f), (-0.21f, 0, 0.215f, 0.215f));
        Log(r, H, Smith.Ten, Tone.Neon, 1.5f, 0, 0, (-0.205f, 0, 0.180f, 0.180f), (-0.255f, 0, 0.120f, 0.120f));
        r.F(H, Tone.Suit, 0.1f, 0, V(0, 0.115f, -0.262f), V(0.035f, 0, -0.268f), V(0, -0.115f, -0.262f), V(-0.035f, 0, -0.268f));
        r.Band(H, 0.12f, 0.30f, 0.30f, 0.30f, 0.02f, -0.24f, 0.24f, 6, -0.10f, Tone.Plate, 1.5f);
        r.Band(Puppet.Jaw, -0.22f, -0.10f, 0.30f, 0.30f, 0.04f, -0.24f, 0.24f, 6, 0.10f, Tone.Plate, 1.5f);
        Sails(r, 0.50f, 1.2f);
        for (var i = 0; i < 5; ++i)
        {
            var x = 0.10f * (i - 2);
            Spike(r, H, 0.026f, i % 2 == 0 ? Tone.Neon : Tone.Chrome, 1.3f, V(x, -0.28f, 0.04f), V(1.6f * x, -0.52f, 0.10f), V(1.2f * x, -0.80f + 0.05f * Math.Abs(i - 2), 0.04f));
        }
    }

    private static void Gargoyle(Smith r)
    {
        Fly(r, 1.02f, 0.26f, 0.17f, 0.40f, 0.56f, 4.0f, 1.05f, 0.10f, 0.28f, 0.28f);
        Log(r, C, Smith.Box, Tone.Plate, 1.2f, 0, 0, (0.30f, 0, 0.11f, 0.10f), (0.06f, 0.01f, 0.16f, 0.13f), (-0.14f, 0.02f, 0.24f, 0.16f), (-0.24f, 0.01f, 0.12f, 0.10f));
        r.F(C, Tone.Neon, 1.6f, 0, V(0, -0.155f, -0.16f), V(0.10f, -0.150f, -0.06f), V(0, -0.135f, 0.10f), V(-0.10f, -0.150f, -0.06f));
        Muzzled(r, Muzzle.Bear, 0.95f);
        Horns(r, H, 0.040f, Tone.Chrome, 1.5f, V(0.09f, 0.14f, 0), V(0.22f, 0.24f, 0.04f), V(0.26f, 0.44f, -0.08f));
        Sails(r, 0.52f);
        foreach (var (arm, k) in new[] { (Puppet.ArmL, 1), (Puppet.ArmR, -1) })
        {
            // stone arms, held in front of it
            r.B(C, V(0.23f * k, 0, -0.10f), V(0.38f * k, -0.10f, 0.14f), 0.075f, 0.060f, Tone.Plate, 1.4f);
            r.B(C, V(0.38f * k, -0.10f, 0.14f), V(0.30f * k, -0.36f, 0.02f), 0.066f, 0.080f, Tone.Chrome, 1.3f);
            for (var i = -1; i <= 1; ++i)
                r.B(C, V((0.30f + 0.04f * i) * k, -0.36f, 0.02f), V((0.28f + 0.07f * i) * k, -0.54f, 0), 0.024f, 0.002f, Tone.Neon, 1.4f);
            _ = arm;
        }
        Talons(r, 1.50f);
        Tail(r, 0.28f, 0.046f, 1.1f);
    }

    private static void Griffin(Smith r)
    {
        Fly(r, 0.98f, 0.38f, 0.14f, 0.42f, 0.66f, 4.4f, 0.80f, 0.22f, 0.30f, 0.34f);
        Log(r, C, Smith.Rib, Tone.Plate, 1.25f, 1, 0, (0.40f, 0, 0.12f, 0.12f), (0.02f, 0, 0.19f, 0.20f), (-0.18f, 0.04f, 0.12f, 0.13f));
        Log(r, Hips, Smith.Rib, Tone.Plate, 1.2f, 1, 0, (-0.06f, 0, 0.12f, 0.12f), (0.12f, 0, 0.15f, 0.15f), (0.30f, 0.02f, 0.06f, 0.07f));
        Neck(r, C, V(0, 0.04f, -0.12f), V(0, 0.24f, -0.36f), 0.11f, 0.12f, 0.080f, 0.085f, Tone.Plate, 1.5f, 1);
        Muzzled(r, Muzzle.Bird, 1.30f);
        r.Fins(H, H, Tone.Plate, 1.6f, 1, V(0.05f, 0.11f, 0.02f), V(0.13f, 0.34f, 0.10f), V(0.10f, 0.07f, 0.08f));
        Pinions(r, 0.52f, Tone.Neon, 5);
        Talons(r, 1.45f);
        foreach (var k in new[] { 1, -1 })
        {
            r.B(C, V(0.13f * k, -0.08f, -0.08f), V(0.16f * k, -0.30f, -0.22f), 0.060f, 0.044f, Tone.Plate, 1.4f);
            r.B(C, V(0.16f * k, -0.30f, -0.22f), V(0.16f * k, -0.50f, -0.16f), 0.040f, 0.030f, Tone.Chrome, 1.2f);
            for (var i = -1; i <= 1; ++i)
                r.B(C, V(0.16f * k, -0.49f, -0.16f), V(0.16f * k + 0.06f * i, -0.60f, -0.28f), 0.020f, 0.002f, Tone.Neon, 1.4f);
        }
        Tail(r, 0.34f, 0.034f, 1.1f);
        r.B(Puppet.Tail3, V(0, -0.40f), V(0, -0.41f), 0.060f, 0.050f, Tone.Neon, 1.2f);
    }

    private static void Owl(Smith r)
    {
        Fly(r, 1.08f, 0.16f, 0.15f, 0.36f, 0.58f, 4.8f, 1.10f, 0.10f, 0.16f, 0.24f);
        Log(r, C, Smith.Ten, Tone.Plate, 1.3f, 0, 0, (0.46f, 0, 0.07f, 0.07f), (0.22f, 0, 0.20f, 0.18f), (-0.02f, 0, 0.23f, 0.20f), (-0.16f, 0.01f, 0.13f, 0.12f));
        for (var i = 0; i < 6; ++i)
            r.F(C, i % 2 == 0 ? Tone.Neon : Tone.Chrome, 1.1f, 0, V(-0.10f + 0.10f * (i % 3), -0.205f, 0.02f + 0.14f * (i / 3)), V(-0.05f + 0.10f * (i % 3), -0.210f, 0.10f + 0.14f * (i / 3)), V(-0.10f + 0.10f * (i % 3), -0.205f, 0.16f + 0.14f * (i / 3)), V(-0.15f + 0.10f * (i % 3), -0.205f, 0.10f + 0.14f * (i / 3)));
        // a face like a dish, with two moons in it
        r.Tube(H, Smith.Ten, [(V(0, 0.04f, 0.08f), 0.19f, 0.17f), (V(0, 0.04f, -0.04f), 0.25f, 0.21f), (V(0, 0.04f, -0.10f), 0.23f, 0.19f)], Tone.Plate, 1.4f, 0, 2, Lie);
        foreach (var k in new[] { 1, -1 })
        {
            Wheel(r, H, V(0.105f * k, 0.06f, -0.112f), 0.062f, 0.100f, 10, 0.05f, 1, 0, Tone.Chrome, light: 1.7f);
            r.B(H, V(0.105f * k, 0.06f, -0.112f), V(0.105f * k, 0.06f, -0.122f), 0.056f, 0.046f, Tone.Neon, 2.4f);
            r.F(H, Tone.Plate, 1.7f, 1, V(0.02f * k, 0.13f, -0.12f), V(0.30f * k, 0.36f, -0.02f), V(0.20f * k, 0.14f, -0.08f));
        }
        r.B(H, V(0, 0.02f, -0.12f), V(0, -0.09f, -0.18f), 0.034f, 0.003f, Tone.Neon, 1.6f, Smith.Blade);
        Pinions(r, 0.54f, Tone.Chrome, 6);
        Talons(r, 1.0f);
    }

    private static void Dragonfly(Smith r)
    {
        Fly(r, 1.05f, 0.30f, 0.08f, 0.40f, 0.52f, 26, 1.02f, 0.02f, tail: 0.36f);
        Log(r, C, Smith.Eight, Tone.Plate, 1.4f, 0, 0, (0.26f, 0, 0.06f, 0.06f), (0, 0.01f, 0.13f, 0.14f), (-0.22f, 0.01f, 0.07f, 0.07f));
        Log(r, Hips, Smith.Eight, Tone.Chrome, 1.3f, 0, 0, (0.25f, 0.015f, 0.052f, 0.052f), (-0.16f, 0.005f, 0.066f, 0.066f));
        r.B(H, V(0, 0, -0.04f), V(0, 0.002f, -0.042f), 0.060f, 0.060f, Tone.Chrome, 1.4f);
        r.Both(H, H, V(0.070f, 0.03f, -0.05f), V(0.078f, 0.04f, -0.05f), 0.068f, 0.062f, Tone.Neon, 1.7f);
        foreach (var (bone, i) in new[] { (Puppet.Tail1, 0), (Puppet.Tail2, 1), (Puppet.Tail3, 2) })
            for (var j = 0; j < 2; ++j)
                r.Tube(bone, Smith.Eight, [(V(0, 0.01f - 0.18f * j), 0.052f - 0.005f * i, 0.052f - 0.005f * i), (V(0, -0.16f - 0.18f * j), 0.046f - 0.005f * i, 0.046f - 0.005f * i)], j == 0 ? Tone.Plate : Tone.Neon, j == 0 ? 1.4f : 0.9f);
        foreach (var k in new[] { 1, -1 })
            r.F(Puppet.Tail3, Tone.Chrome, 1.5f, 0, V(0, -0.34f), V(0.11f * k, -0.52f), V(0.03f * k, -0.48f));
        foreach (var (inner, outer, k) in new[] { (Puppet.WingL, Puppet.Arm2L, 1), (Puppet.WingR, Puppet.Arm2R, -1) })
            foreach (var z in new[] { -0.10f, 0.16f })
            {
                r.F(inner, Tone.Neon, 0.45f, 1 | 1 << 2, V(0, 0, z), V(0.40f * k, 0, 1.6f * z - 0.05f), V(0.40f * k, 0, 1.6f * z + 0.07f), V(0.02f * k, 0, z + 0.05f));
                r.F(outer, Tone.Neon, 0.6f, 1 | 1 << 1 | 1 << 2, V(0, 0, 1.6f * z - 0.05f), V(0.44f * k, 0, 2.0f * z - 0.03f), V(0.52f * k, 0, 2.0f * z + 0.04f), V(0.40f * k, 0, 2.0f * z + 0.09f), V(0, 0, 1.6f * z + 0.07f));
                r.F(outer, Tone.Plate, 1.6f, 0, V(0.36f * k, 0.006f, 1.95f * z - 0.03f), V(0.44f * k, 0.006f, 2.0f * z - 0.03f), V(0.44f * k, 0.006f, 2.0f * z + 0.02f), V(0.36f * k, 0.006f, 1.95f * z + 0.02f));
            }
        Talons(r, 0.6f);
    }

    private static void Gunship(Smith r)
    {
        Fly(r, 1.12f, 0.46f, 0.16f, 0.40f, 0.42f, 0.9f, -0.22f, -0.02f, tail: 0.30f);
        Log(r, C, Smith.Box, Tone.Plate, 1.3f, 0, 0, (0.40f, 0.02f, 0.10f, 0.08f), (0.10f, 0.02f, 0.20f, 0.15f), (-0.26f, 0, 0.15f, 0.12f), (-0.62f, -0.04f, 0.03f, 0.03f));
        r.F(C, Tone.Neon, 1.8f, 0, V(-0.09f, 0.135f, -0.20f), V(0.09f, 0.135f, -0.20f), V(0.04f, 0.055f, -0.44f), V(-0.04f, 0.055f, -0.44f));
        foreach (var (inner, outer, k) in new[] { (Puppet.WingL, Puppet.Arm2L, 1), (Puppet.WingR, Puppet.Arm2R, -1) })
        {
            // wings that end in turning blades
            r.F(inner, Tone.Plate, 1.4f, 1 | 1 << 2, V(0, 0, -0.16f), V(0.40f * k, 0, -0.06f), V(0.40f * k, 0, 0.16f), V(0, 0, 0.24f));
            r.Tube(outer, Smith.Ten, [(V(0.20f * k, -0.05f, 0.03f), 0.24f, 0.24f), (V(0.20f * k, 0.05f, 0.03f), 0.25f, 0.25f)], Tone.Plate, 1.4f, 0, 2);
            Wheel(r, outer, V(0.20f * k, 0.060f, 0.03f), 0.03f, 0.21f, 6, 0.45f, 1, 0, flat: true, light: 0.9f);
            r.Place = (V(0.24f * k, -0.10f, 0), Quaternion.Identity, 1);
            Log(r, inner, Smith.Eight, Tone.Chrome, 1.3f, 0, 0, (0.18f, 0, 0.060f, 0.060f), (-0.34f, 0, 0.050f, 0.050f));
            r.B(inner, V(0, 0, -0.34f), V(0, 0, -0.35f), 0.036f, 0.030f, Tone.Neon, 2);
            r.Place = null;
            r.F(Hips, Tone.Plate, 1.5f, 1 << 1, V(0.04f * k, 0.04f, -0.02f), V(0.30f * k, 0.34f, 0.22f), V(0.30f * k, 0.32f, 0.34f), V(0.04f * k, 0.03f, 0.24f));
        }
        Log(r, Hips, Smith.Eight, Tone.Neon, 1.6f, 0, 0, (0.06f, 0.02f, 0.075f, 0.065f), (0.12f, 0.02f, 0.050f, 0.040f));
        r.Lose(b => b is Puppet.LegL or Puppet.LegR);
    }

    // ---------------------------------------------------------------- a face in the air, and two hands
    // the hands hang from no arm: a palm, four fingers that close, a thumb
    private static void Hands(Smith r, float hip, float face, float wide, float s, Tone tone = Tone.Plate, bool claws = false)
    {
        var p = r.P;
        (p.Rig, p.Hovers, p.Hip, p.Trunk, p.Wide, p.Fore, p.HeadUp, p.Tall) = (Rig.Idol, true, hip, face, wide, 0.24f * s, 0, 1.7f);
        var f = p.Fore;
        foreach (var (palm, fingers, thumb, k) in new[] { (Puppet.ArmL, Puppet.ForeL, Puppet.Arm2L, 1), (Puppet.ArmR, Puppet.ForeR, Puppet.Arm2R, -1) })
        {
            Log(r, palm, Smith.Box, tone, 1.4f, 0, 1, (0.10f * s, 0, 0.085f * s, 0.050f * s), (-0.02f, 0.005f, 0.135f * s, 0.060f * s), (-f, 0, 0.140f * s, 0.045f * s));
            r.F(palm, Tone.Neon, 1.4f, 0, V(0.06f * s, 0.066f * s, -0.12f * s), V(0, 0.070f * s, -0.04f * s), V(-0.06f * s, 0.066f * s, -0.12f * s), V(0, 0.064f * s, -0.20f * s));
            for (var i = 0; i < 4; ++i)
            {
                var (x, len) = ((0.066f * i - 0.099f) * s * k, (i is 0 or 3 ? 0.20f : 0.25f) * s);
                r.B(fingers, V(x, 0, 0.01f), V(1.10f * x, 0.01f * s, -0.52f * len), 0.034f * s, 0.030f * s, tone, 1.5f);
                r.B(fingers, V(1.10f * x, 0.01f * s, -0.50f * len), V(1.12f * x, -0.045f * s, -len * (claws ? 1.35f : 1)), 0.029f * s, claws ? 0.002f : 0.018f * s, claws ? Tone.Neon : Tone.Chrome, 1.3f);
            }
            r.B(thumb, V(0, 0, 0.02f), V(0, -0.01f * s, -0.12f * s), 0.036f * s, 0.030f * s, tone, 1.4f);
            r.B(thumb, V(0, -0.01f * s, -0.11f * s), V(0, -0.03f * s, -0.22f * s), 0.029f * s, claws ? 0.002f : 0.018f * s, claws ? Tone.Neon : Tone.Chrome, 1.3f);
        }
    }

    private static void EyePair(Smith r, float x0, float x1, float y0, float y1, float thick, float z0, float z1, float light = 2.3f)
        => r.Fins(H, H, Tone.Neon, light, 0, V(x0, y0, z0), V(x1, y1, z1), V(x1 - 0.02f, y1 - thick, z1), V(x0 + 0.02f, y0 - thick, z0));

    private static void StoneFace(Smith r)
    {
        Hands(r, 1.00f, 0.60f, 0.62f, 1.10f);
        // long, heavy, with a brow like a roof
        r.Tube(H, Smith.Box, [(V(0, -0.26f, 0.02f), 0.20f, 0.17f), (V(0, 0, 0), 0.27f, 0.21f), (V(0, 0.22f, 0.02f), 0.28f, 0.20f), (V(0, 0.44f, 0.06f), 0.24f, 0.15f), (V(0, 0.50f, 0.08f), 0.18f, 0.10f)], Tone.Plate, 1.2f, 0, 0);
        r.Tube(H, Smith.Box, [(V(0, 0.16f, -0.12f), 0.27f, 0.12f), (V(0, 0.25f, -0.10f), 0.29f, 0.13f)], Tone.Plate, 1.6f, 0, 1);
        r.Tube(H, Smith.Blade, [(V(0, -0.10f, -0.20f), 0.085f, 0.11f), (V(0, 0.18f, -0.16f), 0.045f, 0.07f)], Tone.Plate, 1.5f);
        EyePair(r, 0.07f, 0.23f, 0.12f, 0.14f, 0.055f, -0.215f, -0.190f);
        r.Tube(Puppet.Jaw, Smith.Box, [(V(0, -0.52f, 0.01f), 0.14f, 0.12f), (V(0, -0.44f, 0), 0.20f, 0.17f), (V(0, -0.28f, 0), 0.21f, 0.18f)], Tone.Plate, 1.3f);
        r.F(H, Tone.Neon, 1.6f, 0, V(-0.15f, -0.245f, -0.165f), V(0.15f, -0.245f, -0.165f), V(0.14f, -0.285f, -0.165f), V(-0.14f, -0.285f, -0.165f));
        foreach (var k in new[] { 1, -1 })
            r.F(H, Tone.Neon, 1.1f, 0, V(0.10f * k, 0.44f, -0.09f), V(0.13f * k, 0.44f, -0.09f), V(0.19f * k, 0.30f, -0.17f), V(0.14f * k, 0.34f, -0.15f));
    }

    private static void GreatSkull(Smith r)
    {
        Hands(r, 1.05f, 0.45f, 0.58f, 1.05f, Tone.Chrome, true);
        r.Tube(H, Smith.Ten, [(V(0, -0.16f, -0.02f), 0.20f, 0.17f), (V(0, 0, 0), 0.29f, 0.27f), (V(0, 0.20f, 0.04f), 0.33f, 0.32f), (V(0, 0.38f, 0.06f), 0.24f, 0.24f), (V(0, 0.46f, 0.07f), 0.10f, 0.10f)], Tone.Chrome, 1.2f);
        foreach (var k in new[] { 1, -1 })
        {
            r.F(H, Tone.Suit, 0.1f, 0, V(0.05f * k, 0.12f, -0.285f), V(0.22f * k, 0.18f, -0.245f), V(0.25f * k, 0.04f, -0.225f), V(0.14f * k, -0.03f, -0.255f), V(0.05f * k, 0.02f, -0.285f));
            r.B(H, V(0.145f * k, 0.075f, -0.270f), V(0.145f * k, 0.075f, -0.290f), 0.056f, 0.036f, Tone.Neon, 2.6f);
            Spike(r, H, 0.070f, Tone.Plate, 1.5f, V(0.24f * k, 0.28f, 0.02f), V(0.46f * k, 0.42f, 0.04f), V(0.56f * k, 0.70f, -0.06f), V(0.44f * k, 0.92f, -0.16f));
        }
        r.F(H, Tone.Neon, 1.6f, 0, V(0, -0.01f, -0.285f), V(0.035f, -0.09f, -0.250f), V(-0.035f, -0.09f, -0.250f));
        for (var i = -3; i <= 3; ++i)
        {
            r.B(H, V(0.048f * i, -0.15f, -0.185f + 0.006f * i * i), V(0.048f * i, -0.22f, -0.185f + 0.006f * i * i), 0.021f, 0.016f, Tone.Chrome, 1.8f, Smith.Blade);
            r.B(Puppet.Jaw, V(0.044f * i, -0.28f, -0.165f + 0.006f * i * i), V(0.044f * i, -0.225f, -0.170f + 0.006f * i * i), 0.020f, 0.012f, Tone.Chrome, 1.8f, Smith.Blade);
        }
        r.Tube(Puppet.Jaw, Smith.Rib, [(V(0, -0.40f, -0.06f), 0.10f, 0.08f), (V(0, -0.29f, -0.02f), 0.19f, 0.15f)], Tone.Chrome, 1.3f);
    }

    private static void TwoFaced(Smith r)
    {
        Hands(r, 1.05f, 0.45f, 0.60f, 0.95f, Tone.Chrome);
        // one half laughs, the other one weeps
        foreach (var k in new[] { 1, -1 })
        {
            var tone = k > 0 ? Tone.Plate : Tone.Chrome;
            r.F(H, tone, k > 0 ? 1.1f : 1.8f, 1 << 1 | 1 << 2 | 1 << 3 | 1 << 4, V(0.006f * k, 0.44f, -0.14f), V(0.26f * k, 0.38f, -0.05f), V(0.33f * k, 0.08f, 0.02f), V(0.24f * k, -0.26f, -0.03f), V(0.006f * k, -0.44f, -0.12f), V(0.006f * k, 0, -0.22f));
            if (k > 0)
            {
                r.F(H, Tone.Neon, 2.4f, 0, V(0.07f, 0.10f, -0.20f), V(0.15f, 0.19f, -0.15f), V(0.26f, 0.12f, -0.08f), V(0.15f, 0.14f, -0.16f));
                r.F(H, Tone.Neon, 2.0f, 0, V(0.01f, -0.24f, -0.20f), V(0.12f, -0.18f, -0.15f), V(0.21f, -0.06f, -0.08f), V(0.15f, -0.23f, -0.13f), V(0.01f, -0.30f, -0.18f));
            }
            else
            {
                r.F(H, Tone.Neon, 2.4f, 0, V(-0.07f, 0.17f, -0.20f), V(-0.17f, 0.10f, -0.14f), V(-0.27f, 0.04f, -0.06f), V(-0.16f, 0.06f, -0.15f));
                r.F(H, Tone.Neon, 2.0f, 0, V(-0.01f, -0.16f, -0.21f), V(-0.12f, -0.21f, -0.15f), V(-0.20f, -0.31f, -0.08f), V(-0.12f, -0.26f, -0.15f), V(-0.01f, -0.21f, -0.20f));
                r.F(H, Tone.Neon, 1.5f, 0, V(-0.16f, 0.03f, -0.155f), V(-0.13f, -0.06f, -0.165f), V(-0.16f, -0.10f, -0.155f), V(-0.19f, -0.06f, -0.145f));
            }
            // ribbons
            for (var i = 0; i < 2; ++i)
                r.F(H, i == 0 ? Tone.Neon : Tone.Plate, 0.9f, 1, V(0.28f * k, 0.26f, 0.02f), V((0.52f + 0.08f * i) * k, 0.38f - 0.30f * i, 0.08f), V((0.72f - 0.05f * i) * k, 0.18f - 0.42f * i, 0.12f), V((0.50f + 0.08f * i) * k, 0.28f - 0.32f * i, 0.09f));
        }
        r.F(H, Tone.Plate, 0.8f, 0, V(-0.28f, 0.34f, 0.04f), V(0.28f, 0.34f, 0.04f), V(0.30f, 0, 0.08f), V(0, -0.40f, 0.02f), V(-0.30f, 0, 0.08f));
    }

    private static void Pharaoh(Smith r)
    {
        Hands(r, 1.02f, 0.50f, 0.66f, 1.0f, Tone.Plate);
        r.Tube(H, Smith.Rib, [(V(0, -0.24f, -0.04f), 0.10f, 0.11f), (V(0, -0.10f, -0.02f), 0.20f, 0.18f), (V(0, 0.14f, 0), 0.22f, 0.21f), (V(0, 0.30f, 0.04f), 0.18f, 0.16f)], Tone.Chrome, 1.3f);
        // the striped cloth, the snake on the brow, the beard
        r.Tube(H, Smith.Box, [(V(0, 0.18f, 0.05f), 0.30f, 0.20f), (V(0, 0.34f, 0.05f), 0.29f, 0.22f), (V(0, 0.44f, 0.08f), 0.18f, 0.14f)], Tone.Plate, 1.4f, 0, 3);
        for (var i = 0; i < 5; ++i)
            r.Fins(H, H, i % 2 == 0 ? Tone.Plate : Tone.Neon, i % 2 == 0 ? 1.5f : 1.0f, 0, V(0.20f + 0.010f * i, 0.24f - 0.13f * i, -0.02f), V(0.36f + 0.024f * i, 0.18f - 0.13f * i, 0.04f), V(0.38f + 0.024f * i, 0.05f - 0.13f * i, 0.04f), V(0.20f + 0.010f * i, 0.12f - 0.13f * i, -0.04f));
        EyePair(r, 0.045f, 0.17f, 0.075f, 0.105f, 0.040f, -0.225f, -0.165f);
        r.Fins(H, H, Tone.Neon, 1.4f, 0, V(0.17f, 0.085f, -0.165f), V(0.23f, 0.050f, -0.110f), V(0.17f, 0.070f, -0.165f));
        r.F(H, Tone.Neon, 1.6f, 0, V(-0.065f, -0.125f, -0.195f), V(0.065f, -0.125f, -0.195f), V(0.030f, -0.150f, -0.190f), V(-0.030f, -0.150f, -0.190f));
        r.Tube(Puppet.Jaw, Smith.Blade, [(V(0, -0.24f, -0.13f), 0.040f, 0.040f), (V(0, -0.52f, -0.17f), 0.060f, 0.055f), (V(0, -0.56f, -0.17f), 0.030f, 0.030f)], Tone.Neon, 1.0f);
        Spike(r, H, 0.044f, Tone.Neon, 1.6f, V(0, 0.32f, -0.19f), V(0, 0.44f, -0.30f), V(0, 0.60f, -0.24f), V(0, 0.64f, -0.34f));
        Wheel(r, Puppet.Off, V(0, 0.10f, 0.26f), 0.56f, 0.60f, 24, 0.20f, 3, 0.10f);
    }

    private static void WarMask(Smith r)
    {
        Hands(r, 1.05f, 0.42f, 0.60f, 1.05f, Tone.Plate, true);
        r.Tube(H, Smith.Rib, [(V(0, -0.14f, -0.02f), 0.22f, 0.20f), (V(0, 0.06f, 0), 0.27f, 0.24f), (V(0, 0.24f, 0.03f), 0.25f, 0.22f), (V(0, 0.36f, 0.06f), 0.13f, 0.12f)], Tone.Plate, 1.2f);
        r.Fins(H, H, Tone.Plate, 1.9f, 1, V(0.02f, 0.10f, -0.285f), V(0.24f, 0.27f, -0.20f), V(0.27f, 0.17f, -0.17f), V(0.05f, 0.04f, -0.285f));
        EyePair(r, 0.05f, 0.20f, 0.045f, 0.120f, 0.055f, -0.275f, -0.225f, 2.6f);
        r.Tube(H, Smith.Blade, [(V(0, -0.12f, -0.23f), 0.060f, 0.080f), (V(0, 0.06f, -0.22f), 0.025f, 0.050f)], Tone.Chrome, 1.6f);
        // a mouth full of teeth, tusks, a beard like smoke
        r.F(H, Tone.Suit, 0.1f, 0, V(-0.18f, -0.14f, -0.210f), V(0.18f, -0.14f, -0.210f), V(0.15f, -0.26f, -0.190f), V(-0.15f, -0.26f, -0.190f));
        for (var i = -2; i <= 2; ++i)
            r.B(H, V(0.060f * i, -0.135f, -0.225f + 0.01f * i * i), V(0.060f * i, -0.21f, -0.220f + 0.01f * i * i), 0.025f, 0.003f, Tone.Chrome, 1.8f, Smith.Blade);
        r.Tube(Puppet.Jaw, Smith.Rib, [(V(0, -0.34f, -0.05f), 0.14f, 0.12f), (V(0, -0.24f, -0.02f), 0.21f, 0.18f)], Tone.Plate, 1.5f, 0, 2);
        r.Both(Puppet.Jaw, Puppet.Jaw, V(0.13f, -0.25f, -0.19f), V(0.16f, -0.02f, -0.27f), 0.034f, 0.003f, Tone.Neon, 1.6f);
        Horns(r, H, 0.075f, Tone.Chrome, 1.4f, V(0.15f, 0.30f, 0), V(0.32f, 0.46f, 0.02f), V(0.36f, 0.72f, -0.08f));
        for (var i = 0; i < 11; ++i)
        {
            var a = MathF.PI * (0.14f + 0.72f * i / 10) + MathF.PI;
            var (s, c) = (MathF.Sin(a), MathF.Cos(a));
            r.F(H, i % 2 == 0 ? Tone.Plate : Tone.Neon, i % 2 == 0 ? 1.4f : 0.9f, 1, V(0.22f * c + 0.04f * s, -0.06f + 0.24f * s, 0.04f), V(0.46f * c, -0.06f + 0.52f * s, 0.14f), V(0.22f * c - 0.04f * s, -0.06f + 0.24f * s, 0.05f));
        }
    }

    private static void MoonFace(Smith r)
    {
        Hands(r, 1.05f, 0.45f, 0.64f, 0.90f, Tone.Chrome);
        // a crescent with a face on its inner side
        const int n = 12;
        for (var i = 0; i < n; ++i)
        {
            Vector3 P(int j, bool out_)
            {
                var a = MathF.PI * (-0.72f + 1.44f * j / n) - MathF.PI / 2;
                var (s, c) = MathF.SinCos(a);
                return out_ ? V(0.12f + 0.52f * s, 0.05f + 0.52f * c, 0.02f) : V(0.21f + 0.40f * s * 0.86f, 0.05f + 0.445f * c, -0.06f);
            }
            r.F(H, i % 4 == 1 ? Tone.Chrome : Tone.Plate, i % 4 == 1 ? 1.8f : 1.5f, 1, P(i, true), P(i + 1, true), P(i + 1, false), P(i, false));
        }
        r.F(H, Tone.Neon, 2.4f, 0, V(-0.26f, 0.20f, -0.06f), V(-0.17f, 0.24f, -0.08f), V(-0.13f, 0.19f, -0.08f), V(-0.20f, 0.17f, -0.07f));
        r.F(H, Tone.Neon, 1.8f, 0, V(-0.13f, 0.08f, -0.08f), V(-0.02f, 0, -0.12f), V(-0.14f, -0.02f, -0.08f));
        r.F(Puppet.Jaw, Tone.Neon, 1.8f, 0, V(-0.22f, -0.10f, -0.07f), V(-0.06f, -0.14f, -0.09f), V(-0.12f, -0.18f, -0.08f));
        // stars on threads
        for (var i = 0; i < 4; ++i)
        {
            var at = V(0.02f + 0.16f * i, -0.10f - 0.17f * (i % 2) - 0.05f * i, -0.02f);
            r.B(H, V(at.X, 0.40f - 0.05f * i, 0), at, 0.004f, 0.004f, Tone.Chrome, 1.5f);
            r.F(H, Tone.Neon, 1.8f, 0, at + V(0, 0.08f), at + V(0.022f, 0.022f), at + V(0.08f, 0), at + V(0.022f, -0.022f), at + V(0, -0.08f), at + V(-0.022f, -0.022f), at + V(-0.08f, 0), at + V(-0.022f, 0.022f));
        }
    }

    private static void ScreenFace(Smith r)
    {
        Hands(r, 1.05f, 0.45f, 0.68f, 1.0f, Tone.Chrome);
        r.Tube(H, Smith.Box, [(V(0, -0.36f, 0.05f), 0.40f, 0.14f), (V(0, -0.30f, 0.02f), 0.46f, 0.18f), (V(0, 0.32f, 0.02f), 0.46f, 0.18f), (V(0, 0.38f, 0.05f), 0.40f, 0.14f)], Tone.Plate, 1.2f, 0, 6);
        r.F(H, Tone.Neon, 0.30f, 0, V(-0.38f, -0.26f, -0.165f), V(-0.38f, 0.28f, -0.165f), V(0.38f, 0.28f, -0.165f), V(0.38f, -0.26f, -0.165f));
        // two crosses for eyes, a line that jumps for a mouth
        foreach (var k in new[] { 1, -1 })
            foreach (var d in new[] { 1, -1 })
                r.F(H, Tone.Neon, 2.4f, 0, V(0.19f * k - 0.085f, 0.13f - 0.085f * d - 0.018f, -0.175f), V(0.19f * k - 0.085f, 0.13f - 0.085f * d + 0.018f, -0.175f), V(0.19f * k + 0.085f, 0.13f + 0.085f * d + 0.018f, -0.175f), V(0.19f * k + 0.085f, 0.13f + 0.085f * d - 0.018f, -0.175f));
        ReadOnlySpan<float> line = [0, 0, 0.09f, -0.09f, 0.05f, 0, 0];
        for (var i = 0; i < 6; ++i)
            r.F(H, Tone.Neon, 2, 0, V(-0.27f + 0.09f * i, -0.13f + line[i] - 0.014f, -0.175f), V(-0.27f + 0.09f * i, -0.13f + line[i] + 0.014f, -0.175f), V(-0.18f + 0.09f * i, -0.13f + line[i + 1] + 0.014f, -0.175f), V(-0.18f + 0.09f * i, -0.13f + line[i + 1] - 0.014f, -0.175f));
        r.Both(H, H, V(0.10f, 0.38f, 0.05f), V(0.32f, 0.78f, 0.08f), 0.014f, 0.010f, Tone.Chrome, 1.6f);
        r.Both(H, H, V(0.32f, 0.78f, 0.08f), V(0.322f, 0.79f, 0.08f), 0.036f, 0.036f, Tone.Neon, 2);
        for (var i = 0; i < 5; ++i)
            Spike(r, H, 0.026f, i % 2 == 0 ? Tone.Suit : Tone.Chrome, 1.5f, V(0.15f * (i - 2), -0.36f, 0.06f), V(0.18f * (i - 2) + 0.04f, -0.56f, 0.12f), V(0.14f * (i - 2), -0.80f + 0.05f * Math.Abs(i - 2), 0.06f));
    }

    // ---------------------------------------------------------------- machines, and things that should not move
    private static void Hang(Smith r, float hip = 1.05f)
    {
        var p = r.P;
        (p.Rig, p.Hovers, p.Tall, p.Hip) = (Rig.Machine, true, 1.9f, hip);
    }

    private static void Obelisk(Smith r)
    {
        Hang(r, 1.0f);
        r.Tube(C, Smith.Blade, [(V(0, -0.72f), 0.02f, 0.02f), (V(0, -0.44f), 0.24f, 0.24f), (V(0, -0.36f), 0.24f, 0.24f)], Tone.Plate, 1.2f, 0, 4);
        r.Tube(C, Smith.Blade, [(V(0, -0.30f), 0.27f, 0.27f), (V(0, 0.62f), 0.17f, 0.17f), (V(0, 0.86f), 0.005f, 0.005f)], Tone.Plate, 1.3f, 5, 3);
        for (var i = 0; i < 4; ++i)
            foreach (var k in new[] { 1, -1 })
                r.F(C, Tone.Neon, 1.8f, 0, V(0.06f * k, -0.14f + 0.18f * i, -0.215f + 0.02f * i), V(0.15f * k, -0.14f + 0.18f * i, -0.125f + 0.02f * i), V(0.13f * k, -0.06f + 0.18f * i, -0.135f + 0.02f * i), V(0.09f * k, -0.08f + 0.18f * i, -0.18f + 0.02f * i));
        for (var i = 0; i < 6; ++i)
        {
            var o = Around(default, i / 6f, 0.56f, i % 2 == 0 ? 0.10f : -0.16f);
            r.Tube(Puppet.Loose, Smith.Box, [(o - V(0, 0.13f), 0.060f, 0.050f), (o + V(0, 0.13f), 0.060f, 0.050f)], i % 2 == 0 ? Tone.Chrome : Tone.Neon, i % 2 == 0 ? 1.4f : 1.0f, 0, 3);
        }
    }

    private static void Clock(Smith r)
    {
        Hang(r);
        // a dial, two hands that go their own ways, a pendulum
        r.Tube(H, Smith.Ten, [(V(0, 0.08f, 0.10f), 0.42f, 0.42f), (V(0, 0.08f, 0.02f), 0.50f, 0.50f), (V(0, 0.08f, -0.07f), 0.47f, 0.47f)], Tone.Plate, 1.2f, 0, 2, Lie);
        for (var i = 0; i < 12; ++i)
        {
            var (s, c) = MathF.SinCos(MathF.Tau * i / 12);
            var (o, n) = (V(s, c), V(c, -s) * (i % 3 == 0 ? 0.022f : 0.011f));
            var at = V(0, 0.08f, -0.085f);
            r.F(H, i % 3 == 0 ? Tone.Neon : Tone.Chrome, 1.9f, 0, at + 0.33f * o - n, at + 0.42f * o - n, at + 0.42f * o + n, at + 0.33f * o + n);
        }
        Vector3 D(float a, float far, float side) { var (s, c) = MathF.SinCos(a); return V(far * s + side * c, 0.08f + far * c - side * s, -0.10f); }
        r.F(H, Tone.Neon, 2.3f, 0, D(0.9f, -0.06f, 0), D(0.9f, 0.10f, -0.035f), D(0.9f, 0.36f, 0), D(0.9f, 0.10f, 0.035f));
        r.F(H, Tone.Neon, 2.3f, 0, D(-0.7f, -0.05f, 0), D(-0.7f, 0.08f, -0.042f), D(-0.7f, 0.25f, 0), D(-0.7f, 0.08f, 0.042f));
        r.B(H, V(0, 0.08f, -0.10f), V(0, 0.08f, -0.112f), 0.040f, 0.034f, Tone.Chrome, 1.9f);
        r.B(H, V(0, -0.38f, 0), V(0, -0.80f, 0), 0.012f, 0.012f, Tone.Chrome, 1.5f);
        r.Tube(H, Smith.Eight, [(V(0, -0.84f, 0.02f), 0.11f, 0.11f), (V(0, -0.84f, -0.02f), 0.11f, 0.11f)], Tone.Neon, 1.3f, 0, 0, Lie);
        // toothed wheels beside it
        Wheel(r, Puppet.Off, V(0, 0.08f, 0.16f), 0.52f, 0.60f, 16, 0.42f, 4, 0.08f);
        r.B(H, V(0, 0.60f, 0.02f), V(0, 0.80f, 0.02f), 0.110f, 0.006f, Tone.Plate, 1.5f);
    }

    private static void Bell(Smith r)
    {
        Hang(r, 1.02f);
        r.Tube(H, Smith.Ten, [(V(0, -0.46f), 0.48f, 0.48f), (V(0, -0.36f), 0.41f, 0.41f), (V(0, 0), 0.32f, 0.32f), (V(0, 0.28f), 0.26f, 0.26f), (V(0, 0.42f), 0.10f, 0.10f)], Tone.Plate, 1.3f, 0, 3);
        r.Tube(H, Smith.Eight, [(V(0, 0.54f, -0.03f), 0.12f, 0.12f), (V(0, 0.54f, 0.03f), 0.12f, 0.12f)], Tone.Chrome, 1.4f, 0, 3, Lie);
        // the clapper is a tongue, and it has a face
        r.Tube(Puppet.Loose, Smith.Eight, [(V(0, -0.70f), 0.05f, 0.05f), (V(0, -0.62f), 0.13f, 0.13f), (V(0, -0.52f), 0.09f, 0.09f), (V(0, -0.36f), 0.04f, 0.04f)], Tone.Neon, 1.3f);
        r.Fins(H, H, Tone.Neon, 2.4f, 0, V(0.05f, 0.03f, -0.325f), V(0.20f, 0.10f, -0.255f), V(0.20f, 0.02f, -0.265f), V(0.07f, -0.03f, -0.330f));
        r.F(H, Tone.Neon, 2.0f, 0, V(-0.16f, -0.12f, -0.310f), V(0, -0.17f, -0.365f), V(0.16f, -0.12f, -0.310f), V(0.10f, -0.24f, -0.350f), V(0, -0.27f, -0.375f), V(-0.10f, -0.24f, -0.350f));
        for (var i = 0; i < 2; ++i)
            r.Tube(H, Smith.Ten, [(V(0, 0.17f + 0.07f * i), 0.29f - 0.012f * i, 0.29f - 0.012f * i), (V(0, 0.20f + 0.07f * i), 0.285f - 0.012f * i, 0.285f - 0.012f * i)], Tone.Neon, 0.9f);
        foreach (var k in new[] { 1, -1 })
            for (var i = 0; i < 4; ++i)
                r.F(H, i % 2 == 0 ? Tone.Chrome : Tone.Neon, 1.4f, 0, V((0.14f + 0.12f * i) * k, 0.56f + 0.07f * i, 0), V((0.24f + 0.12f * i) * k, 0.60f + 0.07f * i, 0), V((0.25f + 0.12f * i) * k, 0.67f + 0.07f * i, 0), V((0.15f + 0.12f * i) * k, 0.63f + 0.07f * i, 0));
    }

    private static void Gyroscope(Smith r)
    {
        Hang(r);
        r.B(H, V(0, 0), V(0, 0.004f), 0.200f, 0.200f, Tone.Plate, 1.4f, Smith.Ten);
        r.B(H, V(0, 0, -0.17f), V(0, 0, -0.19f), 0.100f, 0.074f, Tone.Neon, 2.4f);
        Wheel(r, Puppet.Off, default, 0.34f, 0.40f, 16, 0.04f, 4, 0.05f);
        Wheel(r, Puppet.Loose, default, 0.48f, 0.55f, 18, 0.04f, 6, 0.07f, flat: true);
        Wheel(r, C, default, 0.62f, 0.69f, 20, 0.04f, 5, 0.06f);
        r.B(H, V(0, 0.20f), V(0, 0.92f), 0.030f, 0.004f, Tone.Chrome, 1.5f);
        r.B(H, V(0, -0.20f), V(0, -0.88f), 0.030f, 0.004f, Tone.Chrome, 1.5f);
    }

    private static void LivingSword(Smith r)
    {
        Hang(r, 1.12f);
        // point down, an eye in the guard
        r.Tube(H, Smith.Blade, [(V(0, -1.00f), 0.004f, 0.004f), (V(0, -0.74f), 0.120f, 0.030f), (V(0, 0.16f), 0.150f, 0.045f)], Tone.Neon, 1.1f);
        r.Tube(H, Smith.Blade, [(V(0, -0.66f, 0.01f), 0.030f, 0.046f), (V(0, 0.18f, 0.01f), 0.060f, 0.070f)], Tone.Plate, 1.6f);
        Horns(r, H, 0.090f, Tone.Plate, 1.4f, V(0.06f, 0.22f, 0), V(0.34f, 0.26f, 0), V(0.52f, 0.10f, 0), V(0.54f, -0.12f, 0));
        Horns(r, H, 0.050f, Tone.Chrome, 1.5f, V(0.12f, 0.28f, 0), V(0.32f, 0.44f, 0), V(0.36f, 0.62f, 0));
        r.B(H, V(0, 0.24f, -0.01f), V(0, 0.241f, -0.01f), 0.140f, 0.140f, Tone.Chrome, 1.3f);
        r.B(H, V(0, 0.24f, -0.125f), V(0, 0.24f, -0.145f), 0.080f, 0.060f, Tone.Neon, 2.6f);
        r.B(H, V(0, 0.34f), V(0, 0.72f), 0.040f, 0.036f, Tone.Suit, 1.8f);
        r.B(H, V(0, 0.76f), V(0, 0.77f), 0.070f, 0.070f, Tone.Neon, 1.5f);
        for (var i = 0; i < 4; ++i)
        {
            // smaller ones circle it
            var o = Around(default, i / 4f, 0.66f, 0);
            r.Tube(Puppet.Loose, Smith.Blade, [(o - V(0, 0.34f), 0.002f, 0.002f), (o - V(0, 0.22f), 0.030f, 0.030f), (o + V(0, 0.10f), 0.034f, 0.034f)], Tone.Neon, 1);
            r.Tube(Puppet.Loose, Smith.Blade, [(o + V(0, 0.10f), 0.090f, 0.030f), (o + V(0, 0.13f), 0.080f, 0.026f)], Tone.Chrome, 1.5f);
            r.B(Puppet.Loose, o + V(0, 0.13f), o + V(0, 0.28f), 0.016f, 0.016f, Tone.Plate, 1.5f);
        }
    }

    private static void Lantern(Smith r)
    {
        Hang(r, 1.02f);
        r.Tube(H, Smith.Eight, [(V(0, 0.30f), 0.38f, 0.38f), (V(0, 0.38f), 0.35f, 0.35f), (V(0, 0.54f), 0.13f, 0.13f), (V(0, 0.60f), 0.06f, 0.06f)], Tone.Plate, 1.4f, 0, 1);
        r.Tube(H, Smith.Eight, [(V(0, -0.50f), 0.14f, 0.14f), (V(0, -0.40f), 0.30f, 0.30f), (V(0, -0.32f), 0.32f, 0.32f)], Tone.Plate, 1.3f, 0, 4);
        for (var i = 0; i < 6; ++i)
        {
            var (s, c) = MathF.SinCos(MathF.Tau * (i + 0.5f) / 6);
            r.B(H, V(0.27f * s, -0.32f, 0.27f * c), V(0.31f * s, 0.30f, 0.31f * c), 0.022f, 0.022f, Tone.Chrome, 1.4f);
        }
        // a flame that looks at you
        for (var i = 0; i < 5; ++i)
        {
            var (s, c) = MathF.SinCos(MathF.Tau * i / 5);
            r.Tube(C, Smith.Blade, [(V(0.07f * s, -0.28f, 0.07f * c), 0.050f, 0.050f), (V(0.12f * s, -0.08f, 0.12f * c), 0.075f, 0.075f), (V(0.03f * s, 0.26f - 0.06f * (i % 2), 0.03f * c), 0.003f, 0.003f)], Tone.Neon, i % 2 == 0 ? 1.7f : 1.2f);
        }
        r.Fins(H, H, Tone.Suit, 0.1f, 0, V(0.03f, -0.02f, -0.22f), V(0.13f, 0.05f, -0.20f), V(0.11f, -0.05f, -0.21f));
        r.Tube(H, Smith.Eight, [(V(0, 0.70f, -0.015f), 0.11f, 0.11f), (V(0, 0.70f, 0.015f), 0.11f, 0.11f)], Tone.Chrome, 1.4f, 0, 3, Lie);
        for (var i = 0; i < 4; ++i)
        {
            var o = Around(default, i / 4f, 0.60f, -0.10f + 0.16f * (i % 2));
            r.Tube(Puppet.Loose, Smith.Blade, [(o - V(0, 0.06f), 0.034f, 0.034f), (o + V(0, 0.13f), 0.003f, 0.003f)], Tone.Neon, 1.6f);
        }
        for (var i = 0; i < 3; ++i)
            r.B(H, V(0.09f * (i - 1), -0.48f, 0), V(0.11f * (i - 1), -0.78f + 0.08f * Math.Abs(i - 1), 0), 0.020f, 0.004f, i == 1 ? Tone.Neon : Tone.Chrome, 1.4f);
    }

    private static void Star(Smith r)
    {
        Hang(r);
        r.B(H, V(0, 0), V(0, 0.004f), 0.220f, 0.220f, Tone.Chrome, 1.3f, Smith.Eight);
        r.B(H, V(0, 0, -0.19f), V(0, 0, -0.21f), 0.110f, 0.080f, Tone.Neon, 2.5f);
        for (var i = 0; i < 14; ++i)
        {
            // spikes in all directions, as even as fourteen can be
            var y = 1 - 2 * (i + 0.5f) / 14;
            var (s, c) = MathF.SinCos(2.39996f * i);
            var d = V(MathF.Sqrt(1 - y * y) * s, y, MathF.Sqrt(1 - y * y) * c);
            r.B(C, 0.16f * d, (i % 2 == 0 ? 0.80f : 0.56f) * d, i % 2 == 0 ? 0.080f : 0.066f, 0.002f, i % 2 == 0 ? Tone.Plate : Tone.Neon, i % 2 == 0 ? 1.5f : 1.1f, Smith.Blade);
        }
    }

    private static void Mirror(Smith r)
    {
        Hang(r, 1.08f);
        // an oval frame, a glass, and somebody in it who is not you
        const int n = 16;
        for (var i = 0; i < n; ++i)
        {
            var ((s0, c0), (s1, c1)) = (MathF.SinCos(MathF.Tau * i / n), MathF.SinCos(MathF.Tau * (i + 1) / n));
            var k = i % 4 == 0 ? 1.22f : 1.0f;
            r.F(H, i % 4 == 0 ? Tone.Neon : Tone.Plate, 1.4f, 1 << 1, V(0.34f * s0, 0.58f * c0, -0.05f), V(0.44f * s0 * k, 0.70f * c0 * k, 0.02f), V(0.44f * s1, 0.70f * c1, 0.02f), V(0.34f * s1, 0.58f * c1, -0.05f));
        }
        r.F(H, Tone.Chrome, 1.7f, 0, [.. Enumerable.Range(0, 12).Select(i => { var (s, c) = MathF.SinCos(MathF.Tau * i / 12); return V(0.34f * s, 0.58f * c, -0.03f); })]);
        r.F(H, Tone.Suit, 0.1f, 0, V(0, 0.32f, -0.05f), V(0.10f, 0.22f, -0.05f), V(0.08f, 0.06f, -0.05f), V(0.22f, -0.06f, -0.05f), V(0.24f, -0.40f, -0.05f), V(-0.24f, -0.40f, -0.05f), V(-0.22f, -0.06f, -0.05f), V(-0.08f, 0.06f, -0.05f), V(-0.10f, 0.22f, -0.05f));
        r.Fins(H, H, Tone.Neon, 2.8f, 0, V(0.015f, 0.18f, -0.065f), V(0.080f, 0.22f, -0.065f), V(0.065f, 0.16f, -0.065f));
        r.F(H, Tone.Neon, 1.1f, 0, V(-0.28f, 0.30f, -0.055f), V(-0.25f, 0.34f, -0.055f), V(-0.12f, -0.52f, -0.055f), V(-0.15f, -0.52f, -0.055f));
        for (var i = 0; i < 6; ++i)
        {
            var o = Around(default, i / 6f, 0.68f, 0.22f * (i % 3 - 1));
            r.F(Puppet.Loose, i % 2 == 0 ? Tone.Neon : Tone.Chrome, 1.4f, 0, o + V(0, 0.16f), o + V(0.07f, 0.02f, 0.02f), o + V(0.01f, -0.13f), o + V(-0.06f, -0.02f, 0.02f));
        }
    }

    private static void Gate(Smith r)
    {
        Hang(r, 1.10f);
        // a ring that stands open, and what looks out of it
        const int n = 14;
        for (var i = 0; i < n; ++i)
        {
            var ((s0, c0), (s1, c1)) = (MathF.SinCos(MathF.Tau * i / n), MathF.SinCos(MathF.Tau * (i + 0.86f) / n));
            foreach (var z in new[] { -0.07f, 0.07f })
                r.F(H, i % 7 == 0 ? Tone.Neon : Tone.Plate, z < 0 ? 1.5f : 1.0f, 1, V(0.56f * s0, 0.56f * c0, z), V(0.72f * s0, 0.72f * c0, z), V(0.72f * s1, 0.72f * c1, z), V(0.56f * s1, 0.56f * c1, z));
            r.F(H, Tone.Chrome, 1.2f, 0, V(0.72f * s0, 0.72f * c0, -0.07f), V(0.72f * s0, 0.72f * c0, 0.07f), V(0.72f * s1, 0.72f * c1, 0.07f), V(0.72f * s1, 0.72f * c1, -0.07f));
        }
        Wheel(r, Puppet.Off, default, 0.40f, 0.44f, 9, 0.35f, 1, 0, light: 0.9f);
        Wheel(r, C, default, 0.26f, 0.30f, 7, 0.35f, 1, 0, light: 1.2f);
        r.B(Puppet.Head, V(0, 0, 0), V(0, 0, -0.02f), 0.130f, 0.110f, Tone.Neon, 1.8f);
        r.F(H, Tone.Suit, 0.1f, 0, V(0, 0.11f, -0.15f), V(0.028f, 0, -0.155f), V(0, -0.11f, -0.15f), V(-0.028f, 0, -0.155f));
        foreach (var a in new[] { 0f, 2.094f, -2.094f })
        {
            var (s, c) = MathF.SinCos(a);
            r.B(H, V(0.70f * s, 0.70f * c, 0), V(0.98f * s, 0.98f * c, 0), 0.080f, 0.004f, Tone.Plate, 1.5f, Smith.Blade);
        }
    }

    private static void Satellite(Smith r)
    {
        Hang(r, 1.10f);
        r.Tube(H, Smith.Eight, [(V(0, -0.30f), 0.16f, 0.16f), (V(0, -0.24f), 0.21f, 0.21f), (V(0, 0.22f), 0.21f, 0.21f), (V(0, 0.28f), 0.14f, 0.14f)], Tone.Plate, 1.3f, 0, 6);
        foreach (var k in new[] { 1, -1 })
        {
            // panels, dark with a net of light
            r.B(H, V(0.20f * k, 0, 0), V(0.38f * k, 0, 0), 0.026f, 0.026f, Tone.Chrome, 1.4f);
            for (var i = 0; i < 3; ++i)
            {
                var x = (0.38f + 0.21f * i) * k;
                r.F(H, Tone.Plate, 1.2f + 0.2f * i, 15, V(x, -0.24f, -0.02f), V(x, 0.24f, 0.02f), V(x + 0.19f * k, 0.24f, 0.02f), V(x + 0.19f * k, -0.24f, -0.02f));
                r.F(H, Tone.Neon, 1, 0, V(x, -0.012f, -0.01f), V(x, 0.012f, -0.01f), V(x + 0.19f * k, 0.012f, -0.01f), V(x + 0.19f * k, -0.012f, -0.01f));
            }
        }
        // a dish, and the cannon under it
        r.Tube(H, Smith.Ten, [(V(0, 0.42f, -0.02f), 0.06f, 0.06f), (V(0, 0.50f, -0.10f), 0.24f, 0.24f), (V(0, 0.53f, -0.13f), 0.27f, 0.27f)], Tone.Chrome, 1.4f, 0, 4, Turned(-0.75f));
        Spike(r, H, 0.012f, Tone.Neon, 1.7f, V(0, 0.45f, -0.04f), V(0, 0.66f, -0.28f));
        r.B(H, V(0, 0.26f), V(0, 0.44f), 0.030f, 0.030f, Tone.Chrome, 1.4f);
        r.Tube(H, Smith.Eight, [(V(0, -0.30f), 0.10f, 0.10f), (V(0, -0.62f), 0.075f, 0.075f), (V(0, -0.66f), 0.105f, 0.105f)], Tone.Chrome, 1.3f, 0, 4);
        r.B(H, V(0, -0.67f), V(0, -0.69f), 0.075f, 0.060f, Tone.Neon, 2.2f);
        r.B(H, V(0, 0, -0.20f), V(0, 0, -0.215f), 0.095f, 0.070f, Tone.Neon, 2.4f);
    }

    private static void Drill(Smith r)
    {
        Hang(r, 1.15f);
        r.Tube(H, Smith.Eight, [(V(0, 0.10f), 0.36f, 0.36f), (V(0, 0.22f), 0.40f, 0.40f), (V(0, 0.42f), 0.34f, 0.34f), (V(0, 0.54f), 0.16f, 0.16f)], Tone.Plate, 1.3f, 0, 3);
        for (var i = 0; i < 5; ++i)
            r.Tube(C, Smith.Five, [(V(0, 0.10f - 0.21f * i), 0.32f - 0.062f * i, 0.32f - 0.062f * i), (V(0, -0.09f - 0.21f * i), 0.24f - 0.056f * i, 0.24f - 0.056f * i)], i % 2 == 0 ? Tone.Chrome : Tone.Neon, i % 2 == 0 ? 1.4f : 0.9f, i % 2 == 0 ? 0x15 : 0);
        r.B(C, V(0, -0.94f), V(0, -1.08f), 0.034f, 0.002f, Tone.Neon, 1.6f);
        r.Band(H, 0.27f, 0.33f, 0.405f, 0.405f, 0, -0.16f, 0.16f, 5, 0, Tone.Neon, 2.2f);
        foreach (var k in new[] { 1, -1 })
        {
            r.Tube(H, Smith.Box, [(V(0.46f * k, 0.12f, 0), 0.060f, 0.11f), (V(0.50f * k, 0.34f, 0), 0.090f, 0.14f), (V(0.48f * k, 0.54f, 0), 0.050f, 0.09f)], Tone.Plate, 1.5f, 0, 2);
            r.B(H, V(0.47f * k, 0.13f, 0), V(0.46f * k, -0.10f, 0), 0.054f, 0.003f, Tone.Neon, 1.4f);
            r.B(H, V(0.30f * k, 0.30f, 0), V(0.46f * k, 0.32f, 0), 0.044f, 0.044f, Tone.Chrome, 1.3f);
        }
    }

    private static void Sarcophagus(Smith r)
    {
        Hang(r, 1.05f);
        Vector2[] cut = Smith.Box;
        r.Tube(H, cut, [(V(0, -0.86f, 0.06f), 0.16f, 0.11f), (V(0, -0.70f, 0.05f), 0.20f, 0.13f), (V(0, 0.26f, 0.05f), 0.32f, 0.17f), (V(0, 0.44f, 0.05f), 0.24f, 0.15f), (V(0, 0.80f, 0.06f), 0.19f, 0.12f)], Tone.Plate, 1.2f, 1 << 1 | 1 << 6, 0);
        // the lid is ajar; bandages come out of it
        r.Place = (V(0.10f, 0, -0.13f), Turned(0, -0.35f, 0.06f), 1);
        r.Tube(H, cut, [(V(0, -0.82f, 0), 0.15f, 0.045f), (V(0, 0.26f, 0), 0.30f, 0.065f), (V(0, 0.42f, 0), 0.23f, 0.060f), (V(0, 0.76f, 0), 0.17f, 0.045f)], Tone.Plate, 1.6f, 0, 2);
        r.Fins(H, H, Tone.Neon, 2.2f, 0, V(0.03f, 0.58f, -0.066f), V(0.12f, 0.61f, -0.062f), V(0.11f, 0.57f, -0.062f), V(0.04f, 0.545f, -0.066f));
        r.F(H, Tone.Neon, 1.3f, 0, V(0, 0.52f, -0.066f), V(0.03f, 0.40f, -0.070f), V(0, -0.60f, -0.066f), V(-0.03f, 0.40f, -0.070f));
        for (var i = 0; i < 3; ++i)
            r.F(H, Tone.Neon, 1.1f, 0, V(-0.22f + 0.02f * i, 0.20f - 0.17f * i, -0.072f), V(0.22f - 0.02f * i, 0.20f - 0.17f * i, -0.072f), V(0.21f - 0.02f * i, 0.16f - 0.17f * i, -0.072f), V(-0.21f + 0.02f * i, 0.16f - 0.17f * i, -0.072f));
        r.Place = null;
        foreach (var (arm, fore, k) in new[] { (Puppet.ArmL, Puppet.ForeL, 1), (Puppet.ArmR, Puppet.ForeR, -1), (Puppet.Arm2L, Puppet.Fore2L, 1), (Puppet.Arm2R, Puppet.Fore2R, -1) })
        {
            r.F(arm, Tone.Chrome, 1.5f, 1, V(-0.03f, 0.04f), V(0.03f, 0.04f), V(0.05f * k + 0.035f, -0.44f), V(0.05f * k - 0.035f, -0.44f));
            r.F(fore, Tone.Chrome, 1.7f, 0, V(-0.035f, 0), V(0.035f, 0), V(0.05f, -0.24f, 0.04f), V(0.01f, -0.46f), V(-0.02f, -0.24f, 0.04f));
        }
        (r.P.Hands, r.P.Upper, r.P.Fore, r.P.Wide, r.P.Trunk) = (4, 0.44f, 0.44f, 0.26f, 0.20f);
    }

    // ---------------------------------------------------------------- with too many arms
    private static void Arms(Smith r, float hip, float up, float wide, float upper, float fore, float droop, bool hovers, float thick, Tone tone = Tone.Plate, bool tips = true, bool cups = false)
    {
        var p = r.P;
        (p.Rig, p.Hip, p.HeadUp, p.Wide, p.Upper, p.Fore, p.Droop, p.Hovers, p.Tall) = (Rig.Kraken, hip, up, wide, upper, fore, droop, hovers, 1.6f);
        foreach (var (u, l, i) in new[] { (Puppet.ArmL, Puppet.ForeL, 0), (Puppet.ArmR, Puppet.ForeR, 1), (Puppet.Arm2L, Puppet.Fore2L, 2), (Puppet.Arm2R, Puppet.Fore2R, 3), (Puppet.LegL, Puppet.ShinL, 4), (Puppet.LegR, Puppet.ShinR, 5) })
        {
            r.Tube(u, Smith.Limb, [(V(0, 0.04f), 1.05f * thick, 1.05f * thick), (V(0, -0.5f * upper), 0.92f * thick, 0.92f * thick), (V(0, -upper), 0.74f * thick, 0.74f * thick)], tone, 1.25f, 1);
            r.Tube(l, Smith.Limb, [(V(0, 0.01f), 0.74f * thick, 0.74f * thick), (V(0, -0.5f * fore), 0.50f * thick, 0.50f * thick), (V(0, -fore), 0.05f * thick, 0.05f * thick)], tips && i % 2 == 0 ? Tone.Neon : Tone.Chrome, tips && i % 2 == 0 ? 0.9f : 1.3f, 1);
            if (cups)
                for (var j = 0; j < 3; ++j)
                    r.B(j < 2 ? u : l, V(0, -0.14f - 0.20f * j % 0.34f, 0.8f * thick), V(0, -0.14f - 0.20f * j % 0.34f, 0.95f * thick), 0.034f, 0.026f, Tone.Neon, 1.5f);
        }
    }

    private static void Squid(Smith r)
    {
        Arms(r, 0.52f, 0.12f, 0.15f, 0.40f, 0.46f, 0, false, 0.070f, cups: true);
        r.Tube(H, Smith.Eight, [(V(0, -0.10f), 0.15f, 0.15f), (V(0, 0.08f), 0.24f, 0.22f), (V(0, 0.42f, 0.04f), 0.21f, 0.19f), (V(0, 0.86f, 0.10f), 0.02f, 0.02f)], Tone.Plate, 1.3f, 0x55, 0);
        r.Fins(H, H, Tone.Plate, 1.5f, 1 << 1 | 1, V(0.10f, 0.60f, 0.07f), V(0.44f, 0.56f, 0.10f), V(0.20f, 0.32f, 0.05f));
        r.Both(H, H, V(0.18f, 0.07f, -0.12f), V(0.20f, 0.075f, -0.135f), 0.080f, 0.066f, Tone.Neon, 2.4f);
        r.Tube(Puppet.Jaw, Smith.Blade, [(V(0, -0.12f, -0.10f), 0.060f, 0.060f), (V(0, -0.26f, -0.18f), 0.004f, 0.004f)], Tone.Chrome, 1.7f);
    }

    private static void Jellyfish(Smith r)
    {
        Arms(r, 1.16f, 0.10f, 0.20f, 0.36f, 0.50f, 1, true, 0.034f);
        r.Tube(H, Smith.Ten, [(V(0, -0.14f), 0.42f, 0.42f), (V(0, 0), 0.50f, 0.50f), (V(0, 0.20f), 0.42f, 0.42f), (V(0, 0.36f), 0.20f, 0.20f)], Tone.Plate, 1.3f, 0x3FF, 2);
        r.B(H, V(0, 0.02f), V(0, 0.024f), 0.200f, 0.200f, Tone.Neon, 1.3f);
        for (var i = 0; i < 10; ++i)
        {
            var (s, c) = MathF.SinCos(MathF.Tau * (i + 0.5f) / 10);
            r.F(H, i % 2 == 0 ? Tone.Neon : Tone.Plate, 1.1f, 1, V(0.44f * s - 0.10f * c, -0.12f, 0.44f * c + 0.10f * s), V(0.50f * s, -0.32f, 0.50f * c), V(0.44f * s + 0.10f * c, -0.12f, 0.44f * c - 0.10f * s));
        }
        for (var i = 0; i < 3; ++i)
            r.F(C, i == 1 ? Tone.Neon : Tone.Chrome, 0.9f, 0, V(0.08f * (i - 1) - 0.04f, 0, 0), V(0.10f * (i - 1) + 0.05f, -0.24f, -0.05f), V(0.08f * (i - 1) - 0.03f, -0.46f, 0.02f), V(0.10f * (i - 1), -0.74f, -0.02f), V(0.08f * (i - 1) + 0.05f, -0.44f, 0.02f), V(0.08f * (i - 1) + 0.04f, 0, 0));
    }

    private static void Snapper(Smith r)
    {
        Arms(r, 0.34f, 0.72f, 0.12f, 0.36f, 0.44f, 0, false, 0.046f);
        r.Tube(C, Smith.Eight, [(V(0, -0.32f), 0.26f, 0.26f), (V(0, -0.12f), 0.24f, 0.24f), (V(0, 0.08f), 0.11f, 0.11f)], Tone.Plate, 1.2f, 0, 1);
        Spike(r, C, 0.085f, Tone.Chrome, 1.2f, V(0, 0.04f, 0.02f), V(0.05f, 0.34f, 0.12f), V(0, 0.68f, 0.04f), V(0, 0.74f, -0.60f));
        r.B(C, V(0, 0.03f, 0.02f), V(0.05f, 0.34f, 0.12f), 0.090f, 0.075f, Tone.Plate, 1.3f);
        r.B(C, V(0.05f, 0.34f, 0.12f), V(0, 0.72f, 0.06f), 0.075f, 0.080f, Tone.Plate, 1.4f);
        r.B(H, V(0, 0.04f, 0.02f), V(0, -0.30f, 0.05f), 0.080f, 0.066f, Tone.Plate, 1.4f);
        // two halves with teeth like fingers
        foreach (var (bone, k) in new[] { (H, 1), (Puppet.Jaw, -1) })
        {
            r.Tube(bone, Smith.Ten, [(V(0, 0.02f * k, -0.24f), 0.27f, 0.34f), (V(0, 0.10f * k, -0.23f), 0.26f, 0.32f), (V(0, 0.24f * k, -0.18f), 0.13f, 0.16f)], Tone.Plate, 1.4f, 0, 1);
            r.Tube(bone, Smith.Ten, [(V(0, 0.018f * k, -0.24f), 0.20f, 0.27f), (V(0, 0.004f * k, -0.24f), 0.18f, 0.25f)], Tone.Neon, 1.2f);
            for (var i = 0; i < 9; ++i)
            {
                var (s, c) = MathF.SinCos(MathF.PI * (i - 4) / 5.5f);
                r.B(bone, V(0.25f * s, 0.02f * k, -0.24f - 0.32f * c), V(0.27f * s, -0.13f * k, -0.24f - 0.36f * c), 0.020f, 0.002f, Tone.Chrome, 1.9f);
            }
        }
        r.Both(H, H, V(0.13f, 0.17f, -0.36f), V(0.14f, 0.19f, -0.37f), 0.046f, 0.040f, Tone.Neon, 2.2f);
        foreach (var k in new[] { 1, -1 })
            r.F(C, Tone.Plate, 1.5f, 1 | 1 << 1, V(0.03f * k, 0.30f, 0.10f), V(0.30f * k, 0.52f, 0.14f), V(0.62f * k, 0.44f, 0.04f), V(0.32f * k, 0.32f, 0.04f));
    }

    private static void Rose(Smith r)
    {
        Arms(r, 0.30f, 0.62f, 0.10f, 0.38f, 0.46f, 0, false, 0.038f);
        r.Tube(C, Smith.Eight, [(V(0, -0.28f), 0.20f, 0.20f), (V(0, 0), 0.09f, 0.09f), (V(0, 0.50f, 0.03f), 0.055f, 0.055f)], Tone.Chrome, 1.1f, 0x11);
        r.B(H, V(0, 0.06f, 0), V(0, -0.34f, 0), 0.056f, 0.046f, Tone.Chrome, 1.1f, Smith.Limb); // the flower moves on its own: it keeps a piece of the stem
        for (var i = 0; i < 5; ++i)
            r.B(C, V(0, 0.02f + 0.10f * i, 0), V(i % 2 == 0 ? 0.14f : -0.14f, 0.10f + 0.10f * i, -0.02f), 0.024f, 0.002f, Tone.Neon, 1.3f);
        // three rounds of petals, the inner ones upright
        for (var ring = 0; ring < 3; ++ring)
        {
            var n = 8 - 2 * ring;
            for (var i = 0; i < n; ++i)
            {
                var (s, c) = MathF.SinCos(MathF.Tau * (i + 0.5f * (ring % 2)) / n);
                var (o, m) = (V(s, 0, c), V(c, 0, -s));
                var (far, high, w) = (0.56f - 0.17f * ring, 0.08f + 0.19f * ring, 0.17f - 0.02f * ring);
                r.F(H, (i + ring) % 2 == 0 ? Tone.Neon : Tone.Plate, (i + ring) % 2 == 0 ? 0.85f : 1.4f, 1 << 1 | 1 << 2, 0.06f * o, 0.62f * far * o - w * m + V(0, 0.55f * high, 0), far * o + V(0, high + 0.03f, 0), 0.62f * far * o + w * m + V(0, 0.55f * high, 0));
            }
        }
        r.B(H, V(0, 0.18f, -0.04f), V(0, 0.19f, -0.05f), 0.110f, 0.100f, Tone.Chrome, 1.4f);
        r.B(H, V(0, 0.20f, -0.14f), V(0, 0.205f, -0.155f), 0.066f, 0.050f, Tone.Neon, 2.6f);
        foreach (var k in new[] { 1, -1 })
            r.F(C, Tone.Plate, 1.4f, 1 | 1 << 1, V(0, 0.16f, 0), V(0.24f * k, 0.30f, 0.05f), V(0.46f * k, 0.20f, 0), V(0.22f * k, 0.12f, -0.04f));
    }

    private static void Tree(Smith r)
    {
        Arms(r, 0.74f, 0.06f, 0.15f, 0.36f, 0.42f, 1.75f, false, 0.052f);
        r.Tube(C, Smith.Limb, [(V(0, -0.72f), 0.27f, 0.25f), (V(0, -0.44f), 0.18f, 0.17f), (V(0.02f, -0.06f), 0.17f, 0.16f), (V(0, 0.18f), 0.20f, 0.18f)], Tone.Plate, 1.2f, 1 << 1 | 1 << 4);
        for (var i = 0; i < 7; ++i)
        {
            var (s, c) = MathF.SinCos(MathF.Tau * i / 7);
            r.B(Hips, V(0.18f * s, 0.12f, 0.18f * c), V(0.50f * s, 0.01f, 0.50f * c), 0.070f, 0.004f, i % 3 == 0 ? Tone.Chrome : Tone.Plate, 1.3f);
        }
        // a face in the bark, a crown of leaves like blades
        r.Fins(C, C, Tone.Neon, 2.4f, 0, V(0.03f, 0.02f, -0.185f), V(0.13f, 0.09f, -0.130f), V(0.11f, 0, -0.145f));
        r.F(C, Tone.Neon, 2.0f, 0, V(-0.10f, -0.12f, -0.150f), V(-0.04f, -0.10f, -0.185f), V(0.04f, -0.14f, -0.185f), V(0.10f, -0.10f, -0.150f), V(0.05f, -0.24f, -0.180f), V(-0.05f, -0.22f, -0.180f));
        foreach (var (bone, i) in new[] { (Puppet.ForeL, 0), (Puppet.ForeR, 1), (Puppet.Fore2L, 2), (Puppet.Fore2R, 3), (Puppet.ShinL, 4), (Puppet.ShinR, 5), (Puppet.Loose, 6) })
            for (var j = 0; j < 4; ++j)
            {
                var (s, c) = MathF.SinCos(1.6f * j + i);
                var at = V(0.10f * s, bone == Puppet.Loose ? 0.44f + 0.05f * j : -0.20f - 0.08f * j, 0.10f * c);
                r.F(bone, (i + j) % 3 == 0 ? Tone.Neon : Tone.Plate, (i + j) % 3 == 0 ? 1.1f : 1.6f, 1, at, at + V(0.17f * s + 0.06f * c, -0.05f, 0.17f * c - 0.06f * s), at + V(0.30f * s, 0.06f, 0.30f * c), at + V(0.17f * s - 0.06f * c, 0.04f, 0.17f * c + 0.06f * s));
            }
        Horns(r, H, 0.060f, Tone.Chrome, 1.4f, V(0.06f, 0.10f, 0.02f), V(0.16f, 0.36f, 0.04f), V(0.12f, 0.62f, 0.02f));
    }

    private static void Ooze(Smith r)
    {
        Arms(r, 0.30f, 0.08f, 0.24f, 0.32f, 0.34f, 0.25f, false, 0.085f);
        r.Tube(C, Smith.Ten, [(V(0, -0.29f), 0.54f, 0.50f), (V(0, -0.20f), 0.48f, 0.45f), (V(0, 0.08f), 0.38f, 0.36f), (V(0, 0.36f), 0.30f, 0.28f), (V(0, 0.54f, 0.02f), 0.12f, 0.12f)], Tone.Plate, 1.2f, 0x111, 1);
        // what it has swallowed shines through
        r.Fins(H, H, Tone.Neon, 2.3f, 0, V(0.05f, 0.16f, -0.355f), V(0.17f, 0.22f, -0.290f), V(0.19f, 0.10f, -0.300f), V(0.08f, 0.08f, -0.365f));
        r.F(H, Tone.Suit, 0.1f, 0, V(-0.20f, 0, -0.325f), V(0.20f, 0, -0.325f), V(0.14f, -0.15f, -0.370f), V(-0.14f, -0.15f, -0.370f));
        for (var i = -3; i <= 3; ++i)
            r.B(H, V(0.055f * i, i % 2 == 0 ? 0 : -0.15f, -0.355f), V(0.055f * i, i % 2 == 0 ? -0.075f : -0.08f, -0.375f), 0.020f, 0.002f, Tone.Chrome, 1.9f);
        for (var i = 0; i < 6; ++i)
        {
            var (s, c) = MathF.SinCos(MathF.Tau * i / 6 + 0.4f);
            r.B(Puppet.Loose, V(0.26f * s, 0.34f + 0.07f * (i % 3), 0.26f * c), V(0.27f * s, 0.35f + 0.07f * (i % 3), 0.27f * c), 0.060f - 0.006f * i, 0.060f - 0.006f * i, i % 2 == 0 ? Tone.Neon : Tone.Chrome, 1.3f);
        }
    }

    private static void Urchin(Smith r)
    {
        Arms(r, 0.62f, 0, 0.18f, 0.30f, 0.40f, 0.55f, true, 0.040f);
        r.B(H, V(0, 0), V(0, 0.004f), 0.300f, 0.300f, Tone.Plate, 1.2f, Smith.Ten);
        r.B(H, V(0, 0.02f, -0.26f), V(0, 0.02f, -0.285f), 0.110f, 0.080f, Tone.Neon, 2.5f);
        for (var i = 0; i < 30; ++i)
        {
            var y = 1 - 1.55f * (i + 0.5f) / 30;
            var (s, c) = MathF.SinCos(2.39996f * i);
            var d = V(MathF.Sqrt(1 - y * y) * s, y, MathF.Sqrt(1 - y * y) * c);
            if (d.Z < -0.75f)
                continue;
            r.B(i % 2 == 0 ? H : C, 0.24f * d, (0.66f + 0.14f * (i % 3)) * d, 0.026f, 0.002f, i % 3 == 0 ? Tone.Neon : Tone.Chrome, 1.4f, Smith.Blade);
        }
    }

    private static void Brain(Smith r)
    {
        Arms(r, 1.08f, 0.14f, 0.12f, 0.34f, 0.44f, 1, true, 0.030f);
        // two halves behind glass
        foreach (var k in new[] { 1, -1 })
            for (var i = 0; i < 4; ++i)
                r.B(H, V(0.12f * k, 0.12f + 0.05f * MathF.Sin(1.6f * i), -0.20f + 0.13f * i), V(0.125f * k, 0.125f + 0.05f * MathF.Sin(1.6f * i), -0.20f + 0.13f * i), 0.135f, 0.135f, i % 2 == 0 ? Tone.Neon : Tone.Plate, i % 2 == 0 ? 0.75f : 1.4f, Smith.Eight);
        r.Tube(H, Smith.Eight, [(V(0, -0.18f), 0.16f, 0.16f), (V(0, -0.08f), 0.31f, 0.33f), (V(0, -0.02f), 0.33f, 0.35f)], Tone.Chrome, 1.3f, 0, 4);
        for (var i = 0; i < 6; ++i)
        {
            var (s, c) = MathF.SinCos(MathF.Tau * (i + 0.5f) / 6);
            Spike(r, H, 0.018f, Tone.Chrome, 1.6f, V(0.32f * s, -0.02f, 0.34f * c), V(0.36f * s, 0.24f, 0.38f * c), V(0.16f * s, 0.46f, 0.17f * c), V(0, 0.50f, 0));
        }
        r.Both(H, H, V(0.13f, -0.09f, -0.30f), V(0.135f, -0.09f, -0.315f), 0.050f, 0.040f, Tone.Neon, 2.6f);
        r.B(C, V(0, -0.04f), V(0, -0.30f), 0.060f, 0.020f, Tone.Suit, 1.6f);
    }

    // ---------------------------------------------------------------- on two legs, the other way round
    // hip: how high it carries itself; foot: the long bone above the toes
    private static void Stalk(Smith r, float hip, float trunk, float wide, float thigh, float shin, float foot, float up, float far, float droop, float tail, float thick)
    {
        var p = r.P;
        (p.Rig, p.Hip, p.Trunk, p.Wide, p.Thigh, p.Shin, p.Fore, p.HeadUp, p.Stance, p.Droop, p.TailLong, p.Upper, p.Tall) = (Rig.Strider, hip, trunk, wide, thigh, shin, foot, up, far, droop, tail, 0.20f, 1.7f);
        foreach (var (u, l, f) in new[] { (Puppet.LegL, Puppet.ShinL, Puppet.Arm2L), (Puppet.LegR, Puppet.ShinR, Puppet.Arm2R) })
        {
            r.Tube(u, Smith.Limb, [(V(0, 0.07f), 0.080f * thick, 0.115f * thick), (V(0, -0.08f), 0.095f * thick, 0.140f * thick), (V(0, -thigh), 0.050f * thick, 0.060f * thick)], Tone.Plate, 1.25f, 2 | 1 << 5);
            r.Tube(l, Smith.Limb, [(V(0, 0.02f), 0.052f * thick, 0.066f * thick), (V(0, -0.35f * shin), 0.054f * thick, 0.070f * thick), (V(0, -shin), 0.032f * thick, 0.038f * thick)], Tone.Chrome, 1.1f, 0, 1);
            r.Tube(f, Smith.Limb, [(V(0, 0.01f), 0.036f * thick, 0.042f * thick), (V(0, -foot + 0.03f), 0.032f * thick, 0.038f * thick)], Tone.Plate, 1.3f, 1);
            for (var i = -1; i <= 1; ++i)
                r.B(f, V(0.02f * i * thick, -foot + 0.03f, 0), V(0.080f * i * thick, -foot + 0.06f, -0.15f * thick), 0.026f * thick, 0.003f, Tone.Neon, 1.3f);
        }
    }

    private static void SmallArms(Smith r, float s)
    {
        r.Both(Puppet.ArmL, Puppet.ArmR, Smith.Limb, [(V(0, 0.03f), 0.036f * s, 0.044f * s), (V(0, -0.20f), 0.026f * s, 0.030f * s)], Tone.Plate, 1.4f, 2);
        r.Both(Puppet.ForeL, Puppet.ForeR, V(0, 0), V(0, -0.17f * s), 0.024f * s, 0.018f * s, Tone.Chrome, 1.3f);
        for (var i = -1; i <= 1; ++i)
            r.Both(Puppet.ForeL, Puppet.ForeR, V(0.01f * i, -0.16f * s), V(0.035f * i * s, -0.28f * s, 0.04f * s), 0.012f * s, 0.002f, Tone.Neon, 1.4f);
    }

    private static void Raptor(Smith r)
    {
        Stalk(r, 0.80f, 0.50f, 0.11f, 0.36f, 0.38f, 0.28f, 0.34f, 0.34f, 0.10f, 0.40f, 1);
        Log(r, Hips, Smith.Rib, Tone.Plate, 1.2f, 1, 0, (0.38f, 0.01f, 0.07f, 0.08f), (0.12f, 0, 0.13f, 0.15f), (-0.20f, 0.01f, 0.13f, 0.14f));
        Log(r, C, Smith.Rib, Tone.Plate, 1.3f, 1, 0, (0.10f, 0, 0.12f, 0.13f), (-0.08f, 0.02f, 0.12f, 0.13f), (-0.18f, 0.06f, 0.07f, 0.08f));
        Neck(r, C, V(0, 0.06f, -0.10f), V(0, 0.34f, -0.34f), 0.080f, 0.090f, 0.055f, 0.065f, Tone.Plate, 1.4f, 1);
        Muzzled(r, Muzzle.Dragon, 0.92f);
        for (var i = 0; i < 5; ++i)
            r.F(H, i % 2 == 0 ? Tone.Neon : Tone.Plate, 1.3f, 1, V(0, 0.10f, 0.02f), V(0.05f * (i - 2), 0.36f - 0.05f * i, 0.16f + 0.05f * i), V(0, 0.06f, 0.10f));
        SmallArms(r, 1.15f);
        Tail(r, 0.40f, 0.080f, 1.1f);
    }

    private static void Tyrant(Smith r)
    {
        Stalk(r, 0.86f, 0.44f, 0.18f, 0.38f, 0.38f, 0.28f, 0.26f, 0.30f, 0.16f, 0.42f, 1.6f);
        Log(r, Hips, Smith.Rib, Tone.Plate, 1.2f, 1, 0, (0.40f, 0.02f, 0.11f, 0.13f), (0.10f, 0, 0.22f, 0.24f), (-0.22f, 0.02f, 0.20f, 0.22f));
        Log(r, C, Smith.Rib, Tone.Plate, 1.3f, 1, 0, (0.10f, 0, 0.19f, 0.21f), (-0.10f, 0.04f, 0.19f, 0.20f), (-0.20f, 0.08f, 0.12f, 0.13f));
        Neck(r, C, V(0, 0.08f, -0.06f), V(0, 0.27f, -0.32f), 0.15f, 0.16f, 0.12f, 0.13f, Tone.Plate, 1.4f, 1);
        Muzzled(r, Muzzle.Crocodile, 1.50f, V(0, 0.02f, 0));
        Log(r, H, Smith.Box, Tone.Plate, 1.4f, 0, 0, (0.14f, 0.09f, 0.14f, 0.12f), (-0.12f, 0.11f, 0.17f, 0.12f), (-0.40f, 0.05f, 0.11f, 0.08f));
        r.Fins(H, H, Tone.Neon, 2.5f, 0, V(0.10f, 0.19f, -0.26f), V(0.19f, 0.20f, -0.08f), V(0.18f, 0.15f, -0.10f), V(0.12f, 0.15f, -0.27f));
        SmallArms(r, 0.85f);
        Ridge(r, Hips, 5, 0.30f, -0.24f, 0.17f, 0.24f, 0.18f);
        Tail(r, 0.42f, 0.130f, 1.1f);
    }

    private static void TerrorBird(Smith r)
    {
        Stalk(r, 0.84f, 0.36f, 0.14f, 0.32f, 0.42f, 0.32f, 0.66f, 0.16f, 0.08f, 0.20f, 0.95f);
        Log(r, Hips, Smith.Rib, Tone.Plate, 1.25f, 1, 0, (0.40f, 0.06f, 0.06f, 0.07f), (0.10f, 0.02f, 0.21f, 0.22f), (-0.20f, 0.02f, 0.19f, 0.20f), (-0.38f, 0.06f, 0.09f, 0.10f));
        Spike(r, C, 0.090f, Tone.Chrome, 1.3f, V(0, 0.08f, -0.14f), V(0, 0.36f, -0.24f), V(0, 0.90f, -0.14f));
        r.B(C, V(0, 0.08f, -0.14f), V(0, 0.36f, -0.24f), 0.085f, 0.066f, Tone.Plate, 1.4f, Smith.Limb);
        r.B(C, V(0, 0.36f, -0.24f), V(0, 0.66f, -0.16f), 0.066f, 0.066f, Tone.Plate, 1.5f, Smith.Limb);
        Muzzled(r, Muzzle.Bird, 1.75f);
        // a beak made for breaking, small wings, a fan behind
        for (var i = 0; i < 3; ++i)
        {
            r.Fins(Puppet.WingL, Puppet.WingR, i == 1 ? Tone.Neon : Tone.Plate, 1.4f, 1 << 1, V(-0.02f, 0.06f - 0.05f * i, -0.16f), V(0.12f, 0.04f - 0.08f * i, 0.10f), V(0.14f, -0.06f - 0.10f * i, 0.40f - 0.04f * i), V(0.03f, -0.02f - 0.06f * i, 0.12f));
            r.F(H, i == 1 ? Tone.Neon : Tone.Plate, 1.4f, 1, V(0, 0.15f, 0.03f), V(0.08f * (i - 1), 0.46f - 0.06f * Math.Abs(i - 1), 0.24f), V(0, 0.09f, 0.14f));
        }
        for (var i = -3; i <= 3; ++i)
            r.F(Puppet.Tail1, i % 2 == 0 ? Tone.Plate : Tone.Neon, 1.3f, 1, V(0.02f * i, 0.02f), V(0.10f * i - 0.045f, -0.34f, 0), V(0.13f * i, -0.54f + 0.03f * Math.Abs(i), 0), V(0.10f * i + 0.045f, -0.34f, 0));
    }

    private static void GunWalker(Smith r)
    {
        Stalk(r, 0.92f, 0.30f, 0.20f, 0.40f, 0.42f, 0.30f, 0.02f, 0.18f, 0, 0.1f, 1.25f);
        r.Tube(Hips, Smith.Box, [(V(0, -0.12f), 0.16f, 0.16f), (V(0, 0), 0.24f, 0.22f)], Tone.Chrome, 1.2f, 0, 2);
        r.Tube(C, Smith.Box, [(V(0, 0.02f, 0.12f), 0.22f, 0.24f), (V(0, 0.12f, 0.10f), 0.32f, 0.36f), (V(0, 0.34f, 0.12f), 0.30f, 0.32f), (V(0, 0.44f, 0.14f), 0.18f, 0.20f)], Tone.Plate, 1.35f, 0, 2);
        r.Tube(H, Smith.Box, [(V(0, 0.10f, -0.05f), 0.16f, 0.10f), (V(0, 0.26f, -0.03f), 0.18f, 0.12f)], Tone.Plate, 1.6f, 0, 1);
        r.F(H, Tone.Neon, 2.4f, 0, V(-0.14f, 0.21f, -0.160f), V(0.14f, 0.21f, -0.160f), V(0.11f, 0.15f, -0.158f), V(-0.11f, 0.15f, -0.158f));
        foreach (var (gun, k) in new[] { (Puppet.WingL, 1), (Puppet.WingR, -1) })
        {
            r.Place = (V(0.20f * k, 0.16f, 0), Quaternion.Identity, 1);
            Log(r, gun, Smith.Box, Tone.Plate, 1.4f, 0, 2, (0.30f, 0, 0.10f, 0.12f), (0, 0, 0.13f, 0.15f), (-0.18f, 0, 0.11f, 0.13f));
            foreach (var y in new[] { 0.055f, -0.055f })
            {
                Log(r, gun, Smith.Eight, Tone.Chrome, 1.3f, 0, 2, (-0.16f, y, 0.042f, 0.042f), (-0.52f, y, 0.040f, 0.040f));
                r.B(gun, V(0, y, -0.52f), V(0, y, -0.53f), 0.030f, 0.026f, Tone.Neon, 2);
            }
            r.Place = null;
            r.B(C, V(0.22f * k, 0.22f, 0.12f), V(0.40f * k, 0.24f, 0.14f), 0.060f, 0.060f, Tone.Suit, 1.6f);
        }
        r.B(C, V(0.12f, 0.42f, 0.22f), V(0.14f, 0.84f, 0.26f), 0.010f, 0.006f, Tone.Chrome, 1.5f);
        r.B(C, V(0.14f, 0.84f, 0.26f), V(0.14f, 0.845f, 0.26f), 0.024f, 0.024f, Tone.Neon, 2);
    }

    private static void Boiler(Smith r)
    {
        Stalk(r, 0.78f, 0.24f, 0.22f, 0.34f, 0.36f, 0.26f, 0.10f, 0.10f, 0, 0.1f, 1.35f);
        // a round stove with a door for a mouth and a chimney
        r.Tube(Hips, Smith.Ten, [(V(0, -0.16f), 0.24f, 0.24f), (V(0, 0.02f), 0.42f, 0.40f), (V(0, 0.36f), 0.44f, 0.42f), (V(0, 0.56f), 0.30f, 0.29f), (V(0, 0.62f), 0.14f, 0.14f)], Tone.Plate, 1.25f, 0, 6);
        r.F(H, Tone.Neon, 1.9f, 0, V(-0.24f, 0.12f, -0.225f), V(0.24f, 0.12f, -0.225f), V(0.20f, -0.10f, -0.235f), V(-0.20f, -0.10f, -0.235f));
        for (var i = -2; i <= 2; ++i)
            r.B(H, V(0.085f * i, 0.13f, -0.245f), V(0.080f * i, -0.11f, -0.250f), 0.014f, 0.014f, Tone.Plate, 1.5f);
        r.Fins(H, H, Tone.Neon, 2.4f, 0, V(0.05f, 0.24f, -0.235f), V(0.18f, 0.31f, -0.195f), V(0.17f, 0.24f, -0.205f));
        r.Tube(Hips, Smith.Eight, [(V(0.14f, 0.50f, 0.12f), 0.095f, 0.095f), (V(0.18f, 0.90f, 0.14f), 0.085f, 0.085f), (V(0.18f, 0.96f, 0.14f), 0.115f, 0.115f)], Tone.Chrome, 1.3f, 0, 4);
        r.B(Hips, V(0.18f, 0.96f, 0.14f), V(0.21f, 1.18f, 0.20f), 0.075f, 0.003f, Tone.Neon, 1.3f, Smith.Blade);
        r.Tube(Hips, Smith.Eight, [(V(-0.18f, 0.48f, 0.14f), 0.060f, 0.060f), (V(-0.22f, 0.74f, 0.16f), 0.056f, 0.056f)], Tone.Chrome, 1.4f, 0, 2);
        foreach (var (arm, fore, k) in new[] { (Puppet.ArmL, Puppet.ForeL, 1), (Puppet.ArmR, Puppet.ForeR, -1) })
        {
            r.B(arm, V(0.22f * k, 0.28f, 0), V(0.30f * k, -0.02f, 0), 0.050f, 0.040f, Tone.Chrome, 1.4f);
            r.B(arm, V(0.30f * k, -0.02f, 0), V(0.26f * k, -0.24f, -0.10f), 0.044f, 0.066f, Tone.Plate, 1.5f);
            r.B(arm, V(0.26f * k, -0.27f, -0.12f), V(0.26f * k, -0.28f, -0.125f), 0.090f, 0.085f, Tone.Neon, 0.9f);
            _ = fore;
        }
    }

    private static void Siege(Smith r)
    {
        Stalk(r, 0.98f, 0.40f, 0.18f, 0.42f, 0.44f, 0.32f, 0.10f, 0.26f, 0.05f, 0.1f, 1.35f);
        // a beam of a gun with legs under it
        Log(r, Hips, Smith.Box, Tone.Plate, 1.3f, 0, 2, (0.56f, 0.12f, 0.14f, 0.13f), (0.36f, 0.12f, 0.20f, 0.20f), (-0.16f, 0.12f, 0.20f, 0.20f), (-0.34f, 0.12f, 0.13f, 0.13f));
        Log(r, Hips, Smith.Eight, Tone.Chrome, 1.3f, 0, 0, (-0.30f, 0.14f, 0.095f, 0.095f), (-0.84f, 0.16f, 0.080f, 0.080f));
        Log(r, Hips, Smith.Eight, Tone.Plate, 1.5f, 0, 5, (-0.80f, 0.16f, 0.125f, 0.125f), (-0.90f, 0.16f, 0.130f, 0.130f), (-0.98f, 0.16f, 0.110f, 0.110f));
        r.B(Hips, V(0, 0.16f, -0.98f), V(0, 0.16f, -1.00f), 0.085f, 0.070f, Tone.Neon, 2.2f);
        for (var i = 0; i < 3; ++i)
            r.Tube(Hips, Smith.Eight, [(V(0, 0.147f, -0.42f - 0.12f * i), 0.108f, 0.108f), (V(0, 0.148f, -0.45f - 0.12f * i), 0.108f, 0.108f)], Tone.Neon, 1.1f, 0, 0, Lie);
        r.Tube(H, Smith.Eight, [(V(0, 0.20f, 0.20f), 0.11f, 0.11f), (V(0, 0.32f, 0.20f), 0.12f, 0.12f), (V(0, 0.38f, 0.20f), 0.06f, 0.06f)], Tone.Chrome, 1.5f, 0, 2);
        r.B(H, V(0, 0.28f, 0.09f), V(0, 0.28f, 0.075f), 0.055f, 0.042f, Tone.Neon, 2.5f);
        foreach (var k in new[] { 1, -1 })
        {
            r.F(Hips, Tone.Plate, 1.6f, 1 | 1 << 1, V(0.20f * k, 0.26f, -0.10f), V(0.44f * k, 0.14f, -0.02f), V(0.44f * k, 0.12f, 0.44f), V(0.20f * k, 0.26f, 0.40f));
            r.B(Hips, V(0.10f * k, 0.20f, 0.52f), V(0.24f * k, 0.52f, 0.74f), 0.044f, 0.004f, Tone.Chrome, 1.5f);
        }
    }
}
