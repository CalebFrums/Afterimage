using System.Runtime.CompilerServices;
using System.Numerics;

namespace Afterimage;

// The moves people know, each a handful of drawn poses (keys) that melt into each other: blows for every kind of weapon, shots, spells,
// power-ups, what they do for a friend, how they stand about, duck, cheer. A key only names the joints it cares about; the others go
// on doing what they did (somebody who runs goes on running while the arms strike). Angles as in Moves.cs.
public static partial class Motions
{
    // joints
    public const int Lean = 0, Twist = 1, Side = 2, HeadX = 3, HeadY = 4, Ru = 5, Ro = 6, Rb = 7, Ra = 8, Lu = 9, Lo = 10, Lb = 11, La = 12, ThL = 13, KnL = 14, ThR = 15, KnR = 16, Air = 17, Fwd = 18, Spin = 19, Flip = 20, Count = 21;

    public sealed class Move(string name, float seconds, bool blade, params (float At, float[] Joints)[] keys)
    {
        public readonly string Name = name;
        public readonly float Seconds = seconds;
        public readonly bool Blade = blade;     // the weapon cuts through the air: leaves an arc of light
        public readonly (float At, float[] Joints)[] Keys = keys;
        public int Flash;                       // a light at the hands when it lands: 1 magic, 2 for a friend, 3 power
        public float Land = keys[Math.Min(1, keys.Length - 1)].At; // when it hits
        public float From = keys[0].At, Till = keys[Math.Min(1, keys.Length - 1)].At + 0.18f; // the blow itself
        public bool Shot;                       // an arrow or a bullet flies off
        public int Id;
    }

    private const float X = float.NaN;
    private static float[] K(float lean = X, float twist = X, float side = X, float headX = X, float headY = X, float ru = X, float ro = X, float rb = X, float ra = X, float lu = X, float lo = X, float lb = X, float la = X,
        float thL = X, float knL = X, float thR = X, float knR = X, float air = X, float fwd = X, float spin = X, float flip = X)
        => [lean, twist, side, headX, headY, ru, ro, rb, ra, lu, lo, lb, la, thL, knL, thR, knR, air, fwd, spin, flip];

    // ---------------------------------------------------------------- blows
    public static readonly Move
        Chop = new("chop", 0.62f, true, (0.27f, K(lean: 0.12f, twist: 0.45f, ru: 2.60f, ro: 0.45f, rb: 0.70f, ra: 1.05f)), (0.47f, K(lean: -0.32f, twist: -0.55f, ru: 0.75f, ro: 0.05f, rb: 0.10f, ra: -2.05f, thL: 0.62f, knL: -0.72f)), (0.62f, K(lean: -0.28f, twist: -0.50f, ru: 0.65f, ro: 0.05f, rb: 0.10f, ra: -2.15f, thL: 0.60f, knL: -0.70f))),
        Slash = new("slash", 0.62f, true, (0.27f, K(twist: 1.05f, headY: -0.6f, ru: 1.25f, ro: 0.95f, rb: 0.55f, ra: -0.70f)), (0.46f, K(lean: -0.18f, twist: -0.95f, headY: 0.5f, ru: 1.40f, ro: 0.05f, rb: 0.05f, ra: -1.60f, thL: 0.55f, knL: -0.60f)), (0.62f, K(lean: -0.15f, twist: -1.10f, headY: 0.6f, ru: 1.25f, ro: -0.25f, rb: 0.25f, ra: -1.60f))),
        Backhand = new("backhand", 0.62f, true, (0.27f, K(lean: -0.10f, twist: -0.95f, headY: 0.6f, ru: 1.30f, ro: -0.50f, rb: 1.05f, ra: -0.55f)), (0.46f, K(lean: 0.02f, twist: 0.85f, headY: -0.5f, ru: 1.40f, ro: 0.65f, rb: 0.05f, ra: -1.55f, thR: 0.35f, knR: -0.55f)), (0.62f, K(twist: 1.05f, headY: -0.6f, ru: 1.45f, ro: 0.95f, rb: 0.10f, ra: -1.35f))),
        Rising = new("rising cut", 0.66f, true, (0.28f, K(lean: -0.42f, twist: 0.55f, ru: -0.45f, ro: 0.30f, rb: 0.20f, ra: -2.75f, thL: 0.95f, knL: -1.25f, thR: 0.10f, knR: -1.05f)), (0.48f, K(lean: 0.14f, twist: -0.35f, headX: 0.15f, ru: 2.75f, ro: 0.20f, rb: 0.08f, ra: 0.30f, thL: 0.25f, knL: -0.20f, thR: -0.25f, knR: -0.20f, air: 0.10f)), (0.64f, K(lean: 0.10f, twist: -0.30f, ru: 2.85f, ro: 0.20f, rb: 0.15f, ra: 0.55f, air: 0))),
        Thrust = new("thrust", 0.60f, true, (0.28f, K(lean: 0.05f, twist: 0.75f, ru: 0.15f, ro: 0.32f, rb: 1.65f, ra: -1.57f, lu: 1.2f, lb: 0.2f, fwd: -0.06f)), (0.44f, K(lean: -0.34f, twist: -0.60f, ru: 1.50f, ro: 0.02f, rb: 0.03f, ra: -1.57f, lu: -0.4f, lb: 0.4f, thL: 1.02f, knL: -0.95f, thR: -0.62f, knR: -0.12f, fwd: 0.24f)), (0.64f, K(lean: -0.32f, twist: -0.55f, ru: 1.48f, ro: 0.02f, rb: 0.05f, ra: -1.57f, lu: -0.4f, lb: 0.4f, thL: 1.00f, knL: -0.95f, thR: -0.60f, knR: -0.12f, fwd: 0.22f))),
        Whirl = new("whirl", 0.85f, true, (0.18f, K(lean: -0.12f, twist: 0.80f, ru: 1.25f, ro: 1.00f, rb: 0.30f, ra: -1.30f, thL: 0.55f, knL: -0.95f, thR: 0.25f, knR: -0.90f, spin: 0)), (0.42f, K(lean: -0.05f, twist: -0.20f, ru: 1.45f, ro: 0.90f, rb: 0.05f, ra: -1.55f, lu: 1.0f, lo: 0.9f, air: 0.14f, spin: -3.3f)), (0.66f, K(lean: -0.22f, twist: -0.55f, ru: 1.35f, ro: 0.35f, rb: 0.05f, ra: -1.60f, lu: 0.6f, lo: 0.9f, thL: 0.70f, knL: -0.95f, thR: 0.0f, knR: -0.60f, air: 0, spin: -MathF.Tau))) { From = 0.18f, Till = 0.82f },
        Leap = new("leap", 1.05f, true, (0.16f, K(lean: -0.45f, ru: 0.10f, ro: 0.5f, rb: 0.5f, ra: -1.9f, lu: -0.4f, thL: 1.05f, knL: -1.75f, thR: 0.80f, knR: -1.75f, air: 0)), (0.42f, K(lean: 0.20f, twist: 0.30f, headX: -0.2f, ru: 2.95f, ro: 0.20f, rb: 0.95f, ra: 1.25f, lu: 2.55f, lo: 0.2f, lb: 0.8f, thL: 1.10f, knL: -1.60f, thR: -0.15f, knR: -1.25f, air: 0.62f)), (0.56f, K(lean: -0.60f, twist: -0.25f, ru: 0.75f, ro: 0.02f, rb: 0.05f, ra: -2.25f, lu: 0.65f, lo: 0.1f, lb: 0.3f, thL: 1.35f, knL: -1.70f, thR: 0.10f, knR: -1.55f, air: 0, fwd: 0.18f)), (0.80f, K(lean: -0.55f, twist: -0.20f, ru: 0.65f, ro: 0.02f, rb: 0.08f, ra: -2.30f, lu: 0.55f, lo: 0.2f, lb: 0.4f, thL: 1.30f, knL: -1.65f, thR: 0.10f, knR: -1.50f, fwd: 0.15f))) { From = 0.40f, Till = 0.72f, Land = 0.56f },
        Twin = new("both hands", 0.70f, true, (0.16f, K(twist: 0.65f, ru: 0.4f, rb: 1.7f, ra: -1.3f)), (0.30f, K(lean: -0.15f, twist: -0.60f, ru: 1.50f, ro: 0.05f, rb: 0.08f, ra: -1.57f, lu: 0.4f, lb: 1.7f, la: -1.3f)), (0.48f, K(lean: -0.18f, twist: 0.60f, ru: 0.45f, rb: 1.6f, ra: -1.2f, lu: 1.50f, lo: 0.05f, lb: 0.08f, la: -1.57f)), (0.66f, K(lean: -0.22f, twist: -0.60f, ru: 1.45f, ro: 0.35f, rb: 0.08f, ra: -1.57f, lu: 0.5f, lb: 1.5f, la: -1.2f, thL: 0.7f, knL: -0.75f))) { From = 0.14f, Till = 0.80f, Land = 0.30f },
        Cross = new("cross cut", 0.66f, true, (0.30f, K(lean: 0.05f, ru: 1.7f, ro: -0.55f, rb: 1.0f, ra: 0.1f, lu: 1.7f, lo: -0.55f, lb: 1.0f, la: 0.1f)), (0.48f, K(lean: -0.30f, ru: 0.9f, ro: 1.05f, rb: 0.05f, ra: -1.8f, lu: 0.9f, lo: 1.05f, lb: 0.05f, la: -1.8f, thL: 0.75f, knL: -0.85f, fwd: 0.10f)), (0.66f, K(lean: -0.25f, ru: 0.7f, ro: 1.15f, rb: 0.1f, ra: -1.9f, lu: 0.7f, lo: 1.15f, lb: 0.1f, la: -1.9f))),
        Kick = new("kick", 0.62f, false, (0.24f, K(lean: -0.12f, twist: 0.45f, thR: 0.55f, knR: -1.75f, ru: 0.6f, rb: 1.6f, lu: 0.9f, lb: 1.5f)), (0.44f, K(lean: 0.38f, twist: -0.45f, thR: 1.85f, knR: -0.05f, ru: 0.0f, ro: 0.7f, rb: 0.6f, lu: 0.6f, lo: 0.8f, lb: 0.8f)), (0.60f, K(lean: 0.30f, twist: -0.40f, thR: 1.70f, knR: -0.20f, ru: 0.0f, ro: 0.7f, rb: 0.6f, lu: 0.6f, lo: 0.8f, lb: 0.8f))),
        Uppercut = new("uppercut", 0.62f, false, (0.26f, K(lean: -0.35f, twist: 0.60f, ru: 0.1f, ro: 0.3f, rb: 1.6f, thL: 0.9f, knL: -1.3f, thR: 0.4f, knR: -1.3f)), (0.46f, K(lean: 0.16f, twist: -0.55f, headX: 0.2f, ru: 2.35f, ro: 0.05f, rb: 0.75f, thL: 0.2f, knL: -0.2f, thR: -0.35f, knR: -0.3f, air: 0.13f)), (0.62f, K(lean: 0.10f, twist: -0.45f, ru: 2.45f, ro: 0.05f, rb: 0.8f, air: 0))),
        Smash = new("smash", 0.90f, true, (0.36f, K(lean: 0.28f, headX: 0.1f, ru: 2.85f, ro: 0.25f, rb: 0.75f, ra: 1.0f, lu: 2.85f, lo: 0.25f, lb: 0.75f, la: 1.0f)), (0.52f, K(lean: -0.62f, headX: 0.25f, ru: 0.70f, ro: 0.02f, rb: 0.05f, ra: -2.2f, lu: 0.70f, lo: 0.02f, lb: 0.05f, la: -2.2f, thL: 0.95f, knL: -1.20f, thR: 0.45f, knR: -1.15f)), (0.72f, K(lean: -0.58f, headX: 0.25f, ru: 0.62f, ro: 0.02f, rb: 0.08f, ra: -2.2f, lu: 0.62f, lo: 0.02f, lb: 0.08f, la: -2.2f, thL: 0.92f, knL: -1.15f, thR: 0.42f, knR: -1.10f))),
        Stomp = new("stomp", 0.85f, false, (0.36f, K(lean: 0.14f, ru: 0.6f, ro: 1.0f, rb: 0.9f, lu: 0.6f, lo: 1.0f, lb: 0.9f, thR: 1.55f, knR: -1.60f)), (0.50f, K(lean: -0.30f, ru: 0.2f, ro: 0.6f, rb: 0.3f, lu: 0.2f, lo: 0.6f, lb: 0.3f, thR: 0.55f, knR: -0.65f, thL: 0.15f, knL: -0.6f)), (0.70f, K(lean: -0.26f, ru: 0.2f, ro: 0.6f, rb: 0.3f, lu: 0.2f, lo: 0.6f, lb: 0.3f, thR: 0.55f, knR: -0.65f, thL: 0.15f, knL: -0.6f)));

    public static readonly Move
        Double = new("double cut", 0.86f, true, (0.16f, K(twist: 0.90f, headY: -0.5f, ru: 1.6f, ro: 0.95f, rb: 0.6f, ra: -0.5f)), (0.32f, K(lean: -0.16f, twist: -0.80f, headY: 0.4f, ru: 1.2f, ro: -0.10f, rb: 0.05f, ra: -1.7f, thL: 0.55f, knL: -0.6f)), (0.46f, K(lean: 0.10f, twist: 0.30f, ru: 2.75f, ro: 0.3f, rb: 0.7f, ra: 0.9f, air: 0.06f)), (0.62f, K(lean: -0.40f, twist: -0.40f, ru: 0.65f, ro: 0.05f, rb: 0.08f, ra: -2.1f, thL: 0.75f, knL: -0.85f, thR: -0.2f, knR: -0.6f, air: 0, fwd: 0.12f)), (0.76f, K(lean: -0.36f, twist: -0.38f, ru: 0.60f, ro: 0.05f, rb: 0.10f, ra: -2.1f, thL: 0.72f, knL: -0.80f))) { Till = 0.74f },
        Low = new("low sweep", 0.74f, true, (0.24f, K(lean: -0.35f, twist: 1.05f, headY: -0.6f, ru: 0.75f, ro: 0.9f, rb: 0.3f, ra: -1.5f, thL: 1.25f, knL: -1.55f, thR: 0.75f, knR: -1.60f)), (0.50f, K(lean: -0.40f, twist: -1.05f, headY: 0.6f, ru: 0.85f, ro: 0.0f, rb: 0.05f, ra: -1.45f, thL: 1.30f, knL: -1.55f, thR: 0.55f, knR: -1.50f)), (0.68f, K(lean: -0.32f, twist: -1.10f, headY: 0.6f, ru: 0.90f, ro: -0.2f, rb: 0.2f, ra: -1.45f, thL: 1.15f, knL: -1.40f, thR: 0.50f, knR: -1.35f))) { Till = 0.62f },
        Drop = new("drop", 0.95f, true, (0.20f, K(lean: -0.3f, ru: 0.6f, rb: 1.2f, lu: 0.6f, lb: 1.2f, thL: 1.0f, knL: -1.7f, thR: 0.8f, knR: -1.7f, air: 0, spin: 0)), (0.42f, K(lean: 0.05f, ru: 2.6f, ro: 0.35f, rb: 0.3f, ra: 0.4f, lu: 2.6f, lo: 0.35f, lb: 0.3f, thL: 1.4f, knL: -2.0f, thR: 1.2f, knR: -2.0f, air: 0.70f, spin: -3.2f)), (0.58f, K(lean: -0.65f, headX: 0.3f, ru: 0.55f, ro: 0.05f, rb: 0.05f, ra: -2.4f, lu: 0.4f, lo: 0.7f, lb: 0.2f, thL: 1.35f, knL: -1.75f, thR: 0.2f, knR: -1.75f, air: 0, spin: -6.283f)), (0.78f, K(lean: -0.55f, headX: 0.3f, ru: 0.55f, ro: 0.05f, rb: 0.08f, ra: -2.4f, thL: 1.30f, knL: -1.70f, thR: 0.2f, knR: -1.70f, spin: -6.283f))) { Land = 0.58f, From = 0.40f, Till = 0.70f },
        Spinkick = new("spin kick", 0.78f, false, (0.20f, K(lean: -0.10f, twist: 0.7f, ru: 0.6f, rb: 1.6f, lu: 0.8f, lb: 1.5f, thR: 0.4f, knR: -1.3f, spin: 0)), (0.46f, K(lean: 0.30f, twist: -0.3f, ru: 0.4f, ro: 0.9f, rb: 0.7f, lu: 0.4f, lo: 0.9f, lb: 0.7f, thR: 1.65f, knR: -0.10f, air: 0.10f, spin: -3.9f)), (0.62f, K(lean: 0.20f, thR: 1.35f, knR: -0.5f, air: 0, spin: -6.283f)), (0.80f, K(lean: 0.0f, thR: 0.3f, knR: -0.8f, spin: -6.283f))),
        Toss = new("toss", 0.72f, true, (0.28f, K(lean: 0.14f, twist: 0.95f, headY: -0.5f, ru: 1.7f, ro: 1.05f, rb: 1.2f, ra: 0.6f)), (0.46f, K(lean: -0.24f, twist: -0.75f, headY: 0.3f, ru: 1.55f, ro: 0.05f, rb: 0.02f, ra: -1.5f, thL: 0.7f, knL: -0.7f, fwd: 0.08f)), (0.66f, K(lean: -0.18f, twist: -0.70f, ru: 1.2f, ro: -0.3f, rb: 0.3f, ra: -1.2f, thL: 0.6f, knL: -0.6f))),
        // the entrance of a boss, and what it does when it comes back into the fight
        Roar = new("roar", 1.50f, false, (0.18f, K(lean: -0.45f, headX: -0.45f, ru: 0.7f, ro: -0.1f, rb: 1.9f, lu: 0.7f, lo: -0.1f, lb: 1.9f, thL: 0.8f, knL: -1.3f, thR: 0.5f, knR: -1.3f)), (0.34f, K(lean: 0.34f, headX: 0.55f, ru: 0.7f, ro: 1.35f, rb: 0.45f, ra: -0.9f, lu: 0.7f, lo: 1.35f, lb: 0.45f, la: -0.9f, thL: 0.45f, knL: -0.55f, thR: -0.20f, knR: -0.45f)), (0.50f, K(lean: 0.30f, headX: 0.60f, headY: 0.18f, ru: 0.8f, ro: 1.45f, rb: 0.35f, ra: -0.9f, lu: 0.8f, lo: 1.45f, lb: 0.35f, la: -0.9f)), (0.66f, K(lean: 0.36f, headX: 0.55f, headY: -0.18f, ru: 0.7f, ro: 1.35f, rb: 0.45f, ra: -0.9f, lu: 0.7f, lo: 1.35f, lb: 0.45f, la: -0.9f)), (0.82f, K(lean: 0.28f, headX: 0.45f, headY: 0, ru: 0.6f, ro: 1.2f, rb: 0.5f, lu: 0.6f, lo: 1.2f, lb: 0.5f))) { Flash = 3, Land = 0.34f },
        Drag = new("drag it round", 1.00f, true, (0.32f, K(lean: -0.10f, twist: 1.20f, headY: -0.7f, ru: 0.45f, ro: 1.15f, rb: 0.2f, ra: -1.7f, thL: 0.5f, knL: -0.9f, thR: 0.3f, knR: -0.9f)), (0.52f, K(lean: -0.34f, twist: -0.40f, ru: 1.0f, ro: 0.25f, rb: 0.05f, ra: -1.6f, thL: 0.85f, knL: -0.9f, thR: -0.3f, knR: -0.4f, fwd: 0.14f)), (0.68f, K(lean: -0.22f, twist: -1.15f, headY: 0.6f, ru: 1.9f, ro: -0.3f, rb: 0.2f, ra: -1.2f, thL: 0.75f, knL: -0.8f, fwd: 0.14f)), (0.84f, K(lean: -0.18f, twist: -1.05f, headY: 0.5f, ru: 1.8f, ro: -0.3f, rb: 0.3f, ra: -1.1f, thL: 0.6f, knL: -0.7f))) { Land = 0.52f, Till = 0.76f },
        Grab = new("grab", 0.95f, false, (0.32f, K(lean: 0.22f, headX: 0.2f, ru: 2.3f, ro: 0.95f, rb: 0.5f, ra: -0.6f, lu: 2.3f, lo: 0.95f, lb: 0.5f)), (0.50f, K(lean: -0.50f, headX: 0.35f, ru: 1.35f, ro: -0.05f, rb: 0.25f, ra: -1.3f, lu: 1.35f, lo: -0.05f, lb: 0.25f, thL: 1.0f, knL: -1.1f, thR: -0.35f, knR: -0.4f, fwd: 0.22f)), (0.72f, K(lean: -0.25f, headX: 0.1f, ru: 0.9f, ro: -0.15f, rb: 1.5f, lu: 0.9f, lo: -0.15f, lb: 1.5f, thL: 0.7f, knL: -0.9f, fwd: 0.12f))) { Flash = 1, Land = 0.50f };

    // ---------------------------------------------------------------- shots (the arrow hand is the right one)
    public static readonly Move
        Draw = new("draw", 0.70f, false, (0.18f, K(twist: 0.35f, lu: 1.50f, lo: 0.12f, lb: 0.05f, ru: 1.35f, ro: 0.25f, rb: 0.9f)), (0.46f, K(lean: 0.04f, twist: 0.55f, headY: -0.4f, lu: 1.52f, lo: 0.12f, lb: 0.04f, ru: 1.35f, ro: 0.60f, rb: 2.15f)), (0.54f, K(lean: -0.04f, twist: 0.45f, headY: -0.3f, lu: 1.48f, lo: 0.12f, lb: 0.05f, ru: 1.45f, ro: 0.95f, rb: 1.05f)), (0.74f, K(twist: 0.40f, headY: -0.3f, lu: 1.45f, lo: 0.12f, lb: 0.05f, ru: 1.35f, ro: 0.90f, rb: 0.95f))) { Shot = true, Land = 0.47f },
        DrawHigh = new("draw high", 0.80f, false, (0.20f, K(lean: 0.12f, twist: 0.35f, headX: 0.3f, lu: 2.25f, lo: 0.12f, lb: 0.05f, ru: 2.0f, ro: 0.25f, rb: 0.9f)), (0.48f, K(lean: 0.24f, twist: 0.50f, headX: 0.4f, lu: 2.32f, lo: 0.12f, lb: 0.04f, ru: 2.05f, ro: 0.55f, rb: 2.2f)), (0.56f, K(lean: 0.16f, twist: 0.40f, headX: 0.4f, lu: 2.28f, lo: 0.12f, lb: 0.05f, ru: 2.0f, ro: 0.95f, rb: 1.0f)), (0.76f, K(lean: 0.14f, twist: 0.35f, headX: 0.3f, lu: 2.2f, lo: 0.12f, lb: 0.05f, ru: 1.9f, ro: 0.9f, rb: 0.9f))) { Shot = true, Land = 0.49f },
        DrawLow = new("draw on one knee", 0.85f, false, (0.22f, K(lean: -0.05f, twist: 0.4f, lu: 1.45f, lo: 0.12f, lb: 0.05f, ru: 1.3f, ro: 0.25f, rb: 0.9f, thL: 1.50f, knL: -1.05f, thR: 0.03f, knR: -1.55f)), (0.48f, K(lean: 0.02f, twist: 0.55f, lu: 1.5f, lo: 0.12f, lb: 0.04f, ru: 1.35f, ro: 0.6f, rb: 2.15f, thL: 1.50f, knL: -1.05f, thR: 0.03f, knR: -1.55f)), (0.56f, K(twist: 0.45f, lu: 1.48f, lo: 0.12f, lb: 0.05f, ru: 1.45f, ro: 0.95f, rb: 1.05f, thL: 1.50f, knL: -1.05f, thR: 0.03f, knR: -1.55f)), (0.74f, K(twist: 0.4f, lu: 1.4f, lo: 0.12f, lb: 0.05f, ru: 1.35f, ro: 0.9f, rb: 0.95f, thL: 1.35f, knL: -1.40f, thR: 0.0f, knR: -1.45f))) { Shot = true, Land = 0.49f },
        Shoot = new("shoot", 0.50f, false, (0.22f, K(twist: -0.2f, ru: 1.45f, ro: 0.10f, rb: 0.08f, ra: -1.50f, lu: 1.40f, lo: -0.15f, lb: 0.30f)), (0.36f, K(lean: 0.10f, twist: 0.05f, headX: 0.05f, ru: 1.80f, ro: 0.10f, rb: 0.45f, ra: -1.20f, lu: 1.55f, lo: -0.10f, lb: 0.60f)), (0.62f, K(twist: -0.15f, ru: 1.45f, ro: 0.10f, rb: 0.10f, ra: -1.50f, lu: 1.40f, lo: -0.15f, lb: 0.30f))) { Shot = true, Land = 0.23f },
        Burst = new("burst", 0.80f, false, (0.16f, K(lean: -0.15f, ru: 1.40f, ro: 0.10f, rb: 0.10f, ra: -1.50f, lu: 1.35f, lo: -0.15f, lb: 0.35f, thL: 0.7f, knL: -0.9f)), (0.28f, K(ru: 1.62f, rb: 0.30f, ra: -1.32f)), (0.38f, K(ru: 1.40f, rb: 0.10f, ra: -1.50f)), (0.50f, K(ru: 1.62f, rb: 0.30f, ra: -1.32f)), (0.60f, K(ru: 1.40f, rb: 0.10f, ra: -1.50f)), (0.72f, K(ru: 1.70f, ro: 0.10f, rb: 0.35f, ra: -1.25f, lu: 1.35f, lo: -0.15f, lb: 0.35f, thL: 0.7f, knL: -0.9f))) { Shot = true, Land = 0.17f },
        HopShot = new("hop back", 0.75f, false, (0.18f, K(lean: -0.3f, thL: 0.9f, knL: -1.5f, thR: 0.6f, knR: -1.5f, air: 0)), (0.42f, K(lean: 0.22f, lu: 1.6f, lo: 0.1f, lb: 0.1f, ru: 1.5f, ro: 0.2f, rb: 0.4f, ra: -1.5f, thL: 1.2f, knL: -1.2f, thR: 0.7f, knR: -1.5f, air: 0.36f, fwd: -0.30f)), (0.62f, K(lean: -0.2f, lu: 1.5f, lb: 0.1f, ru: 1.45f, rb: 0.2f, ra: -1.5f, thL: 0.8f, knL: -1.2f, thR: 0.2f, knR: -1.0f, air: 0, fwd: -0.20f))) { Shot = true, Land = 0.42f };

    // ---------------------------------------------------------------- spells
    public static readonly Move
        Push = new("push", 0.60f, false, (0.24f, K(lean: 0.10f, twist: 0.2f, ru: 0.6f, ro: 0.3f, rb: 1.7f, lu: 0.7f, lo: 0.3f, lb: 1.7f)), (0.44f, K(lean: -0.26f, ru: 1.55f, ro: 0.12f, rb: 0.08f, ra: -0.9f, lu: 1.55f, lo: 0.12f, lb: 0.08f, thL: 0.6f, knL: -0.6f, fwd: 0.08f)), (0.64f, K(lean: -0.22f, ru: 1.50f, ro: 0.15f, rb: 0.12f, ra: -0.8f, lu: 1.50f, lo: 0.15f, lb: 0.12f, thL: 0.55f, knL: -0.55f, fwd: 0.06f))) { Flash = 1 },
        Sky = new("to the sky", 0.75f, false, (0.22f, K(lean: -0.18f, headX: -0.2f, ru: 0.7f, rb: 1.5f, lu: 0.7f, lb: 1.5f, thL: 0.5f, knL: -0.8f, thR: 0.2f, knR: -0.7f)), (0.48f, K(lean: 0.18f, headX: 0.35f, ru: 2.95f, ro: 0.2f, rb: 0.08f, ra: 0.0f, lu: 2.75f, lo: 0.35f, lb: 0.15f, air: 0.05f)), (0.70f, K(lean: 0.14f, headX: 0.3f, ru: 2.85f, ro: 0.25f, rb: 0.12f, ra: 0.0f, lu: 2.65f, lo: 0.4f, lb: 0.2f, air: 0))) { Flash = 1 },
        Sweep = new("sweep", 0.66f, false, (0.26f, K(twist: -0.6f, headY: 0.3f, lu: 1.45f, lo: -0.6f, lb: 0.9f)), (0.50f, K(lean: -0.08f, twist: 0.55f, headY: -0.3f, lu: 1.50f, lo: 0.95f, lb: 0.05f)), (0.68f, K(twist: 0.60f, headY: -0.3f, lu: 1.35f, lo: 1.15f, lb: 0.10f))) { Flash = 1 },
        Ring = new("draw a ring", 0.80f, false, (0.20f, K(twist: 0.3f, ru: 1.3f, ro: 0.9f, rb: 0.2f, ra: -0.6f)), (0.36f, K(ru: 2.6f, ro: 0.35f, rb: 0.2f, ra: 0.0f)), (0.50f, K(twist: -0.3f, ru: 1.7f, ro: -0.4f, rb: 0.2f, ra: -0.6f)), (0.64f, K(lean: -0.18f, ru: 1.45f, ro: 0.05f, rb: 0.05f, ra: -1.2f, lu: 1.2f, lb: 0.4f))) { Flash = 1 },
        Plant = new("plant", 0.75f, false, (0.28f, K(lean: 0.10f, ru: 2.45f, ro: 0.25f, rb: 0.5f, ra: 0.1f, lu: 1.6f, lb: 0.6f)), (0.46f, K(lean: -0.34f, headX: 0.1f, ru: 0.95f, ro: 0.15f, rb: 0.55f, ra: 0.0f, lu: 0.4f, lo: 0.8f, lb: 0.4f, thL: 0.95f, knL: -1.30f, thR: 0.15f, knR: -1.15f)), (0.70f, K(lean: -0.30f, headX: 0.1f, ru: 0.95f, ro: 0.15f, rb: 0.55f, ra: 0.0f, lu: 0.4f, lo: 0.8f, lb: 0.4f, thL: 0.90f, knL: -1.25f, thR: 0.12f, knR: -1.10f))) { Flash = 1 };

    public static readonly Move
        Wring = new("wring it out", 0.72f, false, (0.26f, K(lean: 0.12f, ru: 1.2f, ro: 1.2f, rb: 0.3f, lu: 1.2f, lo: 1.2f, lb: 0.3f, headX: 0.15f)), (0.48f, K(lean: -0.28f, headX: 0.1f, ru: 1.25f, ro: -0.12f, rb: 0.65f, ra: -0.4f, lu: 1.25f, lo: -0.12f, lb: 0.65f, thL: 0.5f, knL: -0.7f)), (0.66f, K(lean: -0.12f, ru: 1.4f, ro: 0.55f, rb: 0.25f, ra: -0.7f, lu: 1.4f, lo: 0.55f, lb: 0.25f))) { Flash = 1, Land = 0.48f },
        Halo = new("round the head", 0.90f, false, (0.20f, K(lean: 0.05f, headX: 0.2f, ru: 2.7f, ro: 0.75f, rb: 0.5f, ra: 0.3f)), (0.36f, K(side: 0.10f, headX: 0.2f, ru: 2.9f, ro: 0.0f, rb: 0.8f, ra: -0.7f)), (0.50f, K(side: -0.10f, headX: 0.2f, ru: 2.6f, ro: -0.4f, rb: 0.9f, ra: 0.2f)), (0.64f, K(lean: -0.20f, headX: 0, ru: 1.5f, ro: 0.1f, rb: 0.05f, ra: -1.1f, lu: 0.8f, lo: 0.6f, lb: 0.4f, thL: 0.5f, knL: -0.5f)), (0.80f, K(lean: -0.16f, ru: 1.45f, ro: 0.1f, rb: 0.1f, ra: -1.1f))) { Flash = 1, Land = 0.62f },
        Lift = new("lift off", 0.95f, false, (0.24f, K(lean: -0.2f, headX: -0.2f, ru: 0.4f, ro: 0.5f, rb: 0.6f, lu: 0.4f, lo: 0.5f, lb: 0.6f, thL: 0.6f, knL: -1.0f, thR: 0.4f, knR: -1.0f, air: 0)), (0.50f, K(lean: 0.16f, headX: 0.35f, ru: 1.9f, ro: 1.1f, rb: 0.2f, lu: 1.9f, lo: 1.1f, lb: 0.2f, thL: 0.35f, knL: -0.7f, thR: 0.05f, knR: -0.5f, air: 0.34f)), (0.70f, K(lean: 0.05f, headX: 0.2f, ru: 1.6f, ro: 1.0f, rb: 0.3f, lu: 1.6f, lo: 1.0f, lb: 0.3f, air: 0.30f)), (0.86f, K(lean: -0.1f, ru: 0.8f, ro: 0.6f, lu: 0.8f, lo: 0.6f, thL: 0.5f, knL: -0.8f, air: 0))) { Flash = 1, Land = 0.50f };

    // ---------------------------------------------------------------- power-ups and what they do for a friend
    public static readonly Move
        Power = new("power up", 0.80f, false, (0.32f, K(lean: -0.34f, headX: -0.35f, ru: 0.55f, ro: 0.15f, rb: 2.1f, lu: 0.55f, lo: 0.15f, lb: 2.1f, thL: 0.7f, knL: -1.15f, thR: 0.35f, knR: -1.15f)), (0.52f, K(lean: 0.24f, headX: 0.40f, ru: 0.25f, ro: 1.10f, rb: 0.55f, lu: 0.25f, lo: 1.10f, lb: 0.55f, thL: 0.35f, knL: -0.45f, thR: -0.10f, knR: -0.45f)), (0.74f, K(lean: 0.20f, headX: 0.35f, ru: 0.25f, ro: 1.05f, rb: 0.60f, lu: 0.25f, lo: 1.05f, lb: 0.60f))) { Flash = 3, Land = 0.46f },
        Raise = new("weapon up", 0.70f, false, (0.36f, K(lean: 0.08f, headX: 0.25f, ru: 2.95f, ro: 0.22f, rb: 0.08f, ra: 0.0f, lu: 0.0f, lo: 0.5f, lb: 0.9f)), (0.66f, K(lean: 0.08f, headX: 0.25f, ru: 2.90f, ro: 0.22f, rb: 0.10f, ra: 0.05f, lu: 0.0f, lo: 0.5f, lb: 0.9f))) { Flash = 3, Land = 0.36f },
        Salute = new("salute", 0.70f, false, (0.32f, K(headX: -0.1f, ru: 1.05f, ro: -0.12f, rb: 1.95f, ra: 0.0f)), (0.62f, K(headX: -0.1f, ru: 1.05f, ro: -0.12f, rb: 1.95f, ra: 0.0f))) { Flash = 3, Land = 0.32f },
        Sign = new("hand sign", 0.50f, false, (0.30f, K(lean: -0.08f, headX: -0.15f, ru: 1.0f, ro: -0.22f, rb: 1.75f, ra: 0.1f, lu: 1.0f, lo: -0.22f, lb: 1.75f, la: 0.1f)), (0.45f, K(ru: 1.15f, rb: 1.85f, lu: 0.85f, lb: 1.65f)), (0.66f, K(lean: -0.08f, headX: -0.15f, ru: 0.9f, ro: -0.22f, rb: 1.70f, ra: 0.1f, lu: 1.1f, lo: -0.22f, lb: 1.85f, la: 0.1f))) { Flash = 3 },
        Guard = new("guard", 0.90f, false, (0.24f, K(lean: -0.20f, headX: 0.1f, ru: 1.40f, ro: -0.10f, rb: 0.95f, ra: -0.10f, lu: 1.30f, lo: 0.05f, lb: 1.15f, thL: 0.80f, knL: -1.10f, thR: -0.15f, knR: -0.70f)), (0.76f, K(lean: -0.20f, headX: 0.1f, ru: 1.42f, ro: -0.10f, rb: 0.95f, ra: -0.10f, lu: 1.32f, lo: 0.05f, lb: 1.15f, thL: 0.80f, knL: -1.10f, thR: -0.15f, knR: -0.70f))) { Flash = 3, Land = 0.24f },
        Reach = new("reach out", 0.70f, false, (0.24f, K(twist: -0.2f, lu: 0.8f, lo: 0.1f, lb: 1.5f)), (0.46f, K(lean: -0.14f, twist: 0.35f, headY: -0.2f, lu: 1.70f, lo: 0.10f, lb: 0.05f)), (0.70f, K(lean: -0.12f, twist: 0.32f, headY: -0.2f, lu: 1.75f, lo: 0.12f, lb: 0.08f))) { Flash = 2 },
        Gift = new("gift", 0.80f, false, (0.28f, K(lean: -0.10f, headX: -0.2f, ru: 0.85f, ro: -0.05f, rb: 1.95f, lu: 0.85f, lo: -0.05f, lb: 1.95f)), (0.54f, K(lean: 0.10f, headX: 0.2f, ru: 1.75f, ro: 0.55f, rb: 0.30f, lu: 1.75f, lo: 0.55f, lb: 0.30f)), (0.74f, K(lean: 0.10f, headX: 0.2f, ru: 1.80f, ro: 0.65f, rb: 0.30f, lu: 1.80f, lo: 0.65f, lb: 0.30f))) { Flash = 2 },
        Revive = new("bring back", 1.30f, false, (0.22f, K(lean: -0.30f, headX: -0.25f, ru: 1.0f, ro: 0.05f, rb: 0.7f, lu: 1.0f, lo: 0.05f, lb: 0.7f, thL: 1.50f, knL: -1.05f, thR: 0.03f, knR: -1.55f)), (0.46f, K(lean: -0.30f, headX: -0.25f, ru: 0.9f, rb: 0.7f, lu: 0.9f, lb: 0.7f, thL: 1.50f, knL: -1.05f, thR: 0.03f, knR: -1.55f)), (0.66f, K(lean: 0.16f, headX: 0.35f, ru: 2.75f, ro: 0.45f, rb: 0.15f, lu: 2.75f, lo: 0.45f, lb: 0.15f)), (0.82f, K(lean: 0.14f, headX: 0.3f, ru: 2.70f, ro: 0.55f, rb: 0.2f, lu: 2.70f, lo: 0.55f, lb: 0.2f))) { Flash = 2, Land = 0.62f };

    public static readonly Move
        Pound = new("fist to the ground", 0.90f, false, (0.26f, K(lean: 0.20f, headX: 0.25f, ru: 2.6f, ro: 0.3f, rb: 1.1f, lu: 0.2f, lo: 0.6f, lb: 0.8f)), (0.44f, K(lean: -0.70f, headX: 0.25f, ru: 0.75f, ro: 0.0f, rb: 0.15f, lu: -0.4f, lo: 0.7f, lb: 0.3f, thL: 1.40f, knL: -1.35f, thR: 0.05f, knR: -1.60f)), (0.74f, K(lean: -0.62f, headX: 0.30f, ru: 0.75f, ro: 0.0f, rb: 0.15f, lu: -0.4f, lo: 0.7f, lb: 0.3f, thL: 1.38f, knL: -1.35f, thR: 0.05f, knR: -1.60f))) { Flash = 3, Land = 0.44f },
        Twirl = new("twirl", 0.95f, true, (0.20f, K(ru: 0.9f, ro: 0.5f, rb: 1.0f, ra: -0.8f)), (0.36f, K(ru: 1.0f, ro: 0.5f, rb: 0.9f, ra: -3.2f)), (0.54f, K(ru: 1.0f, ro: 0.5f, rb: 0.9f, ra: -6.0f)), (0.72f, K(lean: 0.05f, ru: 1.5f, ro: 0.4f, rb: 0.5f, ra: -6.9f)), (0.88f, K(ru: 0.9f, ro: 0.4f, rb: 0.9f, ra: -6.9f))) { Flash = 3, Land = 0.72f, Till = 0.72f };

    // ---------------------------------------------------------------- standing about, slow
    public static readonly Move[] Idle =
    [
        new("look about", 3.2f, false, (0.20f, K(twist: 0.22f, headY: 0.85f)), (0.42f, K(twist: 0.22f, headY: 0.85f)), (0.60f, K(twist: -0.18f, headY: -0.75f)), (0.82f, K(twist: -0.18f, headY: -0.75f))),
        new("stretch", 2.6f, false, (0.30f, K(lean: 0.16f, headX: 0.3f, ru: 2.95f, ro: 0.15f, rb: 0.9f, ra: 0.6f, lu: 2.95f, lo: 0.15f, lb: 0.9f)), (0.60f, K(lean: 0.20f, side: 0.12f, headX: 0.3f, ru: 3.0f, ro: 0.10f, rb: 0.5f, ra: 0.3f, lu: 3.0f, lo: 0.10f, lb: 0.5f))),
        new("look at the weapon", 3.0f, false, (0.24f, K(headX: -0.25f, headY: -0.25f, ru: 1.15f, ro: 0.05f, rb: 1.25f, ra: 0.25f)), (0.50f, K(headX: -0.15f, headY: -0.2f, ru: 1.25f, ro: 0.05f, rb: 1.15f, ra: -0.6f)), (0.78f, K(headX: -0.25f, headY: -0.25f, ru: 1.15f, ro: 0.05f, rb: 1.25f, ra: 0.25f))),
        new("hand on the hip", 3.6f, false, (0.18f, K(side: 0.07f, twist: -0.15f, lu: 0.05f, lo: 0.80f, lb: 1.45f, thL: 0.30f, knL: -0.40f)), (0.84f, K(side: 0.07f, twist: -0.15f, lu: 0.05f, lo: 0.80f, lb: 1.45f, thL: 0.30f, knL: -0.40f))),
        new("over the shoulder", 3.4f, false, (0.20f, K(ru: 1.05f, ro: 0.15f, rb: 2.15f, ra: 0.95f, side: -0.05f)), (0.82f, K(ru: 1.05f, ro: 0.15f, rb: 2.15f, ra: 0.95f, side: -0.05f, headY: 0.35f))),
        new("on their toes", 1.8f, false, (0.12f, K(lean: -0.1f, thL: 0.5f, knL: -0.75f, thR: 0.2f, knR: -0.7f, air: 0)), (0.24f, K(air: 0.07f)), (0.36f, K(lean: -0.1f, thL: 0.5f, knL: -0.75f, thR: 0.2f, knR: -0.7f, air: 0)), (0.48f, K(air: 0.07f)), (0.60f, K(lean: -0.1f, thL: 0.5f, knL: -0.75f, thR: 0.2f, knR: -0.7f, air: 0)), (0.72f, K(air: 0.07f)), (0.86f, K(lean: -0.1f, thL: 0.4f, knL: -0.6f, thR: 0.1f, knR: -0.5f, air: 0))),
        new("folded arms", 3.8f, false, (0.16f, K(lean: 0.04f, ru: 0.75f, ro: -0.30f, rb: 1.60f, lu: 0.75f, lo: -0.30f, lb: 1.60f)), (0.50f, K(lean: 0.04f, headX: -0.12f, ru: 0.75f, ro: -0.30f, rb: 1.60f, lu: 0.75f, lo: -0.30f, lb: 1.60f)), (0.86f, K(lean: 0.04f, ru: 0.75f, ro: -0.30f, rb: 1.60f, lu: 0.75f, lo: -0.30f, lb: 1.60f))),
        new("roll the neck", 2.8f, false, (0.18f, K(headX: -0.35f, headY: 0.4f, ru: 0.2f, lu: 0.2f)), (0.38f, K(headX: 0.1f, headY: 0.7f, side: 0.05f)), (0.58f, K(headX: 0.4f, headY: 0.0f)), (0.78f, K(headX: 0.1f, headY: -0.7f, side: -0.05f))),
        new("beckon", 2.2f, false, (0.22f, K(twist: 0.25f, lu: 1.45f, lo: 0.10f, lb: 0.10f)), (0.36f, K(twist: 0.25f, lu: 1.45f, lo: 0.05f, lb: 1.20f)), (0.50f, K(twist: 0.25f, lu: 1.45f, lo: 0.10f, lb: 0.15f)), (0.64f, K(twist: 0.25f, lu: 1.45f, lo: 0.05f, lb: 1.20f)), (0.80f, K(lu: 1.0f, lb: 0.6f))),
        new("squat down", 3.6f, false, (0.18f, K(lean: -0.30f, headX: 0.25f, ru: 0.75f, ro: 0.15f, rb: 1.1f, lu: 0.85f, lo: 0.2f, lb: 0.7f, thL: 1.55f, knL: -2.05f, thR: 1.25f, knR: -2.05f)), (0.50f, K(lean: -0.30f, headX: 0.25f, headY: 0.5f, ru: 0.75f, rb: 1.1f, lu: 0.85f, lb: 0.7f, thL: 1.55f, knL: -2.05f, thR: 1.25f, knR: -2.05f)), (0.82f, K(lean: -0.30f, headX: 0.25f, headY: -0.4f, ru: 0.75f, rb: 1.1f, lu: 0.85f, lb: 0.7f, thL: 1.55f, knL: -2.05f, thR: 1.25f, knR: -2.05f))),
        new("play with the weapon", 2.4f, false, (0.18f, K(ru: 0.9f, ro: 0.45f, rb: 1.0f, ra: -0.7f, headX: -0.15f)), (0.38f, K(ru: 0.95f, ro: 0.45f, rb: 0.95f, ra: -3.6f)), (0.58f, K(ru: 0.95f, ro: 0.45f, rb: 0.95f, ra: -6.9f, headX: -0.15f)), (0.84f, K(ru: 0.8f, ro: 0.4f, rb: 1.0f, ra: -6.9f))),
    ];

    // what enemies do while nobody fights them: they know they are strong
    public static readonly Move[] Proud =
    [
        new("laugh", 2.4f, false, (0.14f, K(lean: 0.16f, headX: 0.35f, ru: 0.05f, ro: 0.85f, rb: 1.40f, lu: 0.05f, lo: 0.85f, lb: 1.40f)), (0.26f, K(lean: 0.08f, headX: 0.20f)), (0.38f, K(lean: 0.20f, headX: 0.42f)), (0.50f, K(lean: 0.10f, headX: 0.22f)), (0.62f, K(lean: 0.20f, headX: 0.42f)), (0.82f, K(lean: 0.12f, headX: 0.25f, ru: 0.05f, ro: 0.85f, rb: 1.40f, lu: 0.05f, lo: 0.85f, lb: 1.40f))),
        new("point at you", 2.6f, false, (0.22f, K(lean: 0.05f, twist: -0.35f, headX: -0.05f, ru: 1.50f, ro: 0.05f, rb: 0.05f, ra: -1.5f, lu: 0.05f, lo: 0.8f, lb: 1.4f)), (0.78f, K(lean: 0.05f, twist: -0.35f, headX: -0.05f, ru: 1.50f, ro: 0.05f, rb: 0.05f, ra: -1.5f, lu: 0.05f, lo: 0.8f, lb: 1.4f))),
        new("open arms", 2.8f, false, (0.24f, K(lean: 0.14f, headX: 0.25f, ru: 0.6f, ro: 1.15f, rb: 0.5f, lu: 0.6f, lo: 1.15f, lb: 0.5f)), (0.76f, K(lean: 0.16f, headX: 0.30f, headY: 0.2f, ru: 0.7f, ro: 1.25f, rb: 0.4f, lu: 0.7f, lo: 1.25f, lb: 0.4f))),
        new("weigh the weapon", 2.6f, false, (0.22f, K(headX: -0.2f, ru: 1.1f, ro: 0.1f, rb: 1.3f, ra: 0.2f, lu: 0.9f, lo: -0.2f, lb: 1.4f)), (0.42f, K(ru: 0.9f, rb: 1.45f, ra: 0.0f)), (0.62f, K(ru: 1.15f, rb: 1.25f, ra: 0.25f)), (0.82f, K(ru: 0.95f, rb: 1.4f, ra: 0.1f))),
    ];

    // the bosses on the first page: held in one pose. Beaten = on both knees, the arms pulled up and out by chains
    public static readonly Move Beaten = new("beaten", 1, false, (0.10f, K(lean: -0.42f, twist: 0, headX: -0.55f, ru: 0.45f, ro: 1.75f, rb: 0.35f, ra: 0, lu: 0.45f, lo: 1.75f, lb: 0.35f, la: 0, thL: 0.22f, knL: -1.62f, thR: 0.10f, knR: -1.58f)),
        (0.90f, K(lean: -0.42f, twist: 0, headX: -0.55f, ru: 0.45f, ro: 1.75f, rb: 0.35f, ra: 0, lu: 0.45f, lo: 1.75f, lb: 0.35f, la: 0, thL: 0.22f, knL: -1.62f, thR: 0.10f, knR: -1.58f)));
    public static readonly Move[] Watch =
    [
        Held("arms folded", K(lean: 0.05f, headX: 0.05f, ru: 0.75f, ro: -0.30f, rb: 1.60f, lu: 0.75f, lo: -0.30f, lb: 1.60f)),
        Held("weapon on the shoulder", K(ru: 1.05f, ro: 0.15f, rb: 2.15f, ra: 0.95f, side: -0.05f, headX: 0.05f, lu: 0.05f, lo: 0.80f, lb: 1.45f)),
        Held("leaning on it", K(lean: -0.10f, ru: 0.75f, ro: 0.25f, rb: 0.75f, ra: -2.9f, thL: 0.30f, knL: -0.40f, headX: 0.08f)),
        Held("fists at the hips", K(lean: 0.06f, headX: 0.08f, ru: 0.05f, ro: 0.85f, rb: 1.40f, lu: 0.05f, lo: 0.85f, lb: 1.40f)),
    ];
    private static Move Held(string name, float[] pose) => new(name, 1, false, (0.10f, pose), (0.90f, pose));

    // ---------------------------------------------------------------- the boss is down
    public static readonly Move[] Joy =
    [
        new("fist up", 1.1f, false, (0.30f, K(lean: 0.10f, headX: 0.25f, ru: 2.95f, ro: 0.15f, rb: 0.15f, ra: 0.0f, lu: 0.3f, lo: 0.5f, lb: 1.2f)), (0.50f, K(lean: 0.02f, ru: 2.2f, ro: 0.15f, rb: 1.0f, ra: 0.1f)), (0.72f, K(lean: 0.10f, headX: 0.25f, ru: 2.95f, ro: 0.15f, rb: 0.15f, ra: 0.0f, lu: 0.3f, lo: 0.5f, lb: 1.2f))),
        new("jump for joy", 1.0f, false, (0.18f, K(lean: -0.3f, thL: 0.8f, knL: -1.4f, thR: 0.6f, knR: -1.4f, ru: -0.3f, lu: -0.3f, air: 0)), (0.45f, K(lean: 0.15f, headX: 0.3f, ru: 2.8f, ro: 0.5f, rb: 0.2f, ra: 0.2f, lu: 2.8f, lo: 0.5f, lb: 0.2f, thL: 0.6f, knL: -1.3f, thR: 0.2f, knR: -1.5f, air: 0.42f)), (0.70f, K(lean: -0.15f, thL: 0.6f, knL: -1.0f, thR: 0.4f, knR: -1.0f, air: 0))),
        new("bow", 2.2f, false, (0.30f, K(lean: -0.95f, headX: -0.3f, ru: 0.6f, ro: -0.45f, rb: 1.5f, lu: -0.5f, lo: 0.7f, lb: 0.2f)), (0.62f, K(lean: -0.95f, headX: -0.3f, ru: 0.6f, ro: -0.45f, rb: 1.5f, lu: -0.5f, lo: 0.7f, lb: 0.2f))),
        new("take a stand", 2.4f, false, (0.24f, K(lean: 0.06f, ru: 1.05f, ro: 0.15f, rb: 2.15f, ra: 0.95f, lu: 0.05f, lo: 0.80f, lb: 1.45f, headX: 0.1f)), (0.80f, K(lean: 0.06f, ru: 1.05f, ro: 0.15f, rb: 2.15f, ra: 0.95f, lu: 0.05f, lo: 0.80f, lb: 1.45f, headX: 0.1f))),
        new("spin for joy", 1.3f, false, (0.16f, K(lean: -0.2f, thL: 0.6f, knL: -1.0f, thR: 0.4f, knR: -1.0f, spin: 0)), (0.40f, K(lean: 0.05f, ru: 1.9f, ro: 0.9f, rb: 0.2f, lu: 1.9f, lo: 0.9f, lb: 0.2f, air: 0.22f, spin: -3.5f)), (0.62f, K(ru: 2.4f, ro: 0.6f, rb: 0.2f, lu: 2.4f, lo: 0.6f, lb: 0.2f, air: 0, spin: -6.283f)), (0.84f, K(lean: 0.1f, headX: 0.2f, ru: 2.8f, ro: 0.3f, rb: 0.2f, lu: 2.8f, lo: 0.3f, lb: 0.2f, spin: -6.283f))),
        new("both fists", 1.4f, false, (0.18f, K(lean: -0.25f, ru: 0.6f, rb: 1.9f, lu: 0.6f, lb: 1.9f, thL: 0.6f, knL: -0.9f)), (0.36f, K(lean: 0.12f, headX: 0.25f, ru: 2.9f, ro: 0.35f, rb: 0.3f, lu: 2.9f, lo: 0.35f, lb: 0.3f)), (0.52f, K(ru: 2.2f, rb: 1.3f, lu: 2.2f, lb: 1.3f)), (0.68f, K(lean: 0.12f, headX: 0.25f, ru: 2.9f, ro: 0.35f, rb: 0.3f, lu: 2.9f, lo: 0.35f, lb: 0.3f))),
        new("twirl it and hold", 1.8f, false, (0.20f, K(ru: 1.6f, ro: 0.5f, rb: 0.6f, ra: -1.0f)), (0.40f, K(ru: 1.8f, ro: 0.5f, rb: 0.5f, ra: -4.0f)), (0.58f, K(ru: 2.8f, ro: 0.2f, rb: 0.15f, ra: -6.283f, headX: 0.25f, lean: 0.06f)), (0.86f, K(ru: 2.8f, ro: 0.2f, rb: 0.15f, ra: -6.283f, headX: 0.25f, lean: 0.06f, lu: 0.05f, lo: 0.8f, lb: 1.4f))),
        new("clap", 1.5f, false, (0.16f, K(ru: 1.5f, ro: 0.45f, rb: 0.6f, lu: 1.5f, lo: 0.45f, lb: 0.6f)), (0.28f, K(ru: 1.5f, ro: -0.15f, rb: 0.7f, lu: 1.5f, lo: -0.15f, lb: 0.7f)), (0.40f, K(ru: 1.5f, ro: 0.45f, rb: 0.6f, lu: 1.5f, lo: 0.45f, lb: 0.6f)), (0.52f, K(ru: 1.5f, ro: -0.15f, rb: 0.7f, lu: 1.5f, lo: -0.15f, lb: 0.7f)), (0.64f, K(ru: 1.5f, ro: 0.45f, rb: 0.6f, lu: 1.5f, lo: 0.45f, lb: 0.6f)), (0.76f, K(ru: 1.5f, ro: -0.15f, rb: 0.7f, lu: 1.5f, lo: -0.15f, lb: 0.7f))),
    ];

    // ---------------------------------------------------------------- poses that are held: weights, not times
    public static readonly float[]
        Brace = K(lean: -0.28f, headX: -0.25f, ru: 1.30f, ro: -0.22f, rb: 1.80f, ra: 0.3f, lu: 1.40f, lo: -0.22f, lb: 1.85f, thL: 0.80f, knL: -1.25f, thR: 0.30f, knR: -1.15f),
        Kneel = K(lean: -0.40f, headX: -0.40f, ru: 0.95f, ro: 0.20f, rb: 0.55f, ra: 0.0f, lu: 0.55f, lo: 0.10f, lb: 0.75f, thL: 1.50f, knL: -1.00f, thR: 0.05f, knR: -1.55f),
        Dash = K(lean: -0.75f, headX: 0.35f, ru: -0.9f, ro: 0.3f, rb: 0.3f, ra: -2.6f, lu: -0.8f, lo: 0.3f, lb: 0.4f, thL: 1.15f, knL: -1.0f, thR: -0.85f, knR: -0.5f),
        Recoil = K(lean: 0.42f, side: 0.10f, headX: -0.35f, ru: 0.5f, ro: 0.9f, rb: 0.7f, lu: 0.7f, lo: 0.9f, lb: 0.7f, thL: 0.55f, knL: -0.9f, thR: 0.1f, knR: -0.9f);
    public static readonly float[][] Cast =
    [
        K(lean: 0.05f, headX: 0.16f, ru: 2.25f, ro: 0.55f, rb: 0.45f, ra: -0.10f, lu: 2.05f, lo: 0.60f, lb: 0.50f),                                                      // both arms up
        K(lean: 0.02f, twist: 0.35f, headX: 0.10f, ru: 2.70f, ro: 0.20f, rb: 0.15f, ra: 0.0f, lu: 0.25f, lo: 0.65f, lb: 0.6f),                                           // one arm up
        K(lean: -0.22f, headX: -0.10f, ru: 0.80f, ro: -0.05f, rb: 1.35f, ra: 0.1f, lu: 0.80f, lo: -0.05f, lb: 1.35f, thL: 0.55f, knL: -0.95f, thR: 0.25f, knR: -0.90f),   // gathers it before the chest
        K(lean: 0.22f, headX: 0.35f, ru: 1.20f, ro: 1.25f, rb: 0.35f, ra: -0.6f, lu: 1.20f, lo: 1.25f, lb: 0.35f),                                                       // arms spread
        K(lean: -0.12f, twist: -0.25f, ru: 1.50f, ro: 0.05f, rb: 0.10f, ra: -1.2f, lu: 1.10f, lo: 0.05f, lb: 1.0f, thL: 0.50f, knL: -0.60f),                              // points at it
        K(lean: -0.12f, headX: -0.15f, ru: 0.95f, ro: -0.12f, rb: 0.75f, ra: 3.05f, lu: 0.95f, lo: -0.12f, lb: 0.75f, thL: 0.35f, knL: -0.45f),                           // both hands on the weapon, planted
    ];

    // ---------------------------------------------------------------- who does what
    private static readonly Move[] _one = [Chop, Slash, Backhand, Rising, Thrust, Whirl, Double, Low, Drop], _pole = [Thrust, Slash, Whirl, Rising, Chop, Backhand, Low, Drop], _fists = [Twin, Kick, Uppercut, Spinkick, Whirl, Cross, Drop], _pair = [Twin, Cross, Slash, Backhand, Whirl, Rising, Double, Low, Toss],
        _gun = [Shoot, Burst, Shoot, HopShot], _bow = [Draw, DrawHigh, DrawLow, Draw], _magic = [Push, Sweep, Ring, Sky, Plant, Wring, Halo, Lift], _self = [Power, Raise, Salute, Pound, Twirl], _tank = [Guard, Raise, Power, Pound], _friend = [Reach, Gift], _foe = [Smash, Slash, Backhand, Rising, Thrust, Whirl, Leap, Stomp, Chop, Cross, Drag, Grab, Drop, Double, Low];
    public static readonly Move[] All;
    static Motions()
    {
        Make();
        (Idle, Proud, Joy, Cast) = ([.. Idle, .. _idleMore], [.. Proud, .. _proudMore], [.. Joy, .. _joyMore], [.. Cast, .. _castMore]);
        (_self, _tank, _friend, _foe) = ([.. _self, .. _selfMore], [.. _tank, .. _tankMore], [.. _friend, .. _friendMore], [.. _foe, .. _foeMore]);
        (Recoils, Braces, Kneels, Dashes) = ([Recoil, .. _recoil], [Brace, .. _brace], [Kneel, .. _kneel], [Dash, .. _dash]);
        Share();
        All = [Chop, Slash, Backhand, Rising, Thrust, Whirl, Leap, Twin, Cross, Kick, Uppercut, Smash, Stomp, Draw, DrawHigh, DrawLow, Shoot, Burst, HopShot, Push, Sky, Sweep, Ring, Plant, Power, Raise, Salute, Sign, Guard, Reach, Gift, Revive, Double, Low, Drop, Spinkick, Toss, Roar, Drag, Grab, Wring, Halo, Lift, Pound, Twirl, .. More(), .. Idle, .. Proud, .. Joy];
        for (var i = 0; i < All.Length; ++i)
            All[i].Id = i;
    }

    public static bool Magic(Arm a) => a is Arm.Staff or Arm.Book or Arm.Globe or Arm.Nouliths or Arm.Brush;

    // kind as in Afterimage's Deeds.cs: 1 a blow, 2 a spell, 3 an ability, 4 a limit break, 5 for a friend, 6 brings somebody back, 7 an ordinary hit.
    // The same action is always the same move
    public static Move Of(Arm arm, int kind, uint action, bool foe, bool tank)
    {
        static Move Pick(Move[] of, uint n) => of[(int)((n * 2654435761u >> 8) % (uint)of.Length)];
        if (foe)
            return kind == 7 ? Pick([Slash, Backhand, Chop], action + 1) : arm is Arm.Bow or Arm.Gun || Magic(arm) && action % 3 != 0 ? Pick(_of[(int)arm], action) : Pick(_foe, action);
        switch (kind)
        {
            case 4: return arm is Arm.Bow ? DrawHigh : arm is Arm.Gun ? Burst : Magic(arm) ? Sky : Leap;
            case 6: return Revive;
            case 5: return Pick(_friend, action);
            case 3: return arm is Arm.Daggers ? Pick([Sign, Sign, Slash, Backhand], action) : tank ? Pick(_tank, action) : Pick(_self, action);
            case 2: return Pick(Magic(arm) ? _of[(int)arm] : _magic, action);
        }
        return Pick(_of[(int)arm], action);
    }

    // ---------------------------------------------------------------- the melting
    private static float Soft(float x) { x = Math.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }

    // lays a move over what the body does anyway. legs = how much of it the legs and the hips follow (0 while they run)
    [MethodImpl(Warm.Hot)]
    public static void Play(Move m, float at, Span<float> j, float weight, float legs)
    {
        if (at <= 0 || at >= 1 || weight <= 0)
            return;
        var k = 0;
        while (k < m.Keys.Length && m.Keys[k].At <= at)
            ++k;
        var (from, to) = (k == 0 ? 0 : m.Keys[k - 1].At, k == m.Keys.Length ? 1 : m.Keys[k].At);
        var f = Soft((at - from) / MathF.Max(0.001f, to - from));
        var (a, b) = (k == 0 ? null : m.Keys[k - 1].Joints, k == m.Keys.Length ? null : m.Keys[k].Joints);
        for (var i = 0; i < Count; ++i)
        {
            var own = j[i];
            var (va, vb) = (a == null || float.IsNaN(a[i]) ? own : a[i], b == null || float.IsNaN(b[i]) ? own : b[i]);
            if (i is Spin or Flip)
                (va, vb) = (Turned(m, k - 1, i), Turned(m, b == null ? k - 1 : k, i)); // a full turn stays one: nobody unwinds
            if (i is Ra or La && b == null)
                vb = own + MathF.Tau * MathF.Round((va - own) / MathF.Tau); // nor does a weapon come back the long way
            var w = weight * (i is >= ThL and <= KnR or Fwd ? legs : 1);
            j[i] += (va + (vb - va) * f - own) * w;
        }
    }

    private static float Turned(Move m, int k, int which)
    {
        for (; k >= 0; --k)
            if (!float.IsNaN(m.Keys[k].Joints[which]))
                return m.Keys[k].Joints[which];
        return 0;
    }

    [MethodImpl(Warm.Hot)]
    public static void Hold(float[] pose, Span<float> j, float weight, float legs = 1)
    {
        if (weight <= 0.001f)
            return;
        for (var i = 0; i < Count; ++i)
            if (!float.IsNaN(pose[i]))
                j[i] += (pose[i] - j[i]) * weight * (i is >= ThL and <= KnR ? legs : 1);
    }
}
