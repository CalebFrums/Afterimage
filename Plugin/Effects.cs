using System.Runtime.CompilerServices;
using System.Numerics;

namespace Afterimage;

// The light that belongs to a move: the arc behind a blade, an arrow, the flash at the hands, what gathers there during a cast, the
// lines behind somebody who dashes, the pillar somebody comes back in. All through the figure's own Pen, so it is kept and shown again with it.
public static unsafe partial class Figure
{
    private const int EffectQuads = 96;

    private static uint Shine(Vector3 c, float a) => Paint.Col(c, Math.Clamp(a, 0, 1));

    [MethodImpl(Warm.Hot)]
    private static void Behind(ref Pen pen, in Pose pose, Puppet p, in Act a, in Look look, float metre)
    {
        if (a.Rise > 0)
        {
            // a pillar, wide at first, that thins out
            var (foot, top) = (pose.On(new(0, 0, 0)), pose.On(new(0, 2.6f * p.Tall / 1.8f, 0)));
            var power = MathF.Sin(MathF.PI * MathF.Min(1, a.Rise)) * look.Bright;
            for (var i = 0; i < 3; ++i)
            {
                var half = new Vector2((0.62f - 0.22f * i) * metre * (0.4f + 0.6f * a.Rise), 0);
                var c = Shine(i == 2 ? look.Tone.Light : look.Tone.Mid, (0.16f + 0.10f * i) * power);
                pen.Quad(foot - half, foot + half, top + half, top - half, c, c, c & 0x00FFFFFF, c & 0x00FFFFFF);
            }
        }
        if (a.Dash > 0.05f)
            for (var i = 0; i < 6; ++i)
            {
                var (x, y) = ((Dice.Of(i, 5) - 0.5f) * 0.6f, 0.25f + 0.26f * i * p.Tall / 1.8f);
                var len = (0.7f + 1.3f * Dice.Of(i, (int)(a.Time * 11))) * a.Dash;
                var c = Shine(i % 2 == 0 ? look.Glow.Light : look.Tone.Light, 0.75f * a.Dash * look.Bright);
                pen.Line(pose.On(new(x, y, 0.15f)), pose.On(new(x, y, 0.15f + len)), MathF.Max(1, 0.028f * metre), c, c & 0x00FFFFFF);
            }
    }

    [MethodImpl(Warm.Hot)]
    private static void Before(ref Pen pen, in Pose pose, Puppet p, in Act a, in Look look, ReadOnlySpan<Bone> b, float metre)
    {
        var tint = look.Glow;
        var hot = Vector3.Lerp(tint.Mid, tint.Light, 0.45f);
        if (a.Cast > 0.1f && a.Down < 0.3f && p.Rig != Rig.Critter)
        {
            // it gathers between the hands, before the jaws, in the middle of a machine
            var at = p.Rig switch { Rig.Beast or Rig.Serpent or Rig.Crawler or Rig.Flyer or Rig.Strider => b[p.Mouth.Bone].On(p.Mouth.At), Rig.Idol or Rig.Kraken => b[Puppet.Head].On(new(0, 0.10f, -0.45f)), Rig.Machine => b[Puppet.Pelvis].On(new(0, 0, -0.30f)), _ => a.Style % Motions.Cast.Length is 1 or 6 ? b[Puppet.Tool].On(new(0, p.Arm is Arm.Staff or Arm.Brush ? p.Reach : 0, 0)) : (b[Puppet.ForeL].On(new(0, -p.Fore, 0)) + b[Puppet.ForeR].On(new(0, -p.Fore, 0))) / 2 };
            var r = (0.10f + 0.24f * a.Charge) * (1 - 0.35f * look.Hush) * (1 + 0.12f * MathF.Sin(17 * a.Time)) * metre * MathF.Max(1, p.Tall / 2.2f);
            var q = pose.On(at);
            pen.Glow(q, new(2.1f * r), Shine(tint.Mid, 0.55f * a.Cast * look.Bright));
            pen.Glow(q, new(0.75f * r), Shine(tint.Light, (0.90f - 0.25f * look.Hush) * a.Cast * look.Bright));
        }
        if (p.Rig != Rig.Human || a.Do is not { } move || a.At <= 0 || a.Down > 0.3f)
        {
            // the paw, the tail, the arm of a machine lands
            if (p.Rig is not (Rig.Human or Rig.Critter) && a.At > 0 && a.Way is < Moves.BeastWays or >= Feats.First and < Feats.Rest && a.Down < 0.3f && a.At - Feats.Lands(p.Rig, a.Way) + 0.10f is > 0 and < 0.36f and var gone)
            {
                var f = 1 - gone / 0.36f;
                var at = p.Rig is Rig.Machine or Rig.Idol ? b[Puppet.Pelvis].On(new(0, 0, -0.45f)) : Feats.Limb(p.Rig, a.Way) switch { 1 => b[Puppet.ForeL].On(new(0, -p.Fore, -0.1f)), 2 => b[Puppet.ForeR].On(new(0, -p.Fore, -0.1f)), 3 => b[Puppet.Tail3].On(new(0, -0.3f, 0)), _ => b[p.Mouth.Bone].On(p.Mouth.At * new Vector3(1, 1, 0.8f)) };
                pen.Glow(pose.On(at), new((0.25f + 0.35f * (1 - f)) * metre), Shine(tint.Light, (0.6f - 0.3f * look.Hush) * f * f * look.Bright));
            }
            return;
        }
        // only the blow itself leaves an arc, not the way back
        var strike = Math.Clamp(MathF.Min((a.At - move.From) / 0.05f, (move.Till - a.At) / 0.10f), 0, 1);
        if (move.Blade && p.Reach > 0.12f && strike > 0)
        {
            var both = p.Arm is Arm.Fists or Arm.Daggers or Arm.Twins or Arm.Chakrams or Arm.Claws;
            for (var hand = 0; hand < (both && !float.IsNaN(move.Keys[1].Joints[Motions.Lu]) ? 2 : 1); ++hand)
            {
                const int steps = 9;
                var bone = b[hand == 1 ? Puppet.Off : Puppet.Tool];
                var (f0, t0) = (bone.On(new(0, 0.45f * p.Reach, 0)), bone.On(new(0, p.Reach, 0)));
                var (qf, qt) = (pose.On(f0), pose.On(t0));
                var c0 = 0f;
                for (var k = 1; k <= steps && a.At - 0.013f * k / move.Seconds > 0.02f; ++k)
                {
                    var (f1, t1) = Moves.Blade(p, a, a.At - 0.013f * k / move.Seconds, hand == 1);
                    // slow = no arc
                    var fast = strike * Math.Clamp(((t1 - t0).Length() - 0.04f) / 0.12f, 0, 1);
                    var fade = 1 - k / (steps + 1f);
                    var c1 = fast * fade * fade;
                    if (k == 1)
                        c0 = fast;
                    var (rf, rt) = (pose.On(f1), pose.On(t1));
                    if (c0 + c1 > 0.02f)
                    {
                        pen.Quad(qf, qt, rt, rf, Shine(tint.Mid, 0), Shine(hot, 0.85f * c0 * look.Bright), Shine(tint.Mid, 0.85f * c1 * look.Bright), Shine(tint.Mid, 0));
                        pen.Line(qt, rt, MathF.Max(1, 0.03f * metre), Shine(Vector3.One, 0.95f * c0 * look.Bright), Shine(tint.Light, 0.9f * c1 * look.Bright));
                    }
                    (qf, qt, t0, c0) = (rf, rt, t1, c1);
                }
            }
        }
        // how bright the flash is: it gathers, then it goes off
        var late = (a.At - move.Land) * move.Seconds;
        var flash = late >= 0 ? MathF.Exp(-7 * late) : 0.35f * MathF.Pow(Math.Clamp(a.At / move.Land, 0, 1), 3);
        var (left, right) = (b[Puppet.ForeL].On(new(0, -p.Fore, 0)), b[Puppet.ForeR].On(new(0, -p.Fore, 0)));
        if (move.Shot)
        {
            // an arrow or a bullet, straight ahead from the hand that holds the weapon
            var bow = p.Arm == Arm.Bow;
            var from = bow ? left : b[Puppet.Tool].On(new(0, p.Reach, 0));
            var way = bow ? Vector3.Normalize(left - right + new Vector3(0, 0, -0.001f)) : Vector3.Transform(Vector3.UnitY, b[Puppet.Tool].Q);
            if (bow && late < 0 && a.At > 0.4f * move.Land)
                pen.Line(pose.On(right), pose.On(from + 0.25f * way), MathF.Max(1, 0.03f * metre), Shine(tint.Mid, 0.5f * look.Bright), Shine(tint.Light, 0.95f * look.Bright));
            if (late is >= 0 and < 0.16f)
            {
                var far = 0.5f + 16 * late;
                pen.Line(pose.On(from + way * MathF.Max(0, far - 1.6f)), pose.On(from + way * far), MathF.Max(1.5f, 0.045f * metre), Shine(tint.Mid, 0), Shine(Vector3.One, (1 - late / 0.16f) * look.Bright));
            }
            if (!bow)
                pen.Glow(pose.On(from), new(0.30f * metre * (0.4f + flash)), Shine(hot, (late >= 0 ? 1 : 0) * MathF.Exp(-16 * MathF.Max(0, late)) * look.Bright));
            return;
        }
        if (move.Flash == 0 || flash < 0.02f)
            return;
        var place = move.Flash == 3 ? b[Puppet.Chest].On(new(0, 0.45f * p.Trunk, 0)) : move == Motions.Reach || move == Motions.Sweep ? left : p.Arm is Arm.Staff or Arm.Brush && move.Flash == 1 ? b[Puppet.Tool].On(new(0, p.Reach, 0)) : (left + right) / 2;
        var spot = pose.On(place);
        var size = (move.Flash == 3 ? 0.85f : 0.42f) * (1 - 0.45f * look.Hush) * metre * (late >= 0 ? 0.7f + 2.2f * MathF.Min(0.35f, late) : 0.5f);
        var shade = move.Flash == 2 ? new Vector3(0.40f, 1, 0.60f) : hot;
        pen.Glow(spot, new(1.6f * size), Shine(move.Flash == 2 ? new(0.10f, 0.75f, 0.35f) : tint.Mid, 0.55f * flash * look.Bright));
        pen.Glow(spot, new(0.55f * size), Shine(shade, 0.95f * flash * look.Bright));
        if (late >= 0 && move.Flash != 1 && look.Hush < 0.5f)
        {
            // a ring that opens on the floor
            var (r, c) = (0.35f + 2.4f * late, Shine(shade, 0.8f * flash * look.Bright));
            var was = pose.On(new(0, 0.02f, r));
            for (var i = 1; i <= 20; ++i)
            {
                var (sin, cos) = MathF.SinCos(MathF.Tau * i / 20);
                var q = pose.On(new(r * sin, 0.02f, r * cos));
                pen.Line(was, q, MathF.Max(1, 0.025f * metre), c, c);
                was = q;
            }
        }
    }
}
