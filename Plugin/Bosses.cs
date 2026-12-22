using System.Numerics;

namespace Afterimage;

// The bosses: a table of models that differ in what they are, not only in their colours. Fiends.cs has those with two arms,
// Monsters.cs everything else; here are the table, the parts they share and the heads. All of them are made up, none is taken from a
// game. A pull deals every boss one of them, built from a few hundred points when it is needed and never kept.
public static partial class Wardrobe
{
    public sealed record Boss(string Name, Shed Shed, Action<Smith> Build);

    public static readonly Boss[] Bosses =
    [
        // on two legs, or without any
        new("fallen fiend", Shed.Embers, Fiend), new("minotaur", Shed.Dust, Minotaur), new("jackal guard", Shed.Dust, Jackal), new("stag lord", Shed.Feathers, StagLord), new("crow cloak", Shed.Feathers, Crow),
        new("lich king", Shed.Embers, Lich), new("plague doctor", Shed.Drops, Plague), new("jester", Shed.Embers, Jester), new("witch", Shed.Embers, Witch), new("high priestess", Shed.Embers, Priestess),
        new("oni", Shed.Dust, Oni), new("valkyrie", Shed.Feathers, Valkyrie), new("executioner", Shed.Dust, Executioner), new("tower knight", Shed.Bolts, TowerKnight), new("warlord", Shed.Embers, Warlord),
        new("golem", Shed.Dust, Golem), new("puppet", Shed.Dust, Marionette), new("mantis knight", Shed.Drops, MantisKnight), new("deep diver", Shed.Drops, Diver), new("thunder drummer", Shed.Embers, Drummer),
        new("sword dancer", Shed.Embers, Swords), new("gun commander", Shed.Bolts, Commander), new("reaper", Shed.Embers, Reaper), new("six wings", Shed.Feathers, SixWings), new("demon", Shed.Embers, Demon),
        new("three faces", Shed.Embers, ThreeFaces), new("scarecrow", Shed.Feathers, Scarecrow), new("broadcaster", Shed.Bolts, Broadcaster), new("furnace brute", Shed.Embers, Furnace), new("frost queen", Shed.Drops, FrostQueen),
        new("drill engineer", Shed.Bolts, Driller), new("coffin bearer", Shed.Dust, CoffinBearer), new("lamia", Shed.Drops, Lamia), new("spider lady", Shed.Drops, SpiderLady), new("centaur", Shed.Dust, Centaur),
        new("bone giant", Shed.Dust, BoneGiant), new("bell monk", Shed.Dust, BellMonk), new("shark raider", Shed.Drops, SharkRaider), new("hare duelist", Shed.Feathers, Hare), new("lion king", Shed.Embers, LionKing),
        // on four
        new("war hound", Shed.Embers, Beast), new("three-headed hound", Shed.Embers, ThreeHeads), new("unicorn", Shed.Feathers, Unicorn), new("boar", Shed.Dust, Boar), new("bull", Shed.Dust, Bull),
        new("lion", Shed.Dust, Lion), new("panther", Shed.Dust, Panther), new("bear", Shed.Dust, Bear), new("great stag", Shed.Feathers, Stag), new("crocodile", Shed.Drops, Crocodile),
        new("tortoise", Shed.Dust, Tortoise), new("rhino", Shed.Dust, Rhino), new("chimera", Shed.Embers, Chimera), new("mammoth", Shed.Dust, Mammoth), new("many-tailed fox", Shed.Embers, Fox),
        new("dragon", Shed.Embers, Dragon), new("ram", Shed.Dust, Ram), new("porcupine", Shed.Dust, Porcupine),
        // without feet
        new("cobra", Shed.Drops, Cobra), new("sea serpent", Shed.Drops, SeaSerpent), new("horned wyrm", Shed.Embers, Wyrm), new("centipede", Shed.Drops, Centipede), new("storm eel", Shed.Drops, Eel),
        new("bone snake", Shed.Dust, BoneSnake), new("hydra", Shed.Drops, Hydra), new("sand worm", Shed.Dust, SandWorm),
        // on many
        new("spider", Shed.Drops, Spider), new("scorpion", Shed.Drops, Scorpion), new("crab", Shed.Drops, Crab), new("beetle", Shed.Dust, Beetle), new("mantis", Shed.Drops, Mantis), new("ant queen", Shed.Drops, Ant),
        new("tick", Shed.Drops, Tick), new("walking tank", Shed.Bolts, Tank), new("hermit", Shed.Dust, Hermit), new("lobster", Shed.Drops, Lobster), new("harvester", Shed.Bolts, Harvester),
        // in the air
        new("wyvern", Shed.Embers, Wyvern), new("bat", Shed.Dust, Bat), new("phoenix", Shed.Feathers, Phoenix), new("harpy", Shed.Feathers, Harpy), new("moth", Shed.Dust, Moth), new("manta", Shed.Drops, Manta),
        new("wasp", Shed.Drops, Wasp), new("winged eye", Shed.Drops, WingedEye), new("gargoyle", Shed.Dust, Gargoyle), new("griffin", Shed.Feathers, Griffin), new("owl", Shed.Feathers, Owl), new("dragonfly", Shed.Drops, Dragonfly), new("gunship", Shed.Bolts, Gunship),
        // a face and two hands
        new("stone face", Shed.Dust, StoneFace), new("great skull", Shed.Embers, GreatSkull), new("two-faced mask", Shed.Embers, TwoFaced), new("pharaoh", Shed.Dust, Pharaoh), new("war mask", Shed.Embers, WarMask), new("moon face", Shed.Drops, MoonFace), new("screen face", Shed.Bolts, ScreenFace),
        // machines, and things that should not move
        new("core", Shed.Bolts, Machine), new("obelisk", Shed.Dust, Obelisk), new("clock", Shed.Bolts, Clock), new("bell", Shed.Dust, Bell), new("gyroscope", Shed.Bolts, Gyroscope), new("living sword", Shed.Embers, LivingSword), new("lantern", Shed.Embers, Lantern),
        new("star", Shed.Embers, Star), new("mirror", Shed.Drops, Mirror), new("gate", Shed.Embers, Gate), new("satellite", Shed.Bolts, Satellite), new("drill", Shed.Bolts, Drill), new("sarcophagus", Shed.Dust, Sarcophagus),
        // with too many arms
        new("squid", Shed.Drops, Squid), new("jellyfish", Shed.Drops, Jellyfish), new("snapping plant", Shed.Drops, Snapper), new("blood rose", Shed.Feathers, Rose), new("old tree", Shed.Feathers, Tree), new("ooze", Shed.Drops, Ooze), new("urchin", Shed.Dust, Urchin), new("brain", Shed.Drops, Brain),
        // on two, the other way round
        new("raptor", Shed.Dust, Raptor), new("tyrant", Shed.Dust, Tyrant), new("terror bird", Shed.Feathers, TerrorBird), new("gun walker", Shed.Bolts, GunWalker), new("walking furnace", Shed.Embers, Boiler), new("siege walker", Shed.Bolts, Siege),
    ];

    // one of the bosses; which = its place in the table, or any
    public static Puppet Foe(uint seed, int grains, int which = -1)
    {
        var r = new Smith(seed ^ 0x5A17);
        var boss = Bosses[which < 0 ? r.Pick(Bosses.Length) : which % Bosses.Length];
        r.P.Tall = 1.9f;
        boss.Build(r);
        r.Place = null;
        (r.P.Model, r.P.Shed, r.P.Mood) = (boss.Name, boss.Shed, r.Dice.Next());
        r.Made.Insert(0, boss.Name);
        var p = r.Done(grains, seed);
        (p.Fit, p.Mouth) = (Fits(p), Mouth(p));
        return p;
    }

    // small ones that come with a boss
    private static readonly Action<Smith>[] _small = [Beast, Machine, Beast, Machine, Spider, Bat, Wasp, Raptor, Jellyfish, Ant, Panther, Cobra, Beetle, Manta, Lantern, LivingSword];
    public static Puppet Add(uint seed, int grains)
    {
        var r = new Smith(seed ^ 0x0ADD);
        r.P.Tall = 1.9f;
        _small[r.Pick(_small.Length)](r);
        r.P.Mood = r.Dice.Next();
        var p = r.Done(grains, seed);
        (p.Fit, p.Mouth) = (Fits(p), Mouth(p));
        return p;
    }

    // how much of the picture it hides, standing still: the broad ones are drawn a little smaller, the thin ones a little larger. In
    // squares of 5 cm, seen from the front and a little from above, as on the radar
    public const float Broad = 1.35f;                                  // square metres
    // before the jaws, or before the head, or before the chest where there is neither
    private static (int Bone, Vector3 At) Mouth(Puppet p)
    {
        foreach (var bone in (ReadOnlySpan<int>)[Puppet.Jaw, Puppet.Head, Puppet.Chest])
        {
            var (low, high, front, any) = (9f, -9f, 0f, false);
            foreach (var x in p.Parts)
            {
                if (x.Bone != bone) continue;
                any = true;
                foreach (var q in p.Points.AsSpan(x.P0, x.P1 - x.P0)) (low, high, front) = (MathF.Min(low, q.Y), MathF.Max(high, q.Y), MathF.Min(front, q.Z));
            }
            if (any)
                return (bone, bone == Puppet.Jaw ? new(0, 0, -0.32f) : new(0, (low + high) / 2, front - 0.06f));
        }
        return (Puppet.Chest, new(0, 0, -0.32f));
    }

    private static float Fits(Puppet p)
    {
        var hides = Hides(p);
        return hides <= 0 ? 1 : Math.Clamp(MathF.Sqrt(Broad / hides), 0.62f, 1);
    }

    public static float Hides(Puppet p)
    {
        const int side = 96;
        const float cell = 0.05f;
        Span<bool> hit = stackalloc bool[side * side];
        hit.Clear();
        Span<Bone> b = stackalloc Bone[Puppet.Count];
        Moves.Set(p, new Act { Time = 1.3f }, b);
        var (sin, cos) = MathF.SinCos(0.5f);
        Span<Vector2> at = stackalloc Vector2[32];
        foreach (var part in p.Parts)
            for (var f = part.F0; f < part.F1; ++f)
            {
                var n = Math.Min(32, p.Faces[f].N);
                var (lo, hi) = (new Vector2(1e9f), new Vector2(-1e9f));
                for (var i = 0; i < n; ++i)
                {
                    var v = b[part.Bone].On(p.Points[p.Index[p.Faces[f].I0 + i]]);
                    at[i] = new Vector2(v.X, v.Y * cos - v.Z * sin) / cell + new Vector2(side / 2, side / 3);
                    (lo, hi) = (Vector2.Min(lo, at[i]), Vector2.Max(hi, at[i]));
                }
                for (var y = Math.Max(0, (int)lo.Y); y <= Math.Min(side - 1, (int)hi.Y); ++y)
                    for (var x = Math.Max(0, (int)lo.X); x <= Math.Min(side - 1, (int)hi.X); ++x)
                    {
                        if (hit[y * side + x])
                            continue;
                        var c = new Vector2(x + 0.5f, y + 0.5f);
                        var inside = false;
                        for (int i = 0, j = n - 1; i < n; j = i++)
                            if (at[i].Y > c.Y != at[j].Y > c.Y && c.X < (at[j].X - at[i].X) * (c.Y - at[i].Y) / (at[j].Y - at[i].Y) + at[i].X)
                                inside = !inside;
                        hit[y * side + x] = inside;
                    }
            }
        var all = 0;
        foreach (var x in hit)
            all += x ? 1 : 0;
        return all * cell * cell;
    }

    // ---------------------------------------------------------------- parts they share
    private static readonly Quaternion Lie = Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI / 2);    // rings stacked along the back
    private static Quaternion Turned(float x, float y = 0, float z = 0) => Quaternion.CreateFromYawPitchRoll(y, x, z);

    // a body along the ground; the ridge of the cut is its back
    private static void Log(Smith r, int bone, Vector2[] cut, Tone tone, float light, int seams, int bands, params (float Z, float Y, float W, float H)[] rings)
        => r.Tube(bone, cut, [.. rings.Select(q => (V(0, q.Y, q.Z), q.W, q.H))], tone, light, seams, bands, Lie);

    // from a to b in the middle of the body: a neck
    private static void Neck(Smith r, int bone, Vector3 a, Vector3 b, float wa, float ha, float wb, float hb, Tone tone = Tone.Suit, float light = 1.1f, int seams = 0, int bands = 0)
        => r.Tube(bone, Smith.Limb, [(a, wa, ha), ((a + b) / 2, 0.45f * (wa + wb), 0.45f * (ha + hb)), (b, wb, hb)], tone, light, seams, bands, Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.Atan2(b.Z - a.Z, b.Y - a.Y)));

    // a pair of horns, or one, along a line to its point
    private static void Horns(Smith r, int bone, float thick, Tone tone, float light, params Vector3[] line)
    {
        for (var i = 0; i + 1 < line.Length; ++i)
            r.Both(bone, bone, line[i], line[i + 1], thick * (1 - i / (line.Length - 1f)), MathF.Max(0.002f, thick * (1 - (i + 1) / (line.Length - 1f))), tone, light);
    }

    private static void Spike(Smith r, int bone, float thick, Tone tone, float light, params Vector3[] line)
    {
        for (var i = 0; i + 1 < line.Length; ++i)
            r.B(bone, line[i], line[i + 1], thick * (1 - i / (line.Length - 1f)), MathF.Max(0.002f, thick * (1 - (i + 1) / (line.Length - 1f))), tone, light);
    }

    // a wheel, a halo, a saw: every so many of its pieces shines and reaches farther
    private static void Wheel(Smith r, int bone, Vector3 at, float r0, float r1, int n, float gap, int every, float spike, Tone lit = Tone.Neon, Tone rest = Tone.Chrome, bool flat = false, float light = 1.3f)
    {
        for (var i = 0; i < n; ++i)
        {
            var ((s0, c0), (s1, c1)) = (MathF.SinCos(MathF.Tau * i / n), MathF.SinCos(MathF.Tau * (i + 1 - gap) / n));
            var big = i % every == 0;
            Vector3 P(float far, float s, float c) => at + (flat ? V(far * s, 0, far * c) : V(far * s, far * c));
            r.F(bone, big ? lit : rest, light, 0, P(r0, s0, c0), P(big ? r1 + spike : r1, s0, c0), P(r1, s1, c1), P(r0, s1, c1));
        }
    }

    // a row of blades along a back
    private static void Ridge(Smith r, int bone, int n, float z0, float z1, float y0, float y1, float high, float lean = 0.10f, bool lit = true)
    {
        for (var i = 0; i < n; ++i)
        {
            var f = n == 1 ? 0.5f : i / (n - 1f);
            var (z, y, h) = (z0 + (z1 - z0) * f, y0 + (y1 - y0) * f, high * (0.70f + 0.30f * MathF.Sin(MathF.PI * f)));
            var step = 0.42f * MathF.Abs(z1 - z0) / MathF.Max(1, n - 1) + (n == 1 ? 0.08f : 0);
            r.F(bone, lit && i % 2 == 0 ? Tone.Neon : Tone.Plate, 1.2f, 1, V(0, y, z - step), V(0, y + h, z + lean), V(0, y, z + step));
        }
    }

    // wings that stand up behind a back: of feathers, or of skin
    private static void Feathers(Smith r, float big, int n = 7, float from = -0.95f, float to = 0.75f, float lift = 0.36f)
    {
        foreach (var (bone, k) in new[] { (Puppet.WingL, 1), (Puppet.WingR, -1) })
        {
            Vector3 W(float x, float y, float z = 0) => new(k * x * big, y * big, z);
            r.B(bone, default, W(0.34f, lift), 0.030f * big, 0.026f * big, Tone.Chrome, 1.3f);
            r.B(bone, W(0.34f, lift), W(0.72f, lift + 0.10f), 0.026f * big, 0.008f * big, Tone.Chrome, 1.3f);
            for (var i = 0; i < n; ++i)
            {
                var f = i / (n - 1f);
                var root = f < 0.5f ? new Vector2(0.68f * f, 2 * f * lift) : new Vector2(0.34f + 0.76f * (f - 0.5f), lift + 0.20f * (f - 0.5f));
                var (s, c) = MathF.SinCos(from + (to - from) * f);
                var far = 0.42f + 0.30f * MathF.Sin(MathF.PI * (0.25f + 0.6f * f));
                var side = new Vector2(-s, c) * 0.055f;
                var (tip, mid) = (root + new Vector2(c, s) * far, root + new Vector2(c, s) * 0.72f * far);
                r.F(bone, i % 3 == 1 ? Tone.Neon : Tone.Plate, i % 3 == 1 ? 0.9f : 1.4f, 1 << 1, W(root.X - side.X, root.Y - side.Y, 0.01f * i), W(mid.X - side.X, mid.Y - side.Y, 0.01f * i), W(tip.X, tip.Y, 0.01f * i), W(mid.X + side.X, mid.Y + side.Y, 0.01f * i), W(root.X + side.X, root.Y + side.Y, 0.01f * i));
            }
        }
    }

    private static void Skins(Smith r, float big)
    {
        foreach (var (bone, k) in new[] { (Puppet.WingL, 1), (Puppet.WingR, -1) })
        {
            Vector3 W(float x, float y) => new(k * x * big, y * big, 0);
            var knee = W(0.30f, 0.52f);
            r.B(bone, default, knee, 0.032f * big, 0.026f * big, Tone.Chrome, 1.3f);
            Spike(r, bone, 0.020f * big, Tone.Neon, 1.4f, knee, W(0.27f, 0.70f));
            Vector3[] tips = [W(1.02f, 0.44f), W(0.98f, 0.02f), W(0.74f, -0.34f), W(0.30f, -0.36f)];
            Vector3[] dips = [W(0.80f, 0.16f), W(0.70f, -0.08f), W(0.42f, -0.16f)];
            for (var i = 0; i < 4; ++i)
                r.B(bone, knee, tips[i], 0.016f * big, 0.004f, Tone.Chrome, 1.4f);
            for (var i = 0; i < 3; ++i)
                r.F(bone, Tone.Plate, 1.1f + 0.15f * i, 1 << 1 | 1 << 2, knee, tips[i], dips[i], tips[i + 1]);
            r.F(bone, Tone.Plate, 1, 1 << 1, knee, tips[3], W(0.08f, -0.14f), default);
        }
    }

    // wings that carry it, flat: two bones each, p.Upper and p.Fore long
    private static void Sails(Smith r, float deep, float light = 1.2f, int fingers = 3)
    {
        var (u, o) = (r.P.Upper, r.P.Fore);
        foreach (var (inner, outer, k) in new[] { (Puppet.WingL, Puppet.Arm2L, 1), (Puppet.WingR, Puppet.Arm2R, -1) })
        {
            Vector3 W(float x, float z) => new(k * x, 0, z);
            r.B(inner, W(0, 0), W(u, -0.05f), 0.042f, 0.032f, Tone.Chrome, 1.3f);
            r.F(inner, Tone.Plate, light, 1 << 2 | 1 << 3, W(0, 0), W(u, -0.03f), W(0.94f * u, 0.92f * deep), W(0.50f * u, 0.70f * deep), W(0.05f, deep));
            Spike(r, outer, 0.022f, Tone.Neon, 1.5f, W(0, -0.05f), W(0.03f, -0.20f));
            Vector3 Tip(int i) => i == fingers ? W(-0.06f * u, 0.92f * deep) : W(o * MathF.Cos(1.45f * i / fingers) + 0.02f, 0.02f + deep * 1.15f * MathF.Sin(1.45f * i / fingers));
            for (var i = 0; i < fingers; ++i)
            {
                var (a, b) = (Tip(i), Tip(i + 1));
                r.B(outer, W(0, -0.04f), a, 0.024f - 0.004f * i, 0.004f, Tone.Chrome, 1.4f);
                r.F(outer, Tone.Plate, light + 0.15f * i, 1 << 1 | 1 << 2, W(0, -0.02f), a, (a + b) * 0.42f + W(0.02f, 0), b);
            }
        }
    }

    // the same out of feathers
    private static void Pinions(Smith r, float deep, Tone odd = Tone.Neon, int n = 5)
    {
        var (u, o) = (r.P.Upper, r.P.Fore);
        foreach (var (inner, outer, k) in new[] { (Puppet.WingL, Puppet.Arm2L, 1), (Puppet.WingR, Puppet.Arm2R, -1) })
        {
            Vector3 W(float x, float z, float y = 0) => new(k * x, y, z);
            r.B(inner, W(0, 0), W(u, -0.04f), 0.050f, 0.040f, Tone.Plate, 1.5f);
            r.B(outer, W(0, -0.04f), W(0.55f * o, 0), 0.040f, 0.010f, Tone.Plate, 1.5f);
            for (var i = 0; i < 3; ++i)
                r.F(inner, i == 1 ? odd : Tone.Plate, 1.2f, 1 << 2, W(u * i / 3f, 0, 0.004f * i), W(u * (i + 1) / 3f, 0, 0.004f * i), W(u * (i + 1.15f) / 3f, deep * (0.80f + 0.05f * i), 0.004f * i), W(u * (i + 0.55f) / 3f, deep * (0.92f + 0.05f * i), 0.004f * i), W(u * (i + 0.05f) / 3f, deep * 0.80f, 0.004f * i));
            for (var i = 0; i < n; ++i)
            {
                var (s, c) = MathF.SinCos(1.42f - 1.34f * i / (n - 1f));
                var far = deep + (o - deep) * i / (n - 1f);
                var root = W(0.45f * o * i / (n - 1f), 0);
                var (d, e) = (W(c, s), W(-s, c));
                r.F(outer, i % 2 == 0 ? Tone.Plate : odd, 1.25f, 1 << 1, root - 0.05f * e, root + 0.72f * far * d - 0.055f * e, root + far * d, root + 0.72f * far * d + 0.050f * e, root + 0.05f * e);
            }
        }
    }

    // ---------------------------------------------------------------- heads with a muzzle: the skull at 0, looking towards -Z, the jaw on a bone of its own
    private enum Muzzle { Wolf, Cat, Bear, Boar, Bull, Horse, Dragon, Crocodile, Shark, Bird, Rhino, Elephant, Goat, Snake, Skull, Hare }

    // on: the bone it sits on, if it is not the head: then the jaw does not move
    private static void Muzzled(Smith r, Muzzle kind, float s, Vector3 at = default, int on = Puppet.Head, bool fixed_ = false, float yaw = 0)
    {
        var (H, J) = (on, on != Puppet.Head || fixed_ ? on : Puppet.Jaw);
        var q = Turned(0, yaw);
        r.Place = (at, q, s);
        void Lid(params (float Z, float Y, float W, float H)[] rings)
        {
            if (J == H)
                r.Place = (at + Vector3.Transform(V(0, -0.085f, -0.01f) * s, q), Quaternion.Concatenate(Turned(-0.28f), q), s);
            Log(r, J, Smith.Blade, Tone.Chrome, 1, 0, 0, rings);
            r.Place = (at, q, s);
        }
        void Eyes(float x0, float y0, float z0, float x1, float y1, float z1, float thick = 0.030f) => r.Fins(H, H, Tone.Neon, 2.4f, 0, V(x0, y0, z0), V(x1, y1, z1), V(x1 - 0.006f, y1 - thick, z1 - 0.02f), V(x0 + 0.02f, y0 - 0.8f * thick, z0 - 0.01f));
        void Teeth(int n, float x0, float x1, float z0, float z1, float y, float len, Tone tone = Tone.Neon)
        {
            for (var i = 0; i < n; ++i)
            {
                var f = n == 1 ? 0 : i / (n - 1f);
                r.Both(H, H, V(x0 + (x1 - x0) * f, y, z0 + (z1 - z0) * f), V(x0 + (x1 - x0) * f - 0.004f, y - len, z0 + (z1 - z0) * f - 0.01f), 0.012f, 0.001f, tone, 1.3f);
            }
        }
        switch (kind)
        {
            case Muzzle.Wolf:
                Log(r, H, Smith.Rib, Tone.Plate, 1.25f, 1, 0, (0.10f, 0.02f, 0.060f, 0.060f), (0, 0.03f, 0.105f, 0.085f), (-0.18f, 0, 0.066f, 0.056f), (-0.38f, -0.02f, 0.026f, 0.026f));
                Lid((0.02f, 0.01f, 0.070f, 0.030f), (-0.16f, 0, 0.050f, 0.026f), (-0.34f, 0.005f, 0.014f, 0.010f));
                Teeth(4, 0.058f, 0.030f, -0.12f, -0.32f, -0.035f, 0.075f);
                Eyes(0.030f, 0.100f, -0.14f, 0.108f, 0.075f, 0);
                r.Fins(H, H, Tone.Plate, 1.5f, 1, V(0.03f, 0.09f, 0.02f), V(0.11f, 0.32f, 0.12f), V(0.10f, 0.05f, 0.09f));
                break;
            case Muzzle.Cat:
                Log(r, H, Smith.Rib, Tone.Plate, 1.25f, 1, 0, (0.12f, 0.02f, 0.070f, 0.070f), (0, 0.04f, 0.125f, 0.105f), (-0.13f, 0.01f, 0.090f, 0.080f), (-0.25f, -0.01f, 0.055f, 0.050f));
                Lid((0.02f, 0, 0.085f, 0.035f), (-0.12f, 0, 0.065f, 0.032f), (-0.22f, 0.005f, 0.030f, 0.016f));
                Teeth(1, 0.045f, 0, -0.22f, 0, -0.04f, 0.13f);
                Eyes(0.030f, 0.080f, -0.16f, 0.110f, 0.095f, -0.05f);
                r.Fins(H, H, Tone.Plate, 1.5f, 1, V(0.05f, 0.12f, 0.02f), V(0.13f, 0.22f, 0.06f), V(0.13f, 0.07f, 0.06f));
                break;
            case Muzzle.Bear:
                Log(r, H, Smith.Box, Tone.Plate, 1.2f, 0, 0, (0.13f, 0.02f, 0.085f, 0.085f), (0, 0.04f, 0.145f, 0.125f), (-0.12f, 0, 0.095f, 0.085f), (-0.30f, -0.02f, 0.055f, 0.050f));
                Lid((0.02f, 0, 0.090f, 0.040f), (-0.14f, 0, 0.065f, 0.034f), (-0.27f, 0.005f, 0.030f, 0.016f));
                Teeth(3, 0.060f, 0.040f, -0.14f, -0.27f, -0.05f, 0.080f);
                Eyes(0.035f, 0.075f, -0.15f, 0.085f, 0.095f, -0.09f, 0.024f);
                r.Both(H, H, V(0.10f, 0.15f, 0.03f), V(0.115f, 0.18f, 0.035f), 0.045f, 0.040f, Tone.Plate, 1.5f);
                break;
            case Muzzle.Boar:
                Log(r, H, Smith.Rib, Tone.Plate, 1.2f, 1, 0, (0.12f, 0.05f, 0.080f, 0.090f), (0, 0.05f, 0.120f, 0.120f), (-0.22f, -0.03f, 0.075f, 0.070f), (-0.42f, -0.07f, 0.055f, 0.050f));
                Log(r, H, Smith.Eight, Tone.Chrome, 1.3f, 0, 2, (-0.41f, -0.07f, 0.062f, 0.058f), (-0.45f, -0.07f, 0.058f, 0.054f));
                Lid((0.02f, -0.01f, 0.080f, 0.035f), (-0.18f, -0.02f, 0.060f, 0.030f), (-0.36f, -0.03f, 0.035f, 0.016f));
                Horns(r, H, 0.026f, Tone.Neon, 1.5f, V(0.055f, -0.10f, -0.30f), V(0.140f, -0.08f, -0.38f), V(0.155f, 0.10f, -0.42f));
                Horns(r, H, 0.018f, Tone.Neon, 1.3f, V(0.055f, -0.07f, -0.20f), V(0.125f, -0.06f, -0.24f), V(0.135f, 0.05f, -0.26f));
                Eyes(0.040f, 0.085f, -0.17f, 0.100f, 0.090f, -0.06f, 0.024f);
                r.Fins(H, H, Tone.Plate, 1.5f, 1, V(0.06f, 0.14f, 0.02f), V(0.18f, 0.24f, 0.08f), V(0.12f, 0.08f, 0.09f));
                break;
            case Muzzle.Bull:
                Log(r, H, Smith.Box, Tone.Plate, 1.2f, 0, 0, (0.10f, 0.03f, 0.080f, 0.080f), (0, 0.04f, 0.125f, 0.105f), (-0.20f, -0.03f, 0.085f, 0.075f), (-0.36f, -0.07f, 0.075f, 0.060f));
                Lid((0.02f, -0.01f, 0.080f, 0.032f), (-0.18f, -0.02f, 0.060f, 0.028f), (-0.32f, -0.04f, 0.045f, 0.018f));
                Horns(r, H, 0.050f, Tone.Chrome, 1.4f, V(0.09f, 0.10f, 0), V(0.27f, 0.14f, 0.02f), V(0.38f, 0.26f, -0.06f), V(0.36f, 0.42f, -0.16f));
                Eyes(0.045f, 0.060f, -0.19f, 0.112f, 0.080f, -0.07f, 0.028f);
                r.Tube(H, Smith.Eight, [(V(0, -0.135f, -0.40f), 0.042f, 0.008f), (V(0, -0.120f, -0.40f), 0.042f, 0.008f)], Tone.Neon, 1.8f);
                r.Fins(H, H, Tone.Plate, 1.3f, 1, V(0.10f, 0.07f, 0.03f), V(0.24f, 0.02f, 0.08f), V(0.11f, 0.02f, 0.05f));
                break;
            case Muzzle.Horse:
                Log(r, H, Smith.Rib, Tone.Plate, 1.2f, 1, 0, (0.09f, 0.03f, 0.055f, 0.080f), (0, 0.04f, 0.080f, 0.105f), (-0.20f, -0.06f, 0.055f, 0.070f), (-0.40f, -0.15f, 0.045f, 0.045f));
                Lid((0.01f, -0.02f, 0.050f, 0.034f), (-0.18f, -0.07f, 0.038f, 0.026f), (-0.34f, -0.13f, 0.026f, 0.014f));
                Eyes(0.050f, 0.050f, -0.12f, 0.078f, 0.075f, -0.02f, 0.026f);
                r.Fins(H, H, Tone.Plate, 1.5f, 1, V(0.02f, 0.13f, 0), V(0.055f, 0.28f, 0), V(0.065f, 0.10f, 0.05f));
                break;
            case Muzzle.Dragon:
                Log(r, H, Smith.Rib, Tone.Plate, 1.25f, 1, 0, (0.13f, 0.03f, 0.070f, 0.065f), (0, 0.05f, 0.125f, 0.095f), (-0.20f, 0.01f, 0.080f, 0.060f), (-0.42f, 0, 0.050f, 0.040f), (-0.50f, -0.01f, 0.026f, 0.022f));
                Lid((0.02f, 0, 0.080f, 0.032f), (-0.22f, 0, 0.055f, 0.026f), (-0.44f, 0.005f, 0.022f, 0.012f));
                Teeth(5, 0.070f, 0.036f, -0.14f, -0.44f, -0.035f, 0.075f);
                Eyes(0.035f, 0.090f, -0.18f, 0.120f, 0.100f, -0.02f);
                Horns(r, H, 0.036f, Tone.Chrome, 1.4f, V(0.075f, 0.10f, 0.04f), V(0.14f, 0.18f, 0.20f), V(0.17f, 0.32f, 0.34f));
                r.Fins(H, H, Tone.Neon, 1, 0, V(0.10f, 0.02f, 0.02f), V(0.22f, 0.04f, 0.18f), V(0.09f, -0.04f, 0.12f));
                break;
            case Muzzle.Crocodile:
                Log(r, H, Smith.Box, Tone.Plate, 1.2f, 0, 0, (0.12f, 0, 0.090f, 0.060f), (0, 0.02f, 0.130f, 0.080f), (-0.20f, -0.01f, 0.085f, 0.045f), (-0.52f, -0.01f, 0.060f, 0.032f), (-0.62f, -0.01f, 0.050f, 0.034f));
                Lid((0.02f, 0.02f, 0.090f, 0.030f), (-0.22f, 0.02f, 0.070f, 0.026f), (-0.58f, 0.025f, 0.040f, 0.014f));
                Teeth(7, 0.080f, 0.048f, -0.14f, -0.60f, -0.035f, 0.060f);
                r.Both(H, H, V(0.070f, 0.095f, -0.04f), V(0.072f, 0.115f, -0.045f), 0.032f, 0.030f, Tone.Neon, 2);
                break;
            case Muzzle.Shark:
                Log(r, H, Smith.Rib, Tone.Plate, 1.25f, 1, 0, (0.16f, 0, 0.100f, 0.110f), (0, 0.02f, 0.125f, 0.125f), (-0.22f, 0.03f, 0.080f, 0.065f), (-0.42f, 0.05f, 0.012f, 0.012f));
                Lid((0.03f, 0, 0.090f, 0.034f), (-0.10f, 0, 0.070f, 0.030f), (-0.20f, 0.01f, 0.030f, 0.014f));
                Teeth(5, 0.095f, 0.030f, -0.02f, -0.26f, -0.050f, 0.060f);
                Eyes(0.070f, 0.055f, -0.17f, 0.105f, 0.065f, -0.09f, 0.026f);
                for (var i = 0; i < 3; ++i)
                    r.Fins(H, H, Tone.Neon, 1.2f, 0, V(0.118f, 0.07f, 0.04f + 0.04f * i), V(0.122f, 0.07f, 0.05f + 0.04f * i), V(0.124f, -0.05f, 0.06f + 0.04f * i), V(0.120f, -0.05f, 0.05f + 0.04f * i));
                r.F(H, Tone.Plate, 1.5f, 1, V(0, 0.12f, -0.02f), V(0, 0.36f, 0.16f), V(0, 0.10f, 0.16f));
                break;
            case Muzzle.Bird:
                Log(r, H, Smith.Rib, Tone.Plate, 1.25f, 1, 0, (0.13f, 0.01f, 0.055f, 0.060f), (0.02f, 0.03f, 0.095f, 0.095f), (-0.10f, 0.02f, 0.070f, 0.070f));
                Log(r, H, Smith.Blade, Tone.Neon, 1.1f, 0, 0, (-0.09f, 0.025f, 0.060f, 0.050f), (-0.24f, 0.020f, 0.034f, 0.040f), (-0.36f, -0.045f, 0.004f, 0.006f));
                Lid((-0.06f, 0.04f, 0.045f, 0.022f), (-0.26f, 0.045f, 0.010f, 0.008f));
                Eyes(0.060f, 0.075f, -0.09f, 0.094f, 0.085f, 0, 0.034f);
                break;
            case Muzzle.Rhino:
                Log(r, H, Smith.Box, Tone.Plate, 1.2f, 0, 0, (0.12f, 0.05f, 0.090f, 0.100f), (0, 0.03f, 0.125f, 0.120f), (-0.24f, -0.06f, 0.085f, 0.080f), (-0.42f, -0.08f, 0.080f, 0.070f));
                Lid((0.02f, -0.02f, 0.080f, 0.032f), (-0.22f, -0.05f, 0.060f, 0.028f), (-0.38f, -0.06f, 0.050f, 0.018f));
                Spike(r, H, 0.062f, Tone.Neon, 1.2f, V(0, -0.02f, -0.36f), V(0, 0.16f, -0.44f), V(0, 0.42f, -0.42f));
                Spike(r, H, 0.044f, Tone.Chrome, 1.4f, V(0, 0.03f, -0.20f), V(0, 0.22f, -0.22f));
                Eyes(0.070f, 0.055f, -0.18f, 0.115f, 0.070f, -0.08f, 0.024f);
                r.Fins(H, H, Tone.Plate, 1.5f, 1, V(0.06f, 0.13f, 0.05f), V(0.14f, 0.27f, 0.08f), V(0.12f, 0.08f, 0.09f));
                break;
            case Muzzle.Elephant:
                Log(r, H, Smith.Box, Tone.Plate, 1.2f, 0, 0, (0.16f, 0.06f, 0.110f, 0.130f), (0.02f, 0.08f, 0.165f, 0.190f), (-0.16f, 0, 0.110f, 0.130f));
                Vector3[] trunk = [V(0, -0.02f, -0.16f), V(0, -0.24f, -0.30f), V(0, -0.50f, -0.32f), V(0, -0.68f, -0.44f), V(0, -0.64f, -0.58f)];
                for (var i = 0; i < 4; ++i)
                    r.B(H, trunk[i], trunk[i + 1], 0.080f - 0.014f * i, 0.068f - 0.014f * i, i % 2 == 0 ? Tone.Plate : Tone.Chrome, 1.3f, Smith.Limb);
                Horns(r, H, 0.040f, Tone.Neon, 1.2f, V(0.10f, -0.10f, -0.12f), V(0.20f, -0.34f, -0.30f), V(0.24f, -0.38f, -0.56f), V(0.18f, -0.20f, -0.74f));
                r.Fins(H, H, Tone.Plate, 1.4f, 1 << 1 | 1 << 2, V(0.14f, 0.18f, 0.04f), V(0.40f, 0.22f, 0.12f), V(0.44f, -0.04f, 0.14f), V(0.28f, -0.22f, 0.10f), V(0.14f, -0.04f, 0.06f));
                Eyes(0.080f, 0.075f, -0.15f, 0.140f, 0.090f, -0.06f, 0.026f);
                break;
            case Muzzle.Goat:
                Log(r, H, Smith.Rib, Tone.Plate, 1.2f, 1, 0, (0.09f, 0.03f, 0.060f, 0.075f), (0, 0.04f, 0.090f, 0.100f), (-0.20f, -0.05f, 0.055f, 0.060f), (-0.34f, -0.10f, 0.040f, 0.040f));
                Lid((0.01f, -0.02f, 0.050f, 0.032f), (-0.16f, -0.05f, 0.038f, 0.024f), (-0.29f, -0.09f, 0.026f, 0.014f));
                Horns(r, H, 0.046f, Tone.Chrome, 1.4f, V(0.050f, 0.12f, 0), V(0.13f, 0.27f, 0.08f), V(0.25f, 0.24f, 0.20f), V(0.29f, 0.06f, 0.16f), V(0.25f, -0.04f, 0));
                Spike(r, H, 0.030f, Tone.Neon, 1, V(0, -0.15f, -0.26f), V(0, -0.36f, -0.22f));
                Eyes(0.045f, 0.060f, -0.14f, 0.086f, 0.080f, -0.04f, 0.026f);
                break;
            case Muzzle.Snake:
                Log(r, H, Smith.Rib, Tone.Plate, 1.25f, 1, 0, (0.10f, 0, 0.055f, 0.050f), (0, 0.02f, 0.115f, 0.070f), (-0.16f, 0.01f, 0.090f, 0.055f), (-0.32f, -0.01f, 0.036f, 0.028f));
                Lid((0.02f, 0.02f, 0.085f, 0.028f), (-0.14f, 0.02f, 0.070f, 0.024f), (-0.28f, 0.025f, 0.026f, 0.012f));
                Teeth(1, 0.040f, 0, -0.24f, 0, -0.02f, 0.15f);
                Eyes(0.050f, 0.065f, -0.19f, 0.112f, 0.060f, -0.05f);
                r.F(J, Tone.Neon, 1.6f, 0, V(-0.006f, -0.03f, -0.22f), V(0.006f, -0.03f, -0.22f), V(0.030f, -0.07f, -0.48f), V(0, -0.05f, -0.40f), V(-0.030f, -0.07f, -0.48f));
                break;
            case Muzzle.Hare:
                Log(r, H, Smith.Rib, Tone.Chrome, 1, 1, 0, (0.10f, 0.01f, 0.055f, 0.060f), (0, 0.03f, 0.088f, 0.090f), (-0.14f, -0.01f, 0.055f, 0.055f), (-0.22f, -0.02f, 0.025f, 0.028f));
                Eyes(0.035f, 0.055f, -0.13f, 0.086f, 0.075f, -0.03f, 0.034f);
                foreach (var k in new[] { 1, -1 })
                    r.Tube(H, Smith.Blade, [(V(0.035f * k, 0.10f, 0.02f), 0.020f, 0.014f), (V(0.075f * k, 0.32f, 0.05f), 0.042f, 0.018f), (V(0.110f * k, 0.52f, 0.12f), 0.026f, 0.012f), (V(0.120f * k, 0.62f, 0.18f), 0.002f, 0.002f)], Tone.Plate, 1.5f, 1);
                break;
            default:
                // bare bone: a brow, two holes that burn, a row of teeth
                Log(r, H, Smith.Box, Tone.Chrome, 1.3f, 0, 0, (0.13f, 0.04f, 0.080f, 0.080f), (0.02f, 0.06f, 0.120f, 0.110f), (-0.10f, 0.04f, 0.105f, 0.085f), (-0.16f, -0.02f, 0.062f, 0.050f));
                Lid((0.04f, -0.02f, 0.070f, 0.026f), (-0.12f, -0.02f, 0.058f, 0.024f));
                r.Fins(H, H, Tone.Neon, 2.4f, 0, V(0.022f, 0.052f, -0.175f), V(0.082f, 0.075f, -0.150f), V(0.080f, 0.020f, -0.160f), V(0.036f, 0.010f, -0.178f));
                r.F(H, Tone.Neon, 1.2f, 0, V(0, 0.010f, -0.185f), V(0.014f, -0.020f, -0.182f), V(-0.014f, -0.020f, -0.182f));
                Teeth(4, 0.012f, 0.056f, -0.165f, -0.13f, -0.055f, 0.045f, Tone.Chrome);
                break;
        }
        r.Place = null;
    }

    // antlers: a beam on either side with points on it
    private static void Antlers(Smith r, int bone, float s, Vector3 at)
    {
        Vector3 A(float x, float y, float z) => at + V(x, y, z) * s;
        Horns(r, bone, 0.030f * s, Tone.Chrome, 1.5f, A(0.04f, 0, 0), A(0.20f, 0.20f, 0.08f), A(0.34f, 0.46f, 0.06f), A(0.30f, 0.74f, -0.04f));
        foreach (var (a, b) in new[] { (A(0.12f, 0.10f, 0.04f), A(0.10f, 0.32f, -0.16f)), (A(0.20f, 0.20f, 0.08f), A(0.42f, 0.24f, -0.04f)), (A(0.28f, 0.34f, 0.07f), A(0.16f, 0.60f, 0)), (A(0.34f, 0.46f, 0.06f), A(0.52f, 0.60f, 0)) })
            r.Both(bone, bone, a, b, 0.018f * s, 0.002f, Tone.Neon, 1.3f);
    }
}
