using System.Runtime.CompilerServices;
using System.Numerics;

namespace Afterimage;

// Players who are something else for a while: toads, chickens, pigs, imps and the like. What somebody is comes
// from the game: the number of the transformation and its name, or the status they have. What is not known is shown as a small
// hooded somebody: changed, but nobody claims to know into what.
public enum Shape : byte { None, Toad, Bird, Owl, Pig, Otter, Imp, Hood, Pumpkin, Leaf, Fairy, Star, Zombie, Stone, Small, Other }

public static class Shapes
{
    // the statuses that turn a player into something, from the game's own list (Status sheet)
    public static Shape OfStatus(uint id) => id switch
    {
        439 or 441 or 511 or 1101 or 2671 or 5317 => Shape.Toad,
        644 or 1102 or 999 => Shape.Bird,
        3502 => Shape.Owl,
        1292 => Shape.Pig,
        1546 => Shape.Otter,
        613 or 1103 or 1134 or 1356 => Shape.Imp,
        1105 => Shape.Pumpkin,
        2505 or 4583 => Shape.Leaf,
        4586 => Shape.Fairy,
        1744 => Shape.Star,
        371 or 2305 => Shape.Zombie,
        437 or 1417 or 4537 or 5058 => Shape.Stone,
        438 or 440 or 2504 => Shape.Small,
        565 or 705 or 998 or 1423 or 1433 or 1448 or 1459 or 1608 or 1609 or 1830 or 2548 or 2727 or 3085 or 4708 => Shape.Other,
        _ => Shape.None,
    };

    // by the skeleton of the creature somebody is drawn as (ModelChara sheet: type and model). Which number is what was looked up through
    // the quest people, hunt marks, minions and mounts that share it; any other creature stays "something else"
    public static Shape OfModel(int type, int model) => (type, model) switch
    {
        (3, 188) or (3, 408) => Shape.Toad,
        (3, 191 or 7 or 44 or 192 or 424 or 479 or 8002 or 8030 or 8119 or 8207 or 8386) => Shape.Bird,
        (3, 8109) => Shape.Owl,
        (3, 80 or 607) => Shape.Pig,
        (3, 8214 or 8297 or 8438 or 8380 or 8419) => Shape.Otter,
        (3, 16 or 496 or 8012 or 8102) => Shape.Imp,
        (3, 22 or 8016) => Shape.Hood,
        (3, 8028 or 8133) => Shape.Pumpkin,
        (3, 55 or 88 or 721 or 8041 or 8332) => Shape.Leaf,
        (2, 1038) or (3, 8319) => Shape.Fairy,
        (2 or 3, _) => Shape.Other,
        _ => Shape.None, // a person in a costume is still a person
    };

    // still themselves, only smaller, grey or rotten: they keep their own body
    public static bool OwnBody(Shape s) => s is Shape.None or Shape.Small or Shape.Stone or Shape.Zombie;
}

public static partial class Wardrobe
{
    private static readonly Quaternion _lie = Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI / 2);

    public static Puppet Changed(uint seed, Shape shape, int grains)
    {
        var r = new Smith(seed * 7 + (uint)shape);
        r.P.Mood = r.Dice.Next();
        switch (shape)
        {
            case Shape.Toad: Toad(r); break;
            case Shape.Bird: Bird(r, false); break;
            case Shape.Owl: Bird(r, true); break;
            case Shape.Pig: Pig(r); break;
            case Shape.Otter: Otter(r); break;
            default: Tiny(r, shape); break;
        }
        return r.Done(grains, seed);
    }

    // sits low and broad, eyes on top, legs folded for the next hop
    private static void Toad(Smith r)
    {
        var p = r.P;
        (p.Rig, p.Tall, p.Hip, p.Trunk, p.Wide) = (Rig.Critter, 1.30f, 0.40f, 0.36f, 0.36f);
        r.Made.Add("toad");
        r.Tube(Puppet.Pelvis, Smith.Rib, [(V(0, 0.02f, 0.52f), 0.16f, 0.10f), (V(0, 0.08f, 0.30f), 0.42f, 0.30f), (V(0, 0.16f, -0.02f), 0.52f, 0.40f), (V(0, 0.16f, -0.30f), 0.44f, 0.36f)], Tone.Plate, 1.15f, 1 | 1 << 2 | 1 << 5, 0, _lie);
        r.Tube(Puppet.Pelvis, Smith.Limb, [(V(0, -0.10f, 0.20f), 0.36f, 0.20f), (V(0, -0.08f, -0.30f), 0.40f, 0.24f)], Tone.Suit, 1.4f, 0, 0, _lie);
        // a wide head with a wide mouth
        r.Tube(Puppet.Head, Smith.Rib, [(V(0, 0.02f, 0.14f), 0.42f, 0.30f), (V(0, 0.02f, -0.14f), 0.46f, 0.26f), (V(0, -0.03f, -0.38f), 0.24f, 0.13f)], Tone.Plate, 1.3f, 0, 0, _lie);
        r.Tube(Puppet.Jaw, Smith.Rib, [(V(0, -0.02f, 0.12f), 0.40f, 0.13f), (V(0, -0.02f, -0.14f), 0.43f, 0.12f), (V(0, 0.00f, -0.36f), 0.22f, 0.07f)], Tone.Chrome, 1.1f, 0, 0, _lie);
        r.Both(Puppet.Head, Puppet.Head, V(0.02f, -0.12f, -0.41f), V(0.30f, -0.10f, -0.26f), 0.026f, 0.026f, Tone.Neon, 1.6f);
        r.Both(Puppet.Head, Puppet.Head, V(0.30f, -0.10f, -0.26f), V(0.45f, -0.04f, 0.02f), 0.026f, 0.014f, Tone.Neon, 1.6f);
        r.Both(Puppet.Head, Puppet.Head, V(0.26f, 0.27f, -0.02f), V(0.27f, 0.32f, -0.02f), 0.17f, 0.17f, Tone.Plate, 1.3f);
        r.Both(Puppet.Head, Puppet.Head, V(0.28f, 0.30f, -0.12f), V(0.29f, 0.32f, -0.16f), 0.125f, 0.115f, Tone.Neon, 2.2f);
        for (var i = 0; i < 7; ++i)
        {
            var (a, z) = (r.Dice.Next() * 1.6f - 0.8f, 0.34f - 0.09f * i);
            r.B(Puppet.Pelvis, V(0.40f * a, 0.50f - 0.18f * a * a - 0.2f * MathF.Abs(z), z), V(0.42f * a, 0.54f - 0.18f * a * a - 0.2f * MathF.Abs(z), z), 0.045f, 0.045f, i % 2 == 0 ? Tone.Neon : Tone.Chrome, 1.1f);
        }
        // hind legs: thigh forward and up, shin back down, a long foot
        r.Both(Puppet.LegL, Puppet.LegR, V(0, 0, 0.05f), V(0.17f, 0.12f, -0.36f), 0.19f, 0.12f, Tone.Plate, 1.25f);
        r.Both(Puppet.ShinL, Puppet.ShinR, V(0, 0.02f, 0), V(0.05f, -0.40f, 0.34f), 0.10f, 0.055f, Tone.Chrome, 1.1f);
        r.Both(Puppet.ShinL, Puppet.ShinR, V(0.05f, -0.42f, 0.36f), V(0.14f, -0.44f, -0.10f), 0.065f, 0.030f, Tone.Plate, 1.2f);
        for (var i = -1; i <= 1; ++i)
            r.Both(Puppet.ShinL, Puppet.ShinR, V(0.14f, -0.44f, -0.08f), V(0.14f + 0.10f * i, -0.445f, -0.26f), 0.026f, 0.010f, Tone.Neon, 1.1f);
        // front legs, toes turned in
        r.Both(Puppet.ArmL, Puppet.ArmR, V(0, 0, 0), V(0.10f, -0.24f, -0.02f), 0.095f, 0.065f, Tone.Plate, 1.2f);
        r.Both(Puppet.ForeL, Puppet.ForeR, V(0, 0, 0), V(-0.03f, -0.22f, -0.10f), 0.060f, 0.045f, Tone.Chrome, 1.1f);
        for (var i = -1; i <= 1; ++i)
            r.Both(Puppet.ForeL, Puppet.ForeR, V(-0.03f, -0.23f, -0.10f), V(-0.03f + 0.08f * i, -0.24f, -0.24f), 0.024f, 0.010f, Tone.Neon, 1.0f);
    }

    // an egg on thin legs: a chicken with its comb, or an owl that is nearly all eyes
    private static void Bird(Smith r, bool owl)
    {
        var p = r.P;
        (p.Rig, p.Tall, p.Hip, p.Trunk, p.Wide) = (Rig.Critter, owl ? 1.15f : 1.35f, owl ? 0.34f : 0.46f, 0.02f, 0.13f);
        r.Made.Add(owl ? "owl" : "chicken");
        r.Tube(Puppet.Pelvis, Smith.Rib, [(V(0, -0.10f, 0.02f), 0.16f, 0.16f), (V(0, 0.05f, 0), 0.34f, 0.36f), (V(0, 0.28f, 0.01f), 0.37f, 0.38f), (V(0, 0.50f, -0.02f), 0.24f, 0.25f)], Tone.Plate, 1.2f, 1 | 1 << 2 | 1 << 5, 0);
        for (var i = -1; i <= 1; ++i) // tail feathers
            r.F(Puppet.Pelvis, i == 0 ? Tone.Neon : Tone.Plate, 1.3f, 1 | 2, V(0.05f * i, 0.16f, 0.28f), V(0.16f * i, 0.62f, 0.62f), V(0.24f * i, 0.42f, 0.66f), V(0.10f * i, 0.10f, 0.32f));
        r.Fins(Puppet.WingL, Puppet.WingR, Tone.Plate, 1.5f, 1 | 4, V(0.02f, 0.10f, -0.14f), V(0.08f, 0.04f, 0.26f), V(0.12f, -0.26f, 0.34f), V(0.08f, -0.30f, 0.02f));
        r.Fins(Puppet.WingL, Puppet.WingR, Tone.Neon, 1.0f, 0, V(0.05f, -0.02f, -0.06f), V(0.10f, -0.06f, 0.20f), V(0.11f, -0.16f, 0.22f), V(0.09f, -0.18f, 0));
        if (owl)
        {
            r.Tube(Puppet.Head, Smith.Eight, [(V(0, -0.12f, 0), 0.24f, 0.22f), (V(0, 0.04f, 0), 0.33f, 0.28f), (V(0, 0.20f, 0), 0.22f, 0.20f)], Tone.Plate, 1.3f, 0, 0);
            r.Both(Puppet.Head, Puppet.Head, V(0.14f, 0.05f, -0.24f), V(0.145f, 0.05f, -0.28f), 0.13f, 0.12f, Tone.Neon, 2.4f);
            r.Fins(Puppet.Head, Puppet.Head, Tone.Plate, 1.5f, 1, V(0.12f, 0.17f, -0.06f), V(0.32f, 0.44f, 0.04f), V(0.28f, 0.10f, 0.02f));
            r.B(Puppet.Jaw, V(0, 0, -0.24f), V(0, -0.10f, -0.36f), 0.050f, 0.006f, Tone.Chrome, 1.6f);
        }
        else
        {
            r.Tube(Puppet.Head, Smith.Limb, [(V(0, -0.22f, 0.02f), 0.17f, 0.18f), (V(0, 0.02f, 0), 0.15f, 0.17f), (V(0, 0.15f, 0), 0.07f, 0.09f)], Tone.Plate, 1.3f, 0, 0);
            r.F(Puppet.Head, Tone.Neon, 2.0f, 1 | 2 | 4 | 8, V(0, 0.10f, -0.16f), V(0, 0.32f, -0.17f), V(0, 0.22f, -0.07f), V(0, 0.36f, -0.01f), V(0, 0.22f, 0.05f), V(0, 0.28f, 0.14f), V(0, 0.08f, 0.13f));
            r.Both(Puppet.Head, Puppet.Head, V(0.115f, 0.05f, -0.10f), V(0.125f, 0.05f, -0.12f), 0.042f, 0.038f, Tone.Neon, 2.4f);
            r.B(Puppet.Jaw, V(0, 0.02f, -0.15f), V(0, -0.01f, -0.36f), 0.065f, 0.004f, Tone.Chrome, 1.8f);
            r.B(Puppet.Jaw, V(0, -0.06f, -0.15f), V(0, -0.18f, -0.17f), 0.040f, 0.030f, Tone.Neon, 1.4f);
        }
        r.Both(Puppet.LegL, Puppet.LegR, V(0, 0.02f, 0), V(0.01f, -0.20f, 0.02f), 0.075f, 0.032f, Tone.Plate, 1.1f);
        r.Both(Puppet.ShinL, Puppet.ShinR, V(0, 0, 0), V(0, -0.16f, -0.02f), 0.026f, 0.022f, Tone.Chrome, 1.6f);
        for (var i = -1; i <= 1; ++i)
            r.Both(Puppet.ShinL, Puppet.ShinR, V(0, -0.17f, -0.02f), V(0.09f * i, -0.18f, -0.17f), 0.020f, 0.008f, Tone.Chrome, 1.6f);
    }

    private static void Four(Smith r, float w, float upper, float lower)
    {
        foreach (var (a, b, c, d) in new[] { (Puppet.ArmL, Puppet.ArmR, Puppet.ForeL, Puppet.ForeR), (Puppet.LegL, Puppet.LegR, Puppet.ShinL, Puppet.ShinR) })
        {
            r.Both(a, b, V(0, 0.04f, 0), V(0, -upper, 0), w, 0.70f * w, Tone.Plate, 1.2f);
            r.Both(c, d, V(0, 0.01f, 0), V(0, -lower, -0.01f), 0.66f * w, 0.55f * w, Tone.Chrome, 1.1f);
            r.Both(c, d, V(0, -lower + 0.03f, -0.02f), V(0, -lower - 0.02f, -0.05f), 0.62f * w, 0.70f * w, Tone.Suit, 1.4f);
        }
    }

    private static void Pig(Smith r)
    {
        var p = r.P;
        (p.Rig, p.Tall, p.Hip, p.Trunk, p.Wide, p.Thigh, p.Shin) = (Rig.Critter, 1.15f, 0.40f, 0.34f, 0.22f, 0.18f, 0.18f);
        r.Made.Add("pig");
        r.Tube(Puppet.Pelvis, Smith.Rib, [(V(0, 0.16f, 0.50f), 0.18f, 0.18f), (V(0, 0.18f, 0.30f), 0.37f, 0.36f), (V(0, 0.18f, -0.10f), 0.40f, 0.38f), (V(0, 0.20f, -0.38f), 0.28f, 0.28f)], Tone.Plate, 1.2f, 1 | 1 << 2 | 1 << 5, 0, _lie);
        r.Tube(Puppet.Head, Smith.Rib, [(V(0, 0, 0.12f), 0.24f, 0.24f), (V(0, 0, -0.10f), 0.27f, 0.25f), (V(0, -0.04f, -0.26f), 0.15f, 0.13f)], Tone.Plate, 1.3f, 0, 0, _lie);
        r.Tube(Puppet.Head, Smith.Ten, [(V(0, -0.05f, -0.25f), 0.12f, 0.095f), (V(0, -0.05f, -0.38f), 0.125f, 0.10f)], Tone.Chrome, 1.5f, 0, 2, _lie);
        r.Both(Puppet.Head, Puppet.Head, V(0.045f, -0.05f, -0.385f), V(0.045f, -0.05f, -0.40f), 0.028f, 0.026f, Tone.Neon, 1.8f);
        r.Both(Puppet.Head, Puppet.Head, V(0.15f, 0.08f, -0.17f), V(0.155f, 0.085f, -0.20f), 0.045f, 0.040f, Tone.Neon, 2.4f);
        r.Fins(Puppet.Head, Puppet.Head, Tone.Plate, 1.6f, 1 | 2, V(0.08f, 0.20f, 0), V(0.20f, 0.40f, -0.08f), V(0.30f, 0.22f, -0.16f), V(0.22f, 0.12f, 0.02f));
        r.B(Puppet.Jaw, V(0, -0.16f, -0.02f), V(0, -0.14f, -0.22f), 0.13f, 0.07f, Tone.Suit, 1.4f);
        Four(r, 0.105f, 0.18f, 0.18f);
        // a curl for a tail
        var was = V(0, 0.26f, 0.52f);
        for (var i = 1; i <= 7; ++i)
        {
            var (s, c) = MathF.SinCos(1.15f * i);
            var at = V(0.075f * s, 0.30f + 0.075f * (1 - c), 0.54f + 0.028f * i);
            r.B(Puppet.Pelvis, was, at, 0.022f, 0.020f, Tone.Neon, 1.6f);
            was = at;
        }
    }

    private static void Otter(Smith r)
    {
        var p = r.P;
        (p.Rig, p.Tall, p.Hip, p.Trunk, p.Wide, p.Thigh, p.Shin) = (Rig.Critter, 1.05f, 0.26f, 0.42f, 0.17f, 0.11f, 0.13f);
        r.Made.Add("otter");
        r.Tube(Puppet.Pelvis, Smith.Rib, [(V(0, 0.10f, 0.62f), 0.12f, 0.12f), (V(0, 0.14f, 0.34f), 0.25f, 0.23f), (V(0, 0.17f, -0.06f), 0.25f, 0.24f), (V(0, 0.22f, -0.46f), 0.18f, 0.19f)], Tone.Plate, 1.2f, 1 | 1 << 2 | 1 << 5, 0, _lie);
        r.Tube(Puppet.Head, Smith.Rib, [(V(0, 0, 0.16f), 0.17f, 0.16f), (V(0, 0.02f, -0.04f), 0.21f, 0.18f), (V(0, -0.03f, -0.24f), 0.12f, 0.095f)], Tone.Plate, 1.3f, 0, 0, _lie);
        r.B(Puppet.Head, V(0, 0, -0.24f), V(0, 0, -0.27f), 0.045f, 0.040f, Tone.Neon, 1.8f);
        r.Both(Puppet.Head, Puppet.Head, V(0.11f, 0.06f, -0.14f), V(0.115f, 0.065f, -0.17f), 0.038f, 0.034f, Tone.Neon, 2.4f);
        r.Both(Puppet.Head, Puppet.Head, V(0.14f, 0.15f, 0.06f), V(0.16f, 0.21f, 0.06f), 0.065f, 0.050f, Tone.Chrome, 1.4f);
        for (var i = -1; i <= 1; ++i)
            r.Both(Puppet.Head, Puppet.Head, V(0.07f, -0.05f, -0.22f), V(0.27f, -0.05f + 0.06f * i, -0.24f), 0.010f, 0.003f, Tone.Neon, 1.1f);
        r.B(Puppet.Jaw, V(0, -0.10f, 0), V(0, -0.09f, -0.20f), 0.09f, 0.05f, Tone.Suit, 1.4f);
        Four(r, 0.085f, 0.11f, 0.13f);
        Tail(r, 0.26f, 0.085f, 1.1f);
    }

    // small ones on two legs: a big head on a child's body, moved like the people
    private static void Tiny(Smith r, Shape shape)
    {
        var p = r.P;
        (p.Rig, p.Arm, p.Tall, p.Hip, p.Trunk, p.Wide, p.Upper, p.Fore, p.Thigh, p.Shin, p.HeadUp) = (Rig.Human, Arm.Fists, 1.30f, 0.42f, 0.36f, 0.135f, 0.17f, 0.17f, 0.19f, 0.21f, 0.20f);
        r.Tube(Puppet.Pelvis, Smith.Rib, [(V(0, -0.07f), 0.10f, 0.09f), (V(0, 0.05f), 0.165f, 0.150f), (V(0, 0.14f), 0.150f, 0.135f)], Tone.Suit, 1.6f);
        r.Tube(Puppet.Chest, Smith.Rib, [(V(0, -0.02f), 0.150f, 0.135f), (V(0, 0.12f), 0.165f, 0.140f), (V(0, 0.25f), 0.085f, 0.080f)], Tone.Plate, 1.2f, 1, 0);
        r.Both(Puppet.ArmL, Puppet.ArmR, V(0, 0.03f, 0), V(0, -0.16f, 0), 0.055f, 0.040f, Tone.Plate, 1.1f);
        r.Both(Puppet.ForeL, Puppet.ForeR, V(0, 0, 0), V(0, -0.18f, 0), 0.042f, 0.058f, Tone.Chrome, 1.1f);
        r.Both(Puppet.LegL, Puppet.LegR, V(0, 0.02f, 0), V(0, -0.18f, 0), 0.070f, 0.052f, Tone.Plate, 1.1f);
        r.Both(Puppet.ShinL, Puppet.ShinR, V(0, 0, 0), V(0, -0.19f, 0), 0.050f, 0.060f, Tone.Chrome, 1.1f);
        r.Both(Puppet.ShinL, Puppet.ShinR, V(0, -0.19f, 0.03f), V(0.01f, -0.20f, -0.14f), 0.052f, 0.030f, Tone.Suit, 1.8f);
        void Eyes(float x, float y, float z, float s) => r.Both(Puppet.Head, Puppet.Head, V(x, y, z), V(1.04f * x, y, z - 0.03f), s, 0.9f * s, Tone.Neon, 2.4f);
        switch (shape)
        {
            case Shape.Imp:
                r.Made.Add("imp");
                r.Tube(Puppet.Head, Smith.Rib, [(V(0, -0.15f, 0), 0.15f, 0.14f), (V(0, 0.02f, 0), 0.28f, 0.24f), (V(0, 0.18f, 0), 0.22f, 0.20f), (V(0, 0.25f, 0), 0.10f, 0.10f)], Tone.Plate, 1.3f);
                r.Tube(Puppet.Head, Smith.Ten, [(V(0, 0.22f, 0), 0.24f, 0.22f), (V(0, 0.28f, 0), 0.17f, 0.16f)], Tone.Chrome, 1.5f, 0, 1);
                Eyes(0.13f, 0.03f, -0.20f, 0.070f);
                r.B(Puppet.Head, V(0, -0.05f, -0.20f), V(0, -0.09f, -0.38f), 0.085f, 0.014f, Tone.Chrome, 1.5f);
                r.Tube(Puppet.Chest, Smith.Ten, [(V(0, 0.10f, 0.12f), 0.20f, 0.05f), (V(0, 0.10f, 0.24f), 0.12f, 0.03f)], Tone.Plate, 1.3f, 0, 1, _lie);
                break;
            case Shape.Pumpkin:
                r.Made.Add("pumpkin");
                r.Tube(Puppet.Head, Smith.Ten, [(V(0, -0.20f, 0), 0.15f, 0.14f), (V(0, -0.08f, 0), 0.33f, 0.30f), (V(0, 0.08f, 0), 0.35f, 0.32f), (V(0, 0.22f, 0), 0.16f, 0.15f)], Tone.Plate, 1.4f, 0b0101010101);
                r.B(Puppet.Head, V(0, 0.20f, 0), V(0.05f, 0.36f, 0.03f), 0.045f, 0.028f, Tone.Chrome, 1.4f);
                r.Fins(Puppet.Head, Puppet.Head, Tone.Neon, 2.6f, 0, V(0.06f, 0.03f, -0.325f), V(0.20f, 0.12f, -0.29f), V(0.21f, 0.02f, -0.30f));
                r.F(Puppet.Head, Tone.Neon, 2.6f, 0, V(-0.20f, -0.05f, -0.29f), V(-0.08f, -0.09f, -0.325f), V(0, -0.05f, -0.33f), V(0.08f, -0.09f, -0.325f), V(0.20f, -0.05f, -0.29f), V(0.08f, -0.16f, -0.29f), V(-0.08f, -0.16f, -0.29f));
                break;
            case Shape.Leaf:
                r.Made.Add("leafman");
                r.Tube(Puppet.Head, Smith.Limb, [(V(0, -0.14f, 0), 0.13f, 0.12f), (V(0, 0.03f, 0), 0.25f, 0.21f), (V(0, 0.20f, 0), 0.08f, 0.08f)], Tone.Plate, 1.3f);
                Eyes(0.10f, 0.02f, -0.18f, 0.050f);
                foreach (var (x, y, z) in new[] { (0f, 0.62f, 0.06f), (0.28f, 0.50f, 0.02f), (-0.28f, 0.50f, 0.02f), (0.36f, 0.24f, 0.12f), (-0.36f, 0.24f, 0.12f) })
                    r.F(Puppet.Head, Tone.Neon, 1.2f, 1 | 2 | 4 | 8, V(0.2f * x, 0.16f, 0), V(0.6f * x + 0.08f, 0.6f * y + 0.02f, z), V(x, y, z + 0.05f), V(0.6f * x - 0.08f, 0.6f * y + 0.04f, z));
                break;
            case Shape.Star:
                r.Made.Add("star");
                for (var i = 0; i < 5; ++i)
                {
                    var (s0, c0) = MathF.SinCos(MathF.Tau * i / 5);
                    var (s1, c1) = MathF.SinCos(MathF.Tau * (i + 0.5f) / 5);
                    r.F(Puppet.Head, i % 2 == 0 ? Tone.Neon : Tone.Plate, 1.6f, 2 | 4, V(0, 0.05f, -0.14f), V(0.46f * s0, 0.05f + 0.46f * c0, 0), V(0.20f * s1, 0.05f + 0.20f * c1, 0));
                    r.F(Puppet.Head, i % 2 == 0 ? Tone.Plate : Tone.Neon, 1.6f, 0, V(0, 0.05f, -0.14f), V(0.20f * s1, 0.05f + 0.20f * c1, 0), V(0.46f * MathF.Sin(MathF.Tau * (i + 1) / 5), 0.05f + 0.46f * MathF.Cos(MathF.Tau * (i + 1) / 5), 0));
                }
                break;
            case Shape.Fairy:
                r.Made.Add("fairy");
                (p.Hovers, p.Hip) = (true, 0.62f);
                r.Tube(Puppet.Head, Smith.Limb, [(V(0, -0.13f, 0), 0.11f, 0.11f), (V(0, 0.03f, 0), 0.19f, 0.18f), (V(0, 0.18f, 0.02f), 0.09f, 0.10f)], Tone.Plate, 1.3f);
                Eyes(0.085f, 0.0f, -0.16f, 0.042f);
                r.F(Puppet.Head, Tone.Neon, 1.3f, 1, V(0, 0.16f, 0.04f), V(0.05f, 0.10f, 0.22f), V(0, -0.30f, 0.36f), V(-0.05f, 0.10f, 0.22f));
                r.Fins(Puppet.WingL, Puppet.WingR, Tone.Neon, 1.1f, 1 | 2 | 4, V(0, 0, 0), V(0.42f, 0.44f, 0.10f), V(0.62f, 0.24f, 0.14f), V(0.40f, 0.02f, 0.08f));
                r.Fins(Puppet.WingL, Puppet.WingR, Tone.Plate, 1.2f, 2, V(0, -0.02f, 0), V(0.36f, -0.06f, 0.08f), V(0.32f, -0.30f, 0.10f));
                break;
            default:
                // a tonberry, or nobody knows what: a hood, two lights in it, and a lantern
                r.Made.Add(shape == Shape.Hood ? "tonberry" : "somebody changed");
                r.Tube(Puppet.Head, Smith.Rib, [(V(0, -0.16f, 0.01f), 0.23f, 0.20f), (V(0, 0.02f, 0.01f), 0.25f, 0.24f), (V(0, 0.20f, 0.05f), 0.14f, 0.16f), (V(0, 0.34f, 0.15f), 0.02f, 0.03f)], Tone.Plate, 1.2f, 1 | 1 << 2 | 1 << 5, 1);
                r.Tube(Puppet.Head, Smith.Limb, [(V(0, -0.11f, -0.10f), 0.13f, 0.12f), (V(0, 0.08f, -0.09f), 0.16f, 0.14f)], Tone.Suit, 0.5f);
                Eyes(0.075f, -0.01f, -0.22f, 0.046f);
                r.Cloths.Add(new(Puppet.Chest, 0.22f, 0.12f, -0.36f, 0.27f, 0.08f, 0.92f, 9, 0.14f, 0.35f));
                r.B(Puppet.Tool, V(0, 0, 0), V(0, 0.02f, -0.02f), 0.075f, 0.075f, Tone.Neon, 2.2f);
                r.B(Puppet.Tool, V(0, 0.08f, 0), V(0, 0.13f, 0), 0.020f, 0.012f, Tone.Chrome, 1.4f);
                break;
        }
    }
}
