// Measured: for attacks that cover the whole room, how far they really hurt and what really gives cover from them.
//
// Repairs.cs only asks "were you inside the shape, were you hit". An attack that covers the room has everyone inside, so it
// looked like a raidwide there, and some deaths went unexplained: Construct 7's Lithobrake (150% of your HP close
// by, 30% far away; it really hurts within 23 yalms, more than the drawn zone) and King Behemoth's Ecliptic Meteor (the module's
// shadow behind a comet is wider than the one that saves you, and an instant kill shows no damage at all).
//
// Instead of mending such modules by hand:
//   watch   every landing of such an attack: where everyone in the instance stood, what they took, who fell, which objects
//           stood around, and whose spot VBM had marked
//   learn   Far:    the distance from which on nobody is hurt much
//           Cover:  the kind of object, and how narrow the strip behind it is in which people live
//   mend    while it is being cast, Guard adds the missing zone: a circle, or everything but the strips behind the objects
//   doubt   the newest landings decide: a rule that stops being true is gone after the next one
// The rule of Repairs.cs holds here too: nothing moves anyone before earlier landings have proven it. The proof may also come from OTHER attacks that carry the same sign in the game's
// own files (FirstSight.cs): those are acted on the first time already, until the landings here say better.
//
// The landings ship in Measured.seed.tsv (recorded pulls) and grow in
// %APPDATA%\vbm\afterimage\measured\<fight>.tsv.
using System.Globalization;
using System.Text;
using BossMod;

namespace AfterimageBrain;

public static class Measured
{
    public const float Room = 25;      // an attack that reaches this far covers the room
    public const int Keep = 12;        // landings kept of one attack, the newest
    public const float Fall = 1.8f;    // seconds from an instant kill to the death it shows as

    public readonly record struct Soul(float X, float Z, float Share, bool Hit, bool Fell, bool Zoned, bool You);
    public readonly record struct Thing(uint Oid, float X, float Z);

    public sealed class Landing
    {
        public string Day = "", Name = "";
        public uint Action;
        public float X, Z;
        public bool Silent;  // it names nobody: an instant kill for whoever it finds
        public bool Pushes;
        public List<Soul> Who = [];
        public List<Thing> Things = [];

        public bool Struck(in Soul s) => Silent ? s.Fell : s.Hit;
        // worth keeping: it can hurt badly, or it hit some and spared others
        public bool Tells
        {
            get
            {
                int hit = 0, spared = 0;
                foreach (var s in Who)
                {
                    if (s.Share >= 0.45f)
                        return true;
                    if (Struck(s)) ++hit;
                    else ++spared;
                }
                return hit > 0 && spared > 0;
            }
        }

        public string Line(string fight)
        {
            var c = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.Append(c, $"{fight}\t{Action}\t{Name}\t{Day}\t{X:0.0}\t{Z:0.0}\t{(Silent ? 1 : 0) | (Pushes ? 2 : 0)}\t");
            foreach (var s in Who)
                sb.Append(c, $"{s.X:0.0},{s.Z:0.0},{s.Share:0.00},{(s.Hit ? 1 : 0) | (s.Fell ? 2 : 0) | (s.Zoned ? 4 : 0) | (s.You ? 8 : 0)} ");
            sb.Append('\t');
            foreach (var t in Things)
                sb.Append(c, $"{t.Oid:X},{t.X:0.0},{t.Z:0.0} ");
            return sb.ToString();
        }

        public static (string Fight, Landing L)? Parse(string line)
        {
            var c = CultureInfo.InvariantCulture;
            var f = line.Split('\t');
            if (line.StartsWith('#') || f.Length < 9 || !uint.TryParse(f[1], NumberStyles.Integer, c, out var a) || !Num(f[4], out var x) || !Num(f[5], out var z) || !int.TryParse(f[6], NumberStyles.Integer, c, out var flags))
                return null;
            var res = new Landing { Action = a, Name = f[2], Day = f[3], X = x, Z = z, Silent = (flags & 1) != 0, Pushes = (flags & 2) != 0 };
            foreach (var w in f[7].Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var v = w.Split(',');
                if (v.Length != 4 || !Num(v[0], out var px) || !Num(v[1], out var pz) || !Num(v[2], out var share) || !int.TryParse(v[3], NumberStyles.Integer, c, out var b))
                    return null;
                res.Who.Add(new(px, pz, share, (b & 1) != 0, (b & 2) != 0, (b & 4) != 0, (b & 8) != 0));
            }
            foreach (var w in f[8].Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var v = w.Split(',');
                if (v.Length != 3 || !uint.TryParse(v[0], NumberStyles.HexNumber, c, out var oid) || !Num(v[1], out var tx) || !Num(v[2], out var tz))
                    return null;
                res.Things.Add(new(oid, tx, tz));
            }
            return (f[0], res);
            static bool Num(string s, out float v) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && float.IsFinite(v);
        }
    }

    // Half = half width of the strip; Behind = how far behind the middle of the object it starts; Near = objects closer to the
    // attack than this save nobody
    public sealed record Shade(uint Oid, float Half, float Behind, float Near, int Saved, int Lost);
    public sealed class Rule
    {
        public float Far;    // 0 = damage does not depend on the distance, or not known yet
        public Shade? Cover;
        public bool Habit;   // Cover because everyone always hides there, not because someone did not
        public float Ring;   // while nothing is proven, an attack the game marks as fading: stay this far away. 0 = no need
        public string Why = "";
        public bool Proven => Far > 0 || Cover != null;
        public string Text => Cover is { } c ? string.Create(CultureInfo.InvariantCulture, $"real cover: within {c.Half:0.#}y of the line behind it") : Far > 0 ? string.Create(CultureInfo.InvariantCulture, $"really hurts within {Far:0}y") : Why;
    }

    public const string TooFew = "not seen often enough yet", Even = "hurts the same at any distance";

    public static Rule Learn(IReadOnlyList<Landing> all)
    {
        var rows = all.Count > Keep ? all.Skip(all.Count - Keep).ToList() : all;
        var res = new Rule();
        (res.Far, res.Why) = FarOf(rows);
        if (res.Far <= 0 && CoverOf(rows) is { } c)
            (res.Cover, res.Why) = (c, "");
        else if (res.Far <= 0 && FirstSight.Habit(rows) is { } h)
            (res.Cover, res.Why, res.Habit) = (h, "", true);
        if (!res.Proven && rows.Count > 0 && FirstSight.Fades(rows[^1].Action))
            res.Ring = FirstSight.RingOf(rows);
        return res;
    }

    private static float Median(List<float> sorted) => sorted.Count == 0 ? 0 : sorted.Count % 2 == 1 ? sorted[sorted.Count / 2] : (sorted[sorted.Count / 2 - 1] + sorted[sorted.Count / 2]) * 0.5f;
    private static float Median(IEnumerable<float> v)
    {
        var l = v.ToList();
        l.Sort();
        return Median(l);
    }

    // the distance from which on nobody is hurt much. Checked in time order on every recording
    private static (float Far, string Why) FarOf(IReadOnlyList<Landing> rows)
    {
        var hits = new List<(float D, float S)>();
        int seen = 0, pushed = 0;
        foreach (var l in rows)
        {
            var any = false;
            foreach (var s in l.Who)
                if (s.Hit && s.Share > 0)
                {
                    hits.Add((MathF.Sqrt((s.X - l.X) * (s.X - l.X) + (s.Z - l.Z) * (s.Z - l.Z)), s.Share));
                    any = true;
                }
            seen += any ? 1 : 0;
            pushed += l.Pushes ? 1 : 0;
        }
        var n = hits.Count;
        if (n < 8 || seen < 2 && n < 12)
            return (0, TooFew);
        if (pushed * 2 > rows.Count)
            return (0, "it pushes or pulls, VBM handles those its own way");
        hits.Sort();
        var calm = MathF.Max(1.8f * Median(hits.Skip(n - Math.Max(4, n / 3)).Select(h => h.S)), 0.25f);
        // the furthest hit that was not calm; one in 25 may be odd (someone without any protection)
        int odd = 0, allow = n / 25;
        float far = 0;
        for (var i = n - 1; i >= 0; --i)
            if (hits[i].S > calm && ++odd > allow)
            {
                far = hits[i].D;
                break;
            }
        if (far < 5)
            return (0, Even);
        if (++far > 35)
            return (0, "hurts nearly everywhere");
        var near = hits.Where(h => h.D < far).Select(h => h.S).ToList(); // the closest first
        var away = hits.Where(h => h.D >= far).Select(h => h.S).ToList();
        if (near.Count < 2 || away.Count < 4 || away.Count * 4 < n)
            return (0, TooFew);
        if (Median(near) < 2.2f * Median(away))
            return (0, Even);
        var k = near.Count / 2;
        if (k >= 2 && Median(near.Take(k)) < 0.8f * Median(near.Skip(k)))
            return (0, Even); // not the closest who suffer most: something else decides
        if (near.Count(s => s > calm) < 0.6f * near.Count)
            return (0, Even);
        near.Sort();
        if (near[(int)(0.75f * (near.Count - 1) + 0.5f)] < 0.45f)
            return (0, "never hurts badly");
        return (far, "");
    }

    private static readonly float[] Halves = [1.5f, 2, 2.5f, 3, 4], Behinds = [0.5f, 1, 2];

    // which kind of object saved those behind it, and how close to the middle line one has to stand. The strip is the part of the
    // shadow in which people LIVE, not its edge: at the edge the game and VBM disagree, and that is where people fall
    private static Shade? CoverOf(IReadOnlyList<Landing> rows)
    {
        int struck = 0, spared = 0, wrong = 0, wrongIn = 0, open = 0, hard = 0;
        foreach (var l in rows)
        {
            var here = 0;
            foreach (var s in l.Who)
                if (l.Struck(s))
                {
                    ++struck;
                    hard += s.Fell || s.Share >= 0.45f ? 1 : 0;
                    here += s.Zoned ? 0 : 1;
                }
                else
                {
                    ++spared;
                    open += s.Zoned ? 0 : 1;
                }
            wrong += here;
            wrongIn += here > 0 ? 1 : 0;
        }
        // VBM called spots safe that were not, more than once; otherwise it knows the attack well enough
        if (rows.Count < 3 || struck < 4 || spared < 10 || wrong < 2 || wrongIn < 2)
            return null;
        // cover matters where being without it is terrible. A raidwide that never names one of the Duty Support allies looks like
        // cover too: three of those turned up in the recordings (Psychic Wave, Electrowave, Eyes on Me)
        if (hard * 2 < struck)
            return null;
        var kinds = new Dictionary<uint, int>();
        foreach (var l in rows)
            foreach (var o in l.Things.Select(t => t.Oid).Distinct())
                kinds[o] = kinds.GetValueOrDefault(o) + 1;
        var good = new List<Shade>();
        var vbm = wrong / (float)Math.Max(1, wrong + open); // how often VBM's own "safe" was wrong
        foreach (var (oid, _) in kinds.Where(k => k.Value >= 0.75f * rows.Count))
            for (var near = 0; near <= 16; ++near)
            {
                // everyone's best spot behind one of them: (sideways, behind), for this 'near'
                foreach (var behind in Behinds)
                {
                    var spots = rows.Select(l => l.Who.Select(s => (Side: Side(l, s, oid, near, behind), Any: Side(l, s, oid, 0, behind), Hit: l.Struck(s))).ToArray()).ToArray();
                    foreach (var half in Halves)
                    {
                        int saved = 0, lost = 0, edge = 0, edgeLost = 0, bare = 0, bareLost = 0, helped = 0;
                        foreach (var l in spots)
                        {
                            var here = false;
                            foreach (var (side, any, hit) in l)
                            {
                                if (side <= half)
                                {
                                    here = true;
                                    if (hit) ++lost;
                                    else ++saved;
                                    if (side > half - 0.5f)
                                    {
                                        ++edge;
                                        edgeLost += hit ? 1 : 0;
                                    }
                                }
                                else if (any > half + 2.5f) // behind none of them, the close ones included
                                {
                                    ++bare;
                                    bareLost += hit ? 1 : 0;
                                }
                            }
                            helped += here ? 1 : 0;
                        }
                        if (saved < 10 || helped < 3 || helped * 4 < rows.Count * 3 || lost > MathF.Max(1, 0.02f * saved) || lost > 0.1f * saved)
                            continue; // it does not save, or nobody ever stood there
                        if (edgeLost > 0 && edgeLost > 0.1f * edge)
                            continue;
                        if (bare < 4 || bareLost < 0.5f * bare)
                            continue; // those without cover live as well: it is not the cover
                        if (lost / (float)(saved + lost) > 0.34f * vbm)
                            continue; // no better than VBM's own idea
                        good.Add(new(oid, half, behind, near, saved, lost));
                    }
                }
            }
        if (good.Count == 0)
            return null;
        // the automatic movement stops at the rim of what is allowed, so: the narrowest strip that still saved nearly all of them
        var top = good.Max(g => g.Saved - 20 * g.Lost);
        return good.Where(g => g.Saved - 20 * g.Lost >= 0.8f * top).OrderBy(g => g.Lost).ThenBy(g => g.Half).ThenByDescending(g => g.Saved).ThenBy(g => g.Behind).First();
    }

    // how far sideways from the middle line behind the best object of this kind; 99 = behind none
    private static float Side(Landing l, in Soul s, uint oid, float near, float behind)
    {
        var res = 99f;
        foreach (var t in l.Things)
        {
            if (t.Oid != oid)
                continue;
            float ux = t.X - l.X, uz = t.Z - l.Z;
            var len = MathF.Sqrt(ux * ux + uz * uz);
            if (len < 0.5f || len < near)
                continue;
            (ux, uz) = (ux / len, uz / len);
            float vx = s.X - l.X, vz = s.Z - l.Z;
            if (vx * ux + vz * uz - len < behind)
                continue;
            res = MathF.Min(res, MathF.Abs(vx * uz - vz * ux));
        }
        return res;
    }

    // ---------------------------------------------------------------- what is known about one fight
    public sealed class Book
    {
        public readonly Dictionary<uint, List<Landing>> Past = [];
        public readonly Dictionary<uint, Rule> Rules = [];

        public void Add(Landing l)
        {
            if (!Past.TryGetValue(l.Action, out var li))
                Past[l.Action] = li = [];
            li.Add(l);
            if (li.Count > Keep)
                li.RemoveAt(0);
        }
        public void LearnAll()
        {
            foreach (var (a, l) in Past)
                Rules[a] = Learn(l);
        }
    }

    public static Func<string, IEnumerable<Landing>>? TestSeed; // testers: only what was known before the replay

    public static Book Load(string fight, string? dir, params string[] older) // older = the boss's former names (Names.cs)
    {
        var res = new Book();
        var all = new List<Landing>();
        try
        {
            foreach (var name in older.Append(fight))
            {
                all.AddRange(Seed(name));
                if (dir != null)
                    all.AddRange(Read(dir, name));
            }
        }
        catch { }
        foreach (var l in older.Length > 0 ? all.OrderBy(l => l.Day, StringComparer.Ordinal) : all.AsEnumerable()) // the newest landings decide
            res.Add(l);
        res.LearnAll();
        return res;
    }

    private static IEnumerable<Landing> Read(string dir, string fight)
        => FileOf(dir, fight) is var file && File.Exists(file) ? File.ReadLines(file).Select(Landing.Parse).Where(p => p != null && p.Value.Fight == fight).Select(p => p!.Value.L) : [];

    private static IEnumerable<Landing> Seed(string fight)
        => TestSeed != null ? TestSeed(fight) : SeedLines().Where(l => l.StartsWith(fight + "\t", StringComparison.Ordinal)).Select(Landing.Parse).Where(p => p != null).Select(p => p!.Value.L);

    private static List<string> SeedLines()
    {
        var res = new List<string>();
        using var s = typeof(Measured).Assembly.GetManifestResourceStream("Measured.seed.tsv");
        if (s != null)
        {
            using var r = new StreamReader(s);
            while (r.ReadLine() is { } l)
                res.Add(l);
        }
        return res;
    }

    public static string FileOf(string dir, string fight) => Path.Combine(dir, string.Concat(fight.Split(Path.GetInvalidFileNameChars())) + ".tsv");

    private const string Head = "# Afterimage: attacks that cover the whole room, the newest landings of each. Written by Afterimage Guard after a pull; safe to delete (it starts over).\n" +
        "# fight\taction\tname\tday\tfrom x\tfrom z\tflags (1 names nobody, 2 pushes)\tx,z,share of HP,flags (1 hit, 2 fell, 4 VBM had marked the spot, 8 you) ...\tobject,x,z ...\n";

    public static void Save(string dir, string fight, IReadOnlyList<Landing> pull, params string[] older)
    {
        // of an attack that never told anything, nothing is kept
        var tell = pull.Where(l => l.Tells || Habitual(l)).Select(l => l.Action).ToHashSet();
        var file = FileOf(dir, fight);
        var had = Read(dir, fight).ToList();
        tell.UnionWith(had.Select(l => l.Action));
        foreach (var name in older) // it told something under the boss's old name
            tell.UnionWith(Read(dir, name).Select(l => l.Action));
        var fresh = pull.Where(l => tell.Contains(l.Action)).ToList();
        if (fresh.Count == 0)
            return;
        Directory.CreateDirectory(dir);
        var rows = had.Concat(fresh).GroupBy(l => l.Action).OrderBy(g => g.Key).SelectMany(g => g.TakeLast(Keep));
        var tmp = file + ".tmp";
        File.WriteAllText(tmp, Head + string.Concat(rows.Select(l => l.Line(fight) + "\n")));
        File.Move(tmp, file, true);
    }

    // nobody was hurt, and it tells something all the same: an attack with a sign (FirstSight.cs), and where everyone stood
    private static bool Habitual(Landing l)
        => FirstSight.Fades(l.Action) ? l.Who.Exists(s => s.Hit) : FirstSight.Hides(l.Action) && FirstSight.Crowd(l.X, l.Z, [.. l.Who.Select(w => (w.X, w.Z))], l.Things).Share >= FirstSight.Need(l.Who.Count);

    // for the Afterimage window, the same columns as Repairs.Table: only what is corrected, or could be with more landings
    public static string Table(string? dir)
    {
        var all = new Dictionary<(string Fight, uint A), List<Landing>>();
        void Take(string x)
        {
            if (Landing.Parse(x) is not { } p)
                return;
            var fight = Names.Newest(p.Fight);
            if (!all.TryGetValue((fight, p.L.Action), out var li))
                all[(fight, p.L.Action)] = li = [];
            li.Add(p.L);
        }
        try
        {
            foreach (var x in SeedLines())
                Take(x);
            if (dir != null && Directory.Exists(dir))
                foreach (var f in Directory.EnumerateFiles(dir, "*.tsv"))
                    foreach (var x in File.ReadLines(f))
                        Take(x);
        }
        catch { }
        var sb = new StringBuilder();
        foreach (var ((fight, a), li) in all.OrderBy(x => x.Key))
        {
            // spots VBM called safe where someone was hurt badly
            var n = li.Sum(l => l.Who.Count(s => !s.Zoned && (l.Silent ? s.Fell : s.Share >= 0.45f)));
            if (Learn(li) is { Proven: true })
                sb.Append(CultureInfo.InvariantCulture, $"{fight}\t{a}\t{li[^1].Name}\t{n}\tcorrected\n");
        }
        return sb.ToString();
    }

    // ---------------------------------------------------------------- one fight, live
    public sealed class Watch(WorldState ws)
    {
        private sealed class Shot { public uint A; public Actor By = null!; public DateTime At; public bool Shown; public WPos? From; public float Ring = -1; public DateTime Asked; public uint Oid; public readonly HashSet<ulong> Behind = []; }
        private sealed class Open { public DateTime At; public Landing L = null!; public List<ulong> Ids = []; public HashSet<ulong> Hurt = []; public bool Shown, Seen; public List<BossMemory.Stand>? Party; }

        private static readonly Dictionary<uint, bool> _wide = [];
        private readonly Dictionary<ulong, Shot> _live = [];
        private readonly List<Open> _open = [];
        private readonly HashSet<ulong> _zoned = [];
        private float _lookAt = -9;
        private bool _looked;
        private readonly List<Task<(uint A, Rule R)>> _thinking = [];
        public Book Known = new();
        public string Day = "";
        public bool Real = true; // a VBM module runs this fight, not our stand-in
        public readonly List<Landing> Pull = [];
        public uint LastMark { get; private set; }
        public string LastWhy { get; private set; } = "";
        public readonly List<(AOEShape Shape, WPos From, Angle Rot, bool Safe)> Marks = []; // what Guard marks itself this frame (radar)
        public static Action<Landing, bool>? OnLanding; // testers: a finished landing, and whether Guard had marked it

        public void Reset()
        {
            _live.Clear(); _open.Clear(); _zoned.Clear(); Marks.Clear(); Pull.Clear(); _thinking.Clear();
            (_lookAt, _looked) = (-9, false);
        }

        // the files are read: what this pull has shown so far comes on top
        public void Learned(Book from)
        {
            foreach (var l in Pull)
                from.Add(l);
            if (Pull.Count > 0)
                from.LearnAll();
            Known = from;
        }

        private static bool Wide(uint action)
        {
            if (!_wide.TryGetValue(action, out var w))
                _wide[action] = w = Service.LuminaRow<Lumina.Excel.Sheets.Action>(action) is { EffectRange: >= (byte)Room, CastType: 2 or 5 or 6 or 7 };
            return w;
        }

        private bool IsPerson(Actor x) => !x.IsDead && (x.Type == ActorType.Player || ws.Party.FindSlot(x.InstanceID) >= 0);

        public void Started(Actor a, ActorCastInfo ci)
        {
            if (Wide(ci.Action.ID) && ci.NPCRemainingTime >= 2 && ws.Actors.Find(ci.TargetID) is not { Type: ActorType.Player })
                _live[a.InstanceID] = new() { A = ci.Action.ID, By = a, At = ws.FutureTime(ci.NPCRemainingTime) };
        }

        private WPos? Place(Shot s)
        {
            if (s.By.CastInfo is not { } ci || ci.Action.ID != s.A)
                return null;
            return ws.Actors.Find(ci.TargetID)?.Position ?? ci.LocXZ; // itself, another one, or a place on the floor
        }

        // Guard, every frame before Mend: in the last second of such a cast, whose spot does VBM mark?
        public void Look(AIHints hints, float now)
        {
            Tick();
            if (_live.Count == 0 || now - _lookAt is >= 0 and < 0.24f)
                return;
            var t = ws.CurrentTime;
            var soon = false;
            foreach (var s in _live.Values)
                if ((s.At - t).TotalSeconds is < 1 and > -0.3)
                    (soon, s.From) = (true, Place(s) ?? s.From);
            if (!soon)
                return;
            (_lookAt, _looked) = (now, true);
            _zoned.Clear();
            foreach (var x in ws.Actors)
                if (IsPerson(x))
                    foreach (var (sdf, act, _) in hints.ForbiddenZones)
                        if ((act - t).TotalSeconds < 1.5 && sdf.Distance(x.Position) <= 0)
                        {
                            _zoned.Add(x.InstanceID);
                            break;
                        }
        }

        // Guard, every frame after Look: the zone VBM lacks. Returns how many it added. first = also what only a sign says
        public int Mend(AIHints hints, bool act, bool first = false)
        {
            Marks.Clear();
            if (_live.Count == 0)
                return 0;
            var now = ws.CurrentTime;
            var zones = hints.ForbiddenZones;
            int vbm = zones.Count, added = 0;
            foreach (var (id, s) in _live)
            {
                if ((now - s.At).TotalSeconds > 2)
                {
                    _live.Remove(id); // the cast was broken off
                    continue;
                }
                if (!act || Place(s) is not { } from || ws.Party.Player() is not { } me)
                    continue;
                if (Known.Rules.TryGetValue(s.A, out var rule) && rule.Proven)
                {
                    if (rule.Far > 0 ? !AddFar(hints, vbm, s, from, rule.Far, me.Position) : !AddCover(hints, vbm, s, from, rule.Cover!, me.Position))
                        continue;
                    LastWhy = rule.Text;
                }
                else if (!first || !(FirstSight.Fades(s.A) ? GuessFar(hints, vbm, s, from, rule?.Ring ?? FirstSight.Ring, me.Position) : FirstSight.Hides(s.A) && GuessCover(hints, vbm, s, from, me)))
                    continue;
                s.Shown = true;
                LastMark = s.A;
                ++added;
            }
            if (added > 0)
                zones.Sort((l, r) => l.activation.CompareTo(r.activation)); // VBM keeps them sorted (AIHints.Normalize)
            return added;
        }

        private bool Marked(AIHints hints, int count, Shot s, WPos p)
        {
            for (var i = 0; i < count; ++i)
                if (Math.Abs((hints.ForbiddenZones[i].activation - s.At).TotalSeconds) < 1.5 && hints.ForbiddenZones[i].shape.Distance(p) <= 0)
                    return true;
            return false;
        }

        private bool AddFar(AIHints hints, int vbm, Shot s, WPos from, float far, WPos me)
        {
            // VBM has as much already? (points near the rim)
            var seen = 0;
            for (var k = 0; k < 8; ++k)
                seen += Marked(hints, vbm, s, from + (far - 1) * (k * 45f).Degrees().ToDirection()) ? 1 : 0;
            var ring = new AOEShapeCircle(far);
            if (seen >= 6 || !Repairs.Watch.WayOut(hints, ring, from, default, me))
                return false;
            hints.AddForbiddenZone(ring, from, default, s.At, s.By.InstanceID);
            Marks.Add((ring, from, default, false));
            return true;
        }

        // never seen, but the game marks it as fading: the widest ring one can still get out of on this floor in time
        private bool GuessFar(AIHints hints, int vbm, Shot s, WPos from, float want, WPos me)
        {
            if (s.Ring < 0)
            {
                s.Ring = 0;
                var left = MathF.Max(0, (float)(s.At - ws.CurrentTime).TotalSeconds);
                for (var d = want; d >= 5 && s.Ring == 0; d -= 3)
                    if (d - (me - from).Length() <= 6 * left + 1 && Free(hints, vbm, s, from, d, me))
                        s.Ring = d;
            }
            if (s.Ring <= 0 || !Free(hints, vbm, s, from, s.Ring, me) || !AddFar(hints, vbm, s, from, s.Ring, me))
                return false;
            LastWhy = string.Create(CultureInfo.InvariantCulture, $"the game's marker says it hurts less the further away you are, {s.Ring:0}y");
            return true;
        }

        // is there floor outside the ring that VBM does not forbid? A guess must never argue with what VBM knows
        private bool Free(AIHints hints, int vbm, Shot s, WPos from, float far, WPos me)
        {
            if ((me - from).LengthSq() >= far * far)
                return true;
            for (var k = 0; k < 16; ++k)
            {
                var dir = (k * 22.5f).Degrees().ToDirection();
                for (var d = 1; d <= 30; ++d)
                {
                    var p = me + dir * d;
                    if (!hints.PathfindMapBounds.Contains(p - hints.PathfindMapCenter))
                        break;
                    if ((p - from).LengthSq() >= far * far && !Marked(hints, vbm, s, p))
                        return true;
                }
            }
            return false;
        }

        private readonly List<(float X, float Z)> _others = [];
        private readonly List<Thing> _things = [];
        // never seen, but one can hide from it: where do the others stand? Asked four times a second in the last eight
        private bool GuessCover(AIHints hints, int vbm, Shot s, WPos from, Actor me)
        {
            // the author of the boss's module says it is a hit on everyone, wherever they stand
            if (Real)
                foreach (var d in hints.PredictedDamage)
                    if (d.Type == AIHints.PredictedDamageType.Raidwide && Math.Abs((d.Activation - s.At).TotalSeconds) < 1)
                        return false;
            var now = ws.CurrentTime;
            if (now >= s.Asked && (s.At - now).TotalSeconds < 8)
            {
                s.Asked = now.AddSeconds(0.25);
                _others.Clear();
                foreach (var x in ws.Actors)
                    if (x != me && IsPerson(x))
                        _others.Add((x.Position.X, x.Position.Z));
                Around(s.By, from, _things);
                var c = FirstSight.Crowd(from.X, from.Z, _others, _things);
                if (c.Share >= FirstSight.Need(c.All) || s.Oid != 0 && c.Oid == s.Oid && c.Share >= 0.4f)
                {
                    s.Oid = c.Oid;
                    s.Behind.Clear();
                    // of that kind the ones they really chose
                    foreach (var x in ws.Actors)
                        if (x.OID == c.Oid && !x.IsDead)
                        {
                            var n = 0;
                            foreach (var (px, pz) in _others)
                                n += FirstSight.Shaded(from.X, from.Z, x.Position.X, x.Position.Z, px, pz) ? 1 : 0;
                            if (n >= 2 || n * 4 >= c.Behind)
                                s.Behind.Add(x.InstanceID);
                        }
                    LastWhy = string.Create(CultureInfo.InvariantCulture, $"one can hide from it, and {c.Behind} of {c.All} others stand behind the same kind of object");
                }
                else
                    s.Oid = 0;
            }
            return s.Oid != 0 && AddCover(hints, vbm, s, from, new(s.Oid, FirstSight.Half, FirstSight.Behind, 0, 0, 0), me.Position, s.Behind);
        }

        // objects that could give cover: not many of a kind, and not the ones right at its source
        private void Around(Actor by, WPos from, List<Thing> to)
        {
            to.Clear();
            var kinds = new Dictionary<uint, int>();
            foreach (var x in ws.Actors)
                if (Stands(x, by, from))
                {
                    kinds[x.OID] = kinds.GetValueOrDefault(x.OID) + 1;
                    to.Add(new(x.OID, x.Position.X, x.Position.Z));
                }
            to.RemoveAll(t => kinds[t.Oid] > 12);
            if (to.Count > 40)
                to.RemoveRange(40, to.Count - 40);
        }

        private const float Reach = FirstSight.Reach; // how long the strip behind an object is taken to be
        private bool AddCover(AIHints hints, int vbm, Shot s, WPos from, Shade c, WPos me, HashSet<ulong>? only = null)
        {
            var strips = new List<DistFn>();
            var left = MathF.Max(0, (float)(s.At - ws.CurrentTime).TotalSeconds);
            var ok = false;
            foreach (var x in ws.Actors)
            {
                if (x.OID != c.Oid || x.IsDead || only != null && !only.Contains(x.InstanceID) || (x.Position - from).Length() is var len && (len < c.Near || len < 0.5f))
                    continue;
                var dir = (x.Position - from) / len;
                var start = x.Position + dir * c.Behind;
                // a spot there that VBM does not forbid, on the floor and near enough to walk to
                var fits = false;
                for (var d = 0.5f; d <= Reach && !fits; d += 1.5f)
                {
                    var p = start + dir * d;
                    fits = hints.PathfindMapBounds.Contains(p - hints.PathfindMapCenter) && !Marked(hints, vbm, s, p) && (p - me).Length() <= 6 * left + 1.5f;
                }
                if (!fits)
                    continue;
                ok = true;
                strips.Add(ShapeDistance.Rect(start, dir, Reach, 0, c.Half));
                Marks.Add((new AOEShapeRect(Reach, c.Half), start, Angle.FromDirection(dir), true));
            }
            if (!ok)
                return false;
            hints.AddForbiddenZone(-ShapeDistance.Union(strips), s.At, s.By.InstanceID);
            return true;
        }

        public void Landed(Actor a, ActorCastEvent ev)
        {
            // what hurts them right after an attack that names nobody explains a death just as well
            foreach (var o in _open)
                if (o.L.Silent)
                    foreach (var t in ev.Targets)
                        if (o.Ids.IndexOf(t.ID) is >= 0 and var i && Damage(t) is var d && d > 0 && ws.Actors.Find(t.ID) is { HPMP.MaxHP: > 0 } x && d >= 0.3f * x.HPMP.MaxHP && !x.IsDead)
                            o.Hurt.Add(t.ID);
            Tick();
            if (!_live.Remove(a.InstanceID, out var shot) || shot.A != ev.Action.ID)
                return;
            var from = ws.Actors.Find(ev.MainTargetID)?.Position ?? new WPos(ev.TargetPos.X, ev.TargetPos.Z);
            var l = new Landing { Action = shot.A, Day = Day, X = from.X, Z = from.Z, Silent = ev.Targets.Count == 0 };
            // kept for later fights only when Guard looked on, and when it landed where its cast said it would
            var open = new Open { At = ws.CurrentTime, L = l, Shown = shot.Shown, Seen = _looked && shot.From is { } told && (told - from).LengthSq() <= 9 };
            var me = ws.Party.Player()?.InstanceID ?? 0;
            var thrown = 0;
            foreach (var x in ws.Actors)
            {
                if (!IsPerson(x) || x.HPMP.MaxHP == 0)
                    continue;
                var (hit, dmg) = (false, 0);
                foreach (var t in ev.Targets)
                    if (t.ID == x.InstanceID)
                    {
                        hit = true;
                        dmg += Damage(t);
                        foreach (var e in t.Effects)
                            thrown += e.Type is ActionEffectType.Knockback or ActionEffectType.Attract1 or ActionEffectType.Attract2 or ActionEffectType.AttractCustom1 or ActionEffectType.AttractCustom2 or ActionEffectType.AttractCustom3 ? 1 : 0;
                    }
                open.Ids.Add(x.InstanceID);
                l.Who.Add(new(x.Position.X, x.Position.Z, dmg / (float)x.HPMP.MaxHP, hit, false, _zoned.Contains(x.InstanceID), x.InstanceID == me));
            }
            if (l.Who.Count < 3)
                return;
            if (l.Silent)
            {
                open.Party = [];
                for (var i = 0; i < PartyState.MaxPartySize; ++i)
                    if (ws.Party[i] is { IsDead: false } p)
                        open.Party.Add(new((byte)i, (byte)p.Role, p.Position.X, p.Position.Z, false));
            }
            l.Pushes = thrown * 2 > l.Who.Count(s => s.Hit) && thrown > 0;
            Around(a, from, l.Things);
            _open.Add(open);
        }

        private static bool Stands(Actor x, Actor by, WPos from)
            => x.Type is ActorType.Enemy or ActorType.EventObj && x.InstanceID != by.InstanceID && !x.IsDead && x.OID != 0 && (x.Position - from).LengthSq() is > 4 and < 3600;

        private static int Damage(ActorCastEvent.Target t)
        {
            var dmg = 0;
            foreach (var e in t.Effects)
                if (e.Type is ActionEffectType.Damage or ActionEffectType.BlockedDamage or ActionEffectType.ParriedDamage)
                    dmg += e.DamageHealValue;
            return dmg;
        }

        // someone fell. Returns the attack that names nobody and landed on them just before (0 = none); stood = where the party was
        // then, told once
        public uint Fell(Actor a, out List<BossMemory.Stand>? stood)
        {
            uint by = 0;
            stood = null;
            foreach (var o in _open)
                if (o.Ids.IndexOf(a.InstanceID) is >= 0 and var i && (ws.CurrentTime - o.At).TotalSeconds <= Fall && !(o.L.Silent && o.Hurt.Contains(a.InstanceID)))
                {
                    o.L.Who[i] = o.L.Who[i] with { Fell = true };
                    if (o.L.Silent)
                    {
                        by = o.L.Action;
                        (stood, o.Party) = (o.Party, null);
                    }
                }
            return by;
        }

        private void Tick()
        {
            for (var i = 0; i < _open.Count; ++i)
                if ((ws.CurrentTime - _open[i].At).TotalSeconds > Fall)
                {
                    var (l, shown, seen) = (_open[i].L, _open[i].Shown, _open[i].Seen);
                    _open.RemoveAt(i--);
                    if (!seen || l.Silent && !l.Who.Exists(s => s.Fell) && !Known.Past.ContainsKey(l.Action) && !Habitual(l))
                        continue; // most casts that name nobody are only for show
                    l.Name = Service.LuminaRow<Lumina.Excel.Sheets.Action>(l.Action)?.Name.ToString().Replace('\t', ' ') ?? "";
                    Pull.Add(l);
                    Known.Add(l);
                    OnLanding?.Invoke(l, shown);
                    // what this landing changes, worked out next to the game
                    var rows = Known.Past[l.Action].ToArray();
                    if (Service.IsMock)
                        Known.Rules[l.Action] = Learn(rows);
                    else
                        _thinking.Add(Task.Run(() => (l.Action, Learn(rows))));
                }
            while (_thinking.Count > 0 && _thinking[0].IsCompleted) // in the order they landed
            {
                if (_thinking[0].IsCompletedSuccessfully)
                    Known.Rules[_thinking[0].Result.A] = _thinking[0].Result.R;
                _thinking.RemoveAt(0);
            }
        }

        // the pull is over: nothing more to wait for
        public void End()
        {
            foreach (var o in _open)
                o.At = DateTime.MinValue;
            Tick();
        }
    }
}
