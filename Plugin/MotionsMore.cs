namespace Afterimage;

// More moves for people, most of them for one kind of weapon only: a bard does not strike as a warrior does. Written as those in Motions.cs
public static partial class Motions
{
    private const float Full = 6.283f; // one turn. A weapon may end a turn or two further on: it is the same place

    // In parts, called from the start of Motions: the runtime needs some hundred bytes of memory for every number in a method while it
    // translates it, and all moves in one piece took 11 MB
    private static void Make()
    {
        Make1();
        Make2();
        Make3();
        Make4();
        Make5();
        Make6();
        Make7();
        Make8();
        Make9();
        Make10();
        Make11();
        Make12();
        Make13();
        Make14();
        Make15();
        Lists();
    }

    // ---------------------------------------------------------------- one blade
    public static Move Mill = null!, Pirouette = null!, Pommel = null!, Lunge = null!, StepIn = null!, Undercut = null!;
    private static void Make1()
    {
        Mill = new("windmill", 0.95f, true, (0.14f, K(twist: 0.50f, ru: 2.2f, ro: 0.5f, rb: 0.5f, ra: 0.6f)), (0.32f, K(lean: -0.15f, twist: -0.40f, ru: 1.1f, ro: 0.1f, rb: 0.2f, ra: -2.4f)), (0.46f, K(twist: 0.15f, ru: 1.5f, ro: 0.6f, rb: 0.7f, ra: -5.6f)), (0.64f, K(lean: -0.32f, twist: -0.50f, ru: 0.8f, ro: 0.05f, rb: 0.1f, ra: -8.4f, thL: 0.75f, knL: -0.85f, fwd: 0.12f)), (0.80f, K(lean: -0.28f, twist: -0.45f, ru: 0.75f, ro: 0.05f, rb: 0.12f, ra: -8.4f, thL: 0.7f, knL: -0.8f, fwd: 0.10f))) { Till = 0.74f, Land = 0.60f };
        Pirouette = new("turn and cut", 0.80f, true, (0.20f, K(lean: 0.05f, twist: -0.70f, ru: 1.2f, ro: -0.5f, rb: 0.9f, ra: -1.0f, spin: 0)), (0.48f, K(twist: 0.60f, ru: 1.5f, ro: 1.1f, rb: 0.05f, ra: -1.57f, lu: 1.3f, lo: 0.8f, thR: 0.35f, knR: -1.3f, spin: 4.2f)), (0.68f, K(lean: -0.10f, twist: 0.90f, ru: 1.6f, ro: 1.2f, rb: 0.1f, ra: -1.3f, thR: 0, knR: -0.4f, spin: Full))) { Till = 0.70f };
        Pommel = new("pommel", 0.55f, false, (0.26f, K(twist: 0.60f, ru: 0.8f, ro: 0.4f, rb: 2.1f, ra: 0.9f)), (0.44f, K(lean: -0.28f, twist: -0.60f, ru: 1.45f, ro: -0.05f, rb: 0.45f, ra: 1.4f, thL: 0.75f, knL: -0.8f, fwd: 0.16f)), (0.62f, K(lean: -0.22f, twist: -0.50f, ru: 1.40f, rb: 0.6f, ra: 1.3f, thL: 0.7f, knL: -0.75f, fwd: 0.12f)));
        Lunge = new("long lunge", 0.80f, true, (0.24f, K(lean: 0.12f, twist: 0.85f, ru: 0.9f, ro: 0.5f, rb: 1.9f, ra: -1.5f, thL: 0.7f, knL: -1.5f)), (0.42f, K(lean: -0.55f, twist: -0.75f, ru: 1.65f, ro: 0, rb: 0.02f, ra: -1.6f, lu: -0.9f, lo: 0.5f, lb: 0.2f, thL: 1.40f, knL: -1.30f, thR: -0.80f, knR: -0.05f, fwd: 0.42f)), (0.68f, K(lean: -0.52f, twist: -0.70f, ru: 1.60f, ro: 0, rb: 0.05f, ra: -1.6f, lu: -0.9f, lo: 0.5f, lb: 0.2f, thL: 1.38f, knL: -1.28f, thR: -0.78f, knR: -0.05f, fwd: 0.38f)));
        StepIn = new("cut in passing", 0.82f, true, (0.22f, K(lean: -0.30f, twist: 1.00f, ru: 0.5f, ro: 0.9f, rb: 0.4f, ra: -2.0f, thL: 0.9f, knL: -1.3f)), (0.44f, K(lean: -0.40f, twist: -0.80f, ru: 1.25f, ro: 0.1f, rb: 0.05f, ra: -1.6f, thL: 0.95f, knL: -0.9f, thR: -0.6f, knR: -0.4f, fwd: 0.55f)), (0.66f, K(lean: -0.20f, twist: -1.10f, headY: 0.7f, ru: 1.6f, ro: -0.4f, rb: 0.1f, ra: -0.9f, thL: 0.7f, knL: -0.8f, fwd: 0.50f))) { Till = 0.62f };
        Undercut = new("scoop", 0.72f, true, (0.24f, K(lean: -0.35f, twist: -0.75f, headY: 0.4f, ru: 0.3f, ro: -0.5f, rb: 0.5f, ra: -2.8f, thL: 1.0f, knL: -1.4f, thR: 0.4f, knR: -1.3f)), (0.46f, K(lean: 0.10f, twist: 0.75f, headY: -0.3f, ru: 2.2f, ro: 0.9f, rb: 0.05f, ra: -0.4f, thL: 0.3f, knL: -0.3f, air: 0.08f)), (0.66f, K(lean: 0.12f, twist: 0.85f, ru: 2.4f, ro: 0.95f, rb: 0.15f, ra: 0.1f, air: 0)));
    }

    // ---------------------------------------------------------------- with a shield, or as if there were one
    public static Move Bash = null!, Barge = null!, Judge = null!;
    private static void Make2()
    {
        Bash = new("shield first", 0.66f, false, (0.24f, K(lean: 0.08f, twist: -0.80f, lu: 0.7f, lo: 0.3f, lb: 1.9f, ru: 0.2f, ro: 0.6f, rb: 0.9f)), (0.42f, K(lean: -0.38f, twist: 0.80f, lu: 1.45f, lo: 0.05f, lb: 0.55f, ru: -0.3f, ro: 0.6f, rb: 0.9f, thL: 1.0f, knL: -0.95f, thR: -0.5f, knR: -0.2f, fwd: 0.30f)), (0.62f, K(lean: -0.30f, twist: 0.70f, lu: 1.40f, lb: 0.7f, thL: 0.95f, knL: -0.9f, thR: -0.45f, knR: -0.2f, fwd: 0.26f))) { Flash = 1 };
        Barge = new("shoulder first", 0.80f, false, (0.24f, K(lean: 0.10f, twist: -0.50f, lu: 0.6f, lo: -0.2f, lb: 1.9f, ru: -0.4f, ro: 0.4f, rb: 1.0f, thR: 0.7f, knR: -1.4f)), (0.44f, K(lean: -0.62f, twist: 1.00f, headX: 0.3f, headY: -0.6f, lu: 0.4f, lo: -0.3f, lb: 2.0f, ru: -0.7f, ro: 0.5f, rb: 0.9f, thL: 1.1f, knL: -1.1f, thR: -0.7f, knR: -0.2f, fwd: 0.48f)), (0.66f, K(lean: -0.50f, twist: 0.90f, headX: 0.3f, lu: 0.4f, lb: 1.9f, thL: 1.0f, knL: -1.05f, thR: -0.6f, knR: -0.3f, fwd: 0.42f)));
        Judge = new("up and judged", 0.92f, true, (0.34f, K(lean: 0.14f, headX: 0.35f, ru: 3.0f, ro: 0.15f, rb: 0.05f, ra: 0, lu: 1.2f, lo: 0.9f, lb: 0.3f)), (0.52f, K(lean: -0.45f, twist: -0.35f, ru: 0.9f, ro: 0.05f, rb: 0.05f, ra: -1.9f, lu: -0.5f, lo: 0.6f, lb: 0.4f, thL: 1.35f, knL: -1.35f, thR: 0.05f, knR: -1.45f)), (0.76f, K(lean: -0.40f, twist: -0.30f, ru: 0.85f, ro: 0.05f, rb: 0.08f, ra: -1.95f, lu: -0.5f, lo: 0.6f, lb: 0.4f, thL: 1.30f, knL: -1.35f, thR: 0.05f, knR: -1.45f)));
    }

    // ---------------------------------------------------------------- heavy ones: axe, greatsword
    public static Move Heave = null!, Hew = null!, Hammer = null!, Split = null!, Shove = null!;
    private static void Make3()
    {
        Heave = new("heave", 1.00f, true, (0.34f, K(lean: -0.40f, twist: 1.10f, headY: -0.5f, ru: 0.1f, ro: 0.8f, rb: 0.3f, ra: -2.7f, thL: 0.7f, knL: -1.2f, thR: 0.6f, knR: -1.3f)), (0.54f, K(lean: 0.22f, twist: -0.60f, headX: 0.2f, ru: 2.5f, ro: 0.1f, rb: 0.05f, ra: -0.2f, thL: 0.5f, knL: -0.4f, thR: -0.3f, knR: -0.3f, air: 0.10f)), (0.74f, K(lean: 0.28f, twist: -0.80f, headX: 0.2f, ru: 2.8f, ro: -0.1f, rb: 0.3f, ra: 0.6f, air: 0))) { Till = 0.70f };
        Hew = new("hew twice", 1.10f, true, (0.18f, K(lean: 0.10f, twist: 0.90f, ru: 2.0f, ro: 0.8f, rb: 0.6f, ra: 0.4f)), (0.34f, K(lean: -0.30f, twist: -0.80f, ru: 0.8f, ro: 0, rb: 0.05f, ra: -1.9f, thL: 0.7f, knL: -0.8f)), (0.52f, K(lean: 0.10f, twist: -0.90f, ru: 2.1f, ro: -0.5f, rb: 0.7f, ra: 0.4f)), (0.70f, K(lean: -0.35f, twist: 0.80f, ru: 0.9f, ro: 0.7f, rb: 0.05f, ra: -1.9f, thR: 0.75f, knR: -0.85f, thL: -0.2f, knL: -0.4f, fwd: 0.14f)), (0.84f, K(lean: -0.30f, twist: 0.75f, ru: 0.85f, ro: 0.75f, rb: 0.1f, ra: -1.95f, thR: 0.7f, knR: -0.8f, fwd: 0.12f))) { Till = 0.80f };
        Hammer = new("round and round", 1.20f, true, (0.14f, K(lean: 0.05f, twist: 0.80f, ru: 1.2f, ro: 0.9f, rb: 0.2f, ra: -1.5f, thL: 0.5f, knL: -0.9f, spin: 0)), (0.40f, K(lean: 0.20f, twist: 0.10f, ru: 1.5f, ro: 0.4f, rb: 0.03f, ra: -1.57f, thR: 0.3f, knR: -1.0f, spin: -5.4f)), (0.62f, K(lean: 0.22f, twist: 0, ru: 1.6f, ro: 0.2f, rb: 0.03f, ra: -1.57f, thL: 0.5f, knL: -1.0f, spin: -2 * Full + 0.6f)), (0.80f, K(lean: -0.30f, twist: -0.70f, ru: 1.2f, ro: 0, rb: 0.05f, ra: -1.8f, thL: 0.8f, knL: -0.9f, spin: -2 * Full))) { From = 0.16f, Till = 0.82f, Land = 0.62f };
        Split = new("split the log", 1.00f, true, (0.36f, K(lean: 0.34f, headX: 0.15f, ru: 3.1f, ro: 0.15f, rb: 0.9f, ra: 1.5f, air: 0.04f)), (0.50f, K(lean: -0.70f, headX: 0.3f, ru: 0.7f, ro: 0, rb: 0.05f, ra: -1.40f, thL: 0.7f, knL: -1.3f, thR: 0.7f, knR: -1.35f, air: 0)), (0.76f, K(lean: -0.64f, headX: 0.3f, ru: 0.65f, ro: 0, rb: 0.08f, ra: -1.42f, thL: 0.7f, knL: -1.25f, thR: 0.7f, knR: -1.3f))) { Till = 0.62f };
        Shove = new("flat of the blade", 0.80f, true, (0.28f, K(lean: 0.10f, twist: 0.40f, ru: 0.9f, ro: 0.1f, rb: 1.9f, ra: 0.1f)), (0.46f, K(lean: -0.36f, twist: -0.20f, ru: 1.5f, ro: 0, rb: 0.15f, ra: 0.0f, thL: 0.95f, knL: -0.95f, thR: -0.45f, knR: -0.2f, fwd: 0.26f)), (0.66f, K(lean: -0.30f, twist: -0.15f, ru: 1.45f, ro: 0, rb: 0.25f, ra: 0.0f, thL: 0.9f, knL: -0.9f, fwd: 0.22f)));
    }

    // ---------------------------------------------------------------- long ones: lance, scythe
    public static Move Stabs = null!, Vault = null!, Wheel = null!, Reap = null!, Sow = null!, Skewer = null!;
    private static void Make4()
    {
        Stabs = new("three stabs", 0.98f, true, (0.12f, K(twist: 0.60f, ru: 0.3f, ro: 0.3f, rb: 1.6f, ra: -1.5f)), (0.24f, K(lean: -0.22f, twist: -0.45f, ru: 1.45f, ro: 0.02f, rb: 0.05f, ra: -1.35f, thL: 0.7f, knL: -0.7f, fwd: 0.10f)), (0.36f, K(twist: 0.40f, ru: 0.5f, rb: 1.5f, ra: -1.5f)), (0.48f, K(lean: -0.26f, twist: -0.50f, ru: 1.45f, ro: 0.02f, rb: 0.05f, ra: -1.57f, thL: 0.8f, knL: -0.8f, fwd: 0.16f)), (0.60f, K(twist: 0.50f, ru: 0.4f, rb: 1.6f, ra: -1.5f)), (0.74f, K(lean: -0.36f, twist: -0.60f, ru: 1.40f, ro: 0.02f, rb: 0.03f, ra: -1.80f, thL: 1.05f, knL: -1.0f, thR: -0.6f, knR: -0.1f, fwd: 0.28f)), (0.86f, K(lean: -0.32f, twist: -0.55f, ru: 1.40f, rb: 0.08f, ra: -1.75f, thL: 1.0f, knL: -1.0f, thR: -0.55f, knR: -0.1f, fwd: 0.24f))) { From = 0.12f, Till = 0.82f, Land = 0.24f };
        Vault = new("vault", 1.10f, true, (0.18f, K(lean: -0.40f, ru: 1.6f, ro: 0.05f, rb: 0.3f, ra: -2.7f, thL: 0.9f, knL: -1.5f, thR: 0.6f, knR: -1.5f, air: 0)), (0.40f, K(lean: -0.10f, headX: -0.3f, ru: 0.7f, ro: 0.05f, rb: 0.1f, ra: -3.1f, thL: 1.5f, knL: -0.4f, thR: 1.3f, knR: -0.6f, air: 0.66f)), (0.56f, K(lean: 0.25f, twist: 0.30f, ru: 2.9f, ro: 0.2f, rb: 0.6f, ra: 0.6f, thL: 1.0f, knL: -1.5f, thR: 0.3f, knR: -1.4f, air: 0.50f, fwd: 0.14f)), (0.68f, K(lean: -0.60f, twist: -0.30f, ru: 0.8f, ro: 0.02f, rb: 0.05f, ra: -2.3f, thL: 1.35f, knL: -1.7f, thR: 0.1f, knR: -1.5f, air: 0, fwd: 0.26f)), (0.84f, K(lean: -0.50f, ru: 0.75f, rb: 0.08f, ra: -2.3f, thL: 1.25f, knL: -1.6f, thR: 0.1f, knR: -1.45f, fwd: 0.22f))) { From = 0.54f, Till = 0.78f, Land = 0.68f };
        Wheel = new("wheel it", 1.05f, true, (0.16f, K(lean: 0.04f, ru: 1.3f, ro: 0.3f, rb: 0.7f, ra: 0.0f)), (0.32f, K(ru: 1.4f, ro: 0.3f, rb: 0.6f, ra: -3.2f)), (0.48f, K(ru: 1.4f, ro: 0.3f, rb: 0.6f, ra: -6.4f)), (0.62f, K(twist: 0.40f, ru: 1.6f, ro: 0.4f, rb: 0.6f, ra: -9.2f)), (0.78f, K(lean: -0.30f, twist: -0.70f, ru: 1.3f, ro: 0, rb: 0.05f, ra: -14.1f, thL: 0.85f, knL: -0.9f, thR: -0.4f, knR: -0.3f, fwd: 0.16f)), (0.88f, K(lean: -0.25f, twist: -0.6f, ru: 1.25f, rb: 0.1f, ra: -14.1f, thL: 0.8f, knL: -0.85f, fwd: 0.12f))) { Till = 0.84f, Land = 0.76f };
        Reap = new("reap", 0.92f, true, (0.30f, K(lean: -0.15f, twist: 1.20f, headY: -0.6f, ru: 1.5f, ro: 1.2f, rb: 0.05f, ra: -1.4f, thL: 0.6f, knL: -0.8f)), (0.52f, K(lean: -0.30f, twist: -0.90f, headY: 0.3f, ru: 1.1f, ro: 0.1f, rb: 0.3f, ra: -1.9f, thL: 0.8f, knL: -1.0f, thR: 0.2f, knR: -0.9f)), (0.70f, K(lean: 0.15f, twist: -1.10f, headY: 0.5f, ru: 0.4f, ro: -0.3f, rb: 1.6f, ra: -1.7f, fwd: -0.10f)), (0.84f, K(lean: 0.10f, twist: -0.9f, ru: 0.4f, ro: -0.2f, rb: 1.5f, ra: -1.6f))) { Till = 0.72f };
        Sow = new("over the shoulders", 1.00f, true, (0.20f, K(twist: 0.70f, ru: 1.8f, ro: 0.9f, rb: 1.3f, ra: 0.8f, spin: 0)), (0.44f, K(lean: -0.20f, twist: -0.60f, ru: 2.2f, ro: 0.2f, rb: 0.4f, ra: -1.0f, spin: -2.2f)), (0.62f, K(lean: -0.10f, twist: 0.50f, ru: 1.4f, ro: 0.9f, rb: 0.1f, ra: -1.6f, thR: 0.4f, knR: -0.9f, spin: -4.6f)), (0.80f, K(lean: -0.34f, twist: -0.60f, ru: 1.0f, ro: 0.05f, rb: 0.1f, ra: -1.9f, thL: 0.8f, knL: -0.9f, spin: -Full))) { From = 0.20f, Till = 0.82f, Land = 0.44f };
        Skewer = new("from above", 0.90f, true, (0.32f, K(lean: 0.16f, headX: 0.1f, ru: 2.9f, ro: 0.4f, rb: 0.9f, ra: -2.5f, thL: 0.9f, knL: -1.5f)), (0.48f, K(lean: -0.55f, headX: 0.25f, ru: 1.2f, ro: 0.05f, rb: 0.1f, ra: -1.80f, thL: 0.95f, knL: -1.2f, thR: 0.2f, knR: -1.1f, fwd: 0.12f)), (0.74f, K(lean: -0.50f, headX: 0.25f, ru: 1.1f, ro: 0.05f, rb: 0.15f, ra: -1.80f, thL: 0.95f, knL: -1.2f, thR: 0.2f, knR: -1.1f, fwd: 0.12f)));
    }

    // ---------------------------------------------------------------- fists
    public static Move Combo = null!, KneeUp = null!, AxeKick = null!, Palm = null!, FlyKick = null!, FlipKick = null!, Elbow = null!, SweepKick = null!;
    private static void Make5()
    {
        Combo = new("one two three", 1.00f, false, (0.10f, K(twist: -0.4f, lu: 0.7f, lb: 1.8f, ru: 0.6f, rb: 1.9f)), (0.22f, K(lean: -0.12f, twist: 0.55f, lu: 1.5f, lo: 0.02f, lb: 0.05f, ru: 0.8f, rb: 2.0f)), (0.38f, K(lean: -0.15f, twist: -0.65f, ru: 1.5f, ro: 0.02f, rb: 0.05f, lu: 0.8f, lb: 2.0f)), (0.54f, K(lean: -0.35f, twist: 0.80f, lu: 0.3f, lb: 1.6f, ru: 0.6f, rb: 1.9f, thL: 0.7f, knL: -1.0f)), (0.68f, K(lean: 0.10f, twist: 0.10f, lu: 2.0f, lo: 0, lb: 0.9f, ru: 0.6f, rb: 1.9f, thL: 0.4f, knL: -0.3f, air: 0.06f)), (0.82f, K(lean: 0.08f, lu: 2.1f, lb: 1.0f, ru: 0.6f, rb: 1.9f, air: 0))) { Land = 0.22f };
        KneeUp = new("knee", 0.66f, false, (0.24f, K(lean: 0.05f, ru: 1.7f, ro: 0.2f, rb: 0.4f, lu: 1.7f, lo: 0.2f, lb: 0.4f, thR: -0.5f, knR: -0.8f)), (0.44f, K(lean: 0.18f, ru: 0.5f, ro: 0.2f, rb: 1.4f, lu: 0.5f, lo: 0.2f, lb: 1.4f, thR: 1.75f, knR: -2.0f, thL: -0.1f, knL: -0.1f, air: 0.08f, fwd: 0.14f)), (0.62f, K(lean: 0.10f, ru: 0.5f, rb: 1.5f, lu: 0.5f, lb: 1.5f, thR: 1.3f, knR: -1.9f, air: 0, fwd: 0.12f))) { Flash = 1 };
        AxeKick = new("heel from above", 0.86f, false, (0.30f, K(lean: 0.42f, twist: -0.2f, thR: 2.35f, knR: -0.05f, ru: 0.2f, ro: 1.0f, rb: 0.8f, lu: 0.5f, lo: 0.9f, lb: 0.9f)), (0.48f, K(lean: -0.22f, thR: 0.75f, knR: -0.10f, thL: 0.15f, knL: -0.7f, ru: 0.6f, ro: 0.4f, rb: 1.4f, lu: 0.6f, lo: 0.4f, lb: 1.4f, fwd: 0.10f)), (0.68f, K(lean: -0.18f, thR: 0.7f, knR: -0.4f, thL: 0.1f, knL: -0.6f, ru: 0.6f, rb: 1.5f, lu: 0.6f, lb: 1.5f, fwd: 0.10f))) { Flash = 1 };
        Palm = new("palm", 0.72f, false, (0.30f, K(lean: 0.06f, twist: 0.85f, ru: 0.4f, ro: 0.3f, rb: 2.0f, lu: 1.3f, lo: 0.1f, lb: 0.2f, thL: 0.5f, knL: -0.9f, thR: 0.4f, knR: -1.0f)), (0.46f, K(lean: -0.26f, twist: -0.75f, ru: 1.55f, ro: 0, rb: 0.02f, lu: 0.3f, lo: 0.3f, lb: 1.9f, thL: 0.95f, knL: -1.0f, thR: -0.55f, knR: -0.1f, fwd: 0.18f)), (0.68f, K(lean: -0.24f, twist: -0.72f, ru: 1.55f, ro: 0, rb: 0.04f, lu: 0.3f, lo: 0.3f, lb: 1.9f, thL: 0.92f, knL: -1.0f, thR: -0.52f, knR: -0.1f, fwd: 0.16f))) { Flash = 1 };
        FlyKick = new("flying kick", 0.95f, false, (0.18f, K(lean: -0.3f, thL: 0.9f, knL: -1.6f, thR: 0.7f, knR: -1.6f, ru: -0.3f, rb: 1.0f, lu: -0.3f, lb: 1.0f, air: 0)), (0.42f, K(lean: 0.40f, twist: -0.3f, thR: 1.60f, knR: -0.02f, thL: 1.0f, knL: -2.0f, ru: 0.3f, ro: 0.7f, rb: 1.2f, lu: 0.8f, lo: 0.5f, lb: 1.3f, air: 0.46f, fwd: 0.38f)), (0.60f, K(lean: 0.30f, thR: 1.4f, knR: -0.3f, thL: 0.9f, knL: -1.7f, air: 0.25f, fwd: 0.44f)), (0.76f, K(lean: -0.2f, thR: 0.7f, knR: -1.2f, thL: 0.5f, knL: -1.2f, air: 0, fwd: 0.34f))) { Flash = 1 };
        FlipKick = new("somersault kick", 1.00f, false, (0.20f, K(lean: -0.45f, thL: 1.2f, knL: -1.9f, thR: 0.9f, knR: -1.9f, ru: -0.5f, rb: 0.6f, lu: -0.5f, lb: 0.6f, air: 0, flip: 0)), (0.40f, K(lean: 0.35f, headX: 0.3f, thR: 1.55f, knR: -0.02f, thL: 0.5f, knL: -1.4f, ru: 0.4f, ro: 1.1f, rb: 0.3f, lu: 0.4f, lo: 1.1f, lb: 0.3f, air: 0.50f, flip: 1.7f)), (0.58f, K(lean: 0.10f, thR: 1.2f, knR: -0.5f, thL: 1.2f, knL: -1.6f, ru: 0.8f, ro: 0.9f, rb: 0.6f, lu: 0.8f, lo: 0.9f, lb: 0.6f, air: 0.55f, flip: 4.4f)), (0.76f, K(lean: -0.3f, thR: 0.8f, knR: -1.4f, thL: 0.9f, knL: -1.4f, air: 0, flip: Full))) { Flash = 1, Land = 0.38f };
        Elbow = new("elbow", 0.62f, false, (0.26f, K(lean: 0.05f, twist: -0.80f, ru: 1.2f, ro: -0.5f, rb: 2.0f, lu: 1.0f, lb: 1.5f)), (0.44f, K(lean: -0.22f, twist: 0.85f, headY: -0.6f, ru: 1.45f, ro: 1.0f, rb: 2.3f, lu: 0.5f, lb: 1.8f, thR: 0.6f, knR: -0.8f, thL: -0.3f, knL: -0.4f, fwd: 0.14f)), (0.62f, K(lean: -0.18f, twist: 0.75f, headY: -0.5f, ru: 1.4f, ro: 0.95f, rb: 2.3f, lu: 0.5f, lb: 1.8f, thR: 0.55f, knR: -0.75f, fwd: 0.12f))) { Flash = 1 };
        SweepKick = new("sweep the legs", 0.85f, false, (0.22f, K(lean: -0.40f, twist: 0.5f, ru: 0.8f, ro: 0.8f, rb: 0.3f, lu: 0.8f, lo: 0.6f, lb: 0.3f, thL: 1.30f, knL: -2.0f, thR: 0.9f, knR: -1.6f, spin: 0)), (0.50f, K(lean: -0.45f, ru: 0.9f, ro: 1.1f, rb: 0.2f, lu: 0.7f, lo: 0.7f, lb: 0.2f, thL: 1.35f, knL: -2.1f, thR: 1.30f, knR: -0.05f, spin: 4.4f)), (0.72f, K(lean: -0.35f, thL: 1.2f, knL: -1.8f, thR: 0.7f, knR: -1.3f, spin: Full)));
    }

    // ---------------------------------------------------------------- one in each hand: daggers, twin blades, chakrams
    public static Move Flurry = null!, Fangs = null!, Shears = null!, Overhead = null!, Dance = null!, Cast2 = null!;
    private static void Make6()
    {
        Flurry = new("flurry", 1.00f, true, (0.12f, K(twist: 0.5f, ru: 1.6f, ro: 0.7f, rb: 1.2f, ra: 0.2f, lu: 0.6f, lb: 1.7f, la: -1.0f)), (0.24f, K(lean: -0.15f, twist: -0.5f, ru: 1.0f, ro: 0, rb: 0.1f, ra: -1.9f, lu: 1.6f, lo: 0.7f, lb: 1.2f, la: 0.2f)), (0.36f, K(twist: 0.5f, ru: 1.6f, ro: 0.7f, rb: 1.2f, ra: 0.2f, lu: 1.0f, lo: 0, lb: 0.1f, la: -1.9f)), (0.48f, K(lean: -0.18f, twist: -0.5f, ru: 1.0f, ro: 0, rb: 0.1f, ra: -1.9f, lu: 1.6f, lo: 0.7f, lb: 1.2f, la: 0.2f)), (0.62f, K(lean: 0.05f, ru: 1.8f, ro: -0.4f, rb: 1.0f, ra: 0.1f, lu: 1.8f, lo: -0.4f, lb: 1.0f, la: 0.1f)), (0.76f, K(lean: -0.32f, ru: 0.9f, ro: 1.1f, rb: 0.05f, ra: -1.8f, lu: 0.9f, lo: 1.1f, lb: 0.05f, la: -1.8f, thL: 0.75f, knL: -0.85f, fwd: 0.12f)), (0.88f, K(lean: -0.28f, ru: 0.8f, ro: 1.1f, rb: 0.1f, ra: -1.8f, lu: 0.8f, lo: 1.1f, lb: 0.1f, la: -1.8f, thL: 0.7f, knL: -0.8f, fwd: 0.10f))) { From = 0.10f, Till = 0.84f, Land = 0.24f };
        Fangs = new("both fangs", 0.78f, true, (0.28f, K(lean: 0.15f, ru: 2.7f, ro: 0.5f, rb: 1.0f, ra: -2.4f, lu: 2.7f, lo: 0.5f, lb: 1.0f, la: -2.4f)), (0.46f, K(lean: -0.50f, ru: 1.0f, ro: -0.05f, rb: 0.2f, ra: -2.7f, lu: 1.0f, lo: -0.05f, lb: 0.2f, la: -2.7f, thL: 1.0f, knL: -1.2f, thR: 0, knR: -0.9f, fwd: 0.18f)), (0.68f, K(lean: -0.45f, ru: 0.95f, ro: 0, rb: 0.25f, ra: -2.7f, lu: 0.95f, lo: 0, lb: 0.25f, la: -2.7f, thL: 0.95f, knL: -1.15f, thR: 0, knR: -0.85f, fwd: 0.16f)));
        Shears = new("shears", 0.72f, true, (0.28f, K(lean: -0.05f, ru: 1.5f, ro: 1.3f, rb: 0.1f, ra: -1.5f, lu: 1.5f, lo: 1.3f, lb: 0.1f, la: -1.5f)), (0.46f, K(lean: -0.30f, ru: 1.45f, ro: -0.45f, rb: 0.3f, ra: -1.6f, lu: 1.45f, lo: -0.45f, lb: 0.3f, la: -1.6f, thL: 0.8f, knL: -0.85f, fwd: 0.16f)), (0.64f, K(lean: -0.26f, ru: 1.4f, ro: -0.5f, rb: 0.4f, ra: -1.5f, lu: 1.4f, lo: -0.5f, lb: 0.4f, la: -1.5f, thL: 0.75f, knL: -0.8f, fwd: 0.12f)));
        Overhead = new("over your head", 0.98f, true, (0.16f, K(lean: -0.35f, thL: 1.0f, knL: -1.7f, thR: 0.8f, knR: -1.7f, ru: 0.2f, lu: 0.2f, air: 0, flip: 0)), (0.42f, K(lean: -0.55f, headX: -0.3f, ru: 1.4f, ro: 0.7f, rb: 0.1f, ra: -2.2f, lu: 1.4f, lo: 0.7f, lb: 0.1f, la: -2.2f, thL: 1.7f, knL: -2.1f, thR: 1.5f, knR: -2.1f, air: 0.80f, flip: -2.9f)), (0.62f, K(lean: -0.40f, ru: 1.3f, ro: 0.8f, rb: 0.05f, ra: -1.7f, lu: 1.3f, lo: 0.8f, lb: 0.05f, la: -1.7f, thL: 1.2f, knL: -1.7f, thR: 0.2f, knR: -1.5f, air: 0.10f, fwd: 0.20f, flip: -Full)), (0.82f, K(lean: -0.25f, ru: 0.9f, ro: 0.7f, lu: 0.9f, lo: 0.7f, thL: 0.8f, knL: -1.2f, thR: 0.1f, knR: -0.9f, air: 0, fwd: 0.14f, flip: -Full))) { From = 0.36f, Till = 0.76f, Land = 0.60f };
        Dance = new("step of a dance", 0.92f, true, (0.20f, K(side: 0.18f, headY: 0.4f, ru: 2.6f, ro: 0.6f, rb: 0.5f, ra: 0.2f, lu: 0.6f, lo: 1.1f, lb: 0.4f, la: -1.2f, thR: 0.5f, knR: -1.4f, spin: 0)), (0.48f, K(side: -0.18f, headY: -0.4f, ru: 1.4f, ro: 1.2f, rb: 0.1f, ra: -1.5f, lu: 2.6f, lo: 0.5f, lb: 0.4f, la: 0.1f, thL: 0.6f, knL: -1.4f, air: 0.06f, spin: 3.6f)), (0.70f, K(side: 0.05f, ru: 1.6f, ro: 0.9f, rb: 0.1f, ra: -1.4f, lu: 1.6f, lo: 0.9f, lb: 0.1f, la: -1.4f, thL: 0.3f, knL: -0.4f, air: 0, spin: Full))) { From = 0.20f, Till = 0.74f };
        Cast2 = new("one after the other", 0.90f, true, (0.18f, K(twist: 0.8f, ru: 1.7f, ro: 1.0f, rb: 1.2f, ra: 0.4f, lu: 0.8f, lb: 1.0f)), (0.34f, K(lean: -0.18f, twist: -0.7f, ru: 1.55f, ro: 0.05f, rb: 0.03f, ra: -1.5f, lu: 1.6f, lo: 1.0f, lb: 1.2f, la: 0.4f)), (0.54f, K(lean: -0.20f, twist: 0.7f, ru: 0.8f, ro: 0.5f, rb: 0.6f, ra: -1.0f, lu: 1.55f, lo: 0.05f, lb: 0.03f, la: -1.5f, thL: 0.6f, knL: -0.6f)), (0.76f, K(lean: -0.14f, twist: 0.6f, ru: 0.7f, rb: 0.7f, lu: 1.4f, lo: 0.1f, lb: 0.15f, la: -1.4f, thL: 0.5f, knL: -0.55f))) { From = 0.16f, Till = 0.66f, Land = 0.34f };
    }

    // ---------------------------------------------------------------- katana, rapier
    public static Move Iai = null!, Moon = null!, Riposte = null!, Zed = null!;
    private static void Make7()
    {
        Iai = new("drawn and gone", 0.90f, true, (0.34f, K(lean: -0.28f, twist: 0.85f, headY: -0.7f, ru: 0.35f, ro: -0.3f, rb: 1.3f, ra: 1.2f, lu: 0.2f, lo: 0.3f, lb: 1.2f, thL: 0.9f, knL: -1.3f, thR: 0.1f, knR: -1.1f)), (0.44f, K(lean: -0.30f, twist: -0.95f, headY: 0.5f, ru: 1.45f, ro: 0.9f, rb: 0.02f, ra: -1.5f, lu: 0.1f, lo: 0.5f, lb: 1.0f, thL: 1.05f, knL: -1.1f, thR: -0.5f, knR: -0.4f, fwd: 0.32f)), (0.74f, K(lean: -0.26f, twist: -1.0f, headY: 0.6f, ru: 1.4f, ro: 1.0f, rb: 0.04f, ra: -1.4f, lu: 0.1f, lo: 0.5f, lb: 1.0f, thL: 1.0f, knL: -1.05f, thR: -0.45f, knR: -0.4f, fwd: 0.28f))) { Till = 0.62f };
        Moon = new("half moon", 0.86f, true, (0.26f, K(lean: 0.08f, twist: 0.70f, ru: 2.7f, ro: 0.8f, rb: 0.2f, ra: 0.5f)), (0.46f, K(lean: -0.15f, twist: -0.30f, ru: 1.5f, ro: 0.9f, rb: 0.03f, ra: -1.5f, thL: 0.6f, knL: -0.7f)), (0.62f, K(lean: -0.35f, twist: -0.90f, headY: 0.4f, ru: 0.5f, ro: 0, rb: 0.08f, ra: -2.8f, thL: 0.9f, knL: -1.1f, thR: 0, knR: -0.7f)), (0.80f, K(lean: -0.30f, twist: -0.9f, headY: 0.4f, ru: 0.45f, ro: -0.05f, rb: 0.1f, ra: -2.8f, thL: 0.85f, knL: -1.05f))) { Till = 0.72f };
        Riposte = new("parry, riposte", 0.86f, true, (0.20f, K(twist: 0.35f, ru: 1.3f, ro: -0.3f, rb: 1.3f, ra: -0.2f)), (0.32f, K(twist: 0.55f, ru: 1.4f, ro: 0.7f, rb: 1.0f, ra: -0.5f)), (0.50f, K(lean: -0.34f, twist: -0.65f, ru: 1.50f, ro: 0, rb: 0.02f, ra: -1.57f, lu: 2.2f, lo: 0.6f, lb: 1.2f, thL: 1.10f, knL: -1.0f, thR: -0.65f, knR: -0.05f, fwd: 0.30f)), (0.72f, K(lean: -0.30f, twist: -0.6f, ru: 1.48f, rb: 0.05f, ra: -1.57f, lu: 2.1f, lo: 0.6f, lb: 1.2f, thL: 1.05f, knL: -1.0f, thR: -0.6f, knR: -0.05f, fwd: 0.26f))) { Till = 0.60f, Land = 0.48f };
        Zed = new("three strokes", 0.95f, true, (0.16f, K(twist: 0.6f, ru: 2.0f, ro: 0.6f, rb: 0.3f, ra: -0.6f)), (0.30f, K(twist: -0.6f, ru: 2.0f, ro: -0.3f, rb: 0.2f, ra: -0.9f)), (0.46f, K(lean: -0.10f, twist: 0.5f, ru: 1.0f, ro: 0.6f, rb: 0.2f, ra: -1.9f)), (0.62f, K(lean: -0.16f, twist: -0.6f, ru: 1.1f, ro: -0.3f, rb: 0.1f, ra: -1.8f, thL: 0.6f, knL: -0.6f)), (0.80f, K(lean: 0.04f, twist: 0.2f, ru: 1.9f, ro: 0.1f, rb: 1.6f, ra: 0.0f, lu: 0.05f, lo: 0.8f, lb: 1.4f))) { Till = 0.70f, Land = 0.30f };
    }

    // ---------------------------------------------------------------- shots
    public static Move LeapShot = null!, TurnShot = null!, Volley = null!, HipShot = null!, KneeShot = null!, SpinGun = null!;
    private static void Make8()
    {
        LeapShot = new("shot in a leap", 1.10f, false, (0.18f, K(lean: -0.3f, thL: 1.0f, knL: -1.7f, thR: 0.8f, knR: -1.7f, lu: 0.8f, ru: 0.8f, rb: 0.8f, air: 0)), (0.44f, K(lean: 0.05f, twist: 0.5f, headX: -0.15f, lu: 1.2f, lo: 0.12f, lb: 0.04f, ru: 1.1f, ro: 0.6f, rb: 2.15f, ra: -1.8f, thL: 1.1f, knL: -1.5f, thR: 0.2f, knR: -1.5f, air: 0.60f)), (0.54f, K(lean: 0.10f, twist: 0.4f, headX: -0.15f, lu: 1.2f, lo: 0.12f, lb: 0.05f, ru: 1.25f, ro: 0.95f, rb: 1.0f, ra: -1.8f, thL: 1.0f, knL: -1.4f, thR: 0.2f, knR: -1.4f, air: 0.52f, flip: 0)), (0.68f, K(lean: -0.4f, thL: 1.8f, knL: -2.1f, thR: 1.6f, knR: -2.1f, ru: 0.8f, rb: 1.2f, lu: 0.8f, lb: 1.0f, air: 0.45f, flip: 3.6f)), (0.84f, K(lean: -0.2f, lu: 1.0f, lb: 0.2f, thL: 0.8f, knL: -1.3f, thR: 0.3f, knR: -1.2f, air: 0, flip: Full))) { Shot = true, Land = 0.46f };
        TurnShot = new("turn and shoot", 0.92f, false, (0.18f, K(lean: -0.10f, twist: -0.4f, lu: 0.9f, lb: 0.8f, ru: 0.9f, rb: 1.2f, thL: 0.5f, knL: -0.9f, spin: 0)), (0.44f, K(lean: 0.05f, twist: 0.5f, lu: 1.5f, lo: 0.12f, lb: 0.05f, ru: 1.4f, ro: 0.55f, rb: 2.0f, ra: -1.5f, thR: 0.3f, knR: -1.1f, air: 0.05f, spin: 5.2f)), (0.56f, K(twist: 0.45f, lu: 1.48f, lo: 0.12f, lb: 0.05f, ru: 1.45f, ro: 0.9f, rb: 1.0f, ra: -1.5f, thL: 0.6f, knL: -0.7f, air: 0, spin: Full)), (0.76f, K(twist: 0.4f, lu: 1.4f, lb: 0.1f, ru: 1.35f, ro: 0.85f, rb: 0.9f, ra: -1.4f, spin: Full))) { Shot = true, Land = 0.54f };
        Volley = new("one after another", 1.05f, false, (0.12f, K(twist: 0.5f, lu: 1.5f, lo: 0.12f, lb: 0.04f, ru: 1.35f, ro: 0.55f, rb: 2.1f)), (0.22f, K(ru: 1.45f, ro: 0.9f, rb: 1.0f)), (0.36f, K(ru: 1.35f, ro: 0.55f, rb: 2.1f)), (0.46f, K(ru: 1.45f, ro: 0.9f, rb: 1.0f)), (0.62f, K(lean: 0.10f, lu: 1.75f, lo: 0.12f, lb: 0.04f, ru: 1.6f, ro: 0.55f, rb: 2.2f)), (0.72f, K(lean: 0.06f, lu: 1.72f, ru: 1.6f, ro: 0.95f, rb: 0.9f)), (0.86f, K(twist: 0.4f, lu: 1.5f, lo: 0.12f, lb: 0.05f, ru: 1.4f, ro: 0.9f, rb: 0.9f))) { Shot = true, Land = 0.20f };
        HipShot = new("from the hip", 0.56f, false, (0.20f, K(lean: 0.08f, twist: 0.25f, ru: 0.5f, ro: 0.2f, rb: 1.05f, ra: -1.5f, lu: 0.1f, lo: 0.7f, lb: 0.6f, thL: 0.5f, knL: -0.7f, thR: 0.1f, knR: -0.7f)), (0.34f, K(lean: 0.14f, twist: 0.35f, ru: 0.4f, ro: 0.25f, rb: 1.35f, ra: -1.1f)), (0.60f, K(lean: 0.06f, twist: 0.2f, ru: 0.5f, ro: 0.2f, rb: 1.05f, ra: -1.5f, thL: 0.45f, knL: -0.65f, thR: 0.1f, knR: -0.65f))) { Shot = true, Land = 0.21f };
        KneeShot = new("shot on one knee", 0.90f, false, (0.26f, K(lean: -0.16f, twist: -0.1f, headX: -0.05f, ru: 1.45f, ro: 0.05f, rb: 0.15f, ra: -1.55f, lu: 1.35f, lo: -0.2f, lb: 0.5f, thL: 1.50f, knL: -1.05f, thR: 0.03f, knR: -1.55f)), (0.42f, K(lean: -0.02f, ru: 1.7f, ro: 0.05f, rb: 0.45f, ra: -1.25f, lu: 1.5f, lb: 0.7f, thL: 1.50f, knL: -1.05f, thR: 0.03f, knR: -1.55f)), (0.70f, K(lean: -0.14f, ru: 1.45f, ro: 0.05f, rb: 0.2f, ra: -1.55f, lu: 1.35f, lo: -0.2f, lb: 0.5f, thL: 1.48f, knL: -1.1f, thR: 0.03f, knR: -1.55f))) { Shot = true, Land = 0.27f };
        SpinGun = new("spin it, then shoot", 0.92f, false, (0.18f, K(ru: 0.7f, ro: 0.3f, rb: 1.4f, ra: -1.0f, headX: -0.1f)), (0.42f, K(ru: 0.8f, ro: 0.3f, rb: 1.4f, ra: -1.5f - Full)), (0.54f, K(lean: -0.06f, twist: -0.25f, ru: 1.5f, ro: 0.05f, rb: 0.05f, ra: -1.5f - Full, headX: 0, thL: 0.5f, knL: -0.6f)), (0.64f, K(lean: 0.10f, ru: 1.85f, ro: 0.05f, rb: 0.45f, ra: -1.1f - Full)), (0.82f, K(ru: 1.45f, rb: 0.15f, ra: -1.5f - Full))) { Shot = true, Land = 0.55f };
    }

    // ---------------------------------------------------------------- spells: staff, book, globe, needles, brush, and those of all of them
    public static Move Slam = null!, PullDown = null!, Flick = null!, Cradle = null!, ReadOut = null!, TurnPage = null!, Juggle = null!, Needles = null!, Aim2 = null!, Stroke = null!, Canvas = null!, Bend = null!;
    private static void Make9()
    {
        Slam = new("staff to the ground", 0.88f, false, (0.32f, K(lean: 0.12f, headX: 0.2f, ru: 2.3f, ro: 0.1f, rb: 1.0f, ra: 0.0f, lu: 2.0f, lo: -0.1f, lb: 1.1f)), (0.46f, K(lean: -0.20f, headX: 0.05f, ru: 1.0f, ro: 0.1f, rb: 0.7f, ra: 0.0f, lu: 0.9f, lo: 0.0f, lb: 0.8f, thL: 0.5f, knL: -0.8f, thR: 0.1f, knR: -0.7f)), (0.74f, K(lean: -0.08f, headX: 0.25f, ru: 1.1f, ro: 0.1f, rb: 0.7f, ra: 0.0f, lu: 1.6f, lo: 1.0f, lb: 0.1f, thL: 0.4f, knL: -0.6f))) { Flash = 1 };
        PullDown = new("pull it out of the sky", 0.98f, false, (0.32f, K(lean: 0.22f, headX: 0.45f, ru: 3.0f, ro: 0.3f, rb: 0.05f, ra: 0.0f, lu: 3.0f, lo: 0.3f, lb: 0.05f)), (0.54f, K(lean: -0.40f, headX: -0.1f, ru: 0.7f, ro: 0.25f, rb: 0.7f, ra: -1.4f, lu: 0.7f, lo: 0.25f, lb: 0.7f, thL: 0.75f, knL: -1.1f, thR: 0.3f, knR: -1.0f)), (0.76f, K(lean: -0.34f, headX: -0.05f, ru: 0.6f, ro: 0.3f, rb: 0.6f, ra: -1.4f, lu: 0.6f, lo: 0.3f, lb: 0.6f, thL: 0.7f, knL: -1.05f, thR: 0.3f, knR: -0.95f))) { Flash = 1 };
        Flick = new("flick", 0.52f, false, (0.24f, K(twist: 0.35f, ru: 1.2f, ro: -0.2f, rb: 1.7f, ra: 0.5f)), (0.42f, K(lean: -0.06f, twist: -0.35f, headY: 0.1f, ru: 1.55f, ro: 0.35f, rb: 0.1f, ra: -1.2f)), (0.62f, K(twist: -0.3f, ru: 1.5f, ro: 0.45f, rb: 0.15f, ra: -1.1f))) { Flash = 1 };
        Cradle = new("cradle and let go", 0.92f, false, (0.24f, K(lean: -0.10f, headX: -0.25f, ru: 0.9f, ro: -0.15f, rb: 1.2f, ra: 0.2f, lu: 0.4f, lo: -0.2f, lb: 1.3f)), (0.40f, K(headX: -0.2f, ru: 0.5f, ro: -0.2f, rb: 1.3f, lu: 1.0f, lo: -0.15f, lb: 1.2f)), (0.58f, K(lean: -0.20f, headX: 0.1f, ru: 1.6f, ro: 0.05f, rb: 0.05f, ra: -1.0f, lu: 1.5f, lo: 0.05f, lb: 0.1f, thL: 0.55f, knL: -0.6f)), (0.76f, K(lean: -0.16f, ru: 1.6f, ro: 0.1f, rb: 0.1f, ra: -1.0f, lu: 1.5f, lo: 0.1f, lb: 0.15f, thL: 0.5f, knL: -0.55f))) { Flash = 1, Land = 0.56f };
        ReadOut = new("read it out", 0.95f, false, (0.24f, K(headX: -0.35f, headY: 0.15f, lu: 1.0f, lo: -0.05f, lb: 1.3f, ru: 0.9f, ro: -0.1f, rb: 1.6f)), (0.46f, K(headX: -0.30f, headY: 0.15f, lu: 1.0f, lb: 1.3f, ru: 1.1f, ro: -0.25f, rb: 1.5f)), (0.62f, K(lean: -0.08f, twist: -0.3f, headX: 0.05f, headY: 0, lu: 0.9f, lb: 1.3f, ru: 1.75f, ro: 0.2f, rb: 0.05f, ra: -1.3f)), (0.80f, K(lean: -0.06f, twist: -0.28f, lu: 0.9f, lb: 1.3f, ru: 1.8f, ro: 0.25f, rb: 0.08f, ra: -1.2f))) { Flash = 1, Land = 0.60f };
        TurnPage = new("tear out a page", 0.80f, false, (0.26f, K(headX: -0.25f, lu: 1.0f, lo: -0.05f, lb: 1.4f, ru: 1.0f, ro: -0.35f, rb: 1.5f)), (0.46f, K(lean: 0.05f, twist: 0.5f, headX: 0, lu: 1.0f, lb: 1.3f, ru: 1.9f, ro: 0.9f, rb: 0.3f, ra: 0.2f)), (0.68f, K(lean: -0.10f, twist: -0.2f, lu: 1.0f, lb: 1.2f, ru: 1.5f, ro: 0.3f, rb: 0.1f, ra: -1.2f))) { Flash = 1 };
        Juggle = new("throw it up and catch it", 0.98f, false, (0.18f, K(lean: -0.06f, headX: -0.1f, ru: 0.6f, ro: 0.1f, rb: 1.0f, lu: 0.6f, lo: 0.1f, lb: 1.0f)), (0.34f, K(lean: 0.08f, headX: 0.45f, ru: 2.0f, ro: 0.4f, rb: 0.4f, lu: 2.0f, lo: 0.4f, lb: 0.4f)), (0.56f, K(lean: 0.05f, headX: 0.3f, ru: 1.4f, ro: 0.1f, rb: 1.0f, lu: 1.4f, lo: 0.1f, lb: 1.0f)), (0.72f, K(lean: -0.15f, headX: 0, twist: 0.35f, lu: 1.6f, lo: 0.1f, lb: 0.05f, ru: 0.6f, ro: 0.5f, rb: 0.8f, thL: 0.5f, knL: -0.5f)), (0.86f, K(lu: 1.5f, lo: 0.15f, lb: 0.1f))) { Flash = 1, Land = 0.70f };
        Needles = new("send them out", 0.74f, false, (0.24f, K(lean: 0.04f, ru: 0.9f, ro: -0.35f, rb: 1.9f, lu: 0.9f, lo: -0.35f, lb: 1.9f)), (0.44f, K(lean: -0.10f, headX: 0.05f, ru: 1.6f, ro: 0.75f, rb: 0.05f, ra: -1.2f, lu: 1.6f, lo: 0.75f, lb: 0.05f)), (0.66f, K(lean: -0.08f, ru: 1.6f, ro: 0.55f, rb: 0.15f, ra: -1.2f, lu: 1.6f, lo: 0.55f, lb: 0.15f))) { Flash = 1 };
        Aim2 = new("two fingers", 0.62f, false, (0.24f, K(twist: 0.4f, headX: -0.05f, ru: 1.6f, ro: 0.1f, rb: 2.0f, ra: 0.2f, lu: 0.1f, lo: 0.7f, lb: 1.4f)), (0.42f, K(lean: -0.08f, twist: -0.45f, ru: 1.6f, ro: 0.02f, rb: 0.03f, ra: -1.4f, lu: 0.1f, lo: 0.7f, lb: 1.4f)), (0.66f, K(lean: -0.06f, twist: -0.42f, ru: 1.65f, ro: 0.02f, rb: 0.06f, ra: -1.3f, lu: 0.1f, lo: 0.7f, lb: 1.4f))) { Flash = 1 };
        Stroke = new("a stroke of paint", 0.80f, true, (0.24f, K(lean: 0.06f, twist: 0.75f, ru: 0.7f, ro: 0.8f, rb: 0.3f, ra: -2.0f)), (0.48f, K(lean: -0.06f, twist: -0.55f, headX: 0.15f, ru: 2.3f, ro: 0.0f, rb: 0.1f, ra: -0.8f)), (0.68f, K(lean: 0.05f, twist: -0.7f, headX: 0.15f, ru: 2.5f, ro: -0.1f, rb: 0.3f, ra: -0.3f))) { Flash = 1 };
        Canvas = new("fill the canvas", 1.05f, true, (0.16f, K(twist: 0.4f, ru: 2.2f, ro: 0.5f, rb: 0.2f, ra: -0.9f)), (0.32f, K(twist: -0.4f, ru: 1.9f, ro: -0.2f, rb: 0.2f, ra: -1.1f)), (0.48f, K(twist: 0.4f, ru: 1.4f, ro: 0.5f, rb: 0.2f, ra: -1.5f)), (0.62f, K(twist: -0.4f, ru: 1.0f, ro: -0.2f, rb: 0.2f, ra: -1.8f)), (0.80f, K(lean: 0.08f, twist: 0.3f, headX: 0.1f, ru: 0.8f, ro: 0.7f, rb: 0.9f, ra: -0.4f, lu: 0.05f, lo: 0.8f, lb: 1.4f))) { Flash = 1, Land = 0.62f, Till = 0.70f };
        Bend = new("lean into the wind", 0.88f, false, (0.24f, K(side: 0.22f, twist: -0.5f, ru: 1.3f, ro: -0.4f, rb: 0.7f, lu: 1.5f, lo: 1.1f, lb: 0.2f, thL: 0.5f, knL: -0.9f)), (0.48f, K(side: -0.24f, twist: 0.5f, headY: -0.2f, ru: 1.5f, ro: 1.1f, rb: 0.1f, ra: -1.2f, lu: 1.3f, lo: -0.4f, lb: 0.7f, thR: 0.5f, knR: -0.9f, thL: 0.1f, knL: -0.4f)), (0.70f, K(side: -0.20f, twist: 0.45f, ru: 1.5f, ro: 1.0f, rb: 0.15f, ra: -1.2f, lu: 1.2f, lo: -0.3f, lb: 0.8f, thR: 0.45f, knR: -0.8f))) { Flash = 1 };
    }

    // ---------------------------------------------------------------- for themselves
    public static Move Breath = null!, Chest = null!, Unfold = null!, Snap = null!, Crouch = null!, Whet = null!, PlantFeet = null!, Taunt = null!, WallUp = null!;
    private static void Make10()
    {
        Breath = new("deep breath", 1.10f, false, (0.36f, K(lean: 0.14f, headX: 0.3f, ru: 0.7f, ro: 0.9f, rb: 0.3f, lu: 0.7f, lo: 0.9f, lb: 0.3f)), (0.66f, K(lean: -0.10f, headX: -0.2f, ru: 0.9f, ro: -0.1f, rb: 1.0f, ra: 0.0f, lu: 0.9f, lo: -0.1f, lb: 1.0f)), (0.84f, K(lean: -0.06f, headX: -0.1f, ru: 0.5f, ro: 0.1f, rb: 0.7f, lu: 0.5f, lo: 0.1f, lb: 0.7f))) { Flash = 3, Land = 0.40f };
        Chest = new("fist on the chest", 0.85f, false, (0.24f, K(twist: 0.2f, ru: 0.9f, ro: 0.7f, rb: 1.6f)), (0.40f, K(lean: 0.08f, headX: 0.15f, ru: 0.75f, ro: -0.35f, rb: 2.0f)), (0.54f, K(ru: 0.9f, ro: 0.3f, rb: 1.7f)), (0.68f, K(lean: 0.10f, headX: 0.15f, ru: 0.75f, ro: -0.35f, rb: 2.0f)), (0.84f, K(lean: 0.06f, ru: 0.75f, ro: -0.3f, rb: 1.95f))) { Flash = 3, Land = 0.40f };
        Unfold = new("arms cross, then open", 0.85f, false, (0.30f, K(lean: -0.18f, headX: -0.3f, ru: 1.0f, ro: -0.45f, rb: 1.6f, lu: 1.0f, lo: -0.45f, lb: 1.6f, thL: 0.4f, knL: -0.7f, thR: 0.1f, knR: -0.6f)), (0.50f, K(lean: 0.14f, headX: 0.25f, ru: 0.8f, ro: 1.3f, rb: 0.1f, ra: -1.2f, lu: 0.8f, lo: 1.3f, lb: 0.1f)), (0.74f, K(lean: 0.12f, headX: 0.2f, ru: 0.7f, ro: 1.2f, rb: 0.2f, ra: -1.2f, lu: 0.7f, lo: 1.2f, lb: 0.2f))) { Flash = 3 };
        Snap = new("snap of the fingers", 0.60f, false, (0.30f, K(headX: 0.05f, twist: 0.2f, lu: 2.1f, lo: 0.3f, lb: 1.0f)), (0.42f, K(headX: 0.10f, twist: 0.25f, lu: 2.25f, lo: 0.35f, lb: 0.7f)), (0.68f, K(headX: 0.05f, twist: 0.2f, lu: 2.1f, lo: 0.3f, lb: 0.9f))) { Flash = 3 };
        Crouch = new("low, ready to spring", 0.85f, false, (0.30f, K(lean: -0.50f, headX: 0.35f, ru: -0.3f, ro: 0.8f, rb: 0.5f, ra: -2.4f, lu: 0.6f, lo: 0.5f, lb: 0.3f, thL: 1.40f, knL: -2.0f, thR: 0.7f, knR: -1.9f)), (0.62f, K(lean: -0.52f, headX: 0.38f, ru: -0.35f, ro: 0.85f, rb: 0.5f, ra: -2.4f, lu: 0.6f, lo: 0.5f, lb: 0.3f, thL: 1.42f, knL: -2.0f, thR: 0.7f, knR: -1.9f))) { Flash = 3, Land = 0.30f };
        Whet = new("hand along the blade", 0.90f, false, (0.24f, K(headX: -0.2f, ru: 1.2f, ro: 0.0f, rb: 1.0f, ra: -0.3f, lu: 1.0f, lo: -0.3f, lb: 1.2f)), (0.58f, K(headX: -0.05f, headY: 0.2f, ru: 1.2f, ro: 0.0f, rb: 1.0f, ra: -0.3f, lu: 1.7f, lo: -0.1f, lb: 0.6f)), (0.78f, K(headX: 0.05f, ru: 1.5f, ro: 0.1f, rb: 0.6f, ra: -0.2f, lu: 0.5f, lo: 0.4f, lb: 0.6f))) { Flash = 3, Land = 0.56f };
        // tanks: they do not go away
        PlantFeet = new("plant their feet", 0.90f, false, (0.24f, K(lean: 0.06f, ru: 0.9f, ro: 0.3f, rb: 1.2f, lu: 0.9f, lo: 0.3f, lb: 1.2f, thR: 1.1f, knR: -1.4f)), (0.40f, K(lean: -0.26f, headX: 0.15f, ru: 0.7f, ro: 0.5f, rb: 1.3f, lu: 1.3f, lo: 0.0f, lb: 1.2f, thL: 0.85f, knL: -1.25f, thR: -0.35f, knR: -0.85f)), (0.78f, K(lean: -0.26f, headX: 0.15f, ru: 0.7f, ro: 0.5f, rb: 1.3f, lu: 1.3f, lo: 0.0f, lb: 1.2f, thL: 0.85f, knL: -1.25f, thR: -0.35f, knR: -0.85f))) { Flash = 3, Land = 0.40f };
        Taunt = new("come here", 0.95f, false, (0.24f, K(lean: 0.08f, headX: 0.2f, ru: 1.0f, ro: 1.0f, rb: 0.4f, ra: -1.0f, lu: 1.0f, lo: 1.0f, lb: 0.4f)), (0.44f, K(lean: -0.12f, headX: 0.35f, ru: 0.8f, ro: 1.2f, rb: 0.6f, ra: -1.0f, lu: 0.8f, lo: 1.2f, lb: 0.6f, thL: 0.4f, knL: -0.6f)), (0.60f, K(lean: 0.05f, ru: 1.1f, ro: 1.1f, rb: 0.3f, lu: 1.1f, lo: 1.1f, lb: 0.3f)), (0.80f, K(lean: -0.06f, headX: 0.25f, ru: 0.8f, ro: 1.0f, rb: 0.6f, lu: 0.8f, lo: 1.0f, lb: 0.6f))) { Flash = 3 };
        WallUp = new("wall of light", 0.95f, false, (0.24f, K(lean: 0.04f, ru: 0.8f, ro: -0.2f, rb: 1.5f, lu: 0.8f, lo: -0.2f, lb: 1.5f)), (0.44f, K(lean: -0.14f, headX: 0.1f, ru: 1.65f, ro: 0.45f, rb: 0.2f, ra: 0.0f, lu: 1.65f, lo: 0.45f, lb: 0.2f, thL: 0.7f, knL: -0.95f, thR: -0.2f, knR: -0.6f)), (0.78f, K(lean: -0.14f, headX: 0.1f, ru: 1.7f, ro: 0.5f, rb: 0.2f, ra: 0.0f, lu: 1.7f, lo: 0.5f, lb: 0.2f, thL: 0.7f, knL: -0.95f, thR: -0.2f, knR: -0.6f))) { Flash = 3 };
    }

    // ---------------------------------------------------------------- for a friend
    public static Move Throw = null!, Heart = null!, Pray = null!, Shower = null!;
    private static void Make11()
    {
        Throw = new("throw it over", 0.76f, false, (0.28f, K(lean: 0.12f, twist: -0.7f, headY: 0.3f, lu: 2.0f, lo: 0.6f, lb: 1.5f)), (0.46f, K(lean: -0.18f, twist: 0.55f, headY: -0.1f, lu: 1.7f, lo: 0.1f, lb: 0.05f, thR: 0.5f, knR: -0.5f)), (0.68f, K(lean: -0.14f, twist: 0.5f, lu: 1.4f, lo: 0.1f, lb: 0.2f, thR: 0.45f, knR: -0.5f))) { Flash = 2 };
        Heart = new("hand on the heart", 0.95f, false, (0.28f, K(lean: -0.06f, headX: -0.2f, lu: 0.8f, lo: -0.35f, lb: 1.9f)), (0.54f, K(lean: 0.04f, headX: 0.15f, lu: 1.6f, lo: 0.35f, lb: 0.15f)), (0.76f, K(lean: 0.04f, headX: 0.12f, lu: 1.55f, lo: 0.45f, lb: 0.2f))) { Flash = 2 };
        Pray = new("both hands together", 1.00f, false, (0.26f, K(lean: -0.14f, headX: -0.35f, ru: 1.1f, ro: -0.25f, rb: 1.6f, ra: 0.1f, lu: 1.1f, lo: -0.25f, lb: 1.6f)), (0.56f, K(lean: -0.14f, headX: -0.35f, ru: 1.1f, ro: -0.25f, rb: 1.6f, ra: 0.1f, lu: 1.1f, lo: -0.25f, lb: 1.6f)), (0.74f, K(lean: 0.08f, headX: 0.25f, ru: 1.9f, ro: 0.6f, rb: 0.3f, ra: 0.1f, lu: 1.9f, lo: 0.6f, lb: 0.3f)), (0.88f, K(lean: 0.05f, headX: 0.2f, ru: 1.8f, ro: 0.7f, rb: 0.3f, lu: 1.8f, lo: 0.7f, lb: 0.3f))) { Flash = 2, Land = 0.70f };
        Shower = new("rain it on them", 0.95f, false, (0.26f, K(lean: 0.08f, headX: 0.3f, lu: 2.8f, lo: 0.3f, lb: 0.2f, ru: 0.6f, rb: 0.8f)), (0.48f, K(headX: 0.1f, twist: 0.3f, lu: 2.0f, lo: 0.9f, lb: 0.1f)), (0.64f, K(twist: -0.3f, lu: 1.9f, lo: -0.2f, lb: 0.4f)), (0.80f, K(twist: 0.1f, lu: 1.6f, lo: 0.4f, lb: 0.2f))) { Flash = 2 };
    }

    // ---------------------------------------------------------------- how a boss comes into the fight
    public static Move Descend = null!, Awaken = null!;
    private static void Make12()
    {
        Descend = new("comes down from above", 1.60f, false, (0.10f, K(lean: 0.10f, ru: 1.2f, ro: 1.0f, rb: 0.3f, ra: -0.6f, lu: 1.2f, lo: 1.0f, lb: 0.3f, thL: 0.9f, knL: -1.5f, thR: 0.5f, knR: -1.4f, air: 1.10f)), (0.30f, K(lean: -0.55f, headX: -0.20f, ru: 0.3f, ro: 0.9f, rb: 0.3f, ra: -2.0f, lu: 0.8f, lo: 0.5f, lb: 0.2f, thL: 1.40f, knL: -1.50f, thR: 0.05f, knR: -1.50f, air: 0)), (0.46f, K(lean: -0.50f, headX: -0.10f, ru: 0.3f, ro: 0.9f, rb: 0.3f, ra: -2.0f, lu: 0.8f, lo: 0.5f, lb: 0.2f, thL: 1.35f, knL: -1.50f, thR: 0.05f, knR: -1.45f)), (0.72f, K(lean: 0.20f, headX: 0.30f, ru: 0.9f, ro: 1.25f, rb: 0.4f, ra: -0.9f, lu: 0.9f, lo: 1.25f, lb: 0.4f, thL: 0.4f, knL: -0.6f))) { Land = 0.30f };
        Awaken = new("wakes up", 1.80f, false, (0.10f, K(lean: -0.40f, headX: -0.60f, ru: 0.2f, ro: 0.15f, rb: 0.3f, lu: 0.2f, lo: 0.15f, lb: 0.3f, thL: 0.6f, knL: -1.1f, thR: 0.4f, knR: -1.1f)), (0.34f, K(lean: -0.42f, headX: -0.55f, ru: 0.25f, ro: 0.20f, rb: 0.4f, lu: 0.25f, lo: 0.20f, lb: 0.4f, thL: 0.6f, knL: -1.1f, thR: 0.4f, knR: -1.1f)), (0.52f, K(lean: 0.05f, headX: 0.05f, headY: 0.5f, side: 0.08f, ru: 0.4f, ro: 0.6f, rb: 0.5f, lu: 0.4f, lo: 0.6f, lb: 0.5f)), (0.64f, K(headY: -0.5f, side: -0.08f)), (0.82f, K(lean: 0.16f, headX: 0.25f, headY: 0, side: 0, ru: 1.7f, ro: 0.5f, rb: 0.9f, ra: 0.2f, lu: 0.6f, lo: 1.0f, lb: 0.5f, thL: 0.4f, knL: -0.6f))) { Land = 0.52f };
    }
    public static readonly Move[] Arrivals = new Move[3];

    // ---------------------------------------------------------------- standing about
    private static Move[] _idleMore = [];
    private static void Make13() => _idleMore =
    [
        new("yawn", 3.0f, false, (0.22f, K(lean: 0.10f, headX: 0.35f, lu: 1.9f, lo: -0.15f, lb: 2.1f)), (0.48f, K(lean: 0.16f, headX: 0.45f, lu: 1.9f, lo: -0.15f, lb: 2.1f, ru: 0.6f, ro: 1.2f, rb: 0.9f)), (0.74f, K(lean: -0.02f, headX: -0.1f, lu: 0.6f, lb: 1.0f))),
        new("sit on the floor", 5.0f, false, (0.12f, K(lean: -0.25f, thL: 1.2f, knL: -1.8f, thR: 1.0f, knR: -1.8f)), (0.24f, K(lean: 0.12f, headX: -0.05f, ru: 0.7f, ro: 0.1f, rb: 0.5f, ra: -1.2f, lu: -0.5f, lo: 0.4f, lb: 0.1f, thL: 1.72f, knL: -0.22f, thR: 2.15f, knR: -1.75f)), (0.54f, K(lean: 0.16f, headX: 0.1f, headY: 0.5f, ru: 0.7f, ro: 0.1f, rb: 0.5f, ra: -1.2f, lu: -0.5f, lo: 0.4f, lb: 0.1f, thL: 1.72f, knL: -0.22f, thR: 2.15f, knR: -1.75f)), (0.82f, K(lean: 0.12f, headY: -0.4f, ru: 0.7f, ro: 0.1f, rb: 0.5f, ra: -1.2f, lu: -0.5f, lo: 0.4f, lb: 0.1f, thL: 1.72f, knL: -0.22f, thR: 2.15f, knR: -1.75f))),
        new("wipe the brow", 2.0f, false, (0.26f, K(headX: -0.15f, lu: 2.0f, lo: -0.3f, lb: 2.1f)), (0.50f, K(headX: -0.05f, headY: 0.2f, lu: 2.0f, lo: 0.3f, lb: 1.9f)), (0.70f, K(lu: 0.7f, lo: 0.7f, lb: 0.3f))),
        new("kick a stone", 1.6f, false, (0.24f, K(headX: -0.35f, thR: -0.4f, knR: -0.9f)), (0.44f, K(headX: -0.2f, lean: 0.10f, thR: 0.75f, knR: -0.15f, lu: 0.4f, lo: 0.4f)), (0.66f, K(headX: 0.1f, thR: 0.2f, knR: -0.4f))),
        new("toss a coin", 2.2f, false, (0.18f, K(headX: -0.15f, lu: 0.9f, lo: 0.1f, lb: 1.1f)), (0.30f, K(headX: 0.35f, lu: 1.2f, lo: 0.1f, lb: 1.3f)), (0.56f, K(headX: 0.10f, lu: 1.0f, lo: 0.1f, lb: 1.1f)), (0.66f, K(headX: -0.30f, lu: 0.85f, lo: 0.0f, lb: 1.25f)), (0.84f, K(headX: -0.30f, lu: 0.85f, lo: 0.0f, lb: 1.25f))),
        new("shadow boxing", 2.2f, false, (0.14f, K(lean: -0.12f, twist: 0.4f, lu: 1.45f, lo: 0.02f, lb: 0.1f, ru: 0.8f, rb: 1.9f, thL: 0.5f, knL: -0.7f)), (0.28f, K(twist: -0.45f, ru: 1.45f, ro: 0.02f, rb: 0.1f, lu: 0.8f, lb: 1.9f, thL: 0.5f, knL: -0.7f)), (0.44f, K(lean: -0.20f, side: 0.15f, ru: 0.8f, rb: 1.9f, lu: 0.8f, lb: 1.9f, thL: 0.8f, knL: -1.2f, thR: 0.5f, knR: -1.2f)), (0.62f, K(twist: 0.5f, lu: 1.5f, lo: 0.02f, lb: 0.1f, ru: 0.8f, rb: 1.9f)), (0.80f, K(ru: 0.6f, rb: 1.5f, lu: 0.6f, lb: 1.5f))),
        new("practice swing", 2.0f, true, (0.24f, K(twist: 0.6f, ru: 2.1f, ro: 0.6f, rb: 0.7f, ra: 0.4f)), (0.50f, K(lean: -0.10f, twist: -0.4f, ru: 0.9f, ro: 0.05f, rb: 0.15f, ra: -1.8f, thL: 0.5f, knL: -0.5f)), (0.76f, K(twist: -0.2f, ru: 0.8f, rb: 0.6f, ra: -1.2f))) { From = 2 },
        new("wave", 2.0f, false, (0.18f, K(headX: 0.1f, lu: 2.6f, lo: 0.4f, lb: 0.6f)), (0.32f, K(lu: 2.6f, lo: 0.75f, lb: 0.3f)), (0.46f, K(lu: 2.6f, lo: 0.25f, lb: 0.7f)), (0.60f, K(lu: 2.6f, lo: 0.75f, lb: 0.3f)), (0.78f, K(lu: 2.4f, lo: 0.4f, lb: 0.6f))),
        new("chin in hand", 3.2f, false, (0.20f, K(headX: -0.12f, headY: 0.15f, ru: 0.65f, ro: -0.35f, rb: 1.6f, lu: 1.0f, lo: -0.15f, lb: 2.3f)), (0.52f, K(headX: 0.15f, headY: -0.2f, ru: 0.65f, ro: -0.35f, rb: 1.6f, lu: 1.0f, lo: -0.15f, lb: 2.3f)), (0.84f, K(headX: -0.05f, ru: 0.65f, ro: -0.35f, rb: 1.6f, lu: 1.0f, lo: -0.15f, lb: 2.3f))),
        new("tap the foot", 2.4f, false, (0.14f, K(side: 0.05f, ru: 0.7f, ro: -0.25f, rb: 1.6f, lu: 0.7f, lo: -0.25f, lb: 1.6f, thR: 0.25f, knR: -0.35f)), (0.26f, K(thR: 0.40f, knR: -0.75f)), (0.38f, K(thR: 0.25f, knR: -0.35f)), (0.50f, K(thR: 0.40f, knR: -0.75f)), (0.62f, K(thR: 0.25f, knR: -0.35f)), (0.74f, K(thR: 0.40f, knR: -0.75f)), (0.88f, K(side: 0.05f, ru: 0.7f, ro: -0.25f, rb: 1.6f, lu: 0.7f, lo: -0.25f, lb: 1.6f, thR: 0.25f, knR: -0.35f))),
        new("hands behind the back", 3.4f, false, (0.18f, K(lean: 0.06f, headX: 0.05f, ru: -0.55f, ro: -0.05f, rb: 0.9f, lu: -0.55f, lo: -0.05f, lb: 0.9f)), (0.50f, K(lean: 0.06f, headX: 0.05f, headY: 0.45f, ru: -0.55f, ro: -0.05f, rb: 0.9f, lu: -0.55f, lo: -0.05f, lb: 0.9f)), (0.84f, K(lean: 0.06f, headX: 0.05f, headY: -0.4f, ru: -0.55f, ro: -0.05f, rb: 0.9f, lu: -0.55f, lo: -0.05f, lb: 0.9f))),
        new("touch the toes", 2.6f, false, (0.28f, K(lean: -1.10f, headX: -0.4f, ru: 1.0f, ro: 0.05f, rb: 0.05f, lu: 1.0f, lo: 0.05f, lb: 0.05f, thL: 0.1f, knL: -0.1f, thR: 0.1f, knR: -0.1f)), (0.52f, K(lean: -1.20f, headX: -0.4f, ru: 1.1f, rb: 0.05f, lu: 1.1f, lb: 0.05f)), (0.76f, K(lean: 0.16f, headX: 0.25f, ru: 0.1f, ro: 0.8f, rb: 1.3f, lu: 0.1f, lo: 0.8f, lb: 1.3f))),
    ];

    private static Move[] _proudMore = [];
    private static void Make14() => _proudMore =
    [
        new("slow clap", 2.8f, false, (0.14f, K(lean: 0.06f, headX: 0.1f, ru: 1.1f, ro: 0.35f, rb: 1.1f, lu: 1.1f, lo: 0.35f, lb: 1.1f)), (0.26f, K(ru: 1.1f, ro: -0.15f, rb: 1.2f, lu: 1.1f, lo: -0.15f, lb: 1.2f)), (0.44f, K(ru: 1.1f, ro: 0.35f, rb: 1.1f, lu: 1.1f, lo: 0.35f, lb: 1.1f)), (0.56f, K(ru: 1.1f, ro: -0.15f, rb: 1.2f, lu: 1.1f, lo: -0.15f, lb: 1.2f)), (0.74f, K(ru: 1.1f, ro: 0.35f, rb: 1.1f, lu: 1.1f, lo: 0.35f, lb: 1.1f)), (0.86f, K(ru: 1.1f, ro: -0.15f, rb: 1.2f, lu: 1.1f, lo: -0.15f, lb: 1.2f))),
        new("crack the neck", 2.4f, false, (0.24f, K(headX: 0.05f, headY: 0.5f, side: 0.10f, ru: 0.4f, ro: 0.5f, lu: 0.4f, lo: 0.5f)), (0.44f, K(headX: 0.05f, headY: -0.5f, side: -0.10f)), (0.66f, K(lean: 0.12f, headX: 0.2f, headY: 0, side: 0, ru: 0.3f, ro: 0.9f, rb: 0.9f, lu: 0.3f, lo: 0.9f, lb: 0.9f))),
        new("a finger across the throat", 2.2f, false, (0.24f, K(headX: 0.1f, lu: 1.5f, lo: -0.5f, lb: 1.9f)), (0.54f, K(headX: 0.2f, headY: -0.15f, lu: 1.5f, lo: 0.7f, lb: 1.5f)), (0.76f, K(lu: 1.2f, lo: 0.9f, lb: 0.5f))),
        new("walk up and down", 3.0f, false, (0.12f, K(twist: 0.5f, headY: -0.5f, thL: 0.6f, knL: -0.6f, thR: -0.3f, knR: -0.3f)), (0.28f, K(twist: 0.5f, headY: -0.5f, thL: -0.2f, knL: -0.3f, thR: 0.6f, knR: -0.6f, fwd: 0.05f)), (0.46f, K(twist: 0, headY: 0, thL: 0.2f, knL: -0.4f, thR: -0.1f, knR: -0.3f)), (0.62f, K(twist: -0.5f, headY: 0.5f, thL: 0.6f, knL: -0.6f, thR: -0.3f, knR: -0.3f)), (0.80f, K(twist: -0.5f, headY: 0.5f, thL: -0.2f, knL: -0.3f, thR: 0.6f, knR: -0.6f, fwd: 0.05f))),
        new("look at their claws", 2.8f, false, (0.22f, K(headX: -0.15f, headY: 0.35f, lu: 1.2f, lo: 0.15f, lb: 1.6f)), (0.48f, K(headX: -0.10f, headY: 0.35f, lu: 1.4f, lo: 0.35f, lb: 1.2f)), (0.76f, K(headX: -0.15f, headY: 0.3f, lu: 1.2f, lo: 0.15f, lb: 1.6f))),
    ];

    private static Move[] _joyMore = [];
    private static void Make15() => _joyMore =
    [
        new("backflip", 1.2f, false, (0.18f, K(lean: -0.35f, thL: 1.0f, knL: -1.7f, thR: 0.9f, knR: -1.7f, ru: -0.6f, lu: -0.6f, air: 0, flip: 0)), (0.32f, K(lean: 0.40f, headX: 0.4f, ru: 2.9f, ro: 0.2f, rb: 0.1f, lu: 2.9f, lo: 0.2f, lb: 0.1f, thL: 0.2f, knL: -0.4f, thR: 0.1f, knR: -0.4f, air: 0.45f, flip: 0.9f)), (0.50f, K(lean: -0.6f, ru: 1.0f, rb: 1.4f, lu: 1.0f, lb: 1.4f, thL: 2.0f, knL: -2.2f, thR: 2.0f, knR: -2.2f, air: 0.75f, flip: 3.6f)), (0.70f, K(lean: -0.35f, thL: 1.0f, knL: -1.6f, thR: 0.8f, knR: -1.6f, ru: 0.6f, ro: 0.9f, rb: 0.3f, lu: 0.6f, lo: 0.9f, lb: 0.3f, air: 0, flip: Full)), (0.90f, K(lean: 0.06f, ru: 2.6f, ro: 0.5f, rb: 0.2f, lu: 2.6f, lo: 0.5f, lb: 0.2f))),
        new("left, right, left", 1.6f, false, (0.14f, K(side: 0.18f, headY: 0.2f, ru: 1.4f, ro: 0.9f, rb: 1.5f, lu: 0.5f, lo: 0.6f, lb: 1.3f, thR: 0.35f, knR: -0.9f)), (0.32f, K(side: -0.18f, headY: -0.2f, lu: 1.4f, lo: 0.9f, lb: 1.5f, ru: 0.5f, ro: 0.6f, rb: 1.3f, thL: 0.35f, knL: -0.9f, thR: 0, knR: -0.2f)), (0.50f, K(side: 0.18f, headY: 0.2f, ru: 1.4f, ro: 0.9f, rb: 1.5f, lu: 0.5f, lo: 0.6f, lb: 1.3f, thR: 0.35f, knR: -0.9f, thL: 0, knL: -0.2f)), (0.68f, K(side: -0.18f, headY: -0.2f, lu: 1.4f, lo: 0.9f, lb: 1.5f, ru: 0.5f, ro: 0.6f, rb: 1.3f, thL: 0.35f, knL: -0.9f, thR: 0, knR: -0.2f)), (0.86f, K(lean: 0.08f, headX: 0.2f, ru: 2.8f, ro: 0.4f, rb: 0.3f, lu: 0.05f, lo: 0.8f, lb: 1.4f))),
        new("on one knee", 2.4f, false, (0.24f, K(lean: -0.30f, headX: -0.35f, ru: 0.95f, ro: 0.1f, rb: 0.6f, ra: 0.0f, lu: 0.8f, lo: -0.3f, lb: 1.7f, thL: 1.50f, knL: -1.00f, thR: 0.05f, knR: -1.55f)), (0.80f, K(lean: -0.32f, headX: -0.40f, ru: 0.95f, ro: 0.1f, rb: 0.6f, ra: 0.0f, lu: 0.8f, lo: -0.3f, lb: 1.7f, thL: 1.50f, knL: -1.00f, thR: 0.05f, knR: -1.55f))),
        new("play it like a guitar", 1.8f, false, (0.14f, K(lean: 0.16f, headX: 0.2f, ru: 0.6f, ro: 0.3f, rb: 1.3f, ra: -0.9f, lu: 1.0f, lo: 0.5f, lb: 1.4f, thL: 0.5f, knL: -0.9f)), (0.28f, K(headX: -0.25f, ru: 0.9f, ro: 0.3f, rb: 1.2f)), (0.42f, K(headX: 0.25f, ru: 0.5f, ro: 0.3f, rb: 1.4f)), (0.56f, K(headX: -0.25f, ru: 0.9f, ro: 0.3f, rb: 1.2f)), (0.70f, K(headX: 0.25f, ru: 0.5f, ro: 0.3f, rb: 1.4f)), (0.86f, K(lean: 0.24f, headX: 0.35f, ru: 2.3f, ro: 0.8f, rb: 0.2f, lu: 1.0f, lo: 0.5f, lb: 1.4f, thL: 0.4f, knL: -0.8f))),
        new("heels together", 1.2f, false, (0.18f, K(lean: -0.25f, thL: 0.8f, knL: -1.4f, thR: 0.7f, knR: -1.4f, air: 0)), (0.42f, K(side: 0.22f, headY: 0.3f, ru: 1.7f, ro: 1.1f, rb: 0.2f, lu: 0.7f, lo: 1.2f, lb: 0.3f, thL: 0.7f, knL: -1.2f, thR: 0.6f, knR: -1.2f, air: 0.40f)), (0.66f, K(side: 0, lean: -0.2f, thL: 0.6f, knL: -1.0f, thR: 0.4f, knR: -1.0f, air: 0)), (0.86f, K(lean: 0.06f, headX: 0.15f, lu: 0.05f, lo: 0.8f, lb: 1.4f, ru: 2.4f, ro: 0.4f, rb: 0.6f))),
        new("weapon to the sky and round", 2.0f, false, (0.18f, K(lean: 0.05f, ru: 2.9f, ro: 0.2f, rb: 0.1f, ra: 0.0f, headX: 0.25f)), (0.38f, K(ru: 2.9f, ro: 0.2f, rb: 0.2f, ra: -3.1f)), (0.56f, K(ru: 2.9f, ro: 0.2f, rb: 0.1f, ra: -Full)), (0.86f, K(lean: 0.08f, headX: 0.25f, ru: 2.95f, ro: 0.15f, rb: 0.05f, ra: -Full, lu: 0.05f, lo: 0.8f, lb: 1.4f))),
    ];

    // ---------------------------------------------------------------- held poses, more than one of each
    private static readonly float[][] _castMore =
    [
        K(lean: 0.10f, headX: 0.40f, ru: 2.9f, ro: 0.10f, rb: 0.10f, ra: 0.0f, lu: 1.45f, lo: 0.05f, lb: 0.10f),                                                          // the weapon at the sky, the other hand at you
        K(lean: -0.16f, headX: -0.30f, ru: 1.05f, ro: -0.25f, rb: 1.75f, ra: 0.1f, lu: 1.05f, lo: -0.25f, lb: 1.75f, thL: 1.45f, knL: -1.05f, thR: 0.05f, knR: -1.55f),     // in prayer on one knee
        K(lean: 0.12f, twist: 0.55f, headX: 0.05f, headY: -0.3f, ru: 0.9f, ro: 0.9f, rb: 1.3f, ra: -0.6f, lu: 1.55f, lo: 0.05f, lb: 0.05f, thL: 0.45f, knL: -0.60f),         // side on, one hand ahead, one drawn back
        K(lean: 0.05f, headX: 0.10f, ru: 1.55f, ro: 0.55f, rb: 0.10f, ra: -0.6f, lu: 1.55f, lo: 0.55f, lb: 0.10f, thL: 0.35f, knL: -0.55f, thR: 0.05f, knR: -0.50f),         // holds it in front with both palms
        K(lean: -0.30f, headX: 0.15f, ru: 0.45f, ro: 0.70f, rb: 0.55f, ra: -1.7f, lu: 0.45f, lo: 0.70f, lb: 0.55f, thL: 0.75f, knL: -1.20f, thR: 0.40f, knR: -1.20f),       // low, palms to the ground
        K(lean: 0.18f, side: 0.10f, headX: 0.30f, ru: 2.55f, ro: 0.85f, rb: 0.35f, ra: 0.2f, lu: 0.55f, lo: 1.05f, lb: 0.35f),                                              // one hand up, one down: as above, so below
    ];
    // what stands in the other file is put in front of these in Share(): nobody says which of two files is set up first
    public static readonly float[][] Recoils, Braces, Kneels, Dashes;
    private static readonly float[][]
        // hit: thrown back, bent double, turned by it, on the heels
        _recoil =
        [
            K(lean: -0.55f, headX: -0.45f, ru: 0.7f, ro: -0.1f, rb: 1.5f, lu: 0.7f, lo: -0.2f, lb: 1.6f, thL: 0.7f, knL: -1.2f, thR: 0.4f, knR: -1.2f),
            K(lean: 0.15f, twist: -0.75f, side: -0.16f, headY: 0.5f, ru: 0.3f, ro: 0.8f, rb: 0.9f, lu: 0.9f, lo: 0.7f, lb: 0.9f, thL: 0.2f, knL: -0.6f, thR: 0.4f, knR: -0.9f),
            K(lean: 0.20f, twist: 0.70f, side: 0.18f, headX: -0.2f, headY: -0.5f, ru: 0.8f, ro: 0.9f, rb: 0.5f, lu: 0.2f, lo: 0.9f, lb: 0.8f, thL: 0.5f, knL: -1.0f, thR: 0.0f, knR: -0.5f),
        ],
        // something hard is coming: weapon before the body, arms crossed, turned away from it
        _brace =
        [
            K(lean: -0.36f, headX: -0.35f, ru: 1.45f, ro: -0.45f, rb: 1.55f, ra: 0.1f, lu: 1.55f, lo: -0.45f, lb: 1.50f, thL: 0.60f, knL: -1.10f, thR: 0.45f, knR: -1.15f),
            K(lean: -0.22f, twist: 0.70f, headX: -0.25f, headY: -0.45f, ru: 0.6f, ro: 0.3f, rb: 1.6f, ra: 0.2f, lu: 1.60f, lo: -0.15f, lb: 1.40f, thL: 0.95f, knL: -1.30f, thR: -0.25f, knR: -0.75f),
        ],
        // hardly alive: on one knee, hand on the wound, leaning on the weapon
        _kneel =
        [
            K(lean: -0.48f, side: 0.12f, headX: -0.30f, ru: 0.15f, ro: 0.30f, rb: 0.3f, ra: -2.2f, lu: 0.55f, lo: -0.45f, lb: 1.70f, thL: 0.55f, knL: -0.95f, thR: 0.15f, knR: -0.85f),
            K(lean: -0.42f, headX: -0.45f, ru: 1.05f, ro: 0.0f, rb: 0.55f, ra: 0.0f, lu: 1.0f, lo: -0.2f, lb: 0.75f, thL: 0.50f, knL: -1.00f, thR: 0.20f, knR: -0.90f),
        ],
        _dash =
        [
            K(lean: -0.60f, headX: 0.35f, twist: 0.5f, ru: 1.2f, ro: 0.2f, rb: 0.4f, ra: -1.5f, lu: -0.9f, lo: 0.4f, lb: 0.3f, thL: 1.25f, knL: -1.1f, thR: -0.80f, knR: -0.4f),
            K(lean: -0.90f, headX: 0.50f, ru: -1.0f, ro: 0.15f, rb: 0.1f, ra: -2.8f, lu: -1.0f, lo: 0.15f, lb: 0.1f, thL: 0.9f, knL: -0.6f, thR: -0.6f, knR: -0.9f),
        ],
        // how the arms go along when they run: only those who carry something special have their own
        _runs =
        [
            K(ru: 1.05f, ro: 0.15f, rb: 2.15f, ra: 0.95f),                                                                          // a heavy one lies on the shoulder
            K(lean: -0.42f, headX: 0.25f, ru: -0.85f, ro: 0.25f, rb: 0.15f, ra: -2.6f, lu: -0.85f, lo: 0.25f, lb: 0.15f, la: -2.6f), // arms behind the back, as ninjas do
            K(ru: 0.10f, ro: 0.35f, rb: 0.65f, ra: -1.45f),                                                                          // the long ones are carried low, point ahead
        ];

    public static float[]? Run(Arm a) => a switch { Arm.Greatsword or Arm.Axe => _runs[0], Arm.Daggers or Arm.Claws or Arm.Twins => _runs[1], Arm.Lance or Arm.Scythe => _runs[2], _ => null };

    // ---------------------------------------------------------------- who does what, weapon by weapon
    private static Move[] _selfMore = [], _tankMore = [], _friendMore = [], _foeMore = [];
    private static void Lists()
    {
        _selfMore = [Breath, Chest, Unfold, Snap, Crouch, Whet];
        _tankMore = [PlantFeet, Taunt, WallUp, Chest];
        _friendMore = [Throw, Heart, Pray, Shower];
        _foeMore = [Mill, Heave, Hew, Hammer, Split, Shove, Lunge, Undercut, Barge, KneeUp, Palm, Sow, Skewer, Judge, Pirouette];
    }
    private static readonly Move[][] _of = new Move[20][];

    // all the new ones, in the order of the list; called once, before anybody asks for a move
    private static Move[] More() =>
    [
        Mill, Pirouette, Pommel, Lunge, StepIn, Undercut, Bash, Barge, Judge, Heave, Hew, Hammer, Split, Shove, Stabs, Vault, Wheel, Reap, Sow, Skewer, Combo, KneeUp, AxeKick, Palm, FlyKick, FlipKick, Elbow, SweepKick,
        Flurry, Fangs, Shears, Overhead, Dance, Cast2, Iai, Moon, Riposte, Zed, LeapShot, TurnShot, Volley, HipShot, KneeShot, SpinGun, Slam, PullDown, Flick, Cradle, ReadOut, TurnPage, Juggle, Needles, Aim2, Stroke, Canvas, Bend,
        Breath, Chest, Unfold, Snap, Crouch, Whet, PlantFeet, Taunt, WallUp, Throw, Heart, Pray, Shower, Descend, Awaken,
    ];

    // who fights with a blade does not wave their arms while they gather it
    private static readonly int[] _calm = [2, 3, 4, 5, 7, 8, 9, 10];
    public static int Calm(int n) => _calm[n % _calm.Length];

    public static ReadOnlySpan<Move> Of(Arm arm) => _of[(int)arm];

    private static void Share()
    {
        (Arrivals[0], Arrivals[1], Arrivals[2]) = (Roar, Descend, Awaken);
        Move[]
            blades = [Mill, Pirouette, Pommel, Lunge, StepIn, Undercut],
            shield = [Bash, Barge, Judge],
            heavy = [Heave, Hew, Hammer, Split, Shove, Barge, Smash, Drag],
            poles = [Stabs, Vault, Wheel, Sow, Skewer],
            reaper = [Reap, Sow, Wheel, Mill, Drag],
            hands = [Combo, KneeUp, AxeKick, Palm, FlyKick, FlipKick, Elbow, SweepKick],
            two = [Flurry, Fangs, Shears, Overhead, Pirouette],
            dancer = [Dance, Cast2, Toss, Shears, Pirouette, Dance, Cast2],
            edo = [Iai, Moon, Iai, StepIn, Undercut],
            duel = [Riposte, Zed, Lunge, Riposte, Flick, Pirouette],
            bowMore = [LeapShot, TurnShot, Volley],
            gunMore = [HipShot, KneeShot, SpinGun, LeapShot, TurnShot],
            staff = [Slam, PullDown, Flick, Bend, Cradle],
            book = [ReadOut, TurnPage, Flick, Cradle, PullDown],
            globe = [Juggle, Cradle, Bend, Aim2, PullDown],
            needles = [Needles, Aim2, Flick, Needles, Bend],
            brush = [Stroke, Canvas, Stroke, Flick, Canvas];
        foreach (var arm in Enum.GetValues<Arm>())
            _of[(int)arm] = arm switch
            {
                Arm.Bow => [.. _bow, .. bowMore],
                Arm.Gun => [.. _gun, .. gunMore],
                Arm.Staff => [.. _magic, .. staff],
                Arm.Book => [.. _magic, .. book],
                Arm.Globe => [.. _magic, .. globe],
                Arm.Nouliths => [.. _magic, .. needles],
                Arm.Brush => [.. _magic, .. brush],
                Arm.Fists or Arm.Claws => [.. _fists, .. hands],
                Arm.Daggers or Arm.Twins => [.. _pair, .. two],
                Arm.Chakrams => [.. _pair, .. dancer],
                Arm.Lance => [.. _pole, .. poles],
                Arm.Scythe => [.. _pole, .. reaper],
                Arm.Axe or Arm.Greatsword => [.. _one, .. heavy],
                Arm.SwordShield => [.. _one, .. blades, .. shield],
                Arm.Katana => [.. _one, .. blades, .. edo],
                Arm.Rapier => [.. _one, .. blades, .. duel],
                _ => [.. _one, .. blades],
            };
    }
}
