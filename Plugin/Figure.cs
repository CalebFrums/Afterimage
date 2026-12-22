using System.Numerics;
using System.Runtime.CompilerServices;
using Dalamud.Bindings.ImGui;

namespace Afterimage;

// Draws a puppet as a hologram of a cyborg: a burning outline around the whole of it, then its plates from far to near, black with
// hard light on them, neon in the seams, a line of light that runs down it, and now and then its picture tears. Straight from
// numbers to triangles, a few hundredths of a millisecond each.
public static unsafe partial class Figure
{
    public struct Look
    {
        public Ramp Tone, Glow;     // the body, and what shines on it
        public float Bright;        // 0..1
        public float Grains;        // share of the grains
        public float Rim;           // the outline, in pixels
        public bool Simple;         // not of your party: no inner lines
        public float Key;           // a dark line around the outline, so that one body stands clear of the next
        public bool Bare;           // empty hands: whatever weapon it has is not drawn
        public float Hush;          // 0 = as bright as it likes, up to 1 = there is danger on the floor: the light of a move steps back
        public float Glitch;        // 0 = whole, else how badly the picture is torn right now
    }

    // one strip of cloth
    private struct Strip { public Vector2 A, B, C, D; public float Deep, Light; }

    // pose = where the feet are, size = one metre
    [SkipLocalsInit, MethodImpl(Warm.Hot)]
    public static void Draw(ref Paint p, in Pose pose, Puppet puppet, Act act, in Look look)
    {
        const int bones = Puppet.Count;
        Span<Bone> b = stackalloc Bone[bones];
        Moves.Set(puppet, act, b);
        pose.On(new(0, 1, 0), out var metre);       // pixels a metre
        var tall = metre * puppet.Tall;
        var foot = pose.On(default);
        var (tone, glow, bright, rimWide) = (look.Tone, look.Glow, look.Bright, look.Rim);
        var lines = !look.Simple && tall > 75;
        var little = tall < 56;                     // as small as the players on the radar: only what still shows is drawn
        var least = little ? 3.2f : tall < 95 ? 2.2f : 0.04f; // edges shorter than that (squared) nobody sees
        var lamp = Vector3.Normalize(new(-0.55f, 0.75f, -0.38f));

        // everything on the screen; a torn picture: some strips of it jump aside
        var points = puppet.Points;
        Span<Vector2> at = points.Length <= 2400 ? stackalloc Vector2[points.Length] : new Vector2[points.Length];
        var torn = look.Glitch > 0;
        var roll = (int)(act.Time * 19);
        var slice = MathF.Max(3, tall / 9);
        var jump = look.Glitch * 0.55f;
        float Tear(float y)
        {
            var row = (int)MathF.Floor((foot.Y - y) / slice);
            var luck = Dice.Of(row, roll);
            return luck < 0.62f ? 0 : (luck - 0.81f) * 1.9f * jump * tall;
        }
        // which faces look at you, and how the light falls on them
        var (parts, faces) = (puppet.Parts, puppet.Faces);
        Span<float> lit = faces.Length <= 2400 ? stackalloc float[faces.Length] : new float[faces.Length]; // -1 = turned away
        Span<Matrix4x4> seen = stackalloc Matrix4x4[bones];
        var known = 0u;
        Span<(float Deep, int What)> order = stackalloc (float, int)[parts.Length + 2 * puppet.Cloths.Length];
        var used = 0;
        var one = 1 / pose.Size;
        var tiny = tall < 110 ? (look.Simple ? 2.4f : little ? 2.6f : 1.7f) / metre : 0;  // a part smaller than a point or two is not drawn at all
        for (var n = 0; n < parts.Length; ++n)
        {
            ref readonly var part = ref parts[n];
            if (part.Size < tiny || look.Bare && part.Bone is Puppet.Tool or Puppet.Off && puppet.Rig == Rig.Human)
                continue;
            if ((known >> part.Bone & 1) == 0)
                (seen[part.Bone], known) = (pose.Seen(b[part.Bone]), known | 1u << part.Bone);
            ref readonly var m = ref seen[part.Bone];
            order[used++] = (Vector3.Transform(part.Middle, m).Z, n);
            for (var i = part.P0; i < part.P1; ++i)
                at[i] = pose.Flat(Vector3.Transform(points[i], m));
            for (var f = part.F0; f < part.F1; ++f)
            {
                ref readonly var face = ref faces[f];
                if (face.Normal == default)
                {
                    lit[f] = 0.42f * face.Light;
                    continue;
                }
                var (q0, q1, q2) = (at[puppet.Index[face.I0]], at[puppet.Index[face.I0 + 1]], at[puppet.Index[face.I0 + 2]]);
                var area = (q1.X - q0.X) * (q2.Y - q0.Y) - (q1.Y - q0.Y) * (q2.X - q0.X);
                if (face.N > 3)
                {
                    var q3 = at[puppet.Index[face.I0 + 3]];
                    area += (q2.X - q0.X) * (q3.Y - q0.Y) - (q2.Y - q0.Y) * (q3.X - q0.X);
                }
                if (area <= 0)
                {
                    lit[f] = -1;
                    continue;
                }
                var turned = Vector3.TransformNormal(face.Normal, m) * one;
                var (key, side) = (MathF.Max(0, Vector3.Dot(turned, lamp)), MathF.Max(0, 1 + turned.Z));
                lit[f] = face.Light * (0.05f + 0.62f * key * key + 0.30f * side * side + (key > 0.93f ? 0.35f : 0));
            }
        }
        // from here on 'order' holds the parts that are drawn
        var solid = used;
        if (torn)
            for (var i = 0; i < at.Length; ++i)
                at[i].X += Tear(at[i].Y);

        // cloth: a strip hangs from a ring at the top to a ring at the bottom and is late when the body moves
        var strips = 0;
        foreach (var c in puppet.Cloths)
            strips += c.Strips;
        Span<Strip> cloth = stackalloc Strip[Math.Max(1, strips)];
        Span<(float Near, float Far, int From, int To)> cloths = stackalloc (float, float, int, int)[Math.Max(1, puppet.Cloths.Length)];
        strips = 0;
        for (var m = 0; m < puppet.Cloths.Length; ++m)
        {
            var c = puppet.Cloths[m];
            var bone = b[c.Bone];
            // cloth falls down, whichever way the body leans; a stiff one keeps to the body
            var q = act.Down > 0.5f ? bone.Q : Quaternion.Slerp(Quaternion.CreateFromAxisAngle(Vector3.UnitY, Yaw(bone.Q)), bone.Q, 0.35f + 0.65f * c.Stiff);
            var from = strips;
            var (near, far, nears, fars) = (0f, 0f, 0, 0);
            for (var i = 0; i < c.Strips; ++i, ++strips)
            {
                Vector3 Top(float s) { var (sin, cos) = MathF.SinCos(MathF.Tau * s); return bone.P + Vector3.Transform(new(c.R0 * sin, c.Y0, -c.R0 * cos), q); }
                Vector3 Low(float s, int j)
                {
                    var (sin, cos) = MathF.SinCos(MathF.Tau * s);
                    var loose = (1 - c.Stiff) * (c.Y0 - c.Y1);
                    var wave = 0.045f * MathF.Sin(2.3f * act.Time + 1.7f * j) + act.Run * 0.05f * MathF.Sin(9 * act.Time + 1.3f * j) + act.Cast * 0.06f * MathF.Sin(6 * act.Time + 2.1f * j);
                    var y = c.Y1 + (c.Y0 - c.Y1) * c.Torn * Dice.Of(j, m + c.Strips) + loose * (0.30f * act.Run + 0.10f * act.Cast);
                    var r = c.R1 * (1 + 0.12f * act.Cast) + loose * wave;
                    return bone.P + Vector3.Transform(new(r * sin, y, -r * cos + loose * 0.55f * act.Run), q);
                }
                var (s0, s1) = (c.From + (c.To - c.From) * i / c.Strips, c.From + (c.To - c.From) * (i + 1) / c.Strips);
                var (t0, t1, l0, l1) = (Top(s0), Top(s1), Low(s0, i), Low(s1, i + 1));
                l0.Y = MathF.Max(0.01f, l0.Y);
                l1.Y = MathF.Max(0.01f, l1.Y);
                var side = pose.Turned(Vector3.Transform(new(MathF.Sin(MathF.PI * (s0 + s1)), 0, -MathF.Cos(MathF.PI * (s0 + s1))), q));
                ref var z = ref cloth[strips];
                (z.A, z.B, z.C, z.D) = (pose.On(t0), pose.On(t1), pose.On(l1), pose.On(l0));
                if (torn)
                    (z.A.X, z.B.X, z.C.X, z.D.X) = (z.A.X + Tear(z.A.Y), z.B.X + Tear(z.B.Y), z.C.X + Tear(z.C.Y), z.D.X + Tear(z.D.Y));
                (z.Deep, z.Light) = (side.Z, 0.15f + 0.65f * MathF.Max(0, Vector3.Dot(side, lamp)) + (i % 2 == 0 ? 0.12f : 0));
                var deep = pose.Deep((t0 + t1 + l0 + l1) * 0.25f);
                if (side.Z > 0) (far, fars) = (far + deep, fars + 1); else (near, nears) = (near + deep, nears + 1);
            }
            cloths[m] = (nears > 0 ? near / nears - 0.03f * pose.Size : 1e9f, fars > 0 ? far / fars + 0.06f * pose.Size : 1e9f, from, strips);
        }

        // 1. the outline: every edge between a face that looks at you and one that does not, too wide, in the colour that burns
        var rim = Paint.Col(Vector3.Lerp(tone.Mid, tone.Light, 0.40f) * bright, 0.97f);
        var inner = Paint.Col(tone.Mid * (0.75f * bright), 0.55f);
        var neon = Paint.Col(Vector3.Lerp(glow.Mid, glow.Light, 0.65f) * bright, 1);
        var halo = Paint.Col(tone.Mid, 0.11f * bright);
        [MethodImpl(Warm.Hot)]
        void Rims(ref Pen pen, Span<Vector2> at, Span<float> lit, Span<(float Deep, int What)> drawn, Span<Strip> cloth, Vector2 off, float wide, uint col)
        {
            foreach (ref readonly var s in cloth)
            {
                pen.Line(s.A + off, s.D + off, wide, col, col, least);
                pen.Line(s.B + off, s.C + off, wide, col, col, least);
                pen.Line(s.D + off, s.C + off, wide, col, col, least);
            }
            foreach (var (_, n) in drawn)
            {
                ref readonly var part = ref puppet.Parts[n];
                for (var e = part.E0; e < part.E1; ++e)
                {
                    ref readonly var x = ref puppet.Edges[e];
                    if (x.G < 0 || lit[x.F] < 0 != lit[x.G] < 0)
                        pen.Line(at[x.A] + off, at[x.B] + off, wide, col, col, least);
                }
            }
        }
        var bloom = tall > 90 && !look.Simple;
        var share = tall < 48 ? 0 : look.Grains;
        var grains = share <= 0 ? 0 : (int)(puppet.Grains.Length * share) + parts.Length;
        var quads = (1 + (look.Key > 0 ? 1 : 0) + (bloom ? 1 : 0) + (torn ? 2 : 0)) * (puppet.Edges.Length / 2 + 3 * strips) + puppet.Edges.Length + 3 * strips + grains + EffectQuads;
        var pen = new Pen(p, 4 * quads + puppet.Index.Length, 6 * quads + 3 * puppet.Index.Length);
        if (!look.Simple)
            Behind(ref pen, pose, puppet, act, look, metre);
        if (look.Key > 0)
            Rims(ref pen, at, lit, order[..solid], cloth[..strips], default, 2 * rimWide + 3.4f, Paint.Col(Vector3.Zero, 0.85f * look.Key));
        if (torn)
        {
            // its colours come apart
            var apart = new Vector2(MathF.Max(1.5f, 0.045f * tall * look.Glitch), 0);
            Rims(ref pen, at, lit, order[..solid], cloth[..strips], -apart, 2 * rimWide, 0xB01E0AFF);
            Rims(ref pen, at, lit, order[..solid], cloth[..strips], apart, 2 * rimWide, 0xB0F0D800);
        }
        if (bloom)
            Rims(ref pen, at, lit, order[..solid], cloth[..strips], default, 5.5f * rimWide, halo);
        Rims(ref pen, at, lit, order[..solid], cloth[..strips], default, 2 * rimWide, rim);

        // 2. the parts, the far ones first
        for (var i = 0; i < puppet.Cloths.Length; ++i)
        {
            if (cloths[i].Near < 1e8f) order[used++] = (cloths[i].Near, parts.Length + 2 * i);
            if (cloths[i].Far < 1e8f) order[used++] = (cloths[i].Far, parts.Length + 2 * i + 1);
        }
        for (var i = 1; i < used; ++i)
        {
            var x = order[i];
            var j = i;
            for (; j > 0 && order[j - 1].Deep < x.Deep; --j)
                order[j] = order[j - 1];
            order[j] = x;
        }
        // a line of light runs down the body every few seconds
        var scan = foot.Y - tall * (1.25f - 1.6f * ((0.23f * act.Time) % 1));
        var small = Math.Clamp((80 - tall) / 45, 0, 1);   // so small that no seam is seen any more: then the plates themselves shine
        var (dark, steel) = (Vector3.Lerp(tone.Dark * 0.22f, tone.Mid * 0.38f, small), Vector3.Lerp(tone.Mid, new(0.75f, 0.80f, 0.85f), 0.45f));
        for (var k = 0; k < used; ++k)
        {
            var what = order[k].What;
            if (what >= parts.Length)
            {
                var m = (what - parts.Length) / 2;
                var (_, _, from, to) = cloths[m];
                var back = (what - parts.Length) % 2 == 1;
                for (var i = from; i < to; ++i)
                {
                    ref readonly var s = ref cloth[i];
                    if (s.Deep > 0 != back)
                        continue;
                    var top = Vector3.Lerp(dark, tone.Mid, (back ? 0.10f : 0.46f) * s.Light) * bright;
                    var (ct, cl) = (Paint.Col(top, 0.97f), Paint.Col(Vector3.Lerp(dark, tone.Mid, (back ? 0.04f : 0.20f) * s.Light) * bright, 0.95f));
                    pen.Quad(s.A, s.B, s.C, s.D, ct, ct, cl, cl);
                    if (lines && !back)
                        pen.Line(s.B, s.C, 1, 0x00FFFFFF & inner, inner);
                    if (puppet.Cloths[m].Hem && !look.Simple)
                        pen.Line(s.D, s.C, MathF.Max(1, 0.8f * rimWide), neon, neon);
                }
                continue;
            }
            ref readonly var part = ref parts[what];
            for (var f = part.F0; f < part.F1; ++f)
            {
                var l = lit[f];
                if (l < 0)
                    continue;
                ref readonly var face = ref faces[f];
                var index = puppet.Index.AsSpan(face.I0, face.N);
                Vector3 low, high;
                switch (face.Tone)
                {
                    case Tone.Neon:
                        (low, high) = (glow.Mid * (0.55f + 0.45f * MathF.Min(1, face.Light)), Vector3.Lerp(glow.Light, Vector3.One, 0.25f * MathF.Min(2, face.Light)));
                        break;
                    case Tone.Suit:
                        (low, high) = (dark * 0.6f, Vector3.Lerp(dark, tone.Mid, 0.20f * l));
                        break;
                    case Tone.Chrome:
                        (low, high) = (Vector3.Lerp(dark, steel, 0.35f * l), Vector3.Lerp(dark, steel, MathF.Min(1, 1.05f * l)));
                        break;
                    default:
                        (low, high) = (Vector3.Lerp(dark, tone.Mid, 0.30f * l), Vector3.Lerp(dark, Vector3.Lerp(tone.Mid, tone.Light, 0.35f * small), MathF.Min(1, 0.95f * l)));
                        break;
                }
                pen.Face(at, index, Paint.Col(low * bright, 0.98f), Paint.Col(high * bright, 0.98f));
            }
            // plate edges, and the light in the seams
            for (var e = part.E0; e < part.E1; ++e)
            {
                ref readonly var x = ref puppet.Edges[e];
                var (first, second) = (lit[x.F] >= 0, x.G >= 0 && lit[x.G] >= 0);
                if (x.Seam && (first || second))
                {
                    if (bloom)
                        pen.Line(at[x.A], at[x.B], 4.5f * rimWide, neon & 0x00FFFFFF | 0x26000000, neon & 0x00FFFFFF | 0x26000000, least);
                    pen.Line(at[x.A], at[x.B], MathF.Max(1, 1.05f * rimWide), neon, neon, least);
                }
                else if (lines && first && second)
                    pen.Line(at[x.A], at[x.B], 1, inner, inner);
            }
            // grains in rows, the way an old screen shows a picture
            var (g0, g1) = (puppet.GrainAt[what], puppet.GrainAt[what + 1]);
            g1 = g0 + (int)MathF.Ceiling((g1 - g0) * share);
            if (g1 <= g0 || share <= 0)
                continue;
            ref readonly var on = ref seen[part.Bone];
            var unit = MathF.Max(1, 0.0065f * metre);
            foreach (ref readonly var g in puppet.Grains.AsSpan(g0, g1 - g0))
            {
                var side = 1f;
                if (g.Look != default)
                {
                    var face = Vector3.TransformNormal(g.Look, on) * one;
                    if (face.Z > -0.05f)
                        continue;
                    side = 1 + face.Z;
                }
                var q = pose.Flat(Vector3.Transform(g.At, on));
                if (torn)
                    q.X += Tear(q.Y);
                var near = MathF.Max(0, 1 - MathF.Abs(q.Y - scan) / (0.07f * tall));
                var c = (g.Neon ? glow : tone).At(g.Light * bright * (0.30f + 0.45f * side) + 0.7f * near);
                q.Y = MathF.Round(q.Y / 3) * 3;
                var half = unit * (0.6f + 1.6f * g.Size);
                pen.Quad(new(q.X - half, q.Y - unit), new(q.X + half, q.Y - unit), new(q.X + half, q.Y), new(q.X - half, q.Y), c, c, c, c);
            }
        }
        if (!look.Simple)
            Before(ref pen, pose, puppet, act, look, b, metre);
        pen.Dispose();
    }

    // which way something is turned, without its lean
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float Yaw(Quaternion q)
    {
        var f = Vector3.Transform(Vector3.UnitZ, q);
        return MathF.Atan2(f.X, f.Z);
    }
}
