using System.Numerics;

namespace Afterimage;

// The bosses with two arms: people who are none any more. Most of them wear a body of the players (Wardrobe.cs), larger and other in the
// shoulders, and what makes each of them known from afar: a head, something on the back, something in the hand
public static partial class Wardrobe
{
    private const int H = Puppet.Head, C = Puppet.Chest, Hips = Puppet.Pelvis;

    private static void Folk(Smith r, float tall, float thick, int outfit, Arm arm, float weapon = 1.25f, bool blades = false)
    {
        Person(r, tall, thick, outfit, blades);
        r.Lose(b => b == Puppet.Loose);                     // no drones
        r.P.Arm = arm;
        if (weapon > 0)
            Weapon(r, arm, weapon);
    }

    // no legs: torn cloth that ends in the air
    private static void Floats(Smith r, float wide = 0.17f, float torn = 0.42f, int strips = 9)
    {
        r.P.Hovers = true;
        Legless(r);
        r.Cloths.Add(new(Hips, 0.12f, 0.13f, -1.02f, wide, 0, 1, strips, torn));
    }

    private static void Legless(Smith r)
    {
        r.Lose(b => b is Puppet.LegL or Puppet.LegR or Puppet.ShinL or Puppet.ShinR);
        r.Cloths.RemoveAll(c => c.Bone == Hips);
    }

    private static void Glare(Smith r, float s = 1.08f, float up = 0) => r.Fins(H, H, Tone.Neon, 2.4f, 0, V(0.012f, -0.004f + up, -0.104f) * s, V(0.062f, 0.030f + up, -0.070f) * s, V(0.052f, 0.004f + up, -0.080f) * s);

    // shoulders larger than they need to be
    private static void Pauldrons(Smith r, float s, Tone tone = Tone.Plate, bool spikes = false)
    {
        r.Both(Puppet.ArmL, Puppet.ArmR, Smith.Box, [(V(0.07f, -0.13f) * s, 0.055f * s, 0.075f * s), (V(0.05f, -0.01f) * s, 0.120f * s, 0.120f * s), (V(0.01f, 0.09f) * s, 0.075f * s, 0.085f * s)], tone, 1.3f, 0, 1);
        if (spikes)
            for (var i = -1; i <= 1; ++i)
                r.Both(Puppet.ArmL, Puppet.ArmR, V(0.05f, 0.06f, 0.05f * i) * s, V(0.13f, 0.25f - 0.03f * Math.Abs(i), 0.12f * i) * s, 0.026f * s, 0.002f, i == 0 ? Tone.Neon : Tone.Chrome, 1.3f);
    }

    private static void Gown(Smith r, float wide, Tone band = Tone.Chrome)
    {
        Legless(r);
        r.P.Hovers = true;
        r.Cloths.Add(new(Hips, 0.10f, 0.115f, -0.90f, wide, 0, 1, 12, 0.05f, 0.3f));
        r.Tube(Hips, Smith.Box, [(V(0, 0.02f), 0.130f, 0.100f), (V(0, 0.09f), 0.116f, 0.090f)], band, 1.2f, 0, 2);
    }

    private static void Minotaur(Smith r)
    {
        Folk(r, 1.10f, 1.75f, 1, Arm.Axe, 1.45f);
        Muzzled(r, Muzzle.Bull, 0.92f, V(0, 0, 0.02f), H, true);
        Pauldrons(r, 1.25f);
        Neck(r, C, V(0, 0.28f, 0.08f), V(0, 0.50f, 0), 0.17f, 0.15f, 0.10f, 0.10f, Tone.Plate, 1.2f);
        Tail(r, 0.22f, 0.030f, 0.9f);
    }

    private static void Jackal(Smith r)
    {
        Folk(r, 1.16f, 0.95f, 2, Arm.Lance, 1.30f);
        Muzzled(r, Muzzle.Wolf, 0.78f, V(0, -0.01f, 0.02f), H, true);
        r.Fins(H, H, Tone.Plate, 1.5f, 1, V(0.03f, 0.08f, 0.02f), V(0.09f, 0.42f, 0.03f), V(0.10f, 0.04f, 0.05f));
        // a striped headcloth, a broad collar, a kilt
        r.Fins(H, H, Tone.Neon, 0.9f, 0, V(0.08f, 0.06f, 0.04f), V(0.15f, -0.06f, 0.05f), V(0.14f, -0.26f, -0.04f), V(0.07f, -0.24f, -0.06f));
        Wheel(r, C, V(0, 0.34f, 0), 0.08f, 0.25f, 10, 0.12f, 2, 0.02f, flat: true);
        r.Cloths.Add(new(Hips, 0.06f, 0.14f, -0.42f, 0.25f, 0, 1, 8, 0.02f, 0.4f));
        r.F(Hips, Tone.Neon, 1.1f, 0, V(-0.05f, 0.03f, -0.14f), V(0.05f, 0.03f, -0.14f), V(0.07f, -0.50f, -0.27f), V(-0.07f, -0.50f, -0.27f));
    }

    private static void StagLord(Smith r)
    {
        Folk(r, 1.12f, 1.15f, 5, Arm.Staff, 1.30f);
        Muzzled(r, Muzzle.Skull, 0.85f, V(0, 0, 0.02f), H, true);
        Antlers(r, H, 0.85f, V(0, 0.10f, 0.02f));
        r.Cloths.Add(new(C, 0.37f, 0.15f, 0.02f, 0.36f, 0.05f, 0.95f, 11, 0.20f, 0.5f));
    }

    private static void Crow(Smith r)
    {
        Folk(r, 1.10f, 1.05f, 0, Arm.Claws, 1.25f, true);
        Muzzled(r, Muzzle.Bird, 1.05f, V(0, 0, 0.01f), H, true);
        Feathers(r, 1.15f, 8, -1.45f, 0.10f, 0.24f);
        for (var i = 0; i < 5; ++i)
            r.F(H, i % 2 == 0 ? Tone.Neon : Tone.Plate, 1.2f, 1, V(0, 0.12f, 0), V(0.09f * (i - 2), 0.30f - 0.03f * Math.Abs(i - 2), 0.16f), V(0.02f * (i - 2), 0.07f, 0.09f));
    }

    private static void Lich(Smith r)
    {
        Folk(r, 1.14f, 0.92f, 3, Arm.Staff, 1.35f);
        Floats(r, 0.30f, 0.45f, 11);
        Muzzled(r, Muzzle.Skull, 0.95f, V(0, 0, 0.01f), H, true);
        for (var i = 0; i < 7; ++i)
        {
            var (s, c) = MathF.SinCos(MathF.Tau * i / 7);
            r.F(H, i % 2 == 0 ? Tone.Neon : Tone.Chrome, 1.3f, 0, V(0.095f * s - 0.03f * c, 0.10f, 0.095f * c + 0.03f * s), V(0.135f * s, i % 2 == 0 ? 0.36f : 0.25f, 0.135f * c), V(0.095f * s + 0.03f * c, 0.10f, 0.095f * c - 0.03f * s));
        }
        // bare ribs, a high collar
        for (var i = 0; i < 4; ++i)
            r.Band(C, 0.04f + 0.075f * i, 0.075f + 0.075f * i, 0.135f + 0.012f * i, 0.118f + 0.010f * i, 0, -0.21f, 0.21f, 4, 0.02f, Tone.Chrome, 1.4f);
        r.Fins(C, C, Tone.Plate, 1.3f, 1 << 1 | 1 << 2, V(0.05f, 0.32f, 0.09f), V(0.20f, 0.34f, 0), V(0.34f, 0.66f, 0.10f), V(0.12f, 0.62f, 0.20f));
        Pauldrons(r, 1.05f, Tone.Chrome, true);
    }

    private static void Plague(Smith r)
    {
        Folk(r, 1.10f, 1.05f, 0, Arm.Staff, 1.15f);
        Skull(r, 1.10f, Tone.Suit, 1.4f);
        // the beak, the round glasses, the broad hat
        Log(r, H, Smith.Blade, Tone.Chrome, 1.3f, 0, 0, (-0.07f, -0.02f, 0.055f, 0.055f), (-0.24f, -0.06f, 0.034f, 0.036f), (-0.44f, -0.16f, 0.003f, 0.004f));
        r.Both(H, H, V(0.045f, 0.025f, -0.085f), V(0.048f, 0.026f, -0.095f), 0.036f, 0.030f, Tone.Neon, 2.2f);
        r.Tube(H, Smith.Ten, [(V(0, 0.085f, 0.01f), 0.29f, 0.29f), (V(0, 0.105f, 0.01f), 0.28f, 0.28f)], Tone.Plate, 1.3f, 0, 1);
        r.Tube(H, Smith.Ten, [(V(0, 0.10f, 0.01f), 0.105f, 0.105f), (V(0, 0.27f, 0.02f), 0.095f, 0.095f)], Tone.Plate, 1.5f, 0, 1);
        r.Cloths.Add(new(C, 0.36f, 0.12f, 0.02f, 0.32f, 0, 1, 10, 0.05f, 0.6f));
        // a lantern in the other hand
        r.B(Puppet.Off, V(0, 0.02f), V(0, -0.16f), 0.006f, 0.006f, Tone.Chrome);
        r.B(Puppet.Off, V(0, -0.24f), V(0, -0.25f), 0.075f, 0.075f, Tone.Neon, 1.8f);
    }

    private static void Jester(Smith r)
    {
        Folk(r, 1.08f, 0.82f, 2, Arm.Daggers, 1.45f);
        Skull(r, 1.05f, Tone.Chrome, 1.4f);
        Glare(r);
        r.F(H, Tone.Neon, 1.8f, 0, V(-0.055f, -0.030f, -0.085f), V(0, -0.062f, -0.100f), V(0.055f, -0.030f, -0.085f), V(0, -0.085f, -0.090f));
        foreach (var (a, b, c) in new[] { (V(0.05f, 0.06f), V(0.24f, 0.22f, 0.02f), V(0.33f, -0.02f, -0.02f)), (V(-0.05f, 0.06f), V(-0.24f, 0.22f, 0.02f), V(-0.33f, -0.02f, -0.02f)), (V(0, 0.08f, 0.03f), V(0, 0.32f, 0.14f), V(0, 0.16f, 0.32f)) })
        {
            r.B(H, a, b, 0.070f, 0.046f, a.X < 0 ? Tone.Neon : Tone.Plate, 1.2f);
            r.B(H, b, c, 0.046f, 0.010f, a.X < 0 ? Tone.Neon : Tone.Plate, 1.2f);
            r.B(H, c, c + V(0, -0.01f), 0.034f, 0.034f, Tone.Chrome, 1.8f);
        }
        Wheel(r, C, V(0, 0.38f, 0), 0.06f, 0.27f, 12, 0.10f, 2, 0.05f, flat: true);
        r.Cloths.Add(new(Hips, 0.10f, 0.12f, -0.24f, 0.30f, 0, 1, 9, 0.25f, 0.5f));
    }

    private static void Witch(Smith r)
    {
        Folk(r, 1.05f, 0.95f, 5, Arm.Staff, 1.25f);
        Skull(r, 1.05f, Tone.Suit, 1.5f);
        Glare(r);
        r.Tube(H, Smith.Ten, [(V(0, 0.055f, 0), 0.34f, 0.34f), (V(0, 0.080f, 0), 0.32f, 0.32f)], Tone.Plate, 1.3f, 0, 1);
        r.Tube(H, Smith.Eight, [(V(0, 0.08f, 0.01f), 0.125f, 0.125f), (V(0, 0.13f, 0.01f), 0.115f, 0.115f)], Tone.Neon, 1);
        r.Tube(H, Smith.Eight, [(V(0, 0.13f, 0.01f), 0.115f, 0.115f), (V(0.02f, 0.34f, 0.05f), 0.066f, 0.066f), (V(0.10f, 0.50f, 0.14f), 0.034f, 0.034f), (V(0.22f, 0.54f, 0.20f), 0.003f, 0.003f)], Tone.Plate, 1.5f);
        foreach (var k in new[] { 1, -1 })
            r.Tube(H, Smith.Blade, [(V(0.07f * k, 0.05f, 0.05f), 0.034f, 0.040f), (V(0.12f * k, -0.18f, 0.07f), 0.042f, 0.046f), (V(0.10f * k, -0.44f, 0.05f), 0.003f, 0.003f)], Tone.Neon, 0.9f);
        // what she keeps around her
        for (var i = 0; i < 5; ++i)
        {
            var o = Around(default, i / 5f, 0.56f, 0.1f * (i % 2));
            r.B(Puppet.Loose, o, o + V(0, 0.01f), 0.040f, 0.040f, Tone.Neon, 1.5f);
        }
    }

    private static void Priestess(Smith r)
    {
        Folk(r, 1.12f, 0.90f, 5, Arm.Staff, 1.25f);
        Gown(r, 0.40f);
        Skull(r, 1.0f, Tone.Chrome, 1.4f);
        r.Band(H, 0.005f, 0.045f, 0.080f, 0.104f, 0, -0.25f, 0.25f, 6);         // she does not need eyes
        Wheel(r, C, V(0, 0.55f, 0.16f), 0.40f, 0.45f, 24, 0.18f, 2, 0.16f);
        Wheel(r, C, V(0, 0.55f, 0.16f), 0.31f, 0.34f, 16, 0.10f, 4, 0.0f);
        r.F(H, Tone.Plate, 1.3f, 1 | 1 << 2, V(-0.09f, 0.05f, 0.03f), V(-0.06f, 0.24f, 0.05f), V(0.06f, 0.24f, 0.05f), V(0.09f, 0.05f, 0.03f));
    }

    private static void Oni(Smith r)
    {
        Folk(r, 1.10f, 1.60f, 4, Arm.Greatsword, 0);
        r.Lose(b => b == C);
        r.Tube(C, Smith.Rib, [(V(0, 0), 0.150f, 0.120f), (V(0, 0.13f), 0.205f, 0.160f), (V(0, 0.28f), 0.275f, 0.180f), (V(0, 0.38f), 0.200f, 0.130f)], Tone.Plate, 1.25f, 1, 0);
        Skull(r, 1.30f, Tone.Chrome, 1.0f);
        Glare(r, 1.35f);
        foreach (var k in new[] { 1, -1 })
            r.B(H, V(0.035f * k, -0.085f, -0.10f), V(0.045f * k, 0.015f, -0.145f), 0.016f, 0.002f, Tone.Neon, 1.8f);
        Horns(r, H, 0.046f, Tone.Neon, 1.3f, V(0.055f, 0.09f, -0.04f), V(0.10f, 0.24f, -0.10f), V(0.08f, 0.40f, -0.08f));
        for (var i = -2; i <= 2; ++i)
            r.B(H, V(0.05f * i, 0.06f, 0.06f), V(0.13f * i, 0.10f - 0.05f * Math.Abs(i), 0.32f), 0.050f, 0.003f, Tone.Plate, 1.4f);
        // a club with studs
        r.P.Reach = 1.2f;
        r.B(Puppet.Tool, V(0, -0.22f), V(0, 0.25f), 0.026f, 0.034f, Tone.Chrome);
        r.Tube(Puppet.Tool, Smith.Eight, [(V(0, 0.22f), 0.050f, 0.050f), (V(0, 0.75f), 0.100f, 0.100f), (V(0, 1.12f), 0.120f, 0.120f), (V(0, 1.20f), 0.080f, 0.080f)], Tone.Plate, 1.4f, 0, 8);
        for (var i = 0; i < 12; ++i)
        {
            var (s, c) = MathF.SinCos(MathF.Tau * (i % 4) / 4 + 0.4f * (i / 4));
            var y = 0.55f + 0.22f * (i / 4);
            r.B(Puppet.Tool, V(0.08f * s, y, 0.08f * c), V(0.17f * s, y, 0.17f * c), 0.028f, 0.003f, Tone.Neon, 1.3f);
        }
        r.Cloths.Add(new(Hips, 0.06f, 0.19f, -0.36f, 0.28f, 0, 1, 8, 0.18f, 0.4f));
    }

    private static void Valkyrie(Smith r)
    {
        Folk(r, 1.10f, 1.0f, 1, Arm.Lance, 1.25f);
        Skull(r, 1.10f, Tone.Plate, 1.3f, 1);
        Glare(r, 1.15f);
        foreach (var k in new[] { 1, -1 })
            for (var i = 0; i < 4; ++i)
                r.F(H, i % 2 == 0 ? Tone.Neon : Tone.Chrome, 1.3f, 0, V(0.075f * k, 0.03f, 0.01f), V((0.12f + 0.02f * i) * k, 0.40f - 0.08f * i, 0.10f + 0.06f * i), V(0.080f * k, -0.01f, 0.05f));
        Feathers(r, 1.20f, 8, -0.80f, 1.05f, 0.42f);
        r.Tube(Puppet.Off, Smith.Ten, [(V(0, 0, -0.06f), 0.24f, 0.24f), (V(0, 0, -0.10f), 0.17f, 0.17f), (V(0, 0, -0.13f), 0.05f, 0.05f)], Tone.Plate, 1.4f, 0, 3, Lie);
        r.Cloths.Add(new(Hips, 0.06f, 0.14f, -0.46f, 0.26f, 0.12f, 0.88f, 8, 0.06f, 0.4f));
    }

    private static void Executioner(Smith r)
    {
        Folk(r, 1.12f, 1.55f, 0, Arm.Axe, 1.55f);
        // a sack with two holes in it, a rope
        r.Tube(H, Smith.Eight, [(V(0, -0.20f, 0), 0.150f, 0.140f), (V(0, -0.06f, 0), 0.115f, 0.115f), (V(0, 0.08f, 0), 0.105f, 0.110f), (V(0, 0.20f, 0.03f), 0.050f, 0.055f), (V(0.02f, 0.28f, 0.06f), 0.006f, 0.006f)], Tone.Suit, 1.8f, 0, 1);
        r.Fins(H, H, Tone.Neon, 2.4f, 0, V(0.018f, 0.030f, -0.125f), V(0.075f, 0.050f, -0.100f), V(0.066f, 0.010f, -0.106f), V(0.022f, 0.006f, -0.126f));
        Pauldrons(r, 1.35f, Tone.Chrome, true);
        // a chain across the chest
        for (var i = 0; i < 6; ++i)
            r.F(C, i % 2 == 0 ? Tone.Neon : Tone.Chrome, 1.2f, 0, V(0.20f - 0.070f * i, 0.30f - 0.050f * i, -0.19f), V(0.15f - 0.070f * i, 0.31f - 0.050f * i, -0.19f), V(0.13f - 0.070f * i, 0.25f - 0.050f * i, -0.19f), V(0.18f - 0.070f * i, 0.24f - 0.050f * i, -0.19f));
    }

    private static void TowerKnight(Smith r)
    {
        Folk(r, 1.12f, 1.50f, 1, Arm.SwordShield, 0);
        Heads(r, 1.35f, 10);
        Pauldrons(r, 1.35f);
        r.P.Reach = 1.05f;
        // a wall in one hand, a spiked ball on a staff in the other
        r.Tube(Puppet.Off, Smith.Box, [(V(0, -0.72f, -0.10f), 0.250f, 0.030f), (V(0, -0.62f, -0.13f), 0.320f, 0.035f), (V(0, 0.40f, -0.13f), 0.320f, 0.035f), (V(0, 0.58f, -0.09f), 0.180f, 0.025f)], Tone.Plate, 1.5f, 1 << 1 | 1 << 6, 6);
        r.F(Puppet.Off, Tone.Neon, 1.5f, 0, V(0, 0.34f, -0.18f), V(0.13f, 0.02f, -0.18f), V(0, -0.50f, -0.18f), V(-0.13f, 0.02f, -0.18f));
        r.B(Puppet.Tool, V(0, -0.20f), V(0, 0.78f), 0.022f, 0.022f, Tone.Chrome);
        r.B(Puppet.Tool, V(0, 0.90f), V(0, 0.91f), 0.120f, 0.120f, Tone.Plate, 1.5f);
        for (var i = 0; i < 6; ++i)
        {
            var (s, c) = MathF.SinCos(MathF.Tau * i / 6);
            r.B(Puppet.Tool, V(0, 0.90f + 0.08f * c, 0.08f * s), V(0, 0.90f + 0.24f * c, 0.24f * s), 0.030f, 0.003f, Tone.Neon, 1.3f);
        }
    }

    private static void Warlord(Smith r)
    {
        Folk(r, 1.10f, 1.25f, 1, Arm.Katana, 1.40f);
        // a helmet with a crescent, a mask, two banners on his back
        r.Tube(H, Smith.Eight, [(V(0, -0.02f, 0.02f), 0.135f, 0.140f), (V(0, 0.06f, 0.02f), 0.110f, 0.115f), (V(0, 0.14f, 0.02f), 0.050f, 0.055f)], Tone.Plate, 1.4f, 0, 1);
        for (var i = 0; i < 3; ++i)
            r.Band(H, -0.06f - 0.05f * i, -0.015f - 0.05f * i, 0.150f + 0.030f * i, 0.150f + 0.030f * i, 0.02f, 0.18f, 0.82f, 8, 0, i == 1 ? Tone.Chrome : Tone.Plate, 1.4f);
        Skull(r, 1.05f, Tone.Chrome, 1.0f);
        Glare(r);
        foreach (var k in new[] { 1, -1 })
            r.F(H, Tone.Neon, 1.6f, 0, V(0, 0.08f, -0.125f), V(0.14f * k, 0.14f, -0.10f), V(0.24f * k, 0.36f, -0.06f), V(0.10f * k, 0.21f, -0.10f), V(0, 0.15f, -0.12f));
        foreach (var k in new[] { 1, -1 })
        {
            r.B(C, V(0.08f * k, 0.10f, 0.17f), V(0.20f * k, 1.15f, 0.22f), 0.012f, 0.010f, Tone.Chrome);
            r.F(C, Tone.Plate, 1.4f, 1 << 1 | 1 << 3, V(0.20f * k, 1.12f, 0.22f), V(0.42f * k, 1.14f, 0.24f), V(0.36f * k, 0.46f, 0.24f), V(0.13f * k, 0.44f, 0.21f));
            r.F(C, Tone.Neon, 1.2f, 0, V(0.24f * k, 0.94f, 0.21f), V(0.34f * k, 0.95f, 0.22f), V(0.32f * k, 0.72f, 0.22f), V(0.21f * k, 0.71f, 0.20f));
        }
        r.Both(Puppet.ArmL, Puppet.ArmR, Smith.Box, [(V(0.10f, -0.22f), 0.020f, 0.105f), (V(0.09f, 0.04f), 0.030f, 0.115f)], Tone.Plate, 1.5f, 0, 1);
        r.Cloths.Add(new(Hips, 0.06f, 0.16f, -0.34f, 0.28f, 0, 1, 7, 0.02f, 0.7f));
    }

    private static void Golem(Smith r)
    {
        var p = r.P;
        (p.Hip, p.Trunk, p.Wide, p.Upper, p.Fore, p.Thigh, p.Shin, p.HeadUp, p.Arm, p.Reach) = (0.78f, 0.62f, 0.34f, 0.44f, 0.46f, 0.38f, 0.38f, 0.04f, Arm.Fists, 0.2f);
        // blocks of stone that do not quite touch; light in the joints
        r.Tube(Hips, Smith.Box, [(V(0, -0.10f), 0.17f, 0.15f), (V(0, 0.10f), 0.22f, 0.18f)], Tone.Plate, 1.2f, 0, 2);
        r.B(Hips, V(0, 0.16f), V(0, 0.17f), 0.13f, 0.13f, Tone.Neon, 1.2f);
        r.Tube(C, Smith.Box, [(V(0, 0.02f), 0.21f, 0.18f), (V(0, 0.18f), 0.34f, 0.25f), (V(0, 0.44f), 0.40f, 0.27f), (V(0.02f, 0.58f), 0.24f, 0.20f)], Tone.Plate, 1.2f, 0, 2);
        r.F(C, Tone.Neon, 1.8f, 0, V(0, 0.44f, -0.275f), V(0.09f, 0.30f, -0.275f), V(0, 0.14f, -0.250f), V(-0.09f, 0.30f, -0.275f));
        r.Fins(C, C, Tone.Neon, 1.2f, 0, V(0.10f, 0.33f, -0.275f), V(0.26f, 0.42f, -0.265f), V(0.25f, 0.39f, -0.265f));
        r.Tube(H, Smith.Box, [(V(0, -0.06f, -0.12f), 0.115f, 0.115f), (V(0, 0.07f, -0.10f), 0.135f, 0.125f), (V(0, 0.15f, -0.08f), 0.085f, 0.085f)], Tone.Plate, 1.4f);
        r.Band(H, 0.010f, 0.040f, 0.140f, 0.135f, -0.10f, -0.16f, 0.16f, 3, 0, Tone.Neon, 2.4f);
        r.Both(Puppet.ArmL, Puppet.ArmR, Smith.Box, [(V(0.10f, -0.14f), 0.13f, 0.14f), (V(0.08f, 0.10f), 0.18f, 0.18f), (V(0.05f, 0.21f), 0.10f, 0.11f)], Tone.Plate, 1.3f, 0, 1);
        r.Both(Puppet.ArmL, Puppet.ArmR, Smith.Box, [(V(0.04f, -0.40f), 0.085f, 0.095f), (V(0.06f, -0.18f), 0.100f, 0.110f)], Tone.Suit, 1.6f);
        r.Both(Puppet.ForeL, Puppet.ForeR, Smith.Box, [(V(0.03f, -0.50f, -0.02f), 0.125f, 0.135f), (V(0.03f, -0.38f, 0), 0.165f, 0.175f), (V(0.03f, -0.05f, 0), 0.110f, 0.120f)], Tone.Plate, 1.3f, 0, 4);
        r.Both(Puppet.ForeL, Puppet.ForeR, Smith.Box, [(V(0.02f, -0.66f, -0.04f), 0.100f, 0.110f), (V(0.03f, -0.53f, -0.02f), 0.130f, 0.140f)], Tone.Plate, 1.5f);
        r.Both(Puppet.LegL, Puppet.LegR, Smith.Box, [(V(0, -0.36f), 0.105f, 0.115f), (V(0, 0.02f), 0.130f, 0.140f)], Tone.Suit, 1.6f);
        r.Both(Puppet.ShinL, Puppet.ShinR, Smith.Box, [(V(0, -0.38f, -0.05f), 0.155f, 0.200f), (V(0, -0.27f, -0.02f), 0.145f, 0.160f), (V(0, 0.03f), 0.105f, 0.120f)], Tone.Plate, 1.25f, 0, 4);
        r.B(C, V(0.26f, 0.56f, 0.06f), V(0.32f, 0.80f, 0.10f), 0.070f, 0.004f, Tone.Neon, 1.1f, Smith.Blade);
        r.B(C, V(0.14f, 0.56f, 0.12f), V(0.15f, 0.74f, 0.18f), 0.050f, 0.004f, Tone.Chrome, 1.4f, Smith.Blade);
    }

    private static void Marionette(Smith r)
    {
        Folk(r, 1.10f, 0.78f, 2, Arm.Claws, 1.25f);
        Skull(r, 1.15f, Tone.Chrome, 1.7f);
        r.Both(H, H, V(0.040f, 0.020f, -0.095f), V(0.042f, 0.020f, -0.102f), 0.026f, 0.022f, Tone.Neon, 2.2f);
        r.Fins(H, H, Tone.Neon, 1.3f, 0, V(0.030f, -0.040f, -0.098f), V(0.038f, -0.040f, -0.094f), V(0.030f, -0.105f, -0.076f), V(0.024f, -0.105f, -0.080f));
        // the cross it hangs from, and the threads
        r.B(C, V(-0.48f, 1.12f, -0.02f), V(0.48f, 1.12f, -0.02f), 0.030f, 0.030f, Tone.Plate, 1.5f);
        r.B(C, V(0, 1.12f, -0.30f), V(0, 1.12f, 0.24f), 0.030f, 0.030f, Tone.Plate, 1.5f);
        r.B(C, V(0, 1.10f, 0), V(0, 1.13f, 0), 0.055f, 0.055f, Tone.Neon, 1.5f);
        r.Both(C, C, V(0.44f, 1.12f, -0.02f), V(0.20f, 0.36f, 0), 0.006f, 0.006f, Tone.Neon, 1.2f);
        r.B(C, V(0, 1.12f, -0.26f), V(0, 0.68f, -0.02f), 0.006f, 0.006f, Tone.Neon, 1.2f);
        r.Both(Puppet.ForeL, Puppet.ForeR, V(0, -0.02f, 0), V(0.001f, 0.001f, 0), 0.055f, 0.055f, Tone.Chrome, 1.5f);
        r.Cloths.Add(new(Hips, 0.10f, 0.11f, -0.26f, 0.32f, 0, 1, 10, 0.10f, 0.7f));
        r.Cloths.Add(new(C, 0.38f, 0.07f, 0.30f, 0.24f, 0, 1, 10, 0.02f, 0.9f));
    }

    private static void MantisKnight(Smith r)
    {
        Folk(r, 1.14f, 0.92f, 1, Arm.Twins, 0, true);
        r.P.Reach = 0.95f;
        r.Tube(H, Smith.Five, [(V(0, -0.12f, -0.07f), 0.020f, 0.024f), (V(0, 0, -0.01f), 0.090f, 0.075f), (V(0, 0.08f, 0.02f), 0.110f, 0.060f), (V(0, 0.12f, 0.03f), 0.050f, 0.034f)], Tone.Plate, 1.4f);
        r.Both(H, H, V(0.090f, 0.05f, -0.03f), V(0.120f, 0.09f, -0.01f), 0.050f, 0.040f, Tone.Neon, 2);
        Horns(r, H, 0.010f, Tone.Chrome, 1.6f, V(0.03f, 0.11f, 0), V(0.12f, 0.36f, -0.08f), V(0.26f, 0.46f, 0.10f));
        foreach (var b in new[] { Puppet.Tool, Puppet.Off })
        {
            // the arm goes on as a blade that folds back
            r.B(b, V(0, -0.10f), V(0, 0.24f), 0.040f, 0.046f, Tone.Plate, 1.4f, Smith.Blade);
            r.F(b, Tone.Neon, 1.3f, 0, V(0, 0.18f, 0.05f), V(0, 0.44f, -0.06f), V(0, 0.98f, -0.20f), V(0, 0.52f, -0.24f), V(0, 0.24f, -0.12f));
            for (var i = 0; i < 4; ++i)
                r.F(b, Tone.Chrome, 1.4f, 0, V(0, 0.28f + 0.13f * i, -0.14f - 0.03f * i), V(0, 0.30f + 0.13f * i, -0.27f), V(0, 0.36f + 0.13f * i, -0.15f - 0.02f * i));
        }
        foreach (var (bone, k) in new[] { (Puppet.WingL, 1), (Puppet.WingR, -1) })
            for (var i = 0; i < 2; ++i)
                r.F(bone, i == 0 ? Tone.Plate : Tone.Neon, i == 0 ? 1.4f : 0.7f, 7, default, V(0.42f * k, 0.38f - 0.50f * i, 0.02f * i), V(0.80f * k, 0.20f - 0.70f * i, 0.02f * i), V(0.44f * k, -0.02f - 0.50f * i, 0.02f * i));
        Tail(r, 0.17f, 0.085f, 1.1f);
    }

    private static void Diver(Smith r)
    {
        Folk(r, 1.08f, 1.65f, 1, Arm.Lance, 0);
        r.Lose(b => b == H);
        // a globe of brass with a window, a tank, an anchor
        r.B(H, V(0, 0.01f, 0), V(0, 0.011f, 0), 0.200f, 0.200f, Tone.Chrome, 1.3f, Smith.Ten);
        r.Tube(H, Smith.Eight, [(V(0, 0.02f, -0.15f), 0.120f, 0.120f), (V(0, 0.02f, -0.21f), 0.115f, 0.115f)], Tone.Plate, 1.4f, 0, 2, Lie);
        r.B(H, V(0, 0.02f, -0.205f), V(0, 0.02f, -0.215f), 0.090f, 0.080f, Tone.Neon, 1.9f);
        r.Both(H, H, V(0.17f, 0.02f, 0), V(0.21f, 0.02f, 0), 0.075f, 0.070f, Tone.Plate, 1.4f);
        r.Tube(C, Smith.Ten, [(V(0, 0.32f), 0.260f, 0.230f), (V(0, 0.42f), 0.170f, 0.170f)], Tone.Chrome, 1.2f, 0, 1);
        foreach (var k in new[] { 1, -1 })
            r.Tube(C, Smith.Eight, [(V(0.12f * k, 0.02f, 0.26f), 0.095f, 0.095f), (V(0.12f * k, 0.46f, 0.26f), 0.095f, 0.095f), (V(0.12f * k, 0.55f, 0.26f), 0.040f, 0.040f)], Tone.Plate, 1.3f, 0, 2);
        Spike(r, C, 0.030f, Tone.Suit, 1.6f, V(0.12f, 0.52f, 0.26f), V(0.30f, 0.66f, 0.12f), V(0.20f, 0.60f, -0.05f), V(0.16f, 0.55f, -0.10f));
        r.P.Reach = 1.15f;
        r.B(Puppet.Tool, V(0, -0.75f), V(0, 0.95f), 0.026f, 0.026f, Tone.Chrome);
        foreach (var k in new[] { 1, -1 })
            r.F(Puppet.Tool, Tone.Neon, 1.3f, 0, V(0, 1.12f, 0), V(0, 0.96f, 0.14f * k), V(0, 0.70f, 0.36f * k), V(0, 0.62f, 0.30f * k), V(0, 0.80f, 0.12f * k), V(0, 0.88f, 0));
        r.Tube(Puppet.Tool, Smith.Eight, [(V(0, -0.80f, -0.02f), 0.075f, 0.075f), (V(0, -0.80f, 0.02f), 0.075f, 0.075f)], Tone.Chrome, 1.4f, 0, 3, Lie);
    }

    private static void Drummer(Smith r)
    {
        Folk(r, 1.12f, 1.40f, 3, Arm.Fists, 0);
        Skull(r, 1.15f, Tone.Chrome, 1.1f);
        Glare(r, 1.18f);
        Horns(r, H, 0.030f, Tone.Neon, 1.4f, V(0.04f, 0.10f, -0.03f), V(0.07f, 0.24f, -0.06f));
        for (var i = 0; i < 7; ++i)
        {
            var a = MathF.PI * (i - 3) / 3.4f;
            r.B(H, V(0.06f * MathF.Sin(a), 0.07f + 0.05f * MathF.Cos(a), 0.05f), V(0.26f * MathF.Sin(a), 0.10f + 0.24f * MathF.Cos(a), 0.15f), 0.045f, 0.003f, Tone.Plate, 1.5f);
        }
        // a ring of drums behind him
        const int n = 7;
        for (var i = 0; i < n; ++i)
        {
            var (s, c) = MathF.SinCos(MathF.PI * (i - (n - 1) / 2f) / 4.0f);
            var at = V(0.72f * s, 0.34f + 0.72f * c, 0.24f);
            r.Tube(C, Smith.Eight, [(at + V(0, 0, -0.06f), 0.105f, 0.105f), (at, 0.135f, 0.135f), (at + V(0, 0, 0.06f), 0.105f, 0.105f)], Tone.Plate, 1.3f, 0, 1, Lie);
            r.F(C, Tone.Neon, 1.5f, 0, at + V(0, 0.06f, -0.075f), at + V(0.05f, -0.03f, -0.075f), at + V(-0.05f, -0.03f, -0.075f));
            if (i + 1 < n)
            {
                var (s2, c2) = MathF.SinCos(MathF.PI * (i + 1 - (n - 1) / 2f) / 4.0f);
                r.B(C, V(0.72f * s, 0.34f + 0.72f * c, 0.26f), V(0.72f * s2, 0.34f + 0.72f * c2, 0.26f), 0.018f, 0.018f, Tone.Chrome, 1.3f);
            }
        }
        r.P.Reach = 0.55f;
        foreach (var b in new[] { Puppet.Tool, Puppet.Off })
        {
            r.B(b, V(0, -0.12f), V(0, 0.42f), 0.018f, 0.022f, Tone.Chrome);
            r.B(b, V(0, 0.46f), V(0, 0.47f), 0.070f, 0.070f, Tone.Neon, 1.5f);
        }
    }

    private static void Swords(Smith r)
    {
        Folk(r, 1.12f, 1.0f, 5, Arm.Greatsword, 1.20f);
        Heads(r, 1.12f, 9);
        // six more of them behind her
        foreach (var k in new[] { 1, -1 })
            for (var i = 0; i < 3; ++i)
            {
                var (s, c) = MathF.SinCos(0.42f + 0.52f * i);
                Vector3 P(float far, float side) => V(k * (far * s + side * c), 0.24f + far * c - side * s, 0.20f + 0.02f * i);
                r.F(C, Tone.Neon, 1.1f, 0, P(0.40f, -0.045f), P(0.95f, -0.050f), P(1.12f, 0), P(0.95f, 0.050f), P(0.40f, 0.045f));
                r.F(C, Tone.Chrome, 1.4f, 0, P(0.36f, -0.11f), P(0.41f, -0.11f), P(0.41f, 0.11f), P(0.36f, 0.11f));
                r.F(C, Tone.Plate, 1.5f, 0, P(0.20f, -0.022f), P(0.36f, -0.022f), P(0.36f, 0.022f), P(0.20f, 0.022f));
            }
    }

    private static void Commander(Smith r)
    {
        Folk(r, 1.12f, 1.35f, 1, Arm.Gun, 1.80f);
        // a peaked cap, two cannons on the shoulders
        Skull(r, 1.08f, Tone.Chrome, 1.0f);
        r.Band(H, -0.010f, 0.022f, 0.082f, 0.108f, 0, -0.22f, 0.22f, 6);
        r.Tube(H, Smith.Eight, [(V(0, 0.050f, 0.01f), 0.100f, 0.110f), (V(0, 0.095f, 0.01f), 0.105f, 0.115f), (V(0, 0.165f, 0), 0.160f, 0.165f), (V(0, 0.185f, 0.02f), 0.110f, 0.115f)], Tone.Plate, 1.4f, 0, 2);
        r.F(H, Tone.Plate, 1.7f, 1 << 1, V(-0.09f, 0.055f, -0.09f), V(-0.06f, 0.030f, -0.19f), V(0.06f, 0.030f, -0.19f), V(0.09f, 0.055f, -0.09f));
        r.F(H, Tone.Neon, 2, 0, V(0, 0.175f, -0.165f), V(0.030f, 0.135f, -0.162f), V(0, 0.095f, -0.135f), V(-0.030f, 0.135f, -0.162f));
        foreach (var k in new[] { 1, -1 })
        {
            Log(r, C, Smith.Box, Tone.Chrome, 1.1f, 0, 0, (0.30f, 0.52f, 0.070f, 0.075f), (0.08f, 0.52f, 0.095f, 0.100f), (-0.12f, 0.52f, 0.060f, 0.065f));
            r.Place = (V(0.27f * k, 0, 0), Quaternion.Identity, 1);
            Log(r, C, Smith.Box, Tone.Plate, 1.3f, 0, 4, (0.34f, 0.50f, 0.080f, 0.085f), (0.10f, 0.50f, 0.110f, 0.115f), (-0.14f, 0.50f, 0.072f, 0.078f));
            Log(r, C, Smith.Eight, Tone.Chrome, 1.2f, 0, 2, (-0.12f, 0.50f, 0.050f, 0.050f), (-0.50f, 0.50f, 0.046f, 0.046f));
            r.B(C, V(0, 0.50f, -0.50f), V(0, 0.50f, -0.515f), 0.034f, 0.028f, Tone.Neon, 2);
            r.Place = null;
        }
        r.Cloths.Add(new(C, 0.34f, 0.19f, -0.72f, 0.36f, 0.26f, 0.74f, 7, 0.06f));
    }

    private static void Reaper(Smith r)
    {
        Folk(r, 1.12f, 1.0f, 3, Arm.Scythe, 1.45f);
        Floats(r, 0.24f, 0.50f, 11);
        // nothing under the hood but two lights
        r.Tube(H, Smith.Rib, [(V(0, -0.20f, 0.04f), 0.150f, 0.130f), (V(0, -0.04f, 0.02f), 0.135f, 0.150f), (V(0, 0.10f, 0.02f), 0.115f, 0.145f), (V(0, 0.22f, 0.09f), 0.035f, 0.050f)], Tone.Plate, 1.1f, 1, 0);
        r.F(H, Tone.Suit, 0.1f, 0, V(0, 0.13f, -0.158f), V(0.090f, 0.05f, -0.135f), V(0.080f, -0.11f, -0.120f), V(0, -0.17f, -0.115f), V(-0.080f, -0.11f, -0.120f), V(-0.090f, 0.05f, -0.135f));
        r.Fins(H, H, Tone.Neon, 2.8f, 0, V(0.018f, 0.012f, -0.165f), V(0.066f, 0.036f, -0.150f), V(0.050f, 0, -0.152f));
        r.Cloths.Add(new(C, 0.40f, 0.13f, -0.20f, 0.40f, 0.10f, 0.90f, 11, 0.35f, 0.2f));
        foreach (var fore in new[] { Puppet.ForeL, Puppet.ForeR })
            r.Cloths.Add(new((byte)fore, 0, 0.055f, -0.42f, 0.15f, 0, 1, 6, 0.30f, 0.3f));
    }

    private static void SixWings(Smith r)
    {
        Folk(r, 1.10f, 0.92f, 5, Arm.Twins, 1.25f);
        Gown(r, 0.26f);
        // no face at all: a plate with one line, wings above, beside and below
        r.Tube(H, Smith.Limb, [(V(0, -0.14f, -0.03f), 0.010f, 0.014f), (V(0, -0.02f, 0), 0.078f, 0.090f), (V(0, 0.10f, 0.01f), 0.070f, 0.085f), (V(0, 0.18f, 0.03f), 0.012f, 0.020f)], Tone.Chrome, 1.9f, 1);
        Wheel(r, H, V(0, 0.24f, 0.04f), 0.15f, 0.18f, 12, 0.06f, 1, 0, flat: true, light: 1.8f);
        Feathers(r, 1.05f, 6, -0.10f, 1.15f, 0.44f);
        foreach (var (bone, k) in new[] { (Puppet.WingL, 1), (Puppet.WingR, -1) })
            for (var i = 0; i < 6; ++i)
            {
                // the two lower pairs
                var pair = i / 3;
                var (s, c) = MathF.SinCos((pair == 0 ? -0.22f : -0.95f) - 0.18f * (i % 3));
                var far = (pair == 0 ? 0.92f : 0.80f) - 0.12f * (i % 3);
                r.F(bone, i % 3 == 1 ? Tone.Neon : Tone.Plate, i % 3 == 1 ? 0.9f : 1.4f, 1, V(0.05f * k, -0.05f, 0.03f), V(k * (0.6f * far * c + 0.05f * s), 0.6f * far * s - 0.05f * c, 0.03f), V(k * far * c, far * s, 0.03f), V(k * (0.6f * far * c - 0.05f * s), 0.6f * far * s + 0.05f * c, 0.03f));
            }
    }

    private static void Demon(Smith r)
    {
        Folk(r, 1.14f, 1.30f, 2, Arm.Claws, 1.45f, true);
        Muzzled(r, Muzzle.Goat, 0.90f, V(0, 0, 0.02f), H, true);
        Skins(r, 1.25f);
        Tail(r, 0.30f, 0.050f, 0.9f);
        Pauldrons(r, 1.1f, Tone.Plate, true);
        r.F(C, Tone.Neon, 1.7f, 0, V(0, 0.30f, -0.155f), V(0.07f, 0.20f, -0.160f), V(0, 0.06f, -0.130f), V(-0.07f, 0.20f, -0.160f));
    }

    private static void ThreeFaces(Smith r)
    {
        Folk(r, 1.12f, 1.12f, 3, Arm.Twins, 1.30f);
        r.P.Hands = 4;
        for (var i = 0; i < 3; ++i)
        {
            r.Place = (V(i == 0 ? 0 : i == 1 ? 0.085f : -0.085f, 0, i == 0 ? -0.03f : 0.035f), Turned(0, i == 0 ? 0 : i == 1 ? -1.25f : 1.25f), i == 0 ? 1.05f : 0.95f);
            Skull(r, 1, i == 0 ? Tone.Plate : Tone.Chrome, 1.3f, 1);
            Glare(r, 1);
            r.Place = null;
        }
        // a tower of a crown
        for (var i = 0; i < 3; ++i)
            r.Tube(H, Smith.Eight, [(V(0, 0.11f + 0.08f * i, 0.01f), 0.100f - 0.026f * i, 0.100f - 0.026f * i), (V(0, 0.17f + 0.08f * i, 0.01f), 0.085f - 0.024f * i, 0.085f - 0.024f * i)], i == 1 ? Tone.Neon : Tone.Plate, 1.4f);
        r.Both(Puppet.Arm2L, Puppet.Arm2R, Smith.Limb, [(V(0, 0.03f), 0.050f, 0.056f), (V(0, -0.5f * r.P.Upper), 0.056f, 0.062f), (V(0, -r.P.Upper), 0.036f, 0.040f)], Tone.Chrome, 1.2f, 2);
        r.Both(Puppet.Fore2L, Puppet.Fore2R, Smith.Limb, [(V(0, 0), 0.038f, 0.042f), (V(0, -0.3f * r.P.Fore), 0.050f, 0.056f), (V(0, -r.P.Fore), 0.028f, 0.032f)], Tone.Plate, 1.2f, 2, 1);
        Wheel(r, Puppet.Fore2L, V(0, -r.P.Fore - 0.14f, 0), 0.09f, 0.14f, 8, 0.1f, 2, 0.05f);
        r.B(Puppet.Fore2R, V(0, -r.P.Fore - 0.10f), V(0, -r.P.Fore - 0.11f), 0.085f, 0.085f, Tone.Neon, 1.4f);
        Wheel(r, C, V(0, 0.42f, 0.20f), 0.46f, 0.50f, 18, 0.12f, 3, 0.12f);
    }

    private static void Scarecrow(Smith r)
    {
        Folk(r, 1.14f, 0.80f, 0, Arm.Scythe, 1.30f);
        // a pumpkin with a light in it, a crooked hat, straw at the wrists
        r.Tube(H, Smith.Ten, [(V(0, -0.12f, 0), 0.090f, 0.090f), (V(0, -0.05f, 0), 0.180f, 0.165f), (V(0, 0.05f, 0), 0.185f, 0.170f), (V(0, 0.12f, 0), 0.090f, 0.085f)], Tone.Plate, 1.5f, 0x155);
        r.Fins(H, H, Tone.Neon, 2.6f, 0, V(0.030f, 0.015f, -0.178f), V(0.090f, 0.070f, -0.158f), V(0.105f, 0.015f, -0.150f));
        r.F(H, Tone.Neon, 2.4f, 0, V(-0.110f, -0.020f, -0.150f), V(-0.050f, -0.045f, -0.178f), V(0, -0.030f, -0.184f), V(0.050f, -0.045f, -0.178f), V(0.110f, -0.020f, -0.150f), V(0.060f, -0.085f, -0.162f), V(0, -0.075f, -0.172f), V(-0.060f, -0.085f, -0.162f));
        r.Tube(H, Smith.Ten, [(V(0, 0.10f, 0), 0.250f, 0.250f), (V(0, 0.12f, 0), 0.240f, 0.240f)], Tone.Plate, 1.3f, 0, 1);
        r.Tube(H, Smith.Eight, [(V(0, 0.12f, 0), 0.110f, 0.110f), (V(-0.02f, 0.26f, 0.03f), 0.070f, 0.070f), (V(-0.12f, 0.38f, 0.06f), 0.003f, 0.003f)], Tone.Plate, 1.5f, 0, 1);
        r.B(C, V(-0.62f, 0.33f, 0.07f), V(0.62f, 0.33f, 0.07f), 0.028f, 0.028f, Tone.Chrome, 1.2f);
        foreach (var k in new[] { 1, -1 })
            for (var i = -1; i <= 1; ++i)
                r.B(C, V(0.60f * k, 0.33f, 0.07f), V(0.80f * k, 0.33f + 0.10f * i, 0.07f), 0.014f, 0.003f, Tone.Neon, 1.2f);
        r.Cloths.Add(new(C, 0.37f, 0.10f, 0.05f, 0.30f, 0, 1, 9, 0.40f, 0.5f));
    }

    private static void Broadcaster(Smith r)
    {
        Folk(r, 1.12f, 1.05f, 4, Arm.Gun, 1.40f);
        // a screen for a head
        r.Lose(b => b == H);
        Log(r, H, Smith.Box, Tone.Plate, 1.3f, 0, 0, (0.13f, 0.03f, 0.130f, 0.110f), (0.06f, 0.03f, 0.215f, 0.170f), (-0.13f, 0.03f, 0.225f, 0.180f));
        r.F(H, Tone.Neon, 0.9f, 0, V(-0.18f, -0.10f, -0.135f), V(-0.18f, 0.16f, -0.135f), V(0.18f, 0.16f, -0.135f), V(0.18f, -0.10f, -0.135f));
        r.F(H, Tone.Suit, 0.1f, 0, V(-0.10f, 0.02f, -0.145f), V(-0.06f, 0.10f, -0.145f), V(-0.02f, 0.02f, -0.145f));
        r.F(H, Tone.Suit, 0.1f, 0, V(0.10f, 0.02f, -0.145f), V(0.06f, 0.10f, -0.145f), V(0.02f, 0.02f, -0.145f));
        r.F(H, Tone.Suit, 0.1f, 0, V(-0.10f, -0.03f, -0.145f), V(0.10f, -0.03f, -0.145f), V(0.06f, -0.07f, -0.145f), V(-0.06f, -0.07f, -0.145f));
        r.Both(H, H, V(0.05f, 0.20f, 0.02f), V(0.24f, 0.48f, 0.04f), 0.010f, 0.007f, Tone.Chrome, 1.5f);
        r.Both(H, H, V(0.24f, 0.48f, 0.04f), V(0.241f, 0.49f, 0.04f), 0.026f, 0.026f, Tone.Neon, 2);
        // cables down to the floor, two more screens at his shoulders
        foreach (var k in new[] { 1, -1 })
        {
            Spike(r, C, 0.022f, Tone.Suit, 1.6f, V(0.06f * k, 0.44f, 0.10f), V(0.18f * k, 0.30f, 0.30f), V(0.14f * k, -0.10f, 0.34f), V(0.22f * k, -0.60f, 0.26f));
            r.Tube(Puppet.Loose, Smith.Box, [(V(0.60f * k, 0.14f, 0), 0.022f, 0.120f), (V(0.60f * k, 0.34f, 0), 0.022f, 0.120f)], Tone.Neon, 0.9f, 0, 3);
        }
    }

    private static void Furnace(Smith r)
    {
        Folk(r, 1.08f, 1.70f, 1, Arm.Fists, 1.90f);
        r.Lose(b => b == H);
        // fire where the head should be, and out of the pipes on his back
        for (var i = 0; i < 9; ++i)
        {
            var (s, c) = MathF.SinCos(MathF.Tau * i / 9);
            var far = i % 2 == 0 ? 0.075f : 0.105f;
            r.Tube(H, Smith.Blade, [(V(far * s, -0.12f, far * c), 0.050f, 0.050f), (V(1.15f * far * s, 0.02f, 1.15f * far * c), 0.055f, 0.055f), (V(0.6f * far * s, i % 2 == 0 ? 0.36f : 0.22f, 0.6f * far * c + 0.04f), 0.003f, 0.003f)], i % 3 == 2 ? Tone.Chrome : Tone.Neon, i % 2 == 0 ? 1.5f : 1.1f);
        }
        r.Fins(H, H, Tone.Suit, 0.1f, 0, V(0.020f, 0.030f, -0.165f), V(0.090f, 0.060f, -0.140f), V(0.075f, 0, -0.150f));
        r.Tube(C, Smith.Ten, [(V(0, 0.30f), 0.250f, 0.200f), (V(0, 0.42f), 0.165f, 0.160f)], Tone.Chrome, 1.2f, 0, 2);
        for (var i = 0; i < 4; ++i)
            r.F(C, Tone.Neon, 1.6f, 0, V(-0.15f, 0.05f + 0.055f * i, -0.205f), V(0.15f, 0.05f + 0.055f * i, -0.205f), V(0.15f, 0.080f + 0.055f * i, -0.210f), V(-0.15f, 0.080f + 0.055f * i, -0.210f));
        foreach (var k in new[] { 1, -1 })
        {
            r.Tube(C, Smith.Eight, [(V(0.17f * k, 0.16f, 0.22f), 0.070f, 0.070f), (V(0.24f * k, 0.66f, 0.28f), 0.065f, 0.065f), (V(0.25f * k, 0.72f, 0.28f), 0.085f, 0.085f)], Tone.Chrome, 1.2f, 0, 4);
            r.B(C, V(0.25f * k, 0.72f, 0.28f), V(0.27f * k, 0.95f, 0.32f), 0.060f, 0.003f, Tone.Neon, 1.3f, Smith.Blade);
        }
        Pauldrons(r, 1.4f);
    }

    private static void FrostQueen(Smith r)
    {
        Folk(r, 1.14f, 0.88f, 5, Arm.Staff, 1.35f);
        Gown(r, 0.46f, Tone.Neon);
        Skull(r, 1.02f, Tone.Chrome, 1.6f);
        Glare(r);
        for (var i = 0; i < 9; ++i)
        {
            // a crown of ice, tallest in the middle
            var f = i - 4;
            r.Tube(H, Smith.Blade, [(V(0.024f * f, 0.07f, 0.02f), 0.018f, 0.022f), (V(0.055f * f, 0.20f - 0.012f * f * f, 0.05f), 0.024f, 0.024f), (V(0.080f * f, 0.52f - 0.022f * f * f, 0.09f), 0.002f, 0.002f)], i % 2 == 0 ? Tone.Neon : Tone.Chrome, 1.4f);
        }
        foreach (var k in new[] { 1, -1 })
            for (var i = 0; i < 4; ++i)
                r.B(C, V(0.16f * k, 0.32f, 0.02f + 0.03f * i), V((0.32f + 0.07f * i) * k, 0.62f - 0.11f * i, 0.10f + 0.05f * i), 0.036f, 0.002f, i % 2 == 0 ? Tone.Neon : Tone.Plate, 1.3f, Smith.Blade);
        for (var i = 0; i < 5; ++i)
        {
            var o = Around(default, i / 5f, 0.62f, -0.10f + 0.12f * (i % 3));
            r.Tube(Puppet.Loose, Smith.Blade, [(o - V(0, 0.12f), 0.002f, 0.002f), (o, 0.034f, 0.034f), (o + V(0, 0.09f), 0.002f, 0.002f)], Tone.Neon, 1.4f);
        }
    }

    private static void Driller(Smith r)
    {
        Folk(r, 1.08f, 1.45f, 4, Arm.Lance, 0);
        Heads(r, 1.25f, 11);
        // the arm ends in a drill as long as a leg
        r.P.Reach = 0.95f;
        r.Tube(Puppet.Tool, Smith.Eight, [(V(0, -0.22f), 0.085f, 0.085f), (V(0, 0.10f), 0.150f, 0.150f), (V(0, 0.20f), 0.150f, 0.150f)], Tone.Plate, 1.4f, 0, 6);
        for (var i = 0; i < 4; ++i)
            r.Tube(Puppet.Tool, Smith.Five, [(V(0, 0.20f + 0.19f * i), 0.135f - 0.033f * i, 0.135f - 0.033f * i), (V(0, 0.38f + 0.19f * i), 0.092f - 0.030f * i, 0.092f - 0.030f * i)], i % 2 == 0 ? Tone.Chrome : Tone.Neon, 1.3f, i % 2 == 0 ? 5 : 0);
        r.Tube(C, Smith.Box, [(V(0, 0, 0.24f), 0.170f, 0.100f), (V(0, 0.36f, 0.26f), 0.190f, 0.120f), (V(0, 0.44f, 0.26f), 0.120f, 0.080f)], Tone.Plate, 1.3f, 0, 2);
        foreach (var k in new[] { 1, -1 })
            r.Tube(C, Smith.Eight, [(V(0.11f * k, 0.42f, 0.28f), 0.040f, 0.040f), (V(0.13f * k, 0.80f - 0.12f * k, 0.32f), 0.036f, 0.036f)], Tone.Chrome, 1.3f, 0, 2);
        Pauldrons(r, 1.3f, Tone.Chrome);
    }

    private static void CoffinBearer(Smith r)
    {
        Folk(r, 1.12f, 1.25f, 0, Arm.Claws, 1.35f);
        Heads(r, 1.12f, 4);
        // across his back, taller than he is
        r.Tube(C, Smith.Box, [(V(0.10f, -0.78f, 0.34f), 0.140f, 0.080f), (V(0, 0.44f, 0.32f), 0.270f, 0.110f), (V(-0.05f, 0.84f, 0.30f), 0.150f, 0.090f)], Tone.Plate, 1.5f, 1 << 1 | 1 << 6, 7);
        r.F(C, Tone.Neon, 1.6f, 0, V(-0.05f, 0.74f, 0.20f), V(0.01f, 0.74f, 0.20f), V(0.05f, 0.05f, 0.20f), V(-0.01f, 0.05f, 0.20f));
        r.F(C, Tone.Neon, 1.6f, 0, V(-0.17f, 0.56f, 0.20f), V(0.13f, 0.58f, 0.20f), V(0.13f, 0.52f, 0.20f), V(-0.17f, 0.50f, 0.20f));
        for (var i = 0; i < 7; ++i)
            r.F(C, i % 2 == 0 ? Tone.Chrome : Tone.Neon, 1.3f, 0, V(-0.20f + 0.065f * i, 0.02f + 0.052f * i, -0.165f), V(-0.16f + 0.065f * i, 0.02f + 0.052f * i, -0.165f), V(-0.14f + 0.065f * i, 0.06f + 0.052f * i, -0.165f), V(-0.18f + 0.065f * i, 0.06f + 0.052f * i, -0.165f));
    }

    private static void Lamia(Smith r)
    {
        Folk(r, 1.05f, 0.92f, 2, Arm.Twins, 1.30f);
        Legless(r);
        var p = r.P;
        (p.Below, p.Hip, p.Thigh, p.Shin) = (Below.Snake, 0.86f, 0.36f, 0.12f);
        Muzzled(r, Muzzle.Snake, 0.95f, V(0, 0, 0.04f), H, true);
        r.Fins(H, H, Tone.Plate, 1.3f, 1 << 1 | 1 << 2, V(0.04f, 0.12f, 0.05f), V(0.24f, 0.10f, 0.09f), V(0.27f, -0.12f, 0.09f), V(0.10f, -0.32f, 0.05f), V(0.03f, -0.16f, 0.05f));
        r.Fins(H, H, Tone.Neon, 1.2f, 0, V(0.12f, 0.06f, 0.05f), V(0.20f, 0, 0.06f), V(0.13f, -0.14f, 0.05f));
        r.Tube(Puppet.Loose, Smith.Rib, [(V(0, 0.03f), 0.110f, 0.095f), (V(0, -0.36f), 0.140f, 0.125f), (V(0, -0.82f), 0.120f, 0.115f)], Tone.Plate, 1.2f, 1, 0);
        SnakeBody(r, 0.12f, Tone.Plate, false);
    }

    // seven pieces on the floor
    private static void SnakeBody(Smith r, float thick, Tone tone, bool fins)
    {
        ReadOnlySpan<int> bones = [Puppet.LegL, Puppet.ShinL, Puppet.LegR, Puppet.ShinR, Puppet.Tail1, Puppet.Tail2, Puppet.Tail3];
        for (var i = 0; i < 7; ++i)
        {
            var (a, b) = (thick * (1 - 0.115f * i), i == 6 ? 0.012f : thick * (1 - 0.115f * (i + 1)));
            r.Tube(bones[i], Smith.Limb, [(V(0, 0.03f), 0.92f * a, 0.85f * a), (V(0, -0.45f * r.P.Thigh), 1.04f * (a + b) / 2, 0.95f * (a + b) / 2), (V(0, -r.P.Thigh), 0.92f * b, 0.85f * b)], i == 6 ? Tone.Neon : i % 2 == 0 ? tone : Tone.Chrome, i % 2 == 0 ? 1.25f : 0.9f, 1);
            if (fins && i < 6)
                r.F(bones[i], i % 2 == 0 ? Tone.Neon : Tone.Plate, 1.1f, 1, V(0, -0.02f, -0.8f * a), V(0, -0.30f, -0.8f * a - 0.20f + 0.02f * i), V(0, -0.24f, -0.8f * a));
        }
    }

    private static void SpiderLady(Smith r)
    {
        Folk(r, 1.05f, 0.90f, 2, Arm.Claws, 1.30f);
        Legless(r);
        var p = r.P;
        (p.Below, p.Hip, p.Stance, p.Thigh, p.Shin) = (Below.Spider, 0.80f, 0.62f, 0.56f, 0.84f);
        Skull(r, 1.05f, Tone.Chrome, 1.3f);
        for (var i = 0; i < 3; ++i)
            r.Both(H, H, V(0.024f + 0.014f * i, 0.055f - 0.034f * i, -0.090f + 0.008f * i), V(0.025f + 0.014f * i, 0.056f - 0.034f * i, -0.096f + 0.008f * i), 0.018f, 0.014f, Tone.Neon, 2.4f);
        foreach (var k in new[] { 1, -1 })
            r.Tube(H, Smith.Blade, [(V(0.06f * k, 0.09f, 0.03f), 0.040f, 0.044f), (V(0.14f * k, -0.08f, 0.10f), 0.050f, 0.050f), (V(0.15f * k, -0.42f, 0.10f), 0.003f, 0.003f)], Tone.Plate, 1.5f, 1);
        // the rest of her
        Log(r, Puppet.Loose, Smith.Eight, Tone.Plate, 1.2f, 0, 0, (-0.14f, -0.02f, 0.110f, 0.090f), (0.06f, -0.02f, 0.180f, 0.130f), (0.24f, 0, 0.110f, 0.090f));
        Log(r, Puppet.Loose, Smith.Eight, Tone.Plate, 1.4f, 0, 0, (0.22f, 0.04f, 0.100f, 0.100f), (0.42f, 0.12f, 0.270f, 0.230f), (0.64f, 0.14f, 0.270f, 0.220f), (0.86f, 0.06f, 0.060f, 0.050f));
        r.F(Puppet.Loose, Tone.Neon, 1.6f, 0, V(-0.10f, 0.36f, 0.42f), V(0.10f, 0.36f, 0.42f), V(0, 0.38f, 0.53f));
        r.F(Puppet.Loose, Tone.Neon, 1.6f, 0, V(-0.10f, 0.36f, 0.66f), V(0.10f, 0.36f, 0.66f), V(0, 0.38f, 0.54f));
        foreach (var (u, l) in new[] { (Puppet.LegL, Puppet.ShinL), (Puppet.Arm2L, Puppet.Fore2L), (Puppet.WingL, Puppet.Tail1), (Puppet.LegR, Puppet.ShinR), (Puppet.Arm2R, Puppet.Fore2R), (Puppet.WingR, Puppet.Tail2) })
            Leg(r, u, l, p.Thigh, p.Shin, 0.046f);
    }

    // one leg of many
    private static void Leg(Smith r, int upper, int lower, float a, float b, float thick, Tone tone = Tone.Plate)
    {
        r.Tube(upper, Smith.Blade, [(V(0, 0.02f), 0.8f * thick, 0.9f * thick), (V(0, -0.45f * a), 1.05f * thick, 1.25f * thick), (V(0, -a), 0.75f * thick, 0.8f * thick)], tone, 1.3f, 1);
        r.B(lower, V(0, 0.01f), V(0, -0.005f), 1.05f * thick, 1.05f * thick, Tone.Neon, 1.2f);
        r.Tube(lower, Smith.Blade, [(V(0, 0), 0.75f * thick, 0.8f * thick), (V(0, -0.35f * b), 0.80f * thick, 0.95f * thick), (V(0, -b), 0.004f, 0.004f)], Tone.Chrome, 1.2f, 1);
    }

    private static void Centaur(Smith r)
    {
        Folk(r, 1.05f, 1.20f, 1, Arm.Lance, 1.45f);
        Legless(r);
        var p = r.P;
        (p.Below, p.Hip, p.Stance, p.Thigh, p.Shin) = (Below.Horse, 1.06f, 0.78f, 0.44f, 0.46f);
        Heads(r, 1.15f, 10);
        Pauldrons(r, 1.1f);
        Log(r, Puppet.Loose, Smith.Rib, Tone.Plate, 1.25f, 1, 0, (-0.18f, 0.02f, 0.120f, 0.120f), (0.02f, -0.02f, 0.185f, 0.180f), (0.36f, -0.01f, 0.165f, 0.155f), (0.74f, 0.02f, 0.185f, 0.180f), (0.94f, 0.04f, 0.090f, 0.095f));
        r.Fins(Puppet.Loose, Puppet.Loose, Tone.Plate, 1.5f, 1 << 2 | 1 << 1, V(0.03f, 0.17f, 0.12f), V(0.03f, 0.17f, 0.72f), V(0.24f, -0.16f, 0.66f), V(0.24f, -0.20f, 0.16f));
        foreach (var (u, l) in new[] { (Puppet.LegL, Puppet.ShinL), (Puppet.LegR, Puppet.ShinR), (Puppet.Arm2L, Puppet.Fore2L), (Puppet.Arm2R, Puppet.Fore2R) })
            Hoof(r, u, l, p.Thigh, p.Shin, 0.075f);
        Tail(r, 0.22f, 0.055f, 1);
    }

    private static void Hoof(Smith r, int upper, int lower, float a, float b, float thick, Tone tone = Tone.Plate)
    {
        r.Tube(upper, Smith.Limb, [(V(0, 0.08f), 0.9f * thick, 1.2f * thick), (V(0, -0.06f), 1.1f * thick, 1.5f * thick), (V(0, -a + 0.01f), 0.55f * thick, 0.70f * thick)], tone, 1.2f, 2);
        r.Tube(lower, Smith.Limb, [(V(0, 0.03f), 0.55f * thick, 0.68f * thick), (V(0, -0.45f * b), 0.42f * thick, 0.52f * thick), (V(0, -b + 0.10f), 0.42f * thick, 0.50f * thick)], Tone.Chrome, 1);
        r.Tube(lower, Smith.Box, [(V(0, -b + 0.115f), 0.55f * thick, 0.62f * thick), (V(0, -b + 0.005f, -0.015f), 0.80f * thick, 0.95f * thick)], Tone.Plate, 1.5f, 0, 1);
    }

    private static void BoneGiant(Smith r)
    {
        var p = r.P;
        (p.Hip, p.Trunk, p.Wide, p.Upper, p.Fore, p.Thigh, p.Shin, p.HeadUp, p.Arm) = (1.02f, 0.56f, 0.24f, 0.40f, 0.40f, 0.50f, 0.52f, 0.17f, Arm.Greatsword);
        for (var i = 0; i < 6; ++i)
            r.B(i < 3 ? Hips : C, V(0, (i < 3 ? 0.02f : -0.06f - 0.07f * 3 + 0.02f) + 0.075f * i, 0.02f), V(0, (i < 3 ? 0.065f : -0.06f - 0.07f * 3 + 0.065f) + 0.075f * i, 0.02f), 0.042f, 0.034f, Tone.Chrome, 1.4f);
        r.B(C, V(0, 0.10f, 0.06f), V(0, 0.42f, 0.05f), 0.040f, 0.040f, Tone.Chrome, 1.3f);
        r.Fins(Hips, Hips, Tone.Chrome, 1.5f, 0, V(0.02f, 0.05f, 0.03f), V(0.17f, 0.12f, 0.04f), V(0.18f, -0.02f, -0.02f), V(0.06f, -0.12f, -0.05f), V(0.02f, -0.06f, -0.03f));
        for (var i = 0; i < 5; ++i)
            r.Band(C, 0.02f + 0.080f * i, 0.056f + 0.080f * i, 0.150f + 0.030f * MathF.Sin(0.7f * i), 0.150f, 0.02f, 0.06f, 0.46f, 4, 0.02f, Tone.Chrome, 1.5f);
        for (var i = 0; i < 5; ++i)
            r.Band(C, 0.02f + 0.080f * i, 0.056f + 0.080f * i, 0.150f + 0.030f * MathF.Sin(0.7f * i), 0.150f, 0.02f, -0.06f, -0.46f, 4, 0.02f, Tone.Chrome, 1.5f);
        r.B(C, V(0, 0.22f, 0), V(0, 0.23f, 0), 0.080f, 0.080f, Tone.Neon, 1.8f);           // what keeps it going
        r.B(C, V(0, 0.40f, 0.02f), V(0, 0.58f, 0), 0.036f, 0.034f, Tone.Chrome, 1.3f);
        r.B(C, V(-0.27f, 0.41f, 0.02f), V(0.27f, 0.41f, 0.02f), 0.030f, 0.030f, Tone.Chrome, 1.5f);
        Muzzled(r, Muzzle.Skull, 1.20f, V(0, 0, 0), H, true);
        Horns(r, H, 0.034f, Tone.Plate, 1.5f, V(0.10f, 0.14f, 0), V(0.24f, 0.22f, 0.02f), V(0.28f, 0.42f, -0.02f));
        foreach (var (u, l, a, b) in new[] { (Puppet.ArmL, Puppet.ForeL, p.Upper, p.Fore), (Puppet.ArmR, Puppet.ForeR, p.Upper, p.Fore), (Puppet.LegL, Puppet.ShinL, p.Thigh, p.Shin), (Puppet.LegR, Puppet.ShinR, p.Thigh, p.Shin) })
        {
            r.B(u, V(0, 0.01f), V(0, 0.012f), 0.060f, 0.060f, Tone.Chrome, 1.5f);
            r.B(u, V(0, -0.02f), V(0, -a + 0.03f), 0.030f, 0.030f, Tone.Chrome, 1.4f);
            r.B(l, V(0, 0), V(0, 0.002f), 0.050f, 0.050f, Tone.Neon, 1.1f);
            r.B(l, V(0.018f, -0.03f), V(0.014f, -b + 0.03f), 0.022f, 0.020f, Tone.Chrome, 1.4f);
            r.B(l, V(-0.020f, -0.03f, 0.01f), V(-0.016f, -b + 0.03f, 0.01f), 0.018f, 0.016f, Tone.Chrome, 1.2f);
        }
        for (var i = -1; i <= 1; ++i)
        {
            r.Both(Puppet.ShinL, Puppet.ShinR, V(0.02f * i, -p.Shin + 0.03f, 0), V(0.05f * i, -p.Shin + 0.012f, -0.22f), 0.020f, 0.010f, Tone.Chrome, 1.4f);
            r.Both(Puppet.ForeL, Puppet.ForeR, V(0.024f * i, -p.Fore, 0), V(0.040f * i, -p.Fore - 0.15f, -0.05f), 0.016f, 0.004f, Tone.Chrome, 1.5f);
        }
        Weapon(r, Arm.Greatsword, 1.30f);
        r.Cloths.Add(new(Hips, 0.06f, 0.19f, -0.46f, 0.26f, 0, 1, 7, 0.45f));
    }

    private static void BellMonk(Smith r)
    {
        Folk(r, 1.08f, 1.25f, 5, Arm.Staff, 1.40f);
        r.Lose(b => b == H);
        // a bell for a head, beads as large as fists
        r.Tube(H, Smith.Ten, [(V(0, -0.20f, 0), 0.235f, 0.235f), (V(0, -0.14f, 0), 0.200f, 0.200f), (V(0, 0.10f, 0), 0.165f, 0.165f), (V(0, 0.22f, 0), 0.080f, 0.080f)], Tone.Plate, 1.4f, 0, 3);
        r.Tube(H, Smith.Eight, [(V(0, 0.26f, -0.02f), 0.060f, 0.060f), (V(0, 0.26f, 0.02f), 0.060f, 0.060f)], Tone.Chrome, 1.4f, 0, 3, Lie);
        r.F(H, Tone.Neon, 2.2f, 0, V(-0.12f, -0.03f, -0.172f), V(0.12f, -0.03f, -0.172f), V(0.12f, 0, -0.166f), V(-0.12f, 0, -0.166f));
        for (var i = 0; i < 11; ++i)
        {
            var (s, c) = MathF.SinCos(MathF.Tau * i / 11);
            var at = V(0.24f * s, 0.22f - 0.13f * c, -0.02f - 0.17f * c);
            r.B(C, at, at + V(0, 0.005f), 0.048f, 0.048f, i % 3 == 0 ? Tone.Neon : Tone.Chrome, 1.4f, Smith.Five);
        }
        Wheel(r, Puppet.Tool, V(0, 1.05f, 0), 0.11f, 0.15f, 10, 0.05f, 5, 0.06f);
    }

    private static void SharkRaider(Smith r)
    {
        Folk(r, 1.10f, 1.45f, 6, Arm.Twins, 1.55f);
        Muzzled(r, Muzzle.Shark, 1.10f, V(0, 0, 0.02f), H, true);
        r.F(C, Tone.Plate, 1.5f, 1, V(0, 0.34f, 0.10f), V(0, 0.70f, 0.42f), V(0, 0.06f, 0.17f));
        r.Both(Puppet.ForeL, Puppet.ForeR, V(0.05f, -0.06f, 0.02f), V(0.18f, -0.02f, 0.18f), 0.040f, 0.003f, Tone.Neon, 1.1f);
        Tail(r, 0.24f, 0.080f, 1.1f);
        r.F(Puppet.Tail3, Tone.Plate, 1.5f, 3, V(0, -0.18f, 0), V(0, -0.36f, -0.24f), V(0, -0.28f, 0), V(0, -0.40f, 0.26f));
    }

    private static void Hare(Smith r)
    {
        Folk(r, 1.10f, 0.92f, 0, Arm.Rapier, 1.45f, true);
        Muzzled(r, Muzzle.Hare, 1.05f, V(0, 0, 0.01f), H, true);
        r.Tube(C, Smith.Ten, [(V(0, 0.33f), 0.170f, 0.150f), (V(0, 0.40f), 0.200f, 0.180f), (V(0, 0.45f), 0.120f, 0.110f)], Tone.Chrome, 1.6f, 0, 2);
        r.Cloths.Add(new(C, 0.36f, 0.16f, -0.62f, 0.44f, 0.24f, 0.76f, 8, 0.10f));
        r.B(Hips, V(0, 0.02f, 0.14f), V(0, 0.03f, 0.15f), 0.085f, 0.085f, Tone.Chrome, 1.6f);
    }

    private static void LionKing(Smith r)
    {
        Folk(r, 1.12f, 1.45f, 3, Arm.Greatsword, 1.40f);
        Muzzled(r, Muzzle.Cat, 1.0f, V(0, 0, -0.01f), H, true);
        Mane(r, H, 1.0f, V(0, 0.01f, 0.05f));
        Pauldrons(r, 1.3f, Tone.Chrome);
        for (var i = 0; i < 5; ++i)
            r.F(H, Tone.Neon, 1.7f, 0, V(0.045f * (i - 2) - 0.02f, 0.13f, -0.06f), V(0.060f * (i - 2), 0.30f - 0.03f * Math.Abs(i - 2), -0.05f), V(0.045f * (i - 2) + 0.02f, 0.13f, -0.06f));
        Tail(r, 0.24f, 0.030f, 1);
    }

    private static void Mane(Smith r, int bone, float s, Vector3 at)
    {
        for (var i = 0; i < 14; ++i)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * i / 14);
            var far = (i % 2 == 0 ? 0.36f : 0.29f) * (cos < -0.5f ? 1.15f : 1);
            var (o, n) = (V(sin, cos), V(cos, -sin) * 0.060f);
            r.F(bone, i % 2 == 0 ? Tone.Plate : Tone.Neon, i % 2 == 0 ? 1.4f : 0.9f, 3, at + (0.09f * o - n) * s, at + (far * o + V(0, 0, 0.12f)) * s, at + (0.09f * o + n) * s);
        }
    }
}
