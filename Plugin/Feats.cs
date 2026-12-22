using System.Runtime.CompilerServices;
using System.Numerics;

namespace Afterimage;

// What a creature does, written down once for all of them: how far it rears up, turns, lunges, opens its jaws, which limb strikes. Every
// kind of body reads these numbers its own way (Gaits.cs), so a blow is one line here, as a move of the people is one line in Motions.cs.
public static class Feats
{
    // Rise: rears up (radians). Turn, Roll: the whole body (radians). High, Fwd, Aside: metres. Nod, Look: the head (radians, up and left).
    // Jaw: 0..1. Open: wings, arms, legs spread (minus = folded). Left, Right: that limb, up (0..1) and down on you (minus). Tail: lashes.
    // Curl: draws itself together. Shake: trembles
    public const int Rise = 0, Turn = 1, Roll = 2, High = 3, Fwd = 4, Aside = 5, Nod = 6, Look = 7, Jaw = 8, Open = 9, Left = 10, Right = 11, Tail = 12, Curl = 13, Shake = 14, Count = 15;

    public enum Mark { None, Claws, Cracks, Dust, Ring }    // what it leaves on the floor for a moment

    public sealed class Feat(string name, float seconds, Mark mark, params (float At, float[] C)[] keys)
    {
        public readonly string Name = name;
        public readonly float Seconds = seconds;
        public readonly Mark Mark = mark;
        public readonly (float At, float[] C)[] Keys = keys;
        public float Land = keys[Math.Min(1, keys.Length - 1)].At;
    }

    private static float[] C(float rise = 0, float turn = float.NaN, float roll = 0, float high = 0, float fwd = 0, float aside = 0, float nod = 0, float look = 0, float jaw = 0, float open = 0, float left = 0, float right = 0, float tail = 0, float curl = 0, float shake = 0)
        => [rise, turn, roll, high, fwd, aside, nod, look, jaw, open, left, right, tail, curl, shake];
    private const float Round = -6.283f;

    // ---------------------------------------------------------------- blows
    private static readonly Feat[]
        _beast =
        [
            new("double bite", 0.95f, Mark.None, (0.16f, C(rise: 0.18f, jaw: 0.9f, nod: 0.25f)), (0.30f, C(fwd: 0.30f, nod: -0.35f)), (0.46f, C(rise: 0.12f, fwd: 0.10f, jaw: 1, nod: 0.25f)), (0.62f, C(fwd: 0.40f, nod: -0.40f)), (0.78f, C(fwd: 0.30f, nod: -0.20f, look: 0.3f))),
            new("throws you over its head", 0.90f, Mark.Dust, (0.26f, C(rise: -0.22f, fwd: 0.10f, nod: -0.7f, curl: 0.7f)), (0.46f, C(rise: 0.42f, fwd: 0.35f, nod: 0.75f, jaw: 0.5f)), (0.66f, C(rise: 0.30f, fwd: 0.25f, nod: 0.5f))),
            new("hind kick", 1.15f, Mark.Dust, (0.24f, C(turn: -2.6f, rise: -0.10f, curl: 0.4f)), (0.46f, C(turn: -3.1f, rise: -0.62f, high: 0.10f, tail: 0.6f)), (0.62f, C(turn: -3.4f, rise: -0.20f)), (0.86f, C(turn: Round))),
            new("rolls over you", 1.05f, Mark.Cracks, (0.20f, C(curl: 1, high: -0.05f)), (0.42f, C(roll: -2.6f, high: 0.28f, aside: 0.35f, curl: 1)), (0.60f, C(roll: Round, high: 0.05f, aside: 0.55f, curl: 0.6f)), (0.84f, C(roll: Round, aside: 0.15f))) { Land = 0.55f },
            new("leaps to the side and claws", 0.85f, Mark.Claws, (0.24f, C(aside: -0.35f, roll: 0.18f, high: 0.22f, right: 1)), (0.46f, C(aside: -0.20f, fwd: 0.35f, right: -1, look: -0.3f)), (0.66f, C(aside: -0.10f, fwd: 0.20f, right: -0.6f))),
            new("both paws come down", 1.00f, Mark.Cracks, (0.32f, C(rise: 0.95f, left: 0.9f, right: 0.9f, jaw: 0.7f, nod: 0.3f)), (0.50f, C(rise: -0.16f, fwd: 0.32f, left: -0.6f, right: -0.6f, nod: -0.4f)), (0.70f, C(rise: -0.10f, fwd: 0.25f, nod: -0.2f))),
            new("breathes along the ground", 1.25f, Mark.None, (0.18f, C(rise: 0.22f, nod: 0.45f, jaw: 0.3f)), (0.34f, C(nod: -0.45f, look: 0.75f, jaw: 1, curl: 0.4f, shake: 0.5f)), (0.70f, C(nod: -0.45f, look: -0.75f, jaw: 1, curl: 0.4f, shake: 0.5f)), (0.82f, C(nod: -0.2f, look: -0.4f, jaw: 0.3f))),
            new("pounces and tears", 1.10f, Mark.Claws, (0.18f, C(curl: 0.9f, rise: -0.10f)), (0.36f, C(high: 0.45f, fwd: 0.40f, rise: 0.30f, left: 0.8f, right: 0.8f, jaw: 0.8f)), (0.50f, C(fwd: 0.70f, rise: -0.10f, left: -0.8f, right: -0.8f, nod: -0.4f)), (0.64f, C(fwd: 0.62f, nod: -0.5f, look: 0.55f, jaw: 0.4f)), (0.78f, C(fwd: 0.50f, nod: -0.5f, look: -0.55f, jaw: 0.4f))) { Land = 0.50f },
            new("half a turn, tail first", 1.20f, Mark.Dust, (0.22f, C(turn: 0.5f, curl: 0.3f)), (0.48f, C(turn: -2.9f, tail: 1, curl: 0.2f)), (0.86f, C(turn: Round, tail: 0.3f))),
            new("rears and drops on one side", 0.95f, Mark.Cracks, (0.30f, C(rise: 0.75f, roll: 0.25f, left: 1)), (0.50f, C(rise: -0.10f, roll: -0.12f, left: -0.9f, fwd: 0.25f)), (0.70f, C(roll: -0.06f, fwd: 0.18f))),
        ],
        _machine =
        [
            new("drops like a hammer", 0.95f, Mark.Cracks, (0.34f, C(high: 0.75f, open: 0.5f)), (0.50f, C(high: -0.42f, open: -0.3f)), (0.68f, C(high: -0.36f, shake: 0.4f))),
            new("two turns", 1.10f, Mark.Dust, (0.16f, C(turn: 0.6f, open: -0.4f)), (0.76f, C(turn: 2 * Round, open: 1.1f, high: 0.12f)), (0.90f, C(turn: 2 * Round, open: 0.3f))) { Land = 0.40f },
            new("tips over and grinds", 1.00f, Mark.Claws, (0.26f, C(rise: 0.35f, high: 0.15f)), (0.44f, C(rise: -0.85f, fwd: 0.25f, high: -0.15f, shake: 0.8f)), (0.74f, C(rise: -0.80f, fwd: 0.45f, high: -0.15f, shake: 0.8f))),
            new("swings to the left", 0.80f, Mark.Dust, (0.28f, C(aside: -0.35f, roll: 0.4f)), (0.48f, C(aside: 0.55f, roll: -0.55f, fwd: 0.15f)), (0.68f, C(aside: 0.40f, roll: -0.3f))),
            new("swings to the right", 0.80f, Mark.Dust, (0.28f, C(aside: 0.35f, roll: -0.4f)), (0.48f, C(aside: -0.55f, roll: 0.55f, fwd: 0.15f)), (0.68f, C(aside: -0.40f, roll: 0.3f))),
            new("a burst of three", 1.00f, Mark.None, (0.14f, C(fwd: 0.05f, rise: -0.1f)), (0.24f, C(fwd: -0.20f, rise: 0.2f)), (0.38f, C(fwd: 0.02f, rise: -0.1f)), (0.48f, C(fwd: -0.22f, rise: 0.2f)), (0.62f, C(fwd: 0.02f, rise: -0.1f)), (0.72f, C(fwd: -0.30f, rise: 0.3f, open: 0.4f))) { Land = 0.20f },
            new("closes up, then bursts open", 1.05f, Mark.Ring, (0.40f, C(open: -1, high: -0.10f, curl: 1, shake: 1)), (0.52f, C(open: 1.2f, high: 0.22f)), (0.72f, C(open: 1, high: 0.18f))),
            new("head over heels", 0.95f, Mark.Cracks, (0.20f, C(rise: 0.3f, high: 0.10f)), (0.50f, C(rise: -3.6f, high: 0.40f, fwd: 0.35f)), (0.70f, C(rise: Round, high: -0.12f, fwd: 0.40f)), (0.88f, C(rise: Round))) { Land = 0.66f },
            new("rams twice", 1.00f, Mark.Dust, (0.16f, C(fwd: -0.15f)), (0.30f, C(fwd: 0.45f, rise: -0.25f)), (0.46f, C(fwd: 0.05f, rise: 0.1f)), (0.62f, C(fwd: 0.60f, rise: -0.35f)), (0.78f, C(fwd: 0.40f))),
        ],
        _serpent =
        [
            new("strikes", 0.70f, Mark.None, (0.28f, C(rise: 0.6f, curl: 0.5f, jaw: 0.9f)), (0.44f, C(fwd: 1, jaw: 1, nod: -0.2f)), (0.60f, C(fwd: 0.75f, jaw: 0.1f))),
            new("strikes from the left", 0.75f, Mark.None, (0.28f, C(rise: 0.4f, look: 0.9f, jaw: 0.6f)), (0.46f, C(fwd: 0.9f, look: -0.5f, jaw: 1)), (0.62f, C(fwd: 0.6f, look: -0.7f))),
            new("strikes from the right", 0.75f, Mark.None, (0.28f, C(rise: 0.4f, look: -0.9f, jaw: 0.6f)), (0.46f, C(fwd: 0.9f, look: 0.5f, jaw: 1)), (0.62f, C(fwd: 0.6f, look: 0.7f))),
            new("tail sweep", 1.00f, Mark.Dust, (0.24f, C(turn: 0.7f, curl: 0.4f)), (0.60f, C(turn: -4.4f, tail: 1, rise: 0.2f)), (0.86f, C(turn: Round, tail: 0.2f))) { Land = 0.46f },
            new("falls on you", 1.00f, Mark.Cracks, (0.34f, C(rise: 1.1f, high: 0.10f, jaw: 0.5f, open: 0.7f)), (0.52f, C(fwd: 1.15f, curl: 0.2f, nod: -0.3f)), (0.74f, C(fwd: 1.05f, nod: -0.2f))),
            new("winds round and squeezes", 1.20f, Mark.None, (0.26f, C(open: 0.4f, rise: 0.4f)), (0.48f, C(curl: 1.1f, turn: -1.6f, nod: -0.3f, jaw: 0.5f, shake: 0.4f)), (0.78f, C(curl: 1.1f, turn: -2.2f, nod: -0.2f, shake: 0.6f)), (0.90f, C(curl: 0.4f, turn: Round))),
            new("spits", 0.85f, Mark.None, (0.34f, C(rise: 0.7f, nod: 0.6f, curl: 0.4f, jaw: 0.2f)), (0.48f, C(fwd: 0.35f, nod: -0.35f, jaw: 1)), (0.66f, C(fwd: 0.25f, nod: -0.2f, jaw: 0.7f))),
            new("three quick bites", 1.05f, Mark.None, (0.12f, C(rise: 0.3f, jaw: 0.8f)), (0.24f, C(fwd: 0.75f, look: 0.3f)), (0.36f, C(rise: 0.2f, jaw: 0.8f)), (0.50f, C(fwd: 0.85f, look: -0.3f)), (0.62f, C(rise: 0.3f, jaw: 0.9f)), (0.76f, C(fwd: 1))),
            new("tail comes over its head", 0.95f, Mark.Cracks, (0.32f, C(tail: 0.7f, curl: 0.7f, nod: -0.2f)), (0.50f, C(tail: -1, curl: 0.9f, fwd: 0.2f)), (0.70f, C(tail: -0.8f, curl: 0.8f))),
            new("breath from side to side", 1.25f, Mark.None, (0.20f, C(rise: 0.5f, nod: 0.4f)), (0.36f, C(fwd: 0.4f, look: 0.9f, jaw: 1, shake: 0.4f)), (0.74f, C(fwd: 0.4f, look: -0.9f, jaw: 1, shake: 0.4f)), (0.86f, C(look: -0.4f))),
        ],
        _crawler =
        [
            new("left limb stabs", 0.70f, Mark.Cracks, (0.30f, C(left: 1, rise: 0.15f)), (0.46f, C(left: -1, fwd: 0.18f)), (0.62f, C(left: -0.9f, fwd: 0.15f))),
            new("right limb stabs", 0.70f, Mark.Cracks, (0.30f, C(right: 1, rise: 0.15f)), (0.46f, C(right: -1, fwd: 0.18f)), (0.62f, C(right: -0.9f, fwd: 0.15f))),
            new("both of them", 0.85f, Mark.Cracks, (0.32f, C(left: 1, right: 1, rise: 0.35f, jaw: 0.8f)), (0.50f, C(left: -1, right: -1, rise: -0.12f, fwd: 0.25f)), (0.68f, C(left: -0.8f, right: -0.8f, fwd: 0.20f))),
            new("jumps on you", 1.00f, Mark.Cracks, (0.24f, C(high: -0.14f, curl: 0.8f)), (0.44f, C(high: 0.80f, fwd: 0.30f, rise: 0.25f, open: -0.5f)), (0.60f, C(high: -0.16f, fwd: 0.40f, open: 0.5f)), (0.78f, C(high: -0.10f, fwd: 0.30f))) { Land = 0.58f },
            new("tail over the head", 0.80f, Mark.Cracks, (0.30f, C(tail: 0.8f, high: -0.06f)), (0.46f, C(tail: -1, fwd: 0.22f, high: 0.05f)), (0.62f, C(tail: -0.9f, fwd: 0.16f))),
            new("turns on the spot", 0.90f, Mark.Dust, (0.20f, C(turn: 0.5f)), (0.62f, C(turn: -4.6f, open: 0.6f, tail: 0.6f)), (0.84f, C(turn: Round))) { Land = 0.42f },
            new("snaps", 0.75f, Mark.None, (0.26f, C(open: 0.5f, left: 0.4f, right: 0.4f, jaw: 1)), (0.42f, C(fwd: 0.35f, open: -0.4f, jaw: 0, nod: -0.2f)), (0.60f, C(fwd: 0.28f, open: -0.3f))),
            new("scuttles aside and cuts", 0.90f, Mark.Claws, (0.26f, C(aside: 0.40f, left: 0.9f, roll: -0.10f)), (0.48f, C(aside: 0.10f, left: -0.8f, fwd: 0.20f, turn: 0.4f)), (0.70f, C(left: -0.4f, turn: 0.2f)), (0.88f, C(turn: 0))),
            new("drums on the ground", 1.10f, Mark.Dust, (0.12f, C(left: 0.8f)), (0.22f, C(left: -0.6f, right: 0.8f)), (0.34f, C(left: 0.8f, right: -0.6f)), (0.46f, C(left: -0.6f, right: 0.8f)), (0.58f, C(left: 0.8f, right: -0.6f)), (0.74f, C(left: -0.8f, right: -0.8f, high: -0.08f))),
            new("lifts its body and lets it fall", 1.00f, Mark.Ring, (0.36f, C(high: 0.35f, open: -0.4f, jaw: 0.5f)), (0.52f, C(high: -0.24f, open: 0.7f, shake: 0.3f)), (0.72f, C(high: -0.18f, open: 0.5f))),
        ],
        _flyer =
        [
            new("dives", 0.95f, Mark.Claws, (0.28f, C(high: 0.45f, rise: 0.4f, open: 0.6f)), (0.50f, C(high: -0.45f, rise: -0.6f, fwd: 0.55f, open: -0.7f, left: -0.8f, right: -0.8f)), (0.68f, C(high: -0.10f, rise: 0.2f, fwd: 0.40f, open: 0.5f))) { Land = 0.48f },
            new("a gust from both wings", 0.90f, Mark.Dust, (0.32f, C(open: 1, rise: 0.55f, high: 0.15f)), (0.48f, C(open: -1, rise: -0.10f, fwd: 0.10f)), (0.66f, C(open: -0.7f, rise: -0.05f))),
            new("claws", 0.75f, Mark.Claws, (0.28f, C(high: 0.22f, rise: 0.35f, left: 0.8f, right: 0.8f)), (0.46f, C(high: -0.10f, fwd: 0.35f, rise: 0.45f, left: -1, right: -1)), (0.62f, C(fwd: 0.25f, left: -0.6f, right: -0.6f))),
            new("pecks", 0.60f, Mark.None, (0.26f, C(rise: 0.25f, nod: 0.4f, jaw: 0.6f)), (0.44f, C(fwd: 0.30f, nod: -0.7f, rise: -0.2f)), (0.60f, C(fwd: 0.20f, nod: -0.3f))),
            new("rolls through the air", 0.95f, Mark.None, (0.18f, C(open: -0.8f, aside: -0.2f)), (0.55f, C(roll: -4.2f, open: -0.9f, fwd: 0.45f, high: 0.15f)), (0.80f, C(roll: Round, open: 0.5f, fwd: 0.2f))),
            new("left wing cuts", 0.75f, Mark.None, (0.28f, C(roll: 0.6f, left: 0.7f, turn: 0.4f)), (0.46f, C(roll: -0.7f, left: -0.9f, turn: -0.6f, fwd: 0.20f)), (0.64f, C(roll: -0.4f, turn: -0.4f)), (0.84f, C(turn: 0))),
            new("right wing cuts", 0.75f, Mark.None, (0.28f, C(roll: -0.6f, right: 0.7f, turn: -0.4f)), (0.46f, C(roll: 0.7f, right: -0.9f, turn: 0.6f, fwd: 0.20f)), (0.64f, C(roll: 0.4f, turn: 0.4f)), (0.84f, C(turn: 0))),
            new("screams", 1.00f, Mark.Ring, (0.24f, C(rise: -0.2f, nod: -0.5f, open: -0.5f)), (0.42f, C(rise: 0.45f, nod: 0.5f, jaw: 1, open: 0.9f, shake: 0.8f)), (0.76f, C(rise: 0.40f, nod: 0.5f, jaw: 1, open: 0.9f, shake: 0.8f))),
            new("tail whips round", 0.85f, Mark.Dust, (0.24f, C(turn: 0.6f, high: -0.05f)), (0.52f, C(turn: -3.4f, tail: 1, high: -0.20f, roll: 0.2f)), (0.84f, C(turn: Round, tail: 0.3f))),
            new("fire from above", 1.15f, Mark.None, (0.24f, C(high: 0.30f, rise: 0.4f, nod: 0.4f, open: 0.5f)), (0.40f, C(high: 0.30f, rise: 0.1f, nod: -0.6f, jaw: 1, look: 0.4f, shake: 0.4f)), (0.74f, C(high: 0.30f, rise: 0.1f, nod: -0.6f, jaw: 1, look: -0.4f, shake: 0.4f))),
        ],
        _idol =
        [
            new("left hand slams", 0.85f, Mark.Cracks, (0.32f, C(left: 1, roll: 0.10f, look: 0.2f)), (0.48f, C(left: -1, high: -0.05f, rise: -0.12f)), (0.68f, C(left: -1, rise: -0.10f))),
            new("right hand slams", 0.85f, Mark.Cracks, (0.32f, C(right: 1, roll: -0.10f, look: -0.2f)), (0.48f, C(right: -1, high: -0.05f, rise: -0.12f)), (0.68f, C(right: -1, rise: -0.10f))),
            new("claps", 0.80f, Mark.Ring, (0.32f, C(open: 1, rise: 0.10f)), (0.46f, C(open: -1.1f, fwd: 0.10f, rise: -0.08f)), (0.62f, C(open: -1, fwd: 0.08f))),
            new("both hands come down", 0.95f, Mark.Cracks, (0.36f, C(left: 1, right: 1, rise: 0.25f, high: 0.12f)), (0.52f, C(left: -1, right: -1, rise: -0.20f, high: -0.10f)), (0.74f, C(left: -1, right: -1, rise: -0.15f))),
            new("sweeps to the left", 0.90f, Mark.Dust, (0.28f, C(turn: -0.8f, right: 0.2f, open: 0.7f)), (0.52f, C(turn: 0.8f, right: -0.5f, fwd: 0.15f, open: 0.5f)), (0.74f, C(turn: 0.6f)), (0.90f, C(turn: 0))),
            new("sweeps to the right", 0.90f, Mark.Dust, (0.28f, C(turn: 0.8f, left: 0.2f, open: 0.7f)), (0.52f, C(turn: -0.8f, left: -0.5f, fwd: 0.15f, open: 0.5f)), (0.74f, C(turn: -0.6f)), (0.90f, C(turn: 0))),
            new("stares you down", 1.05f, Mark.None, (0.28f, C(nod: -0.2f, curl: 0.6f, shake: 0.4f)), (0.42f, C(fwd: 0.25f, nod: 0.12f, jaw: 1, open: 0.5f)), (0.76f, C(fwd: 0.22f, nod: 0.10f, jaw: 1, open: 0.5f, shake: 0.4f))),
            new("butts with its brow", 0.80f, Mark.Cracks, (0.30f, C(rise: 0.5f, fwd: -0.18f, open: 0.3f)), (0.46f, C(rise: -0.65f, fwd: 0.45f)), (0.64f, C(rise: -0.40f, fwd: 0.32f))),
            new("fists one after the other", 1.10f, Mark.Cracks, (0.16f, C(left: 0.9f, curl: 1)), (0.28f, C(left: -1, right: 0.9f, curl: 1)), (0.44f, C(right: -1, left: 0.9f, curl: 1)), (0.60f, C(left: -1, right: 0.9f, curl: 1)), (0.76f, C(right: -1, curl: 1))),
            new("pushes everything away", 0.95f, Mark.Ring, (0.32f, C(fwd: -0.15f, curl: 0.5f, open: -0.6f)), (0.50f, C(fwd: 0.20f, open: 0.4f, left: -0.35f, right: -0.35f, rise: 0.10f)), (0.70f, C(fwd: 0.15f, open: 0.5f, left: -0.3f, right: -0.3f))),
        ],
        _kraken =
        [
            new("left arm lashes", 0.80f, Mark.Claws, (0.30f, C(left: 1, roll: 0.10f)), (0.48f, C(left: -1, fwd: 0.10f)), (0.66f, C(left: -0.8f))),
            new("right arm lashes", 0.80f, Mark.Claws, (0.30f, C(right: 1, roll: -0.10f)), (0.48f, C(right: -1, fwd: 0.10f)), (0.66f, C(right: -0.8f))),
            new("all arms come down", 1.00f, Mark.Cracks, (0.34f, C(open: -0.8f, high: 0.15f, left: 1, right: 1)), (0.52f, C(open: 1.2f, high: -0.10f, left: -1, right: -1)), (0.72f, C(open: 1, high: -0.08f, left: -0.8f, right: -0.8f))),
            new("whirls", 1.00f, Mark.Dust, (0.18f, C(turn: 0.6f, open: -0.3f)), (0.66f, C(turn: -5.2f, open: 1.1f)), (0.86f, C(turn: Round, open: 0.3f))) { Land = 0.44f },
            new("swallows", 0.95f, Mark.None, (0.30f, C(rise: 0.35f, jaw: 1, open: 0.8f, high: 0.10f)), (0.48f, C(rise: -0.50f, fwd: 0.35f, jaw: 0.2f, open: -0.6f)), (0.66f, C(rise: -0.25f, fwd: 0.20f, curl: 0.7f)), (0.80f, C(curl: 0.3f, jaw: 0.3f))),
            new("spews", 0.95f, Mark.None, (0.34f, C(curl: 0.9f, rise: 0.25f, high: -0.08f, shake: 0.5f)), (0.48f, C(rise: -0.15f, jaw: 1, high: 0.12f, open: 0.6f)), (0.70f, C(jaw: 0.9f, high: 0.08f, open: 0.5f, shake: 0.4f))),
            new("draws everything in", 1.15f, Mark.Ring, (0.28f, C(open: 1.2f, jaw: 0.5f)), (0.60f, C(open: -1, curl: 0.8f, shake: 0.6f, jaw: 1)), (0.78f, C(open: 0.4f))) { Land = 0.60f },
            new("two lashes", 1.05f, Mark.Claws, (0.18f, C(left: 1)), (0.32f, C(left: -1, right: 0.8f)), (0.46f, C(right: 1)), (0.62f, C(right: -1)), (0.78f, C(right: -0.7f))),
        ],
        _strider =
        [
            new("bites", 0.70f, Mark.None, (0.28f, C(rise: 0.25f, nod: 0.3f, jaw: 1)), (0.46f, C(rise: -0.25f, fwd: 0.35f, nod: -0.3f)), (0.62f, C(fwd: 0.25f, nod: -0.1f))),
            new("stamps", 0.90f, Mark.Cracks, (0.34f, C(right: 1, roll: 0.12f, rise: 0.12f)), (0.50f, C(right: -0.6f, fwd: 0.15f, rise: -0.10f)), (0.70f, C(right: -0.3f, fwd: 0.10f))),
            new("tail round", 0.90f, Mark.Dust, (0.24f, C(turn: 0.7f)), (0.54f, C(turn: -3.4f, tail: 1)), (0.84f, C(turn: Round, tail: 0.3f))),
            new("jumps and tears", 1.00f, Mark.Claws, (0.22f, C(curl: 0.9f)), (0.42f, C(high: 0.55f, fwd: 0.35f, rise: 0.45f, left: 0.9f, right: 0.9f)), (0.58f, C(fwd: 0.50f, rise: -0.15f, left: -0.4f, right: -0.4f)), (0.76f, C(fwd: 0.35f))) { Land = 0.56f },
            new("rams", 0.85f, Mark.Dust, (0.28f, C(fwd: -0.15f, nod: -0.4f, curl: 0.4f)), (0.48f, C(fwd: 0.60f, nod: -0.5f, rise: -0.20f)), (0.66f, C(fwd: 0.45f, nod: -0.2f))),
            new("a broadside", 1.00f, Mark.None, (0.16f, C(curl: 0.3f)), (0.26f, C(rise: 0.20f, fwd: -0.15f, open: 0.5f)), (0.40f, C(curl: 0.3f)), (0.50f, C(rise: 0.20f, fwd: -0.17f, open: 0.5f)), (0.64f, C(curl: 0.3f)), (0.74f, C(rise: 0.28f, fwd: -0.22f, open: 0.6f))) { Land = 0.24f },
            new("sweeps with its head", 0.95f, Mark.Dust, (0.28f, C(look: 1, nod: -0.4f, jaw: 0.4f)), (0.52f, C(look: -1, nod: -0.5f, jaw: 0.6f, fwd: 0.15f)), (0.72f, C(look: -0.7f, nod: -0.3f))),
            new("kicks", 0.80f, Mark.None, (0.28f, C(rise: 0.15f, left: 1)), (0.46f, C(rise: 0.40f, left: 1.6f, fwd: 0.20f)), (0.64f, C(rise: 0.10f, left: 0.4f))),
        ];

    // ---------------------------------------------------------------- nothing to do: what it does then
    private static readonly Feat[]
        _beastRest =
        [
            new("yawns", 2.0f, Mark.None, (0.30f, C(nod: 0.5f, jaw: 1, rise: 0.05f)), (0.62f, C(nod: 0.6f, jaw: 1, rise: 0.08f)), (0.80f, C(nod: 0.1f))),
            new("stretches", 2.2f, Mark.None, (0.34f, C(rise: -0.30f, fwd: 0.10f, nod: 0.5f, left: 0.4f, right: 0.4f)), (0.70f, C(rise: -0.34f, fwd: 0.12f, nod: 0.6f, jaw: 0.4f, left: 0.4f, right: 0.4f))),
            new("looks behind itself", 2.2f, Mark.None, (0.26f, C(look: 1.1f, turn: 0.3f)), (0.66f, C(look: 1.2f, turn: 0.35f, nod: 0.1f)), (0.88f, C(turn: 0))),
        ],
        _machineRest =
        [
            new("turns over slowly", 2.6f, Mark.None, (0.50f, C(roll: -3.1f, high: 0.12f)), (0.94f, C(roll: Round))),
            new("opens and closes", 2.0f, Mark.None, (0.34f, C(open: 0.9f, high: 0.05f)), (0.68f, C(open: -0.5f))),
            new("blinks and shivers", 1.4f, Mark.None, (0.30f, C(shake: 0.8f)), (0.50f, C(high: -0.06f)), (0.70f, C(shake: 0.6f, high: 0.05f))),
        ],
        _serpentRest =
        [
            new("tastes the air", 2.0f, Mark.None, (0.26f, C(rise: 0.4f, look: 0.5f, jaw: 0.3f)), (0.50f, C(rise: 0.4f, look: -0.1f)), (0.74f, C(rise: 0.4f, look: -0.6f, jaw: 0.3f))),
            new("settles down", 2.6f, Mark.None, (0.34f, C(curl: 0.8f, nod: -0.2f)), (0.72f, C(curl: 0.9f, nod: -0.25f))),
            new("sways", 2.4f, Mark.None, (0.22f, C(look: 0.8f, roll: 0.10f, rise: 0.3f)), (0.46f, C(look: -0.8f, roll: -0.10f, rise: 0.3f)), (0.70f, C(look: 0.7f, roll: 0.08f, rise: 0.2f))),
        ],
        _crawlerRest =
        [
            new("cleans its limbs", 2.2f, Mark.None, (0.20f, C(left: 0.6f, jaw: 0.6f, nod: -0.2f)), (0.38f, C(left: 0.3f, jaw: 0.1f, nod: -0.2f)), (0.56f, C(right: 0.6f, jaw: 0.6f, nod: -0.2f)), (0.76f, C(right: 0.3f, jaw: 0.1f))),
            new("lies in wait", 2.6f, Mark.None, (0.30f, C(high: -0.20f, open: 0.4f)), (0.76f, C(high: -0.22f, open: 0.45f))),
            new("turns a little", 1.8f, Mark.None, (0.30f, C(turn: 0.5f)), (0.56f, C(turn: 0.5f, left: 0.3f)), (0.84f, C(turn: 0))),
        ],
        _flyerRest =
        [
            new("glides in a loop", 2.6f, Mark.None, (0.26f, C(roll: 0.35f, aside: 0.25f, open: 0.6f)), (0.54f, C(high: 0.14f, open: 0.6f)), (0.78f, C(roll: -0.35f, aside: -0.25f, open: 0.6f))),
            new("sinks and climbs", 2.0f, Mark.None, (0.36f, C(high: -0.22f, open: 0.8f)), (0.66f, C(high: 0.16f, open: -0.3f, rise: 0.15f))),
            new("looks down on you", 2.2f, Mark.None, (0.24f, C(nod: -0.5f, look: 0.5f)), (0.52f, C(nod: -0.5f, look: -0.5f)), (0.78f, C(nod: 0.2f))),
        ],
        _idolRest =
        [
            new("rubs its hands", 2.0f, Mark.None, (0.20f, C(open: -0.9f, left: 0.10f)), (0.36f, C(open: -0.9f, right: 0.10f)), (0.52f, C(open: -0.9f, left: 0.10f)), (0.70f, C(open: -0.9f, right: 0.10f))),
            new("beckons", 2.0f, Mark.None, (0.22f, C(left: 0.35f, look: 0.15f)), (0.38f, C(left: 0.35f, curl: 1)), (0.54f, C(left: 0.35f)), (0.70f, C(left: 0.35f, curl: 1))),
            new("tilts its head", 2.4f, Mark.None, (0.28f, C(roll: 0.35f, open: 0.2f)), (0.52f, C(roll: 0.35f)), (0.78f, C(roll: -0.30f))),
        ],
        _krakenRest =
        [
            new("feels about", 2.4f, Mark.None, (0.26f, C(left: 0.5f, open: 0.3f)), (0.50f, C(right: 0.5f, open: 0.3f)), (0.76f, C(left: 0.4f, right: 0.2f))),
            new("swells and sinks", 2.4f, Mark.None, (0.34f, C(high: 0.12f, open: 0.4f, curl: -0.4f)), (0.70f, C(high: -0.08f, curl: 0.6f, open: -0.3f))),
        ],
        _striderRest =
        [
            new("looks round", 2.0f, Mark.None, (0.26f, C(look: 0.9f, nod: 0.15f)), (0.46f, C(look: 0.9f)), (0.70f, C(look: -0.9f, nod: 0.15f))),
            new("scrapes the ground", 1.8f, Mark.None, (0.20f, C(right: 0.4f, nod: -0.4f)), (0.38f, C(right: -0.4f, nod: -0.4f)), (0.56f, C(right: 0.4f, nod: -0.4f)), (0.74f, C(right: -0.4f, nod: -0.3f))),
            new("sits back", 2.4f, Mark.None, (0.30f, C(curl: 0.6f, rise: 0.12f)), (0.74f, C(curl: 0.65f, rise: 0.14f, look: 0.4f))),
        ];

    // ---------------------------------------------------------------- how it comes into the fight, and back into it
    private static readonly Feat[] _entrance =
    [
        new("roars from the depth", 1.6f, Mark.Ring, (0.20f, C(curl: 0.8f, high: -0.10f, nod: -0.4f)), (0.40f, C(rise: 0.45f, nod: 0.5f, jaw: 1, open: 1, left: 0.7f, right: 0.7f, shake: 0.8f)), (0.74f, C(rise: 0.40f, nod: 0.5f, jaw: 1, open: 1, left: 0.7f, right: 0.7f, shake: 0.8f))),
        new("lands", 1.4f, Mark.Cracks, (0.10f, C(high: 0.9f, open: 0.6f, left: 0.5f, right: 0.5f)), (0.34f, C(high: -0.20f, curl: 0.6f, open: 0.8f)), (0.60f, C(rise: 0.25f, nod: 0.4f, jaw: 1, open: 0.7f))) { Land = 0.32f },
        new("turns to face you", 1.8f, Mark.Dust, (0.28f, C(turn: -3.1f, curl: 0.4f)), (0.54f, C(turn: Round, open: 0.5f)), (0.66f, C(turn: Round, rise: 0.25f, jaw: 0.9f, nod: 0.3f, open: 0.8f, shake: 0.4f))),
    ];

    private static readonly Feat[] _none = [];
    public static Feat[] Blows(Rig r) => r switch { Rig.Beast => _beast, Rig.Machine => _machine, Rig.Serpent => _serpent, Rig.Crawler => _crawler, Rig.Flyer => _flyer, Rig.Idol => _idol, Rig.Kraken => _kraken, Rig.Strider => _strider, _ => _none };
    public static Feat[] Rests(Rig r) => r switch { Rig.Beast => _beastRest, Rig.Machine => _machineRest, Rig.Serpent => _serpentRest, Rig.Crawler => _crawlerRest, Rig.Flyer => _flyerRest, Rig.Idol => _idolRest, Rig.Kraken => _krakenRest, Rig.Strider => _striderRest, _ => _none };
    public static int Entrances => _entrance.Length;

    // the number of a way: below 20 those that are coded for beasts and machines (Moves.cs), then the blows of this table, from 100 on
    // what they do at rest, from 200 on the entrances
    public const int First = 20, Rest = 100, Enter = 200;
    public static Feat? Find(Rig r, int way)
    {
        var (of, i) = way >= Enter ? (r is Rig.Human or Rig.Critter ? _none : _entrance, way - Enter) : way >= Rest ? (Rests(r), way - Rest) : (Blows(r), way - First);
        return i >= 0 && i < of.Length ? of[i] : null;
    }
    private static int Coded(Rig r) => r switch { Rig.Beast => Moves.BeastWays, Rig.Machine => 2 * Moves.MachineWays, _ => 0 };
    public static bool Rests(int way) => way is >= Moves.BeastWays and < First or >= Rest and < Enter;

    // the same action is always the same blow; an ordinary hit (kind 7) is one of the plain ones
    public static int Strike(Rig r, int kind, uint action)
    {
        var (coded, more) = (Coded(r), Blows(r).Length);
        if (coded + more == 0)
            return 0;
        if (kind == 7)
            return coded > 0 ? (int)(action % 3) : First + (int)(action % 3);
        var n = (int)((action * 2654435761u >> 8) % (uint)(coded + more));
        return n < coded ? n : First + n - coded;
    }

    public static int Idle(Rig r, float pick)
    {
        var (coded, more) = (r == Rig.Beast ? Moves.Rests : 0, Rests(r).Length);
        var n = (int)(pick * 0.999f * (coded + more));
        return n < coded ? Moves.BeastWays + n : Rest + n - coded;
    }

    public static float Takes(Rig r, int way) => Find(r, way) is { } f ? f.Seconds : way is >= Moves.BeastWays ? 1.7f : way is 4 or 5 or 7 or 9 ? 1.0f : 0.75f;
    public static float Lands(Rig r, int way) => Find(r, way) is { } f ? f.Land : 0.48f;

    public static Mark Leaves(Rig r, int way) => Find(r, way) is { } f ? f.Mark : r == Rig.Beast && way is 1 or 2 ? Mark.Claws : Mark.None;

    // where the blow lands: 1 the left limb, 2 the right one, 3 the tail, 0 the jaws or the body
    public static int Limb(Rig r, int way)
    {
        if (Find(r, way) is not { } f)
            return r == Rig.Beast ? way switch { 1 => 1, 2 => 2, 4 => 3, _ => 0 } : 0;
        foreach (var (at, c) in f.Keys)
            if (at >= f.Land - 0.01f)
                return c[Left] < -0.3f ? 1 : c[Right] < -0.3f ? 2 : MathF.Abs(c[Tail]) > 0.6f ? 3 : 0;
        return 0;
    }

    // where every number stands at that moment
    [MethodImpl(Warm.Hot)]
    public static void Play(Feat? f, float at, Span<float> c)
    {
        c.Clear();
        if (f == null || at <= 0 || at >= 1)
            return;
        var k = 0;
        while (k < f.Keys.Length && f.Keys[k].At <= at)
            ++k;
        var (from, to) = (k == 0 ? 0 : f.Keys[k - 1].At, k == f.Keys.Length ? 1 : f.Keys[k].At);
        var x = Math.Clamp((at - from) / MathF.Max(0.001f, to - from), 0, 1);
        x = x * x * (3 - 2 * x);
        var (a, b) = (k == 0 ? null : f.Keys[k - 1].C, k == f.Keys.Length ? null : f.Keys[k].C);
        for (var i = 0; i < Count; ++i)
        {
            var (va, vb) = (a?[i] ?? 0, b?[i] ?? 0);
            // a full turn stays one: nobody unwinds
            if (i == Turn)
                (va, vb) = (Turned(f, k - 1), Turned(f, Math.Min(k, f.Keys.Length - 1)));
            else if (b == null && i is Roll or Rise && MathF.Abs(va) > 6)
                vb = va;
            c[i] = va + (vb - va) * x;
        }
    }

    private static float Turned(Feat f, int k)
    {
        for (; k >= 0; --k)
            if (!float.IsNaN(f.Keys[k].C[Turn]))
                return f.Keys[k].C[Turn];
        return 0;
    }
}
