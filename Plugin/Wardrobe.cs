using System.Numerics;

namespace Afterimage;

// What there is to put on: 5 bodies, 7 outfits, 13 heads, the weapon of the job. The bosses are in Bosses.cs
public static partial class Wardrobe
{
    private static Vector3 V(float x, float y, float z = 0) => new(x, y, z);

    // the weapon a job carries (numbers of the game's own class list); 0 and anything new = any
    public static Arm ArmOf(int job, uint seed) => job switch
    {
        1 or 19 => Arm.SwordShield, 2 or 20 => Arm.Fists, 3 or 21 => Arm.Axe, 4 or 22 => Arm.Lance, 5 or 23 => Arm.Bow, 6 or 7 or 24 or 25 => Arm.Staff, 26 or 27 or 28 or 36 => Arm.Book, 29 or 30 => Arm.Daggers,
        31 => Arm.Gun, 32 => Arm.Greatsword, 33 => Arm.Globe, 34 => Arm.Katana, 35 => Arm.Rapier, 37 => Arm.Gunblade, 38 => Arm.Chakrams, 39 => Arm.Scythe, 40 => Arm.Nouliths, 41 => Arm.Twins, 42 => Arm.Brush,
        _ => (Arm)(seed % 19),
    };

    // one of the players: body, clothes and head by the number of the look, and the weapon of the job. Give everybody in a raid
    // another number and no two of them look the same, even with the same job
    public const int Looks = 5 * 7 * 13;
    public static Puppet Mate(uint seed, int look, int job, int grains)
    {
        look = ((look % Looks) + Looks) % Looks;
        var r = new Smith(seed);
        r.P.Arm = ArmOf(job, seed);
        var (body, outfit) = (look % 5, look / 5 % 7);
        var (tall, thick) = body switch { 0 => (1f, 1f), 1 => (1.09f, 0.90f), 2 => (1.07f, 1.32f), 3 => (0.95f, 0.84f), _ => (1.04f, 0.95f) };
        r.Made.Add(body switch { 0 => "plain body", 1 => "tall body", 2 => "heavy body", 3 => "slender body", _ => "blade legs" });
        Person(r, tall, thick, outfit, body == 4);
        Heads(r, 0.55f + 0.45f * tall, look / 35);
        Weapon(r, r.P.Arm, 1);
        r.P.Mood = r.Dice.Next();
        return r.Done(grains, seed);
    }

    private static void Person(Smith r, float tall, float thick, int outfit, bool blades)
    {
        const int limbOut = 1 << 1;                 // the outer edge of a limb
        var p = r.P;
        (p.Hip, p.Trunk, p.Upper, p.Fore, p.Thigh, p.Shin) = (0.98f * tall, 0.49f * tall, 0.29f * tall, 0.27f * tall, 0.47f * tall, 0.49f * tall);
        p.Wide = 0.175f * tall * (0.45f + 0.55f * thick);
        p.HeadUp = 0.095f * tall + 0.105f;
        p.Tall = p.Hip + p.Trunk + p.HeadUp + 0.12f;
        var (t, h) = (thick, tall);
        var (exo, net, street) = (outfit == 1, outfit == 2, outfit == 4);
        var lit = net ? 1 << 1 | 1 << 5 : limbOut;  // the netrunner's suit is all lines

        // hips, a dark waist, the ribs
        r.Tube(Puppet.Pelvis, Smith.Box, [(V(0, -0.10f * h, -0.005f), 0.050f * t, 0.055f * t), (V(0, -0.01f, 0), 0.118f * t, 0.088f * t), (V(0, 0.055f * h, 0), 0.105f * t, 0.080f * t)], bands: net ? 4 : 0);
        r.Tube(Puppet.Pelvis, Smith.Rib, [(V(0, 0.05f * h, 0), 0.088f * t, 0.068f * t), (V(0, 0.17f * h, 0), 0.092f * t, 0.070f * t)], Tone.Suit, 1, 1);
        r.Tube(Puppet.Chest, Smith.Rib, [(V(0, 0.005f * h, 0), 0.092f * t, 0.078f * t), (V(0, 0.09f * h, 0), 0.128f * t, 0.100f * t), (V(0, 0.215f * h, -0.004f), 0.168f * t, 0.122f * t), (V(0, 0.30f * h, 0), 0.170f * t, 0.100f * t), (V(0, 0.365f * h, 0.008f), 0.080f * t, 0.062f * t)],
            Tone.Plate, 1.1f, net ? 1 | 1 << 1 | 1 << 6 : exo ? 0 : 1, exo ? 4 : 0);
        r.Tube(Puppet.Chest, Smith.Limb, [(V(0, 0.34f * h, 0.006f), 0.046f, 0.048f), (V(0, 0.36f * h + 0.55f * p.HeadUp, -0.004f), 0.040f, 0.044f)], Tone.Suit);

        // shoulders and arms: plates over a dark suit, a ring of light at the elbow
        var chrome = r.Maybe(0.45f) ? 1 + r.Pick(2) : 0;    // one arm is bare metal
        for (var side = 0; side < 2; ++side)
        {
            var k = side == 0 ? 1 : -1;
            var (arm, fore) = side == 0 ? (Puppet.ArmL, Puppet.ForeL) : (Puppet.ArmR, Puppet.ForeR);
            var skin = chrome == side + 1 ? Tone.Chrome : Tone.Plate;
            var edge = side == 0 ? limbOut : 1 << 5;
            if (net) edge |= 1;
            var big = exo ? 1.45f : outfit == 3 && side == 1 ? 1.35f : street ? 0.95f : 1.05f;
            r.Tube(arm, Smith.Box, [(V(0.034f * k * big, -0.095f * big, 0), 0.040f * t * big, 0.052f * t * big), (V(0.028f * k * big, 0.010f, 0), 0.066f * t * big, 0.070f * t * big), (V(0.004f * k, 0.062f * big, 0), 0.036f * t * big, 0.044f * t * big)], skin, 1.15f, 0, exo || side == 1 ? 1 : 0);
            r.Tube(arm, Smith.Limb, [(V(0, -0.04f, 0), 0.044f * t, 0.047f * t), (V(0, -0.60f * p.Upper, 0), 0.043f * t, 0.048f * t), (V(0, -p.Upper + 0.02f, 0), 0.031f * t, 0.034f * t)], chrome == side + 1 ? Tone.Chrome : Tone.Suit, 1, chrome == side + 1 ? edge : 0);
            r.Tube(arm, Smith.Limb, [(V(0, -p.Upper + 0.022f, 0), 0.035f * t, 0.037f * t), (V(0, -p.Upper + 0.006f, 0), 0.035f * t, 0.037f * t)], Tone.Neon, 1.1f);
            r.Tube(fore, Smith.Limb, [(V(0, -0.010f, 0), 0.030f * t, 0.034f * t), (V(0.004f * k, -0.075f * h, 0), 0.049f * t * (exo ? 1.2f : 1), 0.054f * t * (exo ? 1.2f : 1)), (V(0, -0.80f * p.Fore, 0), 0.038f * t, 0.043f * t), (V(0, -p.Fore + 0.012f, 0), 0.026f * t, 0.030f * t)], skin, 1.1f, edge);
            r.Tube(fore, Smith.Blade, [(V(0, -p.Fore + 0.012f, 0), 0.022f * t, 0.034f * t), (V(0, -p.Fore - 0.045f * h, -0.004f), 0.024f * t, 0.038f * t), (V(-0.006f * k, -p.Fore - 0.095f * h, -0.012f), 0.010f * t, 0.020f * t)], Tone.Suit);
        }

        // legs
        var bag = street ? 1.22f : 1;
        r.Both(Puppet.LegL, Puppet.LegR, Smith.Limb, [(V(0.006f, 0.045f, 0), 0.060f * t, 0.066f * t), (V(0.008f, -0.10f * h, 0), 0.082f * t * bag, 0.086f * t * bag), (V(0, -0.80f * p.Thigh, 0), 0.055f * t * bag, 0.062f * t * bag), (V(0, -p.Thigh + 0.03f, 0), 0.044f * t, 0.048f * t)], Tone.Plate, 1, lit);
        if (blades)
        {
            // sprinter's legs: a bare joint and a bent blade
            r.Both(Puppet.ShinL, Puppet.ShinR, Smith.Limb, [(V(0, 0.040f, -0.010f), 0.034f, 0.044f), (V(0, -0.02f, 0), 0.044f * t, 0.052f * t), (V(0, -0.16f * h, 0.030f), 0.034f * t, 0.044f * t)], Tone.Chrome, 1, 0, 2);
            r.Both(Puppet.ShinL, Puppet.ShinR, Smith.Blade, [(V(0, -0.14f * h, 0.040f), 0.024f, 0.036f), (V(0, -0.27f * h, 0.082f), 0.026f, 0.026f), (V(0, -0.40f * h, 0.046f), 0.026f, 0.022f), (V(0, -p.Shin + 0.012f, -0.045f), 0.026f, 0.024f), (V(0, -p.Shin + 0.012f, -0.135f), 0.020f, 0.010f)], Tone.Neon, 0.75f);
        }
        else
        {
            var boot = exo || street ? 1.22f : 1;
            r.Both(Puppet.ShinL, Puppet.ShinR, Smith.Limb, [(V(0, 0.055f, -0.020f), 0.022f, 0.032f), (V(0, 0.005f, -0.014f), 0.048f * t, 0.056f * t), (V(0, -0.075f * h, -0.006f), 0.038f * t, 0.046f * t)], Tone.Plate, 1.3f, 1);
            r.Both(Puppet.ShinL, Puppet.ShinR, Smith.Limb, [(V(0, -0.03f, 0), 0.042f * t, 0.048f * t), (V(0, -0.15f * h, 0.012f), 0.052f * t * boot, 0.064f * t * boot), (V(0, -0.78f * p.Shin, 0.004f), 0.034f * t * boot, 0.042f * t * boot), (V(0, -p.Shin + 0.055f, 0.004f), 0.034f * boot, 0.042f * boot)], Tone.Plate, 1, lit);
            r.Both(Puppet.ShinL, Puppet.ShinR, Smith.Box, [(V(0, -p.Shin + 0.085f, 0.004f), 0.034f * boot, 0.046f * boot), (V(0, -p.Shin + 0.050f, -0.020f), 0.042f * boot, 0.080f * boot), (V(0, -p.Shin + 0.012f, -0.052f), 0.046f * boot, 0.120f * boot), (V(0, -p.Shin - 0.006f, -0.052f), 0.046f * boot, 0.120f * boot)], Tone.Suit, 1.4f, 0, 4);
        }

        switch (outfit)
        {
            case 0:
                r.Made.Add("long coat");
                r.Cloths.Add(new(Puppet.Pelvis, 0.10f, 0.112f * t, -0.70f * h, 0.27f * h, 0.12f, 0.88f, 8, 0.10f));
                r.Fins(Puppet.Chest, Puppet.Chest, Tone.Plate, 1.4f, 2, V(0.035f, 0.30f * h, -0.11f * t), V(0.080f, 0.45f * h, -0.055f), V(0.105f, 0.47f * h, 0.055f), V(0.13f * t, 0.31f * h, 0.055f));
                break;
            case 1:
                r.Made.Add("exo armour");
                r.Tube(Puppet.Chest, Smith.Eight, [(V(0, 0.205f * h, -0.120f * t), 0.034f, 0.034f), (V(0, 0.205f * h, -0.145f * t), 0.024f, 0.024f)], Tone.Neon, 1.6f, 0, 0, Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI / 2));
                r.Fins(Puppet.Pelvis, Puppet.Pelvis, Tone.Plate, 1.3f, 2, V(0.055f * t, 0.05f, -0.092f * t), V(0.135f * t, 0.04f, -0.03f), V(0.165f * t, -0.17f * h, -0.035f), V(0.085f * t, -0.20f * h, -0.115f * t));
                r.Fins(Puppet.Pelvis, Puppet.Pelvis, Tone.Plate, 1.1f, 2, V(0.055f * t, 0.05f, 0.09f * t), V(0.135f * t, 0.04f, 0.03f), V(0.165f * t, -0.17f * h, 0.045f), V(0.075f * t, -0.20f * h, 0.12f * t));
                foreach (var k in new[] { 1, -1 })
                {
                    r.Tube(Puppet.Chest, Smith.Box, [(V(0.075f * k, 0.10f * h, 0.125f * t), 0.032f, 0.032f), (V(0.080f * k, 0.32f * h, 0.145f * t), 0.046f, 0.046f), (V(0.080f * k, 0.38f * h, 0.140f * t), 0.026f, 0.030f)], Tone.Chrome, 1);
                    r.Tube(Puppet.Chest, Smith.Five, [(V(0.075f * k, 0.10f * h, 0.125f * t), 0.024f, 0.024f), (V(0.075f * k, 0.03f * h, 0.13f * t), 0.004f, 0.004f)], Tone.Neon, 1.6f);
                }
                break;
            case 2:
                r.Made.Add("netrunner suit");
                for (var i = 0; i < 5; ++i)
                    r.B(Puppet.Chest, V(0, (0.03f + 0.065f * i) * h, (0.075f + 0.012f * i) * t), V(0, (0.055f + 0.065f * i) * h, (0.100f + 0.012f * i) * t), 0.022f, 0.006f, Tone.Neon, 1.3f);
                r.Both(Puppet.Chest, Puppet.Chest, V(0.05f, 0.30f * h, 0.09f * t), V(0.035f, 0.36f * h + p.HeadUp * 0.75f, 0.075f), 0.011f, 0.011f, Tone.Chrome);
                r.Tube(Puppet.Pelvis, Smith.Box, [(V(0, 0.030f * h, 0), 0.114f * t, 0.088f * t), (V(0, 0.050f * h, 0), 0.114f * t, 0.088f * t)], Tone.Neon, 1);
                break;
            case 3:
                r.Made.Add("half cape");
                r.Cloths.Add(new(Puppet.Chest, 0.345f * h, 0.155f * t, -0.52f * h, 0.33f * h, 0.42f, 0.86f, 7, 0.16f));
                r.F(Puppet.Chest, Tone.Neon, 0.9f, 0, V(0.150f * t, 0.29f * h, -0.075f * t), V(0.125f * t, 0.31f * h, -0.085f * t), V(-0.105f * t, 0.03f * h, -0.086f * t), V(-0.090f * t, 0.00f, -0.075f * t));
                r.Tube(Puppet.Pelvis, Smith.Box, [(V(0, 0.020f * h, 0), 0.122f * t, 0.094f * t), (V(0, 0.058f * h, 0), 0.118f * t, 0.090f * t)], Tone.Chrome, 1);
                break;
            case 5:
                r.Made.Add("wide robe");
                r.Cloths.Add(new(Puppet.Pelvis, 0.08f, 0.115f * t, -0.84f * h, 0.36f * h, 0, 1, 11, 0.05f, 0.25f));
                foreach (var fore in new[] { Puppet.ForeL, Puppet.ForeR })
                    r.Cloths.Add(new((byte)fore, -0.02f, 0.050f * t, -p.Fore - 0.10f, 0.135f * h, 0, 1, 6, 0.10f, 0.55f));
                r.Tube(Puppet.Pelvis, Smith.Box, [(V(0, 0.010f * h, 0), 0.126f * t, 0.098f * t), (V(0, 0.070f * h, 0), 0.116f * t, 0.090f * t)], Tone.Chrome, 1.1f, 0, 2);
                r.F(Puppet.Pelvis, Tone.Neon, 0.9f, 0, V(-0.035f, 0.02f, -0.125f * t), V(0.035f, 0.02f, -0.125f * t), V(0.050f, -0.62f * h, -0.330f * h), V(-0.050f, -0.62f * h, -0.330f * h));
                r.Fins(Puppet.Chest, Puppet.Chest, Tone.Plate, 1.4f, 2, V(0.03f, 0.36f * h, -0.09f * t), V(0.235f * t, 0.34f * h, -0.02f), V(0.215f * t, 0.27f * h, 0.07f), V(0.05f, 0.30f * h, 0.12f * t));
                break;
            case 6:
                r.Made.Add("poncho");
                r.Cloths.Add(new(Puppet.Chest, 0.37f * h, 0.085f * t, -0.10f * h, 0.36f * h, 0, 1, 10, 0.14f, 0.45f));
                r.Tube(Puppet.Chest, Smith.Eight, [(V(0, 0.335f * h, 0.004f), 0.125f * t, 0.105f * t), (V(0, 0.415f * h, 0.012f), 0.100f * t, 0.090f * t)], Tone.Plate, 1.4f, 0, 2);
                r.B(Puppet.Pelvis, V(-0.14f * t, 0.05f, 0.05f), V(-0.17f * t, -0.12f, 0.08f), 0.035f, 0.030f, Tone.Chrome);
                break;
            default:
                r.Made.Add("street jacket");
                r.Tube(Puppet.Chest, Smith.Rib, [(V(0, 0.08f * h, 0.006f), 0.150f * t, 0.112f * t), (V(0, 0.22f * h, 0.006f), 0.182f * t, 0.128f * t), (V(0, 0.31f * h, 0.006f), 0.172f * t, 0.110f * t), (V(0, 0.36f * h, 0.012f), 0.090f * t, 0.074f * t)], Tone.Chrome, 0.8f, 0, 1);
                r.Fins(Puppet.Chest, Puppet.Chest, Tone.Plate, 1.5f, 4, V(0.02f, 0.27f * h, -0.135f * t), V(0.095f * t, 0.29f * h, -0.12f * t), V(0.115f, 0.43f * h, 0.02f), V(0.060f, 0.42f * h, -0.055f));
                r.Tube(Puppet.Chest, Smith.Box, [(V(0, 0.06f * h, 0.165f * t), 0.085f, 0.040f), (V(0, 0.27f * h, 0.175f * t), 0.095f, 0.050f)], Tone.Plate, 1, 0, 2);
                r.B(Puppet.Chest, V(0.07f, 0.27f * h, 0.18f * t), V(0.09f, 0.27f * h + 0.34f, 0.21f * t), 0.007f, 0.004f, Tone.Chrome);
                r.B(Puppet.Chest, V(0.09f, 0.27f * h + 0.34f, 0.21f * t), V(0.091f, 0.27f * h + 0.36f, 0.21f * t), 0.012f, 0.012f, Tone.Neon, 1.6f);
                break;
        }
        if (r.Maybe(0.25f))
        {
            r.Made.Add("drone");
            r.Tube(Puppet.Loose, Smith.Box, [(V(0.42f, 0.32f * h, 0.02f), 0.030f, 0.040f), (V(0.42f, 0.36f * h, 0.02f), 0.060f, 0.070f), (V(0.42f, 0.385f * h, 0.02f), 0.030f, 0.040f)], Tone.Chrome, 1, 0, 2);
            r.B(Puppet.Loose, V(0.42f, 0.355f * h, -0.05f), V(0.42f, 0.355f * h, -0.065f), 0.016f, 0.012f, Tone.Neon, 1.8f);
        }
    }

    // the head itself: a narrow helmet, chin forward
    private static void Skull(Smith r, float s, Tone tone = Tone.Plate, float light = 1.1f, int seams = 0)
        => r.Tube(Puppet.Head, Smith.Limb, [(V(0, -0.108f, -0.030f) * s, 0.026f * s, 0.040f * s), (V(0, -0.055f, -0.010f) * s, 0.056f * s, 0.072f * s), (V(0, 0.015f, 0) * s, 0.070f * s, 0.084f * s), (V(0, 0.072f, 0.006f) * s, 0.062f * s, 0.080f * s), (V(0, 0.112f, 0.014f) * s, 0.030f * s, 0.046f * s)], tone, light, seams);

    private static void Heads(Smith r, float s, int kind)
    {
        const int H = Puppet.Head;
        void Visor(float y0, float y1, float reach = 0.23f, float slant = 0) => r.Band(H, y0 * s, y1 * s, 0.076f * s, 0.099f * s, 0, -reach, reach, 6, slant * s);
        void Ears() { foreach (var k in new[] { 1, -1 }) r.Tube(H, Smith.Eight, [(V(0.066f * k, 0.005f, 0.012f) * s, 0.030f * s, 0.030f * s), (V(0.086f * k, 0.005f, 0.012f) * s, 0.024f * s, 0.024f * s)], Tone.Chrome, 1.1f, 0, 2, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -MathF.PI / 2 * k)); }
        switch (kind)
        {
            case 0:
                r.Made.Add("wide visor");
                Skull(r, s);
                Visor(-0.018f, 0.026f, 0.25f, 0.010f);
                r.Fins(H, H, Tone.Plate, 1.4f, 1, V(0.068f, 0.055f, 0.02f) * s, V(0.105f, 0.145f, 0.13f) * s, V(0.070f, 0.02f, 0.07f) * s);
                break;
            case 1:
                r.Made.Add("split mask");
                Skull(r, s, Tone.Chrome, 0.9f);
                r.Fins(H, H, Tone.Neon, 1.6f, 0, V(0.008f, -0.004f, -0.103f) * s, V(0.060f, 0.030f, -0.066f) * s, V(0.060f, 0.012f, -0.068f) * s, V(0.010f, -0.024f, -0.103f) * s);
                r.F(H, Tone.Neon, 1.2f, 0, V(-0.004f, -0.035f, -0.101f) * s, V(0.004f, -0.035f, -0.101f) * s, V(0.004f, -0.100f, -0.078f) * s, V(-0.004f, -0.100f, -0.078f) * s);
                r.F(H, Tone.Plate, 1.5f, 1, V(0, 0.095f, -0.075f) * s, V(0, 0.175f, 0.05f) * s, V(0, 0.115f, 0.10f) * s);
                break;
            case 2:
                r.Made.Add("one lens");
                Skull(r, s);
                r.Tube(H, Smith.Eight, [(V(0.022f, 0.008f, -0.080f) * s, 0.036f * s, 0.036f * s), (V(0.022f, 0.008f, -0.112f) * s, 0.028f * s, 0.028f * s)], Tone.Chrome, 1.2f, 0, 2, Quaternion.CreateFromAxisAngle(Vector3.UnitX, -MathF.PI / 2));
                r.B(H, V(0.022f, 0.008f, -0.112f) * s, V(0.022f, 0.008f, -0.118f) * s, 0.020f * s, 0.016f * s, Tone.Neon, 2);
                r.B(H, V(-0.070f, 0.03f, 0.02f) * s, V(-0.105f, 0.27f, 0.07f) * s, 0.008f, 0.003f, Tone.Chrome);
                Ears();
                break;
            case 3:
                r.Made.Add("mohawk");
                Skull(r, s, Tone.Suit, 1.6f);
                for (var i = 0; i < 6; ++i)
                {
                    var a = 0.55f - 0.42f * i;
                    var (sin, cos) = MathF.SinCos(a);
                    var (o, up) = (V(0, 0.018f + 0.092f * cos, -0.088f * sin + 0.008f), V(0, cos, -sin));
                    var back = V(0, -sin, -cos) * -1;
                    r.F(H, Tone.Neon, 0.9f + 0.25f * (i % 2), 0, (o - back * 0.024f) * s, (o + up * (0.115f - 0.010f * i) + back * 0.055f) * s, (o + back * 0.030f) * s);
                }
                Visor(-0.006f, 0.022f, 0.19f, 0.004f);
                break;
            case 4:
                r.Made.Add("hood");
                Skull(r, 0.94f * s, Tone.Suit, 0.7f);
                r.Tube(H, Smith.Rib, [(V(0, -0.135f, 0.030f) * s, 0.108f * s, 0.090f * s), (V(0, -0.03f, 0.024f) * s, 0.102f * s, 0.104f * s), (V(0, 0.075f, 0.026f) * s, 0.080f * s, 0.098f * s), (V(0, 0.150f, 0.075f) * s, 0.020f * s, 0.050f * s)], Tone.Plate, 1, 1 << 1 | 1 << 6);
                r.F(H, Tone.Suit, 0.15f, 0, V(0, 0.090f, -0.100f) * s, V(0.055f, 0.030f, -0.088f) * s, V(0.045f, -0.075f, -0.085f) * s, V(0, -0.110f, -0.088f) * s, V(-0.045f, -0.075f, -0.085f) * s, V(-0.055f, 0.030f, -0.088f) * s);
                r.Fins(H, H, Tone.Neon, 1.8f, 0, V(0.010f, 0.000f, -0.106f) * s, V(0.044f, 0.018f, -0.100f) * s, V(0.040f, 0.002f, -0.100f) * s);
                break;
            case 5:
                r.Made.Add("cat ears");
                Skull(r, s);
                Visor(-0.010f, 0.022f, 0.20f);
                Ears();
                r.Fins(H, H, Tone.Plate, 1.5f, 3, V(0.018f, 0.105f, 0.0f) * s, V(0.082f, 0.205f, 0.012f) * s, V(0.078f, 0.068f, 0.005f) * s);
                break;
            case 6:
                r.Made.Add("cable hair");
                Skull(r, s, Tone.Chrome, 0.8f);
                Visor(-0.004f, 0.018f, 0.24f);
                for (var i = 0; i < 7; ++i)
                {
                    var a = (i - 3) * 0.36f;
                    var (sin, cos) = MathF.SinCos(a);
                    var (p0, p1, p2) = (V(0.052f * sin, 0.075f, 0.040f + 0.035f * cos) * s, V(0.100f * sin, 0.055f - 0.02f * (i % 2), 0.075f + 0.075f * cos) * s, V(0.125f * sin, -0.20f - 0.05f * (i % 3), 0.080f + 0.070f * cos) * s);
                    r.B(H, p0, p1, 0.017f * s, 0.017f * s, Tone.Plate, 1.3f);
                    r.B(H, p1, p2, 0.017f * s, 0.010f * s, Tone.Plate, 1.3f);
                    r.B(H, p2, p2 - V(0, 0.030f), 0.013f * s, 0.007f * s, Tone.Neon, 1.5f);
                }
                break;
            case 7:
                r.Made.Add("demon mask");
                Skull(r, s, Tone.Plate, 1.2f);
                r.Both(H, H, V(0.040f, 0.075f, -0.050f) * s, V(0.085f, 0.140f, -0.080f) * s, 0.017f * s, 0.012f * s, Tone.Chrome, 1.4f);
                r.Both(H, H, V(0.085f, 0.140f, -0.080f) * s, V(0.080f, 0.235f, -0.060f) * s, 0.012f * s, 0.002f, Tone.Neon, 1.3f);
                r.Fins(H, H, Tone.Neon, 2, 0, V(0.014f, -0.004f, -0.102f) * s, V(0.058f, 0.026f, -0.070f) * s, V(0.048f, 0.000f, -0.080f) * s);
                for (var i = -2; i <= 2; ++i)
                    r.F(H, Tone.Neon, 1.2f, 0, V(0.012f * i - 0.004f, -0.052f, -0.098f + 0.004f * i * i) * s, V(0.012f * i + 0.004f, -0.052f, -0.098f + 0.004f * i * i) * s, V(0.011f * i, -0.078f, -0.090f + 0.004f * i * i) * s);
                break;
            case 9:
                r.Made.Add("long tail of hair");
                Skull(r, s, Tone.Chrome, 0.9f);
                Visor(-0.012f, 0.020f, 0.22f, 0.006f);
                r.B(H, V(0, 0.100f, 0.055f) * s, V(0, 0.150f, 0.100f) * s, 0.034f * s, 0.030f * s, Tone.Neon, 1.3f);
                for (var i = -1; i <= 1; ++i)
                {
                    r.Tube(H, Smith.Blade, [(V(0.010f * i, 0.150f, 0.095f) * s, 0.024f * s, 0.030f * s), (V(0.045f * i, 0.060f, 0.215f) * s, 0.030f * s, 0.036f * s), (V(0.060f * i, -0.200f - 0.05f * (1 - Math.Abs(i)), 0.235f) * s, 0.022f * s, 0.026f * s), (V(0.050f * i, -0.420f - 0.08f * (1 - Math.Abs(i)), 0.190f) * s, 0.002f, 0.002f)], i == 0 ? Tone.Neon : Tone.Plate, 1.3f, i == 0 ? 0 : 2);
                }
                break;
            case 10:
                r.Made.Add("crested helmet");
                Skull(r, 1.08f * s, Tone.Plate, 1.2f, 1);
                r.F(H, Tone.Suit, 0.2f, 0, V(-0.060f, 0.022f, -0.080f) * s, V(0, 0.010f, -0.104f) * s, V(0.060f, 0.022f, -0.080f) * s, V(0.058f, -0.012f, -0.084f) * s, V(0, -0.026f, -0.108f) * s, V(-0.058f, -0.012f, -0.084f) * s);
                r.Fins(H, H, Tone.Neon, 2.0f, 0, V(0.010f, 0.004f, -0.110f) * s, V(0.054f, 0.014f, -0.088f) * s, V(0.054f, 0.002f, -0.088f) * s, V(0.010f, -0.010f, -0.110f) * s);
                r.F(H, Tone.Neon, 1.2f, 0, V(0, 0.105f, -0.085f) * s, V(0, 0.250f, -0.035f) * s, V(0, 0.265f, 0.100f) * s, V(0, 0.150f, 0.215f) * s, V(0, 0.020f, 0.200f) * s, V(0, 0.090f, 0.080f) * s);
                r.Fins(H, H, Tone.Chrome, 1.4f, 2, V(0.074f, 0.040f, -0.020f) * s, V(0.125f, 0.150f, 0.075f) * s, V(0.090f, 0.000f, 0.060f) * s);
                break;
            case 11:
                r.Made.Add("scarf and goggles");
                Skull(r, s, Tone.Suit, 1.5f);
                foreach (var k in new[] { 1, -1 })
                {
                    r.Tube(H, Smith.Eight, [(V(0.034f * k, 0.012f, -0.074f) * s, 0.031f * s, 0.031f * s), (V(0.036f * k, 0.012f, -0.104f) * s, 0.026f * s, 0.026f * s)], Tone.Chrome, 1.3f, 0, 2, Quaternion.CreateFromAxisAngle(Vector3.UnitX, -MathF.PI / 2));
                    r.B(H, V(0.036f * k, 0.012f, -0.104f) * s, V(0.036f * k, 0.012f, -0.110f) * s, 0.018f * s, 0.014f * s, Tone.Neon, 2);
                }
                r.Tube(H, Smith.Eight, [(V(0, -0.150f, 0.004f) * s, 0.120f * s, 0.118f * s), (V(0, -0.095f, 0) * s, 0.112f * s, 0.116f * s), (V(0, -0.045f, 0) * s, 0.082f * s, 0.096f * s)], Tone.Plate, 1.5f, 0, 2);
                r.F(H, Tone.Neon, 0.8f, 0, V(0.05f, -0.09f, 0.09f) * s, V(0.09f, -0.13f, 0.07f) * s, V(0.17f, -0.30f, 0.40f) * s, V(0.10f, -0.24f, 0.46f) * s);
                r.F(H, Tone.Plate, 1.4f, 2, V(0.01f, -0.10f, 0.10f) * s, V(0.05f, -0.15f, 0.09f) * s, V(0.06f, -0.42f, 0.36f) * s, V(-0.01f, -0.36f, 0.40f) * s);
                break;
            case 12:
                r.Made.Add("two tails of hair");
                Skull(r, s);
                Visor(-0.014f, 0.024f, 0.20f);
                foreach (var k in new[] { 1, -1 })
                {
                    r.B(H, V(0.062f * k, 0.080f, 0.020f) * s, V(0.098f * k, 0.105f, 0.030f) * s, 0.026f * s, 0.026f * s, Tone.Neon, 1.5f);
                    r.Tube(H, Smith.Blade, [(V(0.098f * k, 0.105f, 0.030f) * s, 0.030f * s, 0.032f * s), (V(0.185f * k, 0.020f, 0.060f) * s, 0.034f * s, 0.040f * s), (V(0.215f * k, -0.210f, 0.080f) * s, 0.026f * s, 0.032f * s), (V(0.185f * k, -0.400f, 0.060f) * s, 0.002f, 0.002f)], Tone.Plate, 1.4f, k > 0 ? 2 : 8);
                }
                break;
            default:
                r.Made.Add("ronin hat");
                Skull(r, s, Tone.Suit, 1.2f);
                r.Tube(H, Smith.Ten, [(V(0, 0.052f, 0.004f) * s, 0.245f * s, 0.245f * s), (V(0, 0.062f, 0.004f) * s, 0.240f * s, 0.240f * s), (V(0, 0.165f, 0.004f) * s, 0.030f * s, 0.030f * s)], Tone.Plate, 1.2f, 0, 1);
                Visor(-0.030f, -0.006f, 0.20f);
                break;
        }
    }

    // held at the origin of the Tool bone (right hand) or the Off bone (left hand), pointing up along +Y
    private static void Weapon(Smith r, Arm arm, float s)
    {
        const int T = Puppet.Tool, O = Puppet.Off, L = Puppet.Loose;
        r.Made.Add(arm.ToString());
        void Rod(int bone, float from, float to, float thick, Tone tone = Tone.Chrome) => r.B(bone, V(0, from) * s, V(0, to) * s, thick, thick, tone);
        // a blade of light: flat, its back in dark metal
        void Edge(int bone, float from, float to, float wide, float bend = 0)
        {
            var mid = (from + to) / 2;
            r.Tube(bone, Smith.Blade, [(V(0, from) * s, 0.30f * wide * s, wide * s), (V(0, mid, bend) * s, 0.28f * wide * s, 0.92f * wide * s), (V(0, to - 1.6f * wide, 2.1f * bend) * s, 0.25f * wide * s, 0.80f * wide * s), (V(0, to, 2.6f * bend + 0.5f * wide) * s, 0.002f, 0.004f)], Tone.Neon, 1.15f);
            r.Tube(bone, Smith.Blade, [(V(0, from, 0.9f * wide) * s, 0.34f * wide * s, 0.40f * wide * s), (V(0, mid, bend + 0.85f * wide) * s, 0.30f * wide * s, 0.36f * wide * s), (V(0, to - 2.2f * wide, 2.0f * bend + 0.7f * wide) * s, 0.10f * wide * s, 0.15f * wide * s)], Tone.Chrome, 1.1f);
        }
        void Guard(int bone, float y, float half) => r.Tube(bone, Smith.Blade, [(V(0, y - 0.018f) * s, 0.55f * half * s, half * s), (V(0, y + 0.018f) * s, 0.40f * half * s, 0.8f * half * s)], Tone.Chrome);
        switch (arm)
        {
            case Arm.SwordShield:
                Rod(T, -0.12f, 0.08f, 0.015f); Guard(T, 0.08f, 0.060f); Edge(T, 0.10f, 0.86f, 0.036f);
                // a shield of light in a metal frame
                r.Tube(O, Smith.Box, [(V(0, -0.40f, -0.07f) * s, 0.030f * s, 0.012f), (V(0, -0.10f, -0.09f) * s, 0.205f * s, 0.020f), (V(0, 0.22f, -0.08f) * s, 0.225f * s, 0.020f), (V(0, 0.32f, -0.06f) * s, 0.130f * s, 0.012f)], Tone.Plate, 1.5f, 0, 6);
                break;
            case Arm.Fists:
                foreach (var b in new[] { T, O })
                {
                    r.Tube(b, Smith.Box, [(V(0, -0.05f) * s, 0.040f * s, 0.045f * s), (V(0, 0.05f) * s, 0.052f * s, 0.058f * s), (V(0, 0.09f) * s, 0.040f * s, 0.045f * s)], Tone.Chrome, 1.2f, 0, 2);
                    for (var i = -1; i <= 1; ++i)
                        r.B(b, V(0.026f * i, 0.08f) * s, V(0.032f * i, 0.24f, 0.02f) * s, 0.010f, 0.002f, Tone.Neon, 1.4f);
                }
                break;
            case Arm.Axe:
                Rod(T, -0.38f, 0.76f, 0.017f);
                r.Tube(T, Smith.Blade, [(V(0, 0.44f, -0.05f) * s, 0.026f, 0.080f * s), (V(0, 0.60f, -0.07f) * s, 0.034f, 0.110f * s), (V(0, 0.74f, -0.05f) * s, 0.026f, 0.080f * s)], Tone.Chrome);
                r.F(T, Tone.Neon, 1.2f, 0, V(0, 0.44f, -0.12f) * s, V(0, 0.30f, -0.30f) * s, V(0, 0.58f, -0.38f) * s, V(0, 0.88f, -0.30f) * s, V(0, 0.74f, -0.12f) * s);
                r.F(T, Tone.Neon, 0.9f, 0, V(0, 0.52f, 0.03f) * s, V(0, 0.68f, 0.03f) * s, V(0, 0.64f, 0.22f) * s);
                break;
            case Arm.Lance:
                Rod(T, -0.85f, 0.78f, 0.015f); Guard(T, 0.78f, 0.055f); Edge(T, 0.80f, 1.24f, 0.042f); r.B(T, V(0, -0.86f) * s, V(0, -1.0f) * s, 0.018f, 0.002f, Tone.Neon);
                break;
            case Arm.Bow:
                r.Tube(O, Smith.Blade, [(V(0, -0.10f, -0.02f) * s, 0.016f, 0.026f), (V(0, 0.10f, -0.02f) * s, 0.016f, 0.026f)], Tone.Chrome, 1.2f);
                foreach (var k in new[] { 1, -1 })
                {
                    r.Tube(O, Smith.Blade, [(V(0, 0.08f * k, -0.03f) * s, 0.018f, 0.032f), (V(0, 0.36f * k, -0.05f) * s, 0.015f, 0.030f), (V(0, 0.62f * k, 0.12f) * s, 0.005f, 0.008f)], Tone.Plate, 1.5f, 1);
                    r.B(O, V(0, 0.61f * k, 0.12f) * s, V(0, 0, 0.14f) * s, 0.0035f, 0.0035f, Tone.Neon, 1.5f);
                }
                break;
            case Arm.Staff:
                Rod(T, -0.75f, 0.66f, 0.014f);
                r.Tube(T, Smith.Blade, [(V(0, 0.70f) * s, 0.010f, 0.010f), (V(0, 0.82f) * s, 0.046f * s, 0.046f * s), (V(0, 0.98f) * s, 0.003f, 0.003f)], Tone.Neon, 1.6f);
                foreach (var k in new[] { 1, -1 })
                    r.F(T, Tone.Chrome, 1.4f, 2, V(0.012f * k, 0.60f) * s, V(0.085f * k, 0.74f) * s, V(0.075f * k, 0.95f) * s, V(0.052f * k, 0.76f) * s);
                break;
            case Arm.Book:
                // a tablet, and the pages of light above it
                r.Tube(O, Smith.Box, [(V(0, 0.035f, -0.03f) * s, 0.150f * s, 0.110f * s), (V(0, 0.055f, -0.03f) * s, 0.150f * s, 0.110f * s)], Tone.Chrome, 1.2f, 0, 2);
                for (var i = 0; i < 3; ++i)
                    r.F(O, Tone.Neon, 0.75f + 0.2f * i, 0, V(-0.12f + 0.09f * i, 0.13f + 0.05f * i, -0.10f + 0.05f * i) * s, V(-0.02f + 0.09f * i, 0.13f + 0.05f * i, -0.10f + 0.05f * i) * s, V(-0.02f + 0.09f * i, 0.29f + 0.05f * i, -0.07f + 0.05f * i) * s, V(-0.12f + 0.09f * i, 0.29f + 0.05f * i, -0.07f + 0.05f * i) * s);
                break;
            case Arm.Daggers:
                foreach (var b in new[] { T, O }) { Rod(b, -0.06f, 0.03f, 0.013f); Edge(b, 0.03f, 0.42f, 0.028f, 0.012f); }
                break;
            case Arm.Gun:
                r.Tube(T, Smith.Box, [(V(0, -0.05f, 0.03f) * s, 0.020f, 0.034f), (V(0, 0.04f, 0.01f) * s, 0.024f, 0.044f), (V(0, 0.26f) * s, 0.024f, 0.036f), (V(0, 0.42f, -0.008f) * s, 0.016f, 0.020f)], Tone.Chrome, 1.2f, 1);
                r.B(T, V(0, 0.42f, -0.008f) * s, V(0, 0.47f, -0.008f) * s, 0.020f, 0.024f, Tone.Neon, 1.7f);
                r.Tube(T, Smith.Blade, [(V(0, 0.10f, -0.05f) * s, 0.012f, 0.020f), (V(0, 0.24f, -0.05f) * s, 0.012f, 0.016f)], Tone.Neon, 1);
                break;
            case Arm.Greatsword:
                Rod(T, -0.24f, 0.12f, 0.017f); Guard(T, 0.13f, 0.110f); Edge(T, 0.16f, 1.36f, 0.072f);
                break;
            case Arm.Globe:
                r.B(O, V(0, 0.22f) * s, V(0, 0.221f) * s, 0.080f * s, 0.080f * s, Tone.Neon, 1.2f);
                for (var i = 0; i < 6; ++i)
                    r.F(L, Tone.Neon, 1, 0, [.. new[] { V(-0.040f, 0.070f), V(0.040f, 0.070f), V(0.040f, -0.070f), V(-0.040f, -0.070f) }.Select(v => Around(v, i / 6f, 0.46f, 0.12f) * s)]);
                break;
            case Arm.Katana:
                Rod(T, -0.20f, 0.05f, 0.013f, Tone.Suit); Guard(T, 0.06f, 0.036f); Edge(T, 0.08f, 1.06f, 0.026f, 0.030f);
                r.B(Puppet.Pelvis, V(0.13f, 0.08f, -0.10f) * s, V(0.20f, -0.10f, 0.58f) * s, 0.022f, 0.014f, Tone.Chrome);
                break;
            case Arm.Rapier:
                Rod(T, -0.10f, 0.05f, 0.012f); Guard(T, 0.05f, 0.050f); Edge(T, 0.08f, 0.98f, 0.016f);
                r.B(O, V(0, 0.18f) * s, V(0, 0.181f) * s, 0.045f, 0.045f, Tone.Neon, 1.6f);
                break;
            case Arm.Gunblade:
                r.B(T, V(0, -0.12f, 0.09f) * s, V(0, 0.02f) * s, 0.018f, 0.024f, Tone.Chrome);
                r.Tube(T, Smith.Box, [(V(0, 0.00f, 0.01f) * s, 0.024f, 0.050f), (V(0, 0.22f, 0.01f) * s, 0.024f, 0.055f), (V(0, 0.42f, 0.03f) * s, 0.014f, 0.022f)], Tone.Chrome, 1.2f, 0, 2);
                Edge(T, 0.16f, 1.02f, 0.046f);
                break;
            case Arm.Chakrams:
                foreach (var b in new[] { T, O })
                    for (var i = 0; i < 8; ++i)
                    {
                        var ((s0, c0), (s1, c1), (sm, cm)) = (MathF.SinCos(MathF.Tau * i / 8), MathF.SinCos(MathF.Tau * (i + 0.92f) / 8), MathF.SinCos(MathF.Tau * (i + 1.0f) / 8));
                        r.F(b, i % 2 == 0 ? Tone.Neon : Tone.Chrome, 1.3f, 0, V(0.15f * s0, 0.15f * c0) * s, V(0.20f * s0, 0.20f * c0) * s, V(0.245f * sm, 0.245f * cm) * s, V(0.15f * s1, 0.15f * c1) * s);
                    }
                break;
            case Arm.Scythe:
                Rod(T, -0.60f, 1.0f, 0.015f); Guard(T, 0.96f, 0.050f);
                r.F(T, Tone.Neon, 1.2f, 0, V(0, 1.06f, 0.06f) * s, V(0, 0.92f, 0.02f) * s, V(0, 0.90f, -0.32f) * s, V(0, 1.08f, -0.26f) * s);
                r.F(T, Tone.Neon, 1.1f, 0, V(0, 1.08f, -0.26f) * s, V(0, 0.90f, -0.32f) * s, V(0, 0.60f, -0.74f) * s);
                break;
            case Arm.Nouliths:
                for (var i = 0; i < 4; ++i)
                {
                    var o = Around(default, i / 4f + 0.125f, 0.50f, 0.25f);
                    r.Tube(L, Smith.Blade, [((o + V(0, -0.20f)) * s, 0.003f, 0.003f), ((o + V(0, 0.02f)) * s, 0.020f, 0.020f), ((o + V(0, 0.08f)) * s, 0.016f, 0.016f)], Tone.Neon, 1.3f);
                    r.Tube(L, Smith.Blade, [((o + V(0, 0.07f)) * s, 0.026f, 0.026f), ((o + V(0, 0.17f)) * s, 0.006f, 0.006f)], Tone.Chrome, 1.2f);
                }
                break;
            case Arm.Twins:
                foreach (var b in new[] { T, O }) { Rod(b, -0.12f, 0.04f, 0.013f); Guard(b, 0.04f, 0.032f); Edge(b, 0.06f, 0.76f, 0.030f, 0.022f); }
                break;
            case Arm.Brush:
                Rod(T, -0.55f, 0.56f, 0.013f); r.B(T, V(0, 0.56f) * s, V(0, 0.64f) * s, 0.018f, 0.040f, Tone.Chrome); r.Tube(T, Smith.Blade, [(V(0, 0.64f) * s, 0.040f, 0.040f), (V(0, 0.74f, 0.01f) * s, 0.034f, 0.034f), (V(0, 0.92f, 0.04f) * s, 0.002f, 0.002f)], Tone.Neon, 1.4f);
                break;
            case Arm.Claws:
                foreach (var b in new[] { T, O })
                    for (var i = -1; i <= 1; ++i)
                        r.Tube(b, Smith.Blade, [(V(0.030f * i, -0.04f) * s, 0.010f, 0.020f), (V(0.045f * i, 0.12f, 0.010f) * s, 0.008f, 0.022f), (V(0.060f * i, 0.32f, -0.05f) * s, 0.001f, 0.002f)], i == 0 ? Tone.Neon : Tone.Chrome, 1.3f);
                break;
        }
    }

    private static Vector3 Around(Vector3 v, float turn, float far, float up)
    {
        var (sin, cos) = MathF.SinCos(MathF.Tau * turn);
        return new(cos * v.X + sin * far, v.Y + up, -sin * v.X + cos * far);
    }

    // ---------------------------------------------------------------- the first bosses: war machines that were people, beasts, or neither
    private static void Fiend(Smith r)
    {
        const int H = Puppet.Head;
        const float s = 1.08f;
        var p = r.P;
        var thick = 1.12f + 0.45f * r.Dice.Next();
        Person(r, 1.12f, thick, r.Pick(4), r.Maybe(0.35f));
        p.Hovers = r.Maybe(0.35f);
        if (p.Hovers)
        {
            // no legs: torn cloth that ends in the air
            r.Made.Add("floats");
            r.Lose(b => b is Puppet.LegL or Puppet.LegR or Puppet.ShinL or Puppet.ShinR);
            r.Cloths.RemoveAll(c => c.Bone == Puppet.Pelvis);
            r.Cloths.Add(new(Puppet.Pelvis, 0.12f, 0.12f * thick, -1.05f, 0.17f, 0, 1, 9, 0.42f));
        }
        else if (r.Maybe(0.45f))
        {
            r.Made.Add("tail");
            Tail(r, 0.20f, 0.046f, 0.7f);
        }
        void Eyes(float up = 0) => r.Fins(H, H, Tone.Neon, 2.4f, 0, V(0.012f, -0.004f + up, -0.104f) * s, V(0.062f, 0.030f + up, -0.070f) * s, V(0.052f, 0.004f + up, -0.080f) * s);
        switch (r.Pick(6))
        {
            case 0:
                r.Made.Add("tall horns");
                Skull(r, s, Tone.Plate, 1.2f); Eyes();
                r.Both(H, H, V(0.045f, 0.075f, -0.01f) * s, V(0.145f, 0.170f, 0.02f) * s, 0.030f, 0.024f, Tone.Chrome, 1.4f);
                r.Both(H, H, V(0.145f, 0.170f, 0.02f) * s, V(0.160f, 0.44f, -0.05f) * s, 0.024f, 0.002f, Tone.Plate, 1.7f);
                break;
            case 1:
                r.Made.Add("swept horns");
                Skull(r, s, Tone.Chrome, 0.9f); Eyes();
                r.Both(H, H, V(0.050f, 0.070f, 0) * s, V(0.17f, 0.11f, 0.07f) * s, 0.032f, 0.028f, Tone.Plate, 1.5f);
                r.Both(H, H, V(0.17f, 0.11f, 0.07f) * s, V(0.235f, -0.02f, 0.04f) * s, 0.028f, 0.020f, Tone.Plate, 1.5f);
                r.Both(H, H, V(0.235f, -0.02f, 0.04f) * s, V(0.200f, -0.11f, -0.14f) * s, 0.020f, 0.002f, Tone.Neon, 1.1f);
                break;
            case 2:
                r.Made.Add("crown of blades");
                Skull(r, s, Tone.Plate, 1.2f); Eyes();
                for (var i = 0; i < 9; ++i)
                {
                    var (sin, cos) = MathF.SinCos(MathF.PI * (0.10f + 0.80f * i / 8));
                    var (o, side) = (new Vector3(cos, sin, 0), new Vector3(-sin, cos, 0) * 0.018f);
                    r.F(H, i % 2 == 0 ? Tone.Neon : Tone.Plate, 1.3f, i % 2 == 0 ? 0 : 3, V(0, 0.03f, 0.03f) + o * 0.09f - side, V(0, 0.03f, 0.05f) + o * (i % 2 == 0 ? 0.36f : 0.27f), V(0, 0.03f, 0.03f) + o * 0.09f + side);
                }
                break;
            case 3:
                r.Made.Add("hood");
                Heads(r, 1.15f, 4);
                break;
            case 4:
                r.Made.Add("halo");
                Skull(r, s, Tone.Chrome, 1); r.Band(H, -0.018f * s, 0.022f * s, 0.078f * s, 0.100f * s, 0, -0.24f, 0.24f, 6, 0.012f);
                for (var i = 0; i < 12; ++i)
                {
                    var ((s0, c0), (s1, c1)) = (MathF.SinCos(MathF.Tau * i / 12), MathF.SinCos(MathF.Tau * (i + 0.74f) / 12));
                    var (r0, r1) = (0.245f, i % 3 == 0 ? 0.36f : 0.275f);
                    r.F(H, i % 3 == 0 ? Tone.Neon : Tone.Chrome, 1.2f, 0, V(r0 * s0, 0.05f + r0 * c0, 0.12f), V(r1 * s0, 0.05f + r1 * c0, 0.12f), V((r1 - 0.03f) * s1, 0.05f + (r1 - 0.03f) * c1, 0.12f), V(r0 * s1, 0.05f + r0 * c1, 0.12f));
                }
                break;
            default:
                r.Made.Add("one great eye");
                r.Tube(H, Smith.Eight, [(V(0, -0.11f, 0), 0.05f, 0.05f), (V(0, -0.02f, 0), 0.105f, 0.105f), (V(0, 0.08f, 0.01f), 0.105f, 0.105f), (V(0, 0.16f, 0.02f), 0.045f, 0.045f)], Tone.Plate, 1.3f, 0, 4);
                r.Tube(H, Smith.Eight, [(V(0, 0.03f, -0.085f), 0.062f, 0.062f), (V(0, 0.03f, -0.125f), 0.046f, 0.046f)], Tone.Chrome, 1.2f, 0, 2, Quaternion.CreateFromAxisAngle(Vector3.UnitX, -MathF.PI / 2));
                r.B(H, V(0, 0.03f, -0.125f), V(0, 0.03f, -0.132f), 0.034f, 0.024f, Tone.Neon, 2.4f);
                break;
        }
        switch (r.Pick(4))
        {
            case 0:
                r.Made.Add("glider wings");
                Wings(r, 1);
                break;
            case 1:
                r.Made.Add("wings of blades");
                foreach (var (bone, k) in new[] { (Puppet.WingL, 1), (Puppet.WingR, -1) })
                    for (var i = 0; i < 5; ++i)
                    {
                        var (sin, cos) = MathF.SinCos(-0.55f + 0.42f * i);
                        var far = 1.12f - 0.10f * MathF.Abs(i - 2.6f);
                        var (o, n) = (new Vector3(k * cos, sin, 0), new Vector3(-k * sin, cos, 0));
                        r.F(bone, i % 2 == 0 ? Tone.Plate : Tone.Neon, i % 2 == 0 ? 1.4f : 0.9f, 1, o * 0.12f, o * 0.50f + n * 0.050f, o * far, o * 0.40f - n * 0.045f);
                    }
                break;
            case 2:
                r.Made.Add("four arms");
                p.Hands = 4;
                r.Both(Puppet.Arm2L, Puppet.Arm2R, Smith.Limb, [(V(0, 0.03f), 0.044f, 0.050f), (V(0, -0.5f * p.Upper), 0.050f, 0.056f), (V(0, -p.Upper), 0.032f, 0.036f)], Tone.Chrome, 1.1f, 2);
                r.Both(Puppet.Fore2L, Puppet.Fore2R, Smith.Limb, [(V(0, 0), 0.034f, 0.038f), (V(0, -0.3f * p.Fore), 0.046f, 0.052f), (V(0, -p.Fore), 0.026f, 0.030f)], Tone.Plate, 1.2f, 2, 1);
                for (var i = -1; i <= 1; ++i)
                    r.Both(Puppet.Fore2L, Puppet.Fore2R, V(0.026f * i, -p.Fore, 0), V(0.050f * i, -p.Fore - 0.24f, -0.04f), 0.014f, 0.002f, i == 0 ? Tone.Neon : Tone.Chrome, 1.3f);
                break;
            default:
                r.Made.Add("shoulder cannons");
                foreach (var k in new[] { 1, -1 })
                {
                    r.Tube(Puppet.Chest, Smith.Box, [(V(0.20f * k, 0.50f, 0.26f), 0.055f, 0.060f), (V(0.20f * k, 0.50f, 0.10f), 0.070f, 0.080f), (V(0.20f * k, 0.50f, -0.14f), 0.048f, 0.055f), (V(0.20f * k, 0.50f, -0.30f), 0.040f, 0.044f)], Tone.Chrome, 1.1f, 0, 4, Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI / 2));
                    r.B(Puppet.Chest, V(0.20f * k, 0.50f, -0.30f), V(0.20f * k, 0.50f, -0.325f), 0.030f, 0.024f, Tone.Neon, 2);
                    r.B(Puppet.Chest, V(0.15f * k, 0.34f, 0.08f), V(0.19f * k, 0.46f, 0.08f), 0.030f, 0.030f, Tone.Suit);
                }
                break;
        }
        ReadOnlySpan<Arm> arms = [Arm.Claws, Arm.Greatsword, Arm.Scythe, Arm.Lance, Arm.Twins, Arm.Staff, Arm.Claws, Arm.Axe];
        p.Arm = arms[r.Pick(arms.Length)];
        Weapon(r, p.Arm, p.Arm == Arm.Claws ? 1.15f : 1.25f);
    }

    // struts with sheets of light between them
    private static void Wings(Smith r, float big)
    {
        foreach (var (bone, k) in new[] { (Puppet.WingL, 1), (Puppet.WingR, -1) })
        {
            Vector3 W(float x, float y) => new(k * x * big, y * big, 0);
            r.B(bone, default, W(0.36f, 0.36f), 0.026f, 0.020f, Tone.Chrome, 1.3f);
            r.B(bone, W(0.36f, 0.36f), W(1.02f, 0.46f), 0.020f, 0.004f, Tone.Chrome, 1.3f);
            r.F(bone, Tone.Plate, 1.1f, 4, W(0.05f, 0), W(0.36f, 0.34f), W(0.50f, -0.20f), W(0.24f, -0.12f));
            r.F(bone, Tone.Plate, 1.3f, 4, W(0.38f, 0.34f), W(0.68f, 0.40f), W(0.84f, -0.12f), W(0.52f, -0.04f));
            r.F(bone, Tone.Plate, 1.5f, 4, W(0.70f, 0.40f), W(1.02f, 0.46f), W(1.14f, 0.08f), W(0.86f, 0.12f));
        }
    }

    private static void Tail(Smith r, float len, float thick, float light)
    {
        if (r.P.Rig == Rig.Beast)
            r.P.TailLong = len;
        r.Tube(Puppet.Tail1, Smith.Limb, [(V(0, 0.01f), thick, thick), (V(0, -len), 0.75f * thick, 0.75f * thick)], Tone.Chrome, light, 1 << 3);
        r.Tube(Puppet.Tail2, Smith.Limb, [(V(0, 0), 0.85f * thick, 0.85f * thick), (V(0, -len), 0.55f * thick, 0.55f * thick)], Tone.Plate, light + 0.2f, 1 << 3);
        r.Tube(Puppet.Tail3, Smith.Blade, [(V(0, 0), 0.6f * thick, 0.6f * thick), (V(0, -0.35f * len), 0.5f * thick, 1.1f * thick), (V(0, -1.35f * len), 0.002f, 0.002f)], Tone.Neon, 1.1f);
    }

    // four legs. Bones: Pelvis = hips, Chest = shoulders, arms = front legs, tail and jaw
    private static void Beast(Smith r)
    {
        var p = r.P;
        p.Rig = Rig.Beast;
        var w = 0.85f + 0.45f * r.Dice.Next();
        (p.Hip, p.Trunk, p.Upper, p.Fore, p.Thigh, p.Shin, p.Wide, p.Tall) = (0.88f, 0.92f, 0.44f, 0.46f, 0.44f, 0.46f, 0.155f * w, 1.55f);
        r.Made.Add(w > 1.1f ? "war hound" : "lean hound");
        var lie = Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI / 2);     // rings stacked along the back
        r.Tube(Puppet.Pelvis, Smith.Rib, [(V(0, 0.02f, 0.14f), 0.070f * w, 0.080f * w), (V(0, 0.02f, 0.02f), 0.150f * w, 0.150f * w), (V(0, 0.01f, -0.18f), 0.120f * w, 0.125f * w)], Tone.Plate, 1.1f, 1, 2, lie);
        r.Tube(Puppet.Pelvis, Smith.Limb, [(V(0, 0.01f, -0.16f), 0.095f * w, 0.100f * w), (V(0, 0.01f, -0.52f), 0.105f * w, 0.115f * w)], Tone.Suit, 1, 0, 0, lie);
        r.Tube(Puppet.Chest, Smith.Rib, [(V(0, 0.00f, 0.44f), 0.115f * w, 0.120f * w), (V(0, 0.00f, 0.22f), 0.185f * w, 0.205f * w), (V(0, 0.01f, -0.02f), 0.180f * w, 0.200f * w), (V(0, 0.05f, -0.16f), 0.095f * w, 0.110f * w)], Tone.Plate, 1.2f, 1 | 1 << 2 | 1 << 5, 0, lie);
        r.Tube(Puppet.Chest, Smith.Limb, [(V(0, 0.08f, -0.08f), 0.105f * w, 0.120f * w), (V(0, 0.34f, -0.40f), 0.066f * w, 0.078f * w)], Tone.Suit, 1.1f, 0, 0, Quaternion.CreateFromAxisAngle(Vector3.UnitX, -0.85f));
        r.Both(Puppet.ArmL, Puppet.ArmR, Smith.Limb, [(V(0.01f, 0.10f, 0.02f), 0.060f * w, 0.080f * w), (V(0.02f, -0.04f, 0), 0.080f * w, 0.115f * w), (V(0, -p.Upper + 0.02f, 0), 0.042f * w, 0.052f * w)], Tone.Plate, 1.2f, 2);
        r.Both(Puppet.ForeL, Puppet.ForeR, Smith.Limb, [(V(0, 0.03f, 0), 0.040f * w, 0.052f * w), (V(0, -0.14f, 0), 0.048f * w, 0.058f * w), (V(0, -p.Fore + 0.04f, 0), 0.028f * w, 0.034f * w)], Tone.Chrome, 1, 0, 1);
        r.Both(Puppet.LegL, Puppet.LegR, Smith.Limb, [(V(0.01f, 0.08f, 0), 0.070f * w, 0.095f * w), (V(0.02f, -0.08f, 0), 0.088f * w, 0.130f * w), (V(0, -p.Thigh + 0.01f, 0), 0.040f * w, 0.050f * w)], Tone.Plate, 1.2f, 2);
        r.Both(Puppet.ShinL, Puppet.ShinR, Smith.Limb, [(V(0, 0.04f, 0.01f), 0.036f * w, 0.050f * w), (V(0, -0.16f, 0.006f), 0.040f * w, 0.046f * w), (V(0, -p.Shin + 0.04f, 0), 0.028f * w, 0.034f * w)], Tone.Chrome, 1, 0, 1);
        foreach (var (a, b, len) in new[] { (Puppet.ForeL, Puppet.ForeR, p.Fore), (Puppet.ShinL, Puppet.ShinR, p.Shin) })
        {
            r.Both(a, b, Smith.Box, [(V(0, -len + 0.06f, -0.010f), 0.034f * w, 0.044f * w), (V(0, -len + 0.005f, -0.040f), 0.052f * w, 0.085f * w)], Tone.Suit, 1.3f);
            for (var i = -1; i <= 1; ++i)
                r.Both(a, b, V(0.030f * i, -len + 0.022f, -0.10f), V(0.040f * i, -len + 0.004f, -0.21f), 0.013f, 0.002f, Tone.Neon, 1.2f);
        }
        // a wedge of a head, a jaw that opens, a slit for an eye
        r.Tube(Puppet.Head, Smith.Rib, [(V(0, 0.02f, 0.10f), 0.060f * w, 0.060f * w), (V(0, 0.03f, 0), 0.105f * w, 0.085f * w), (V(0, 0.00f, -0.18f), 0.066f * w, 0.056f * w), (V(0, -0.02f, -0.38f), 0.026f * w, 0.026f * w)], Tone.Plate, 1.25f, 1, 0, lie);
        r.Tube(Puppet.Jaw, Smith.Blade, [(V(0, 0.01f, 0.02f), 0.070f * w, 0.030f * w), (V(0, 0, -0.16f), 0.050f * w, 0.026f * w), (V(0, 0.005f, -0.34f), 0.014f, 0.010f)], Tone.Chrome, 1, 0, 0, lie);
        for (var i = 0; i < 4; ++i)
            r.Both(Puppet.Head, Puppet.Head, V((0.058f - 0.009f * i) * w, -0.035f, -0.12f - 0.065f * i), V((0.054f - 0.009f * i) * w, -0.110f, -0.13f - 0.065f * i), 0.011f, 0.001f, Tone.Neon, 1.3f);
        r.Fins(Puppet.Head, Puppet.Head, Tone.Neon, 2.4f, 0, V(0.030f * w, 0.092f * w + 0.01f, -0.14f), V(0.108f * w, 0.070f, 0.00f), V(0.100f * w, 0.040f, -0.03f), V(0.060f * w, 0.050f, -0.15f));
        switch (r.Pick(3))
        {
            case 0:
                r.Made.Add("ears"); r.Fins(Puppet.Head, Puppet.Head, Tone.Plate, 1.5f, 1, V(0.03f * w, 0.09f, 0.02f), V(0.12f * w, 0.30f, 0.16f), V(0.10f * w, 0.05f, 0.09f));
                break;
            case 1:
                r.Made.Add("horns"); r.Both(Puppet.Head, Puppet.Head, V(0.06f, 0.09f, 0.03f), V(0.19f, 0.20f, 0.10f), 0.032f, 0.024f, Tone.Chrome, 1.3f); r.Both(Puppet.Head, Puppet.Head, V(0.19f, 0.20f, 0.10f), V(0.23f, 0.42f, -0.10f), 0.024f, 0.002f, Tone.Plate, 1.6f);
                break;
            default:
                r.Made.Add("one horn"); r.B(Puppet.Head, V(0, 0.08f, -0.10f), V(0, 0.44f, -0.36f), 0.030f, 0.002f, Tone.Neon, 1.2f);
                break;
        }
        var back = r.Maybe(0.6f);
        if (back)
        {
            r.Made.Add("blades on its back");
            for (var i = 0; i < 4; ++i)
                r.F(Puppet.Chest, i % 2 == 0 ? Tone.Plate : Tone.Neon, 1.2f, 1, V(0, 0.18f * w, 0.38f - 0.15f * i), V(0, 0.52f + 0.05f * i, 0.52f - 0.15f * i), V(0, 0.19f * w, 0.28f - 0.15f * i));
            for (var i = 0; i < 2; ++i)
                r.F(Puppet.Pelvis, i % 2 == 0 ? Tone.Neon : Tone.Plate, 1.1f, 1, V(0, 0.13f * w, 0.02f - 0.18f * i), V(0, 0.40f, 0.18f - 0.18f * i), V(0, 0.12f * w, -0.10f - 0.18f * i));
        }
        if (!back || r.Maybe(0.35f))
        {
            r.Made.Add("wings");
            Wings(r, 1.18f);
        }
        Tail(r, 0.34f, 0.066f * w, 0.9f);
    }

    // a core that hangs in the air, with rings, shards or arms around it. Bones: Chest = the core, Loose = what circles it, Head = its eye
    private static void Machine(Smith r)
    {
        var p = r.P;
        (p.Rig, p.Hovers, p.Tall, p.Hip) = (Rig.Machine, true, 1.9f, 1.05f);
        var core = r.Pick(3);
        r.Made.Add(core switch { 0 => "armoured core", 1 => "spindle", _ => "twin core" });
        if (core == 0)
        {
            r.Tube(Puppet.Chest, Smith.Eight, [(V(0, -0.36f), 0.10f, 0.10f), (V(0, -0.20f), 0.29f, 0.29f), (V(0, -0.03f), 0.34f, 0.34f)], Tone.Plate, 1.2f, 0, 4);
            r.Tube(Puppet.Chest, Smith.Eight, [(V(0, 0.03f), 0.34f, 0.34f), (V(0, 0.20f), 0.29f, 0.29f), (V(0, 0.36f), 0.10f, 0.10f)], Tone.Plate, 1.3f, 0, 1);
            r.Tube(Puppet.Chest, Smith.Eight, [(V(0, -0.04f), 0.27f, 0.27f), (V(0, 0.04f), 0.27f, 0.27f)], Tone.Neon, 1.3f);
        }
        else if (core == 1)
        {
            r.Tube(Puppet.Chest, Smith.Limb, [(V(0, 0.03f), 0.25f, 0.25f), (V(0, 0.16f), 0.21f, 0.21f), (V(0, 0.68f), 0.004f, 0.004f)], Tone.Plate, 1.3f, 1 | 4 | 16, 1);
            r.Tube(Puppet.Chest, Smith.Limb, [(V(0, -0.82f), 0.004f, 0.004f), (V(0, -0.16f), 0.21f, 0.21f), (V(0, -0.03f), 0.25f, 0.25f)], Tone.Plate, 1.2f, 1 | 4 | 16, 4);
            r.Tube(Puppet.Chest, Smith.Limb, [(V(0, -0.04f), 0.17f, 0.17f), (V(0, 0.04f), 0.17f, 0.17f)], Tone.Neon, 1.4f);
        }
        else
        {
            r.B(Puppet.Chest, V(0, 0.27f), V(0, 0.271f), 0.25f, 0.25f, Tone.Plate, 1.3f);
            r.B(Puppet.Chest, V(0, -0.26f), V(0, -0.261f), 0.19f, 0.19f, Tone.Chrome, 1.1f);
            r.B(Puppet.Chest, V(0, -0.12f), V(0, 0.08f), 0.06f, 0.06f, Tone.Neon, 1.5f);
        }
        var y = core == 2 ? 0.27f : core == 0 ? 0.12f : 0.08f;
        var z = core == 0 ? -0.31f : -0.23f;
        r.Tube(Puppet.Head, Smith.Eight, [(V(0, y, z + 0.06f), 0.11f, 0.11f), (V(0, y, z - 0.04f), 0.085f, 0.085f)], Tone.Chrome, 1.2f, 0, 2, Quaternion.CreateFromAxisAngle(Vector3.UnitX, -MathF.PI / 2));
        r.B(Puppet.Head, V(0, y, z - 0.04f), V(0, y, z - 0.055f), 0.060f, 0.040f, Tone.Neon, 2.2f);
        switch (r.Pick(3))
        {
            case 0:
                r.Made.Add("two rings");
                for (var i = 0; i < 12; ++i)
                {
                    var ((s0, c0), (s1, c1)) = (MathF.SinCos(MathF.Tau * i / 12), MathF.SinCos(MathF.Tau * (i + 0.80f) / 12));
                    var tone = i % 4 == 0 ? Tone.Neon : Tone.Plate;
                    r.F(Puppet.Loose, tone, 1.3f, 0, V(0.62f * s0, 0.03f, 0.62f * c0), V(0.72f * s0, 0, 0.72f * c0), V(0.72f * s1, 0, 0.72f * c1), V(0.62f * s1, 0.03f, 0.62f * c1));
                    r.F(Puppet.Off, i % 4 == 2 ? Tone.Neon : Tone.Chrome, 1.3f, 0, V(0.48f * s0, 0.48f * c0), V(0.56f * s0, 0.56f * c0), V(0.56f * s1, 0.56f * c1), V(0.48f * s1, 0.48f * c1));
                }
                break;
            case 1:
                r.Made.Add("shards");
                for (var i = 0; i < 7; ++i)
                {
                    var o = Around(default, i / 7f, 0.62f + 0.12f * r.Dice.Next(), 0.5f * (r.Dice.Next() - 0.5f));
                    var h = 0.20f + 0.16f * r.Dice.Next();
                    r.Tube(Puppet.Loose, Smith.Blade, [(o - V(0, 1.4f * h), 0.003f, 0.003f), (o, 0.055f, 0.055f), (o + V(0, h), 0.003f, 0.003f)], i % 3 == 0 ? Tone.Neon : Tone.Plate, 1.4f, i % 3 == 0 ? 0 : 1);
                }
                break;
            default:
                r.Made.Add("hanging arms");
                foreach (var (arm, fore, k) in new[] { (Puppet.ArmL, Puppet.ForeL, 1), (Puppet.ArmR, Puppet.ForeR, -1), (Puppet.Arm2L, Puppet.Fore2L, 1), (Puppet.Arm2R, Puppet.Fore2R, -1) })
                {
                    r.Tube(arm, Smith.Limb, [(V(0, 0.02f), 0.050f, 0.056f), (V(0.02f * k, -0.18f), 0.055f, 0.062f), (V(0.05f * k, -0.44f), 0.030f, 0.034f)], Tone.Plate, 1.3f, 2);
                    r.Tube(fore, Smith.Limb, [(V(0, 0.02f), 0.032f, 0.036f), (V(0, -0.14f), 0.042f, 0.048f), (V(0, -0.44f), 0.022f, 0.026f)], Tone.Chrome, 1.1f, 0, 1);
                    for (var i = -1; i <= 1; ++i)
                        r.B(fore, V(0.024f * i, -0.42f), V(0.065f * i, -0.70f, -0.04f), 0.015f, 0.002f, i == 0 ? Tone.Neon : Tone.Chrome, 1.3f);
                }
                p.Hands = 4;
                (p.Upper, p.Fore, p.Wide, p.Trunk) = (0.44f, 0.44f, 0.30f, 0.20f);
                break;
        }
        if (r.Maybe(0.6f))
        {
            r.Made.Add("crest");
            for (var i = -2; i <= 2; ++i)
                r.F(Puppet.Chest, i % 2 == 0 ? Tone.Neon : Tone.Plate, 1.2f, 3, V(0.10f * i - 0.035f, 0.26f, 0.05f), V(0.24f * i, 0.70f - 0.08f * Math.Abs(i), 0.10f), V(0.10f * i + 0.035f, 0.26f, 0.05f));
        }
    }
}
