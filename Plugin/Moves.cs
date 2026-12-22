using System.Runtime.CompilerServices;
using System.Numerics;

namespace Afterimage;

// What somebody is doing, as weights from 0 to 1 that glide
public struct Act
{
    public float Time;          // seconds, their own clock
    public float Run;           // how much they run
    public float Stride;        // where in the step they are (radians)
    public float Veer;          // which way they run while they look ahead: 0 = where they look (radians, up to a quarter turn)
    public float Cast;          // casting
    public int Style;           // which way they cast
    public float Charge;        // how far the cast is
    public Motions.Move? Do;    // a move of the library (Motions.cs), for whoever has two arms and two legs
    public float At;            // 0 = none, else how far through it, or through the blow of a beast or a machine
    public int Way;             // which blow, for beasts and machines
    public int Flinch;          // which way they take a hit
    public float Dash;          // shoots across the floor
    public float Brace;         // ducks behind their arms: something big is coming
    public float Tired;         // down on one knee, hardly any health left
    public float Hurt;          // reels from a hit
    public float Rise;          // being brought back
    public float Down;          // lying on the ground
    public int Fall;            // which way they fell: 0 on their back, 1 on their face, 2 on their side
    public float[]? Last;       // the joints of the picture before, so that nothing jumps from one pose to the next
    public float Ease;          // how much of the new pose to take, 0..1
}

// Puts the bones of a puppet where they belong for that moment. Angles: about X, plus swings what hangs down to the front.
public static partial class Moves
{
    private static Quaternion X(float a) => Quaternion.CreateFromAxisAngle(Vector3.UnitX, a);
    private static Quaternion Y(float a) => Quaternion.CreateFromAxisAngle(Vector3.UnitY, a);
    private static Quaternion Z(float a) => Quaternion.CreateFromAxisAngle(Vector3.UnitZ, a);
    private static Quaternion Then(Quaternion first, Quaternion second) => Quaternion.Concatenate(first, second);
    private static float Mix(float a, float b, float w) => a + (b - a) * w;

    // how a weapon is carried: right arm up, out, elbow, where the weapon points (0 = up, minus = forward), then the left arm
    private readonly record struct Hold(float Up, float Out, float Bend, float Aim, float UpL, float OutL, float BendL, float AimL);
    private static Hold Carry(Arm a) => a switch
    {
        Arm.SwordShield => new(0.15f, 0.34f, 0.95f, -0.75f, 0.55f, 0.28f, 1.10f, 0),
        Arm.Axe => new(0.35f, 0.34f, 1.05f, -0.10f, 0.20f, 0.35f, 0.70f, 0),
        Arm.Lance => new(0.30f, 0.38f, 0.95f, 0.28f, 0.10f, 0.32f, 0.55f, 0),
        Arm.Bow => new(0.35f, 0.40f, 1.35f, 0, 1.10f, 0.28f, 0.30f, 0),
        Arm.Staff => new(0.42f, 0.42f, 1.10f, 0.05f, 0.10f, 0.28f, 0.45f, 0),
        Arm.Book => new(0.30f, 0.34f, 1.25f, -0.3f, 0.70f, 0.20f, 0.95f, 0),
        Arm.Daggers => new(0.25f, 0.55f, 0.95f, -1.00f, 0.25f, 0.55f, 0.95f, -1.00f),
        Arm.Twins => new(0.20f, 0.55f, 0.75f, -1.30f, 0.30f, 0.55f, 0.90f, -0.90f),
        Arm.Gun => new(0.95f, 0.22f, 0.55f, -1.45f, 0.70f, 0.16f, 0.95f, 0),
        Arm.Greatsword => new(0.35f, 0.38f, 1.75f, 0.95f, 0.05f, 0.34f, 0.45f, 0),
        Arm.Globe => new(0.50f, 0.42f, 1.20f, -0.3f, 0.95f, 0.30f, 0.85f, 0),
        Arm.Katana => new(0.40f, 0.30f, 1.00f, -0.75f, 0.50f, 0.16f, 1.20f, 0),
        Arm.Rapier => new(0.65f, 0.34f, 0.60f, -0.95f, -0.30f, 0.40f, 1.30f, 0),
        Arm.Gunblade => new(0.20f, 0.40f, 0.70f, -1.95f, 0.10f, 0.34f, 0.55f, 0),
        Arm.Chakrams => new(0.35f, 0.85f, 0.90f, -0.20f, 0.35f, 0.85f, 0.90f, -0.20f),
        Arm.Scythe => new(0.45f, 0.48f, 1.00f, 0.35f, 0.55f, 0.26f, 1.00f, 0),
        Arm.Nouliths => new(0.45f, 0.60f, 0.95f, 0, 0.45f, 0.60f, 0.95f, 0),
        Arm.Brush => new(0.40f, 0.44f, 1.10f, 0.12f, 0.15f, 0.32f, 0.60f, 0),
        _ => new(0.55f, 0.40f, 1.45f, -0.35f, 0.75f, 0.36f, 1.35f, -0.35f),
    };

    public static void Set(Puppet p, in Act a, Span<Bone> b)
    {
        switch (p.Rig)
        {
            case Rig.Beast: Beast(p, a, b); break;
            case Rig.Machine: Machine(p, a, b); break;
            case Rig.Critter: Critter(p, a, b); break;
            case Rig.Serpent: Serpent(p, a, b); break;
            case Rig.Crawler: Crawler(p, a, b); break;
            case Rig.Flyer: Flyer(p, a, b); break;
            case Rig.Idol: Idol(p, a, b); break;
            case Rig.Kraken: Kraken(p, a, b); break;
            case Rig.Strider: Strider(p, a, b); break;
            default: Human(p, a, b); break;
        }
    }

    // a blow: winds up, comes down, goes back. Gives the share of "wound up" and of "struck"
    private static (float Up, float Hit) Blow(float s)
    {
        if (s <= 0)
            return default;
        var back = 1 - Soft((s - 0.62f) / 0.38f);
        var hit = Soft((s - 0.30f) / 0.18f);
        return (Soft(s / 0.28f) * (1 - hit), hit * back);
    }

    // up to 1 at 'mid' and down again
    private static float Tent(float s, float mid, float half = 0.2f) => Soft(1 - MathF.Abs(s - mid) / half);

    private static bool Both(Arm a) => a is Arm.Axe or Arm.Lance or Arm.Greatsword or Arm.Scythe or Arm.Katana; // two hands on one weapon

    // where every joint is at this moment: what the body does anyway, then what is laid over it
    [MethodImpl(Warm.Hot)]
    private static void Joints(Puppet p, in Act a, Span<float> j)
    {
        var t = a.Time + 10 * p.Mood;
        var (breath, sway) = (MathF.Sin(1.7f * t), MathF.Sin(0.9f * t + 2));
        var (s, c) = MathF.SinCos(a.Stride);
        var (run, cast, down) = (a.Run * (1 - a.Down), a.Cast * (1 - a.Down), a.Down);
        var h = Carry(p.Arm);
        var pump = 0.65f * run;
        static float Knee(float x) => -(0.25f + 1.20f * MathF.Max(0, x));
        j[Motions.Lean] = -0.05f - 0.24f * run;
        j[Motions.Twist] = 0.10f * sway * (1 - run) + 0.16f * s * run;
        j[Motions.Side] = 0.02f * sway * (1 - run);
        j[Motions.HeadX] = 0.03f * breath;
        j[Motions.HeadY] = 0.12f * MathF.Sin(0.5f * t) * (1 - run);
        (j[Motions.Ru], j[Motions.Ro], j[Motions.Rb], j[Motions.Ra]) = (h.Up - pump * s + 0.03f * breath, h.Out, h.Bend + 0.25f * run, h.Aim);
        (j[Motions.Lu], j[Motions.Lo], j[Motions.Lb], j[Motions.La]) = (h.UpL + pump * s + 0.03f * breath, h.OutL, h.BendL + 0.25f * run, h.AimL);
        (j[Motions.ThL], j[Motions.KnL]) = (Mix(0.24f, 0.92f * s, run), Mix(-0.42f, Knee(c), run));
        (j[Motions.ThR], j[Motions.KnR]) = (Mix(-0.16f, -0.92f * s, run), Mix(-0.26f, Knee(-c), run));
        (j[Motions.Air], j[Motions.Fwd], j[Motions.Spin], j[Motions.Flip]) = (0, 0, 0, 0);

        if (run > 0 && Motions.Run(p.Arm) is { } own)
            Motions.Hold(own, j, run);
        Motions.Hold(Motions.Kneels[(int)(p.Mood * 2.99f)], j, a.Tired * (1 - run) * (1 - down), 1);
        Motions.Hold(Motions.Braces[(int)(p.Mood * 8.99f) % 3], j, a.Brace * (1 - down), 1 - run);
        if (cast > 0)
        {
            Motions.Hold(Motions.Cast[a.Style % Motions.Cast.Length], j, cast, 1 - run);
            var hold = (0.07f + 0.07f * a.Charge) * MathF.Sin((5 + 4 * a.Charge) * t) * cast; // the closer to the end, the harder it shakes
            j[Motions.Ru] += hold;
            j[Motions.Lu] -= hold;
        }
        Motions.Hold(Motions.Dashes[(int)(p.Mood * 26.9f) % 3], j, a.Dash * (1 - down));
        if (a.Do is { } move && a.At > 0 && down < 0.5f)
        {
            var w = 1 - down;
            Motions.Play(move, a.At, j, w, 1 - 0.85f * run);
            if (move.Blade && Both(p.Arm) && float.IsNaN(move.Keys[0].Joints[Motions.Lu]))
            {
                w *= Math.Clamp(MathF.Min(a.At / 0.18f, (1 - a.At) / 0.22f), 0, 1);
                (j[Motions.Lu], j[Motions.Lo], j[Motions.Lb]) = (Mix(j[Motions.Lu], j[Motions.Ru], w), Mix(j[Motions.Lo], -0.34f, w), Mix(j[Motions.Lb], j[Motions.Rb] + 0.18f, w));
            }
        }
        Motions.Hold(Motions.Recoils[a.Flinch % Motions.Recoils.Length], j, a.Hurt * (1 - down), 1 - run);
        if (a.Rise > 0)
        {
            Motions.Hold(Motions.Cast[3], j, MathF.Min(1, 2 * a.Rise) * (1 - 0.5f * down)); // carried up by the light, arms wide
            j[Motions.Air] += 0.30f * MathF.Sin(MathF.PI * Math.Clamp(a.Rise, 0, 1));
        }
        if (down <= 0)
            return;
        // the knees give in first, then the ground
        Span<float> flat = stackalloc float[Motions.Count];
        flat.Clear();
        var face = a.Fall % 3 == 1;
        (flat[Motions.ThL], flat[Motions.KnL], flat[Motions.ThR], flat[Motions.KnR]) = (a.Fall % 3) switch { 0 => (0.10f, -0.35f, 0.05f, -0.08f), 1 => (0.35f, -0.60f, -0.05f, -0.10f), _ => (0.75f, -1.10f, 0.25f, -0.55f) };
        (flat[Motions.Ru], flat[Motions.Ro], flat[Motions.Rb], flat[Motions.Ra]) = face ? (2.2f, 0.75f, 0.35f, 0.6f) : (0.10f, 1.15f, 0.30f, -0.9f);
        (flat[Motions.Lu], flat[Motions.Lo], flat[Motions.Lb]) = face ? (0.0f, 0.55f, 0.35f) : (0.05f, 0.85f, 0.55f);
        (flat[Motions.HeadX], flat[Motions.HeadY], flat[Motions.Side]) = (0.1f, 0.8f, a.Fall % 3 == 2 ? 0.12f : 0);
        var give = 4 * down * (1 - down);
        for (var i = 0; i < Motions.Count; ++i)
            if (i < Motions.Spin)
                j[i] = Mix(j[i], flat[i], down);
        j[Motions.ThL] += 0.75f * give;
        j[Motions.KnL] -= 1.15f * give;
        j[Motions.ThR] += 0.35f * give;
        j[Motions.KnR] -= 1.25f * give;
    }

    [MethodImpl(Warm.Hot)]
    private static void Human(Puppet p, in Act a, Span<Bone> b)
    {
        Span<float> j = stackalloc float[Motions.Count];
        Joints(p, a, j);
        if (p.Below != Below.Legs)
            j[Motions.Air] = j[Motions.Flip] = 0; // the horse below does not leap along, so nor does the rider
        if (a.Last is { } last)
        {
            if (a.Ease < 1 && !float.IsNaN(last[0]))
            {
                last[Motions.Ra] += MathF.Tau * MathF.Round((j[Motions.Ra] - last[Motions.Ra]) / MathF.Tau);
                last[Motions.La] += MathF.Tau * MathF.Round((j[Motions.La] - last[Motions.La]) / MathF.Tau);
                for (var i = 0; i < Motions.Spin; ++i)
                    j[i] = last[i] + (j[i] - last[i]) * a.Ease;
            }
            j.CopyTo(last);
        }
        var t = a.Time + 10 * p.Mood;
        var (run, cast, down) = (a.Run * (1 - a.Down), a.Cast * (1 - a.Down), a.Down);
        var c = MathF.Cos(a.Stride);
        var (lean, twist) = (j[Motions.Lean], j[Motions.Twist]);

        // the legs say how high the hips are, unless they are off the ground
        var (thL, knL, thR, knR) = (j[Motions.ThL], j[Motions.KnL], j[Motions.ThR], j[Motions.KnR]);
        var tilt = 0.4f * lean * (1 - down);        // the hips lean with the back, and the legs with the hips
        var stand = MathF.Max(p.Thigh * MathF.Cos(tilt + thL) + p.Shin * MathF.Cos(tilt + thL + knL), p.Thigh * MathF.Cos(tilt + thR) + p.Shin * MathF.Cos(tilt + thR + knR)) + 0.02f;
        if (j[Motions.Air] > 0)
            stand = Mix(stand, MathF.Max(stand, 0.96f * (p.Thigh + p.Shin)), MathF.Min(1, j[Motions.Air] / 0.25f));
        if (p.Below != Below.Legs)
            stand = p.Hip;
        else if (p.Hovers)
            stand = p.Hip * (1.10f + 0.05f * MathF.Sin(1.3f * t)) + 0.10f * cast;
        stand += run * 0.05f * MathF.Abs(c) + 0.006f * MathF.Sin(1.7f * t) + MathF.Max(0, j[Motions.Air]);
        var veer = a.Veer * run;
        var lie = (a.Fall % 3) switch { 0 => X(1.50f * down), 1 => X(-1.52f * down), _ => Then(X(1.40f * down), Y(0)) };
        var roll = a.Fall % 3 == 2 ? Z(1.35f * down) : Quaternion.Identity;
        b[Puppet.Pelvis] = new(new(0.015f * MathF.Sin(0.9f * t + 2) * (1 - run), Mix(stand, a.Fall % 3 == 2 ? 0.17f : 0.13f, down), -j[Motions.Fwd]), Then(Then(Y(0.4f * twist + 0.75f * veer), X(0.4f * lean * (1 - down))), Then(Then(Then(X(j[Motions.Flip]), Y(j[Motions.Spin])), roll), lie)));
        b[Puppet.Chest] = b[Puppet.Pelvis].Then(new(0, 0.28f * p.Trunk, 0), Then(Then(Y(0.6f * twist - 0.75f * veer), Z(j[Motions.Side])), X(Mix(0.6f * lean, 0.05f, down))));
        b[Puppet.Head] = b[Puppet.Chest].Then(new(0, 0.72f * p.Trunk + p.HeadUp, 0), Then(X(-0.75f * lean * (1 - down) + j[Motions.HeadX]), Y(-0.7f * twist + j[Motions.HeadY])));
        b[Puppet.Jaw] = b[Puppet.Head];

        var (ru, ro, rb, ra) = (j[Motions.Ru], j[Motions.Ro], j[Motions.Rb], j[Motions.Ra]);
        var (lu, lo, lb, la) = (j[Motions.Lu], j[Motions.Lo], j[Motions.Lb], j[Motions.La]);
        var shoulder = new Vector3(1.10f * p.Wide, 0.72f * p.Trunk, 0);
        b[Puppet.ArmL] = b[Puppet.Chest].Then(shoulder, Then(Z(lo), X(lu)));
        b[Puppet.ArmR] = b[Puppet.Chest].Then(shoulder with { X = -shoulder.X }, Then(Z(-ro), X(ru)));
        b[Puppet.ForeL] = b[Puppet.ArmL].Then(new(0, -p.Upper, 0), X(lb));
        b[Puppet.ForeR] = b[Puppet.ArmR].Then(new(0, -p.Upper, 0), X(rb));
        b[Puppet.Tool] = b[Puppet.ForeR].Then(new(0, -p.Fore - 0.03f, 0), X(ra - ru - rb));
        b[Puppet.Off] = b[Puppet.ForeL].Then(new(0, -p.Fore - 0.03f, 0), X(la - lu - lb));
        if (p.Hands == 4)
        {
            // the second pair does what the first one does, later and lower
            var low = new Vector3(0.95f * p.Wide, 0.48f * p.Trunk, 0.02f);
            var w = 0.18f * MathF.Sin(1.3f * t + 1);
            var busy = MathF.Max(cast, a.At > 0 ? Math.Clamp(MathF.Min((a.At - 0.15f) / 0.2f, (1 - a.At) / 0.25f), 0, 1) : 0);
            b[Puppet.Arm2L] = b[Puppet.Chest].Then(low, Then(Z(1.05f + w - 0.5f * busy), X(Mix(0.25f, 0.55f * lu + 0.6f, busy))));
            b[Puppet.Arm2R] = b[Puppet.Chest].Then(low with { X = -low.X }, Then(Z(-1.05f + w + 0.5f * busy), X(Mix(0.25f, 0.55f * ru + 0.6f, busy))));
            b[Puppet.Fore2L] = b[Puppet.Arm2L].Then(new(0, -p.Upper, 0), Then(X(0.9f - 0.5f * busy), Z(0.35f)));
            b[Puppet.Fore2R] = b[Puppet.Arm2R].Then(new(0, -p.Upper, 0), Then(X(0.9f - 0.5f * busy), Z(-0.35f)));
        }
        else
            (b[Puppet.Arm2L], b[Puppet.Arm2R], b[Puppet.Fore2L], b[Puppet.Fore2R]) = (b[Puppet.Chest], b[Puppet.Chest], b[Puppet.Chest], b[Puppet.Chest]);

        var hip = new Vector3(0.58f * p.Wide, -0.02f, 0);
        b[Puppet.LegL] = b[Puppet.Pelvis].Then(hip, Then(Z(0.10f * (1 - run) + 0.15f * down), X(thL)));
        b[Puppet.LegR] = b[Puppet.Pelvis].Then(hip with { X = -hip.X }, Then(Z(-0.10f * (1 - run) - 0.22f * down), X(thR)));
        b[Puppet.ShinL] = b[Puppet.LegL].Then(new(0, -p.Thigh, 0), X(knL));
        b[Puppet.ShinR] = b[Puppet.LegR].Then(new(0, -p.Thigh, 0), X(knR));

        // wings: slow at rest, wide open to cast and in the air, folded back in a dash
        var wide = MathF.Max(cast, MathF.Min(1, 3 * j[Motions.Air]));
        var flap = -0.40f - 0.18f * MathF.Sin(1.5f * t) - 0.35f * cast * MathF.Sin(6 * t) + 0.25f * wide - 0.45f * run - 0.6f * a.Dash;
        var back = new Vector3(0.05f, 0.62f * p.Trunk, 0.10f);
        b[Puppet.WingL] = b[Puppet.Chest].Then(back, Then(Z(0.12f * MathF.Sin(1.5f * t + 0.8f)), Y(flap)));
        b[Puppet.WingR] = b[Puppet.Chest].Then(back with { X = -back.X }, Then(Z(-0.12f * MathF.Sin(1.5f * t + 0.8f)), Y(-flap)));
        b[Puppet.Loose] = new(b[Puppet.Chest].P, Y(0.7f * t + 1.8f * cast * MathF.Sin(0.9f * t)));
        if (p.Below != Below.Legs)
            Half(p, a, b, t, run, j[Motions.Spin] + 0.4f * twist);
        else
            Tail(b, b[Puppet.Pelvis].Then(new(0, 0.01f, 0.09f), X(-0.75f - 0.5f * run)), 0.20f, t, 0.35f, 0.30f + 0.25f * a.Hurt);
    }

    // where the point of the weapon was a moment ago, for the arc of light behind it: From = a part of the way up the blade
    public static (Vector3 From, Vector3 To) Blade(Puppet p, in Act a, float at, bool left)
    {
        Span<Bone> b = stackalloc Bone[Puppet.Count];
        Human(p, a with { At = at, Last = null }, b);
        ref readonly var hand = ref b[left ? Puppet.Off : Puppet.Tool];
        return (hand.On(new(0, 0.45f * p.Reach, 0)), hand.On(new(0, p.Reach, 0)));
    }

    [MethodImpl(Warm.Hot)]
    private static void Tail(Span<Bone> b, Bone root, float len, float t, float curl, float wag)
    {
        b[Puppet.Tail1] = root.Then(default, Z(wag * MathF.Sin(1.9f * t)));
        b[Puppet.Tail2] = b[Puppet.Tail1].Then(new(0, -len, 0), Then(X(-curl), Z(wag * MathF.Sin(1.9f * t - 0.9f))));
        b[Puppet.Tail3] = b[Puppet.Tail2].Then(new(0, -len, 0), Then(X(-curl), Z(wag * MathF.Sin(1.9f * t - 1.8f))));
    }

    // ways a beast strikes: 0 bites, 1 and 2 claw with one paw, 3 pounces, 4 sweeps round with its tail, 5 roars, 6 stamps with both
    // paws, 7 tears with one paw and then the other, 8 rams with its head down, 9 throws its head from side to side; what it does at
    // rest: 10 shakes itself, 11 sniffs at the ground, 12 looks round, 13 howls, 14 scratches the ground
    public const int BeastWays = 10, Rests = 5;
    private static float Soft(float x) { x = Math.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }

    [MethodImpl(Warm.Hot)]
    private static void Beast(Puppet p, in Act a, Span<Bone> b)
    {
        var t = a.Time + 10 * p.Mood;
        var (s, c) = MathF.SinCos(a.Stride);
        var (run, cast, down) = (a.Run * (1 - a.Down), a.Cast * (1 - a.Down), a.Down);
        var (up, hit) = down > 0.1f ? default : Blow(a.At);
        var way = a.At > 0 ? a.Way : -1;
        var breath = MathF.Sin(1.4f * t);
        Span<float> x = stackalloc float[Feats.Count];
        Feats.Play(down > 0.1f ? null : Feats.Find(Rig.Beast, way), a.At, x);
        if (a.Style % 6 > 2)
            Casting(a.Style, cast, a.Charge, x);
        var other = way >= Feats.First;
        float bite = 0, clawL = 0, clawR = 0, leap = 0, spin = 0, roar = 0, stamp = 0, sniff = 0, shake = 0, look = 0, rise = 0.45f * up - 0.10f * hit, fwd = 0.20f * hit;
        switch (way)
        {
            case 0: bite = hit; break;
            case 1: (clawL, rise) = (up + hit, 0.30f * up); break;
            case 2: (clawR, rise) = (up + hit, 0.30f * up); break;
            case 3: (leap, rise, fwd, bite) = (MathF.Sin(MathF.PI * Soft((a.At - 0.2f) / 0.45f)), 0.35f * MathF.Sin(MathF.PI * Soft((a.At - 0.15f) / 0.3f)), 0.75f * hit, hit); break;
            case 4: (spin, rise, fwd) = (-MathF.Tau * Soft((a.At - 0.15f) / 0.6f), 0, 0); break;
            case 5: (roar, rise, fwd) = (Math.Clamp(MathF.Min(a.At / 0.2f, (1 - a.At) / 0.25f), 0, 1), 0, 0); break;
            case 6: (stamp, rise) = (hit, 0.85f * up); break;
            case 7: (clawL, clawR, rise, fwd) = (Tent(a.At, 0.28f), Tent(a.At, 0.58f), 0.28f * Tent(a.At, 0.42f, 0.4f), 0.35f * Tent(a.At, 0.5f, 0.4f)); break;
            case 8: (sniff, rise, fwd) = (Tent(a.At, 0.42f, 0.36f), -0.16f * up, -0.18f * up + 0.95f * hit); break;
            case 9: (bite, look, rise, fwd) = (Tent(a.At, 0.5f, 0.4f), MathF.Sin(2 * MathF.Tau * a.At), 0, 0.12f * hit); break;
            case 13: (roar, rise, fwd) = (0.8f * Tent(a.At, 0.5f, 0.45f), 0.30f * Tent(a.At, 0.5f, 0.45f), 0); break;
            case 14: (clawR, sniff, rise, fwd) = (0.5f + 0.5f * MathF.Sin(4 * MathF.Tau * a.At), 0.5f * Tent(a.At, 0.5f, 0.45f), 0, 0); break;
            case 10: (shake, rise, fwd) = (MathF.Sin(MathF.PI * a.At), 0, 0); break;
            case 11: (sniff, rise, fwd) = (Math.Clamp(MathF.Min(a.At / 0.25f, (1 - a.At) / 0.25f), 0, 1), 0, 0); break;
            case 12: (look, rise, fwd) = (MathF.Sin(MathF.Tau * a.At), 0, 0); break;
        }
        if (other)
            (up, hit, rise, fwd) = (0, 0, 0, 0);
        (rise, fwd, look, spin, leap, sniff) = (rise + x[Feats.Rise], fwd + x[Feats.Fwd], look + x[Feats.Look], spin + x[Feats.Turn], leap + MathF.Max(0, x[Feats.High]) / 0.55f, sniff + MathF.Max(0, -x[Feats.Nod]));
        // ways to cast: rears up, roars from a crouch, wings wide and head low
        var crouch = 0f;
        var wings = 0f;
        switch (a.Style % 6)
        {
            case > 2: crouch = x[Feats.Curl]; wings = x[Feats.Open]; break;
            case 0: rise += 0.62f * cast; break;
            case 1: (roar, crouch) = (MathF.Max(roar, cast), cast); break;
            default: (wings, crouch, sniff) = (cast, 0.5f * cast, MathF.Max(sniff, 0.55f * cast)); break;
        }
        var reared = MathF.Max(0, rise) / 0.62f;
        rise -= 0.12f * a.Hurt - 0.04f * MathF.Sin(2 * a.Stride) * run;
        crouch = MathF.Max(MathF.Max(crouch, 0.7f * roar), MathF.Min(1, x[Feats.Curl]));
        // hind legs carry it
        var (thL, thR) = (Mix(0.48f, 0.35f + 0.60f * s, run) + 0.15f * crouch, Mix(0.40f, 0.35f - 0.60f * s, run) + 0.15f * crouch);
        var (knL, knR) = (Mix(-0.80f, -0.60f - 0.55f * MathF.Max(0, c), run) - 0.30f * crouch, Mix(-0.72f, -0.60f - 0.55f * MathF.Max(0, -c), run) - 0.30f * crouch);
        (thL, thR, knL, knR) = (thL - 0.9f * leap, thR - 0.8f * leap, knL + 0.4f * leap, knR + 0.4f * leap);
        var stand = MathF.Max(p.Thigh * MathF.Cos(thL) + p.Shin * MathF.Cos(thL + knL), p.Thigh * MathF.Cos(thR) + p.Shin * MathF.Cos(thR + knR)) + 0.05f * run * MathF.Abs(c) + 0.55f * leap;
        var tremble = 0.04f * MathF.Sin(31 * t) * MathF.Max(roar, a.Charge * cast) + 0.16f * shake * MathF.Sin(24 * a.At) + 0.04f * x[Feats.Shake] * MathF.Sin(31 * t);
        b[Puppet.Pelvis] = new(new(0.10f * a.Hurt + x[Feats.Aside], Mix(stand + 0.03f, 0.20f, down), 0.45f - fwd), Then(Then(X(rise), Z(1.45f * down + tremble + 0.10f * a.Hurt + x[Feats.Roll])), Y(spin + 0.25f * (clawL - clawR) * hit)));
        b[Puppet.Chest] = b[Puppet.Pelvis].Then(new(0, 0.02f * breath, -p.Trunk), Then(X(-0.35f * rise - 0.10f * crouch), Y(0.08f * MathF.Sin(0.7f * t) + 0.25f * look)));
        var paws = reared + 0.9f * leap;
        var (auL, auR) = (Mix(-0.12f, -0.65f * s, run) + 1.0f * paws - 0.3f * stamp + 0.15f * crouch, Mix(-0.20f, 0.65f * s, run) + 0.7f * paws - 0.3f * stamp + 0.15f * crouch);
        var (feL, feR) = (Mix(0.14f, -0.45f * MathF.Max(0, -c), run) - 0.9f * paws * (1 - leap), Mix(0.22f, -0.45f * MathF.Max(0, c), run) - 0.7f * paws * (1 - leap));
        // a claw: the paw goes up and out, then rakes across
        (auL, auR) = (auL + (way == 1 ? 1.35f * up + 0.85f * hit : way == 7 ? 1.5f * clawL : 1.35f * x[Feats.Left]), auR + (way == 2 ? 1.35f * up + 0.85f * hit : way == 7 ? 1.5f * clawR : way == 14 ? 0.6f * clawR : 1.35f * x[Feats.Right]));
        (feL, feR) = (feL - (way == 1 ? 0.9f * up : 0.9f * MathF.Max(0, x[Feats.Left])), feR - (way == 2 ? 0.9f * up : 0.9f * MathF.Max(0, x[Feats.Right])));
        b[Puppet.ArmL] = b[Puppet.Chest].Then(new(p.Wide, 0, 0), Then(Z(way == 1 ? 0.65f * up - 0.55f * hit : 0), X(auL - 0.4f * rise)));
        b[Puppet.ArmR] = b[Puppet.Chest].Then(new(-p.Wide, 0, 0), Then(Z(way == 2 ? -0.65f * up + 0.55f * hit : 0), X(auR - 0.4f * rise)));
        b[Puppet.ForeL] = b[Puppet.ArmL].Then(new(0, -p.Upper, 0), X(feL));
        b[Puppet.ForeR] = b[Puppet.ArmR].Then(new(0, -p.Upper, 0), X(feR));
        b[Puppet.LegL] = b[Puppet.Pelvis].Then(new(p.Wide, 0, 0), X(thL - 0.7f * rise));
        b[Puppet.LegR] = b[Puppet.Pelvis].Then(new(-p.Wide, 0, 0), X(thR - 0.7f * rise));
        b[Puppet.ShinL] = b[Puppet.LegL].Then(new(0, -p.Thigh, 0), X(knL));
        b[Puppet.ShinR] = b[Puppet.LegR].Then(new(0, -p.Thigh, 0), X(knR));
        var nod = -0.22f - 0.35f * rise + 0.05f * breath + 0.62f * roar - 0.65f * sniff - 0.35f * bite + 0.35f * a.Hurt + 0.6f * MathF.Max(0, x[Feats.Nod]);
        b[Puppet.Head] = b[Puppet.Chest].Then(new(0, (p.HeadUp > 0.201f ? p.HeadUp : 0.36f) + 0.012f * breath + 0.10f * roar - 0.22f * sniff, -(p.Stance > 0.901f ? p.Stance - 0.5f : 0.40f) - 0.14f * bite), Then(X(nod), Y(0.22f * MathF.Sin(0.6f * t) * (1 - cast) + 0.7f * look + 0.10f * roar * MathF.Sin(23 * t) + 0.5f * shake * MathF.Sin(24 * a.At))));
        b[Puppet.Jaw] = b[Puppet.Head].Then(new(0, -0.085f, -0.01f), X(-(0.16f + 0.07f * breath + 0.45f * MathF.Max(MathF.Max(reared, roar), way is 0 or 3 ? MathF.Max(up, 0.3f * bite) : MathF.Max(hit, x[Feats.Jaw])))));
        var flap = 0.35f * MathF.Sin(1.6f * t) + cast * 0.5f * MathF.Sin(5 * t) + 0.55f * wings + 0.7f * leap + 0.4f * roar;
        b[Puppet.WingL] = b[Puppet.Chest].Then(new(0.10f, 0.16f, 0.22f), Then(Z(0.15f + flap), Y(-0.35f - 0.3f * run + 0.3f * wings)));
        b[Puppet.WingR] = b[Puppet.Chest].Then(new(-0.10f, 0.16f, 0.22f), Then(Z(-0.15f - flap), Y(0.35f + 0.3f * run - 0.3f * wings)));
        Tail(b, b[Puppet.Pelvis].Then(new(0, 0.05f, 0.12f), X(-1.15f - 0.25f * roar)), p.TailLong, t, -0.12f - 0.25f * cast, 0.32f + (way == 4 ? 0.35f : 0) + 0.5f * MathF.Abs(x[Feats.Tail]));
        (b[Puppet.Tool], b[Puppet.Off], b[Puppet.Loose]) = (b[Puppet.Chest], b[Puppet.Chest], b[Puppet.Chest]);
        (b[Puppet.Arm2L], b[Puppet.Arm2R], b[Puppet.Fore2L], b[Puppet.Fore2R]) = (b[Puppet.Chest], b[Puppet.Chest], b[Puppet.Chest], b[Puppet.Chest]);
    }

    // a small animal, once a player: hops along, looks about, puffs itself up, and now and then jumps on the spot because it cannot believe it
    [MethodImpl(Warm.Hot)]
    private static void Critter(Puppet p, in Act a, Span<Bone> b)
    {
        var t = a.Time + 10 * p.Mood;
        var (run, down) = (a.Run * (1 - a.Down), a.Down);
        var walks = p.Thigh < 0.3f && p.Trunk > 0.1f;            // a pig, an otter: they trot. A toad and a bird hop
        var (s, c) = MathF.SinCos(a.Stride);
        var jump = run * (walks ? 0.10f * MathF.Abs(c) : 0.34f * MathF.Abs(c));
        var beat = 0.23f * t % 1;
        if (run < 0.1f && beat < 0.10f)
            jump += 0.26f * MathF.Sin(MathF.PI * beat / 0.10f);     // on the spot
        if (a.At > 0)
            jump += 0.30f * MathF.Sin(MathF.PI * a.At);              // whatever they try to do, a hop comes out
        var puff = MathF.Sin(2.4f * t);
        var fold = 1 - Math.Clamp(jump / 0.28f, 0, 1);              // the legs stretch in the air
        var pitch = run * (walks ? 0.06f * s : 0.30f * s) + 0.45f * a.Hurt;
        var turn = 0.35f * MathF.Sin(0.5f * t) * (1 - run);
        b[Puppet.Pelvis] = new(new(0.05f * a.Hurt * MathF.Sin(30 * t), Mix(p.Hip + jump + 0.012f * puff, 0.55f * p.Hip, down), 0), Then(Then(X(pitch), Z(2.9f * down + 0.05f * MathF.Sin(9 * t) * run)), Y(turn)));
        b[Puppet.Chest] = b[Puppet.Pelvis];
        var bird = p.Trunk < 0.1f;
        var up = bird ? new Vector3(0, 0.66f, -0.06f - 0.05f * run * s) : walks ? new Vector3(0, 0.30f, -p.Trunk - 0.16f) : new Vector3(0, 0.22f, -p.Trunk - 0.02f);
        var peck = bird && run < 0.1f && beat is > 0.45f and < 0.62f ? MathF.Sin(MathF.PI * (beat - 0.45f) / 0.17f) : 0;
        b[Puppet.Head] = b[Puppet.Pelvis].Then(up + new Vector3(0, -0.10f * peck, -0.08f * peck), Then(X(-0.6f * pitch - 0.9f * peck + 0.04f * puff), Y(0.55f * MathF.Sin(0.83f * t + 1) * (1 - run))));
        b[Puppet.Jaw] = b[Puppet.Head].Then(new(0, bird ? 0 : -0.12f, 0), X(-0.10f * MathF.Max(0, puff) - 0.35f * MathF.Max(a.Hurt, a.At > 0 ? 1 : 0)));
        if (walks)
        {
            foreach (var (arm, fore, x, z, way) in new[] { (Puppet.ArmL, Puppet.ForeL, p.Wide, -p.Trunk + 0.06f, 1), (Puppet.ArmR, Puppet.ForeR, -p.Wide, -p.Trunk + 0.06f, -1), (Puppet.LegL, Puppet.ShinL, p.Wide, p.Trunk - 0.04f, -1), (Puppet.LegR, Puppet.ShinR, -p.Wide, p.Trunk - 0.04f, 1) })
            {
                b[arm] = b[Puppet.Pelvis].Then(new(x, -0.02f, z), X(0.75f * way * s * run + 0.05f * way));
                b[fore] = b[arm].Then(new(0, -p.Thigh, 0), X(-0.5f * run * MathF.Max(0, way * c)));
            }
        }
        else
        {
            var toad = !bird;
            foreach (var (leg, shin, k) in new[] { (Puppet.LegL, Puppet.ShinL, 1), (Puppet.LegR, Puppet.ShinR, -1) })
            {
                b[leg] = b[Puppet.Pelvis].Then(toad ? new(k * p.Wide, 0.02f, 0.28f) : new(k * p.Wide, -0.10f, 0.02f), X(toad ? -1.9f * (1 - fold) : -0.5f * (1 - fold)));
                b[shin] = b[leg].Then(toad ? new(0.17f * k, 0.12f, -0.36f) : new(0.01f * k, -0.20f, 0.02f), X(toad ? 1.2f * (1 - fold) : 0.7f * (1 - fold)));
            }
            foreach (var (arm, fore, k) in new[] { (Puppet.ArmL, Puppet.ForeL, 1), (Puppet.ArmR, Puppet.ForeR, -1) })
            {
                b[arm] = b[Puppet.Pelvis].Then(new(0.34f * k, 0.06f, -0.34f), X(0.9f * (1 - fold)));
                b[fore] = b[arm].Then(new(0.10f * k, -0.24f, -0.02f), X(0.5f * (1 - fold)));
            }
        }
        var flap = 1.3f * (1 - fold) * (0.6f + 0.4f * MathF.Sin(34 * t)) + 0.05f * puff;
        b[Puppet.WingL] = b[Puppet.Pelvis].Then(new(0.33f, 0.34f, 0), Z(flap));
        b[Puppet.WingR] = b[Puppet.Pelvis].Then(new(-0.33f, 0.34f, 0), Z(-flap));
        Tail(b, b[Puppet.Pelvis].Then(new(0, 0.10f, 0.60f), X(-1.25f)), 0.26f, t, -0.10f, 0.30f);
        (b[Puppet.Tool], b[Puppet.Off], b[Puppet.Loose]) = (b[Puppet.Pelvis], b[Puppet.Pelvis], b[Puppet.Pelvis]);
        (b[Puppet.Arm2L], b[Puppet.Arm2R], b[Puppet.Fore2L], b[Puppet.Fore2R]) = (b[Puppet.Pelvis], b[Puppet.Pelvis], b[Puppet.Pelvis], b[Puppet.Pelvis]);
    }

    // ways a machine strikes: 0 rams, 1 whirls, 2 comes down on you, 3 throws its arms wide, 4 fires and jolts back
    public const int MachineWays = 5;

    [MethodImpl(Warm.Hot)]
    private static void Machine(Puppet p, in Act a, Span<Bone> b)
    {
        var t = a.Time + 10 * p.Mood;
        var (up, hit) = a.Down > 0.1f ? default : Blow(a.At);
        var (cast, down) = (a.Cast * (1 - a.Down), a.Down);
        Span<float> x = stackalloc float[Feats.Count];
        Feats.Play(down > 0.1f ? null : Feats.Find(Rig.Machine, a.At > 0 ? a.Way : -1), a.At, x);
        if (a.Style % 6 > 2)
            Casting(a.Style, cast, a.Charge, x);
        var way = a.At > 0 && a.Way < 2 * MachineWays ? a.Way % MachineWays : -1;
        var (fwd, high, turn, open, tip) = way switch
        {
            1 => (0f, 0.10f * up, -MathF.Tau * Soft((a.At - 0.15f) / 0.6f), 0.7f * MathF.Max(up, hit), 0f),
            2 => (0.15f * hit, 0.55f * up - 0.35f * hit, 0f, 0.3f * up, 0.25f * up - 0.35f * hit),
            3 => (0f, 0.15f * hit, 0f, -0.35f * up + 1.1f * hit, 0f),
            4 => (0.10f * up - 0.35f * hit, 0f, 0f, 0.2f * hit, -0.15f * up + 0.40f * hit),
            0 => (0.35f * hit - 0.12f * up, 0f, 0f, 0f, 0.20f * up - 0.30f * hit),
            _ => (0f, 0f, 0f, 0f, 0f),
        };
        (fwd, high, turn, open, tip) = (fwd + x[Feats.Fwd], high + x[Feats.High], turn + x[Feats.Turn], open + x[Feats.Open], tip + x[Feats.Rise]);
        // ways to cast: spins up, climbs and opens, hangs still and shakes
        var (fast, wide, still) = (a.Style % 6) switch { > 2 => (0.5f * cast, 0f, 0f), 0 => (cast, 0f, 0f), 1 => (0.4f * cast, cast, 0f), _ => (0.15f * cast, -0.3f * cast, cast) };
        var shiver = 0.05f * MathF.Sin(33 * t) * MathF.Max(MathF.Max(still * (0.4f + a.Charge), a.Hurt), x[Feats.Shake]);
        var core = new Bone(new(shiver + x[Feats.Aside], Mix(p.Hip + 0.07f * MathF.Sin(1.2f * t) * (1 - still) + 0.12f * cast + 0.20f * MathF.Max(0, wide) + high, 0.30f, down), 0.30f * a.Hurt - fwd),
            Then(Then(X(-0.18f * a.Run + 0.10f * MathF.Sin(0.8f * t) * (1 - still) + tip + 0.35f * a.Hurt), Z(0.08f * MathF.Sin(1.1f * t) + 1.1f * down + 0.35f * a.Veer * a.Run + x[Feats.Roll])), Y(turn)));
        for (var i = 0; i < Puppet.Count; ++i)
            b[i] = core;
        b[Puppet.Chest] = core.Then(default, Y(0.35f * t + 2.2f * fast * MathF.Sin(1.1f * t)));
        b[Puppet.Head] = core.Then(default, Y(0.25f * MathF.Sin(0.7f * t)));
        b[Puppet.Loose] = core.Then(default, Then(Y(0.6f * t + 2.0f * fast * MathF.Sin(0.9f * t)), X(0.32f + 0.10f * MathF.Sin(0.5f * t) + 0.5f * wide)));
        b[Puppet.Off] = core.Then(default, Then(Z(0.8f * t), Y(0.9f * t)));
        var reach = 0.55f + 0.25f * MathF.Sin(1.3f * t) + 0.9f * MathF.Max(MathF.Max(fast, still), way is 0 or 2 or 4 ? hit : 0);
        var spread = 0.75f + 0.65f * MathF.Max(open, wide) + MathF.Min(0, 0.5f * MathF.Min(open, wide));
        for (var i = 0; i < 4; ++i)
        {
            var (arm, fore) = i switch { 0 => (Puppet.ArmL, Puppet.ForeL), 1 => (Puppet.ArmR, Puppet.ForeR), 2 => (Puppet.Arm2L, Puppet.Fore2L), _ => (Puppet.Arm2R, Puppet.Fore2R) };
            var (k, z) = (i % 2 == 0 ? 1 : -1, i < 2 ? -0.10f : 0.12f);
            // they do not strike all at once
            b[arm] = core.Then(new(k * p.Wide, 0, z), Then(Z(k * (spread + 0.12f * MathF.Sin(1.1f * t + i))), X((z < 0 ? reach : -0.4f * reach) + (way == 0 && i % 2 == a.Way / MachineWays % 2 ? 0.5f * hit : 0))));
            b[fore] = b[arm].Then(new(0.05f * k, -0.44f, 0), Then(Z(-k * 0.55f * (1 - 0.7f * MathF.Max(0, MathF.Max(open, wide)))), X(0.45f + 0.2f * MathF.Sin(1.7f * t + i))));
        }
    }
}
