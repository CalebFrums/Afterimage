// BossMemory: what this boss does next, 5-30 seconds ahead.
//
// Two sources, both keyed by the game's own action ids:
//   memory   our own small recordings of earlier pulls: where the last few casts and their gaps match an earlier pull, and
//            which big hits followed there
//   library  cactbot's hand-written duty timelines (OverlayPlugin/cactbot, Apache License 2.0, see
//            THIRD-PARTY.md), packed by Brain\tools\pack_timelines.py; a clock that enemy actions set
//
// These are our own small recordings; VBM's replays are never touched. One file per
// boss in %APPDATA%\vbm\afterimage\fights, one deflated block per pull, only ever appended to. A fight loads its own boss's
// last pulls and nothing else.
//
// For other modules (AppDomain data, BCL types only, survives hot reloads):
//   "Afterimage.BossMemory.Ahead" = Func<object, float, float[]?>  (WorldState, horizon in seconds) ->
//        groups of 6 floats, soonest first: seconds until it lands, share of max HP, tankbuster (1) or party hit (0), chance
//        0..1, source (1 library, 2 memory), action id; null = nothing known
using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace AfterimageBrain;

public sealed class BossMemory
{
    public const float Big = 0.20f;      // share of max HP that makes a hit worth knowing
    public const float HitDelay = 0.4f;  // HitSizes reports a hit this long after it landed (it waits for all targets)
    public const int KeepPulls = 12;     // earlier pulls looked at
    public const float Hurt = 0.35f;     // share of max HP lost that marks a bad place to stand
    private const float Horizon = 32;
    private const int Depth = 5;

    public readonly record struct Stand(byte Slot, byte Role, float X, float Z, bool Hurt);

    // you walked another way than the automatic movement wanted, for this long (Next = the attack that was coming)
    public readonly record struct Over(float T, float Dur, uint Next, float X0, float Z0, float X1, float Z1, bool Hurt);

    // ---------------------------------------------------------------- one pull
    public sealed class Pull
    {
        public string Fight = "", Day = "";
        public uint Zone;
        public float End;
        public readonly List<(float T, uint A)> Tok = [(0, 0)];                        // casts started (0 = the pull itself)
        public readonly List<(float T, uint A)> Acts = [];                             // enemy actions that went off
        public readonly List<(float T, uint A, float Share, bool Buster)> Hits = [];   // big hits
        public readonly List<(float T, uint A, List<Stand> Who)> Spots = [];           // where everyone stood when it landed
        public readonly List<Over> Overs = [];                                         // where you took over from the automatic movement
        public readonly List<(float T, int Slot)> Deaths = [];                         // who fell when (not in the oldest recordings)
        public readonly List<(float T, ArenaShape Shape)> Floors = [];                 // the floor from this moment on, as VBM drew it (from Guard v7 on)

        // the floor people stood on at this moment (null = not written down)
        public ArenaShape? FloorAt(float t)
        {
            ArenaShape? res = null;
            foreach (var (from, s) in Floors)
                if (from <= t || res == null)
                    res = s;
                else
                    break;
            return res;
        }

        // only a real change (a tenth or more): some fights redraw their outline all the time
        public void Floor(float t, ArenaShape s)
        {
            if (Floors.Count == 0 || !ReferenceEquals(_floorSeen, s) && !Floors[^1].Shape.Same(s))
                Floors.Add((t, s));
            _floorSeen = s;
        }
        private ArenaShape? _floorSeen;

        // did something hurt you between these moments?
        public bool HurtMe(float from, float to) => Spots.Exists(s => s.T >= from && s.T <= to && s.Who.Exists(w => w.Slot == 0 && w.Hurt));

        public void Cast(float t, uint a)
        {
            if (!(Tok[^1].A == a && t - Tok[^1].T < 1.5f))
                Tok.Add((t, a));
        }

        public void Act(float t, uint a)
        {
            for (var i = Acts.Count - 1; i >= 0 && t - Acts[i].T < 1.5f; --i)
                if (Acts[i].A == a)
                    return;
            Acts.Add((t, a));
        }

        public void Hit(float t, uint a, float share, bool buster)
        {
            if (share < Big)
                return;
            for (var i = Hits.Count - 1; i >= 0 && t - Hits[i].T < 1.5f; --i)
                if (Hits[i].A == a)
                    return;
            Hits.Add((t, a, share, buster));
        }

        // targets of one attack come as several events: 0.6s of them are one moment
        public void Spot(float t, uint a, List<Stand> who)
        {
            for (var i = Spots.Count - 1; i >= 0 && t - Spots[i].T <= 0.6f; --i)
                if (Spots[i].A == a)
                {
                    var had = Spots[i].Who;
                    foreach (var w in who)
                    {
                        var j = had.FindIndex(x => x.Slot == w.Slot);
                        if (j < 0) had.Add(w);
                        else if (w.Hurt && !had[j].Hurt) had[j] = had[j] with { Hurt = true };
                    }
                    return;
                }
            Spots.Add((t, a, who));
        }

        public void Died(float t, int slot)
        {
            Deaths.Add((t, slot));
            for (var i = Spots.Count - 1; i >= 0 && t - Spots[i].T <= 1.5f; --i)
                if (Spots[i].Who.FindIndex(x => x.Slot == slot) is >= 0 and var j)
                    Spots[i].Who[j] = Spots[i].Who[j] with { Hurt = true };
        }

        public string Save()
        {
            var c = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.Append("R\t").Append(Fight).Append('\t').Append(Zone).Append('\t').Append(Day).Append('\t').Append(End.ToString("0.0", c)).Append('\n');
            foreach (var (t, a) in Tok.Skip(1)) sb.Append("S\t").Append(t.ToString("0.0", c)).Append('\t').Append(a).Append('\n');
            foreach (var (t, a) in Acts) sb.Append("A\t").Append(t.ToString("0.0", c)).Append('\t').Append(a).Append('\n');
            foreach (var (t, a, s, b) in Hits) sb.Append("H\t").Append(t.ToString("0.0", c)).Append('\t').Append(a).Append('\t').Append(b ? 'b' : 'r').Append('\t').Append(s.ToString("0.##", c)).Append('\n');
            foreach (var (t, a, who) in Spots)
            {
                sb.Append("P\t").Append(t.ToString("0.0", c)).Append('\t').Append(a).Append('\t');
                foreach (var w in who) sb.Append(w.Slot).Append(',').Append(w.Role).Append(',').Append(w.X.ToString("0.0", c)).Append(',').Append(w.Z.ToString("0.0", c)).Append(w.Hurt ? ",1;" : ",0;");
                sb.Append('\n');
            }
            foreach (var (t, s) in Floors)
                sb.Append(c, $"G\t{t:0.0}\t{s.Save()}\n");
            foreach (var (t, slot) in Deaths)
                sb.Append(c, $"D\t{t:0.0}\t{slot}\n");
            foreach (var o in Overs)
                sb.Append(c, $"O\t{o.T:0.0}\t{o.Next}\t{o.Dur:0.0}\t{o.X0:0.0}\t{o.Z0:0.0}\t{o.X1:0.0}\t{o.Z1:0.0}\t{(o.Hurt ? 1 : 0)}\n");
            return sb.ToString();
        }

        public static Pull? Load(string text)
        {
            var c = CultureInfo.InvariantCulture;
            Pull? p = null;
            try
            {
                foreach (var line in text.Split('\n'))
                {
                    var f = line.Split('\t');
                    if (f[0] == "R" && f.Length >= 5)
                        p = new() { Fight = f[1], Zone = uint.Parse(f[2], c), Day = f[3], End = float.Parse(f[4], c) };
                    else if (p == null || f.Length < 3) continue;
                    else if (f[0] == "S") p.Tok.Add((float.Parse(f[1], c), uint.Parse(f[2], c)));
                    else if (f[0] == "G") { if (ArenaShape.Load(f[2]) is { } g) p.Floors.Add((float.Parse(f[1], c), g)); }
                    else if (f[0] == "D") p.Deaths.Add((float.Parse(f[1], c), int.Parse(f[2], c)));
                    else if (f[0] == "A") p.Acts.Add((float.Parse(f[1], c), uint.Parse(f[2], c)));
                    else if (f[0] == "H" && f.Length >= 5) p.Hits.Add((float.Parse(f[1], c), uint.Parse(f[2], c), float.Parse(f[4], c), f[3] == "b"));
                    else if (f[0] == "O" && f.Length >= 9)
                        p.Overs.Add(new(float.Parse(f[1], c), float.Parse(f[3], c), uint.Parse(f[2], c), float.Parse(f[4], c), float.Parse(f[5], c), float.Parse(f[6], c), float.Parse(f[7], c), f[8] == "1"));
                    else if (f[0] == "P" && f.Length >= 4)
                        p.Spots.Add((float.Parse(f[1], c), uint.Parse(f[2], c), [.. f[3].Split(';', StringSplitOptions.RemoveEmptyEntries).Select(x => x.Split(',')).Where(x => x.Length == 5)
                            .Select(x => new Stand(byte.Parse(x[0], c), byte.Parse(x[1], c), float.Parse(x[2], c), float.Parse(x[3], c), x[4] == "1"))]));
                }
            }
            catch (FormatException) { return null; }
            catch (OverflowException) { return null; }
            return p;
        }
    }

    // ---------------------------------------------------------------- the recordings on disk: [int length][deflated text] ...
    public static class Files
    {
        private const int MaxBlock = 4 << 20;

        public static string PathOf(string dir, string fight) => Path.Combine(dir, string.Concat(fight.Where(ch => char.IsAsciiLetterOrDigit(ch) || ch == '_')) + ".pbf");

        public static void Append(string path, Pull p)
        {
            using var ms = new MemoryStream();
            using (var z = new DeflateStream(ms, CompressionLevel.SmallestSize, true))
                z.Write(Encoding.ASCII.GetBytes(p.Save()));
            using var f = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read);
            f.SetLength(GoodLength(f)); // a block cut off by a crash would hide everything written after it
            f.Seek(0, SeekOrigin.End);
            f.Write(BitConverter.GetBytes((int)ms.Length));
            ms.WriteTo(f);
        }

        private static long GoodLength(FileStream f)
        {
            long at = 0;
            Span<byte> n = stackalloc byte[4];
            while (at + 4 <= f.Length)
            {
                f.Seek(at, SeekOrigin.Begin);
                f.ReadExactly(n);
                var len = BitConverter.ToInt32(n);
                if (len is <= 0 or > MaxBlock || at + 4 + len > f.Length)
                    break;
                at += 4 + len;
            }
            return at;
        }

        // the newest 'last' pulls, oldest first; only those are unpacked
        public static List<Pull> Read(string path, int last)
        {
            var res = new List<Pull>();
            if (!File.Exists(path))
                return res;
            using var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var spots = new List<(long At, int Len)>();
            Span<byte> n = stackalloc byte[4];
            for (long at = 0; at + 4 <= f.Length;)
            {
                f.Seek(at, SeekOrigin.Begin);
                f.ReadExactly(n);
                var len = BitConverter.ToInt32(n);
                if (len is <= 0 or > MaxBlock || at + 4 + len > f.Length)
                    break;
                spots.Add((at + 4, len));
                at += 4 + len;
            }
            foreach (var (at, len) in spots.Skip(Math.Max(0, spots.Count - last)))
            {
                var buf = new byte[len];
                f.Seek(at, SeekOrigin.Begin);
                f.ReadExactly(buf);
                try
                {
                    using var z = new DeflateStream(new MemoryStream(buf), CompressionMode.Decompress);
                    using var r = new StreamReader(z, Encoding.ASCII);
                    if (Pull.Load(r.ReadToEnd()) is { } p)
                        res.Add(p);
                }
                catch (InvalidDataException) { } // one damaged pull is skipped
            }
            return res;
        }
    }

    // ---------------------------------------------------------------- the library: one duty's timeline as a clock
    public sealed class Entry
    {
        public float T, Before, After;
        public bool Start, Sync, Force;
        public float? Jump;
        public uint[] Ids = [];
        public char Mark = '-';              // cactbot calls it a raidwide (r), a big one (R) or a tankbuster (b)
    }

    public sealed class Library(List<Entry> all)
    {
        private readonly List<Entry> _force = [.. all.Where(e => e.Force && e.Jump != null)];
        private (float T, float Base)? _clock;
        public bool Synced => _clock != null;

        // pack: "PBTL" int count, count x (uint zone, int offset, int length), then deflated text blocks
        public static Library? Load(Stream pack, uint zone)
        {
            using var r = new BinaryReader(pack, Encoding.ASCII, true);
            if (r.ReadUInt32() != 0x4C544250)
                return null;
            var n = r.ReadInt32();
            var dataAt = 8 + 12L * n;
            for (var i = 0; i < n; ++i)
            {
                var (z, off, len) = (r.ReadUInt32(), r.ReadInt32(), r.ReadInt32());
                if (z != zone)
                    continue;
                pack.Seek(dataAt + off, SeekOrigin.Begin);
                using var d = new DeflateStream(new MemoryStream(r.ReadBytes(len)), CompressionMode.Decompress);
                using var t = new StreamReader(d, Encoding.ASCII);
                return Parse(t.ReadToEnd());
            }
            return null;
        }

        // lines: time, S|A, sync 0|1, before, after, jump or -, force 0|1, ids (comma), mark
        public static Library Parse(string text)
        {
            var c = CultureInfo.InvariantCulture;
            var res = new List<Entry>();
            foreach (var line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                var f = line.Split('\t');
                if (f.Length < 8) continue;
                res.Add(new() { T = float.Parse(f[0], c), Start = f[1] == "S", Sync = f[2] == "1", Before = float.Parse(f[3], c), After = float.Parse(f[4], c),
                    Jump = f[5] == "-" ? null : float.Parse(f[5], c), Force = f[6] == "1", Ids = [.. f[7].Split(',', StringSplitOptions.RemoveEmptyEntries).Select(x => uint.Parse(x, c))], Mark = f.Length > 8 && f[8].Length > 0 ? f[8][0] : '-' });
            }
            return new(res);
        }

        public void Feed(float t, uint a, bool start)
        {
            float? now = _clock == null ? null : At(t);
            Entry? best = null;
            foreach (var x in all)
            {
                if (x.Start != start || !x.Sync || Array.IndexOf(x.Ids, a) < 0)
                    continue;
                if (now is not { } n)
                {
                    best = x;
                    break;
                }
                if (x.T - x.Before <= n && n <= x.T + x.After && (best == null || MathF.Abs(x.T - n) < MathF.Abs(best.T - n)))
                    best = x;
            }
            if (best != null)
                _clock = (t, best.Jump ?? best.T);
        }

        private float At(float t)
        {
            var (at, b) = _clock!.Value;
            var now = b + t - at;
            foreach (var x in _force)
                if (b < x.T && x.T <= now)
                    return x.Jump!.Value + now - x.T;
            return now;
        }

        public List<(float When, Entry E)> Ahead(float t)
        {
            var res = new List<(float When, Entry E)>();
            if (_clock == null)
                return res;
            var now = At(t);
            foreach (var x in all)
                if (x.T - now is > -1 and < Horizon)
                    res.Add((t + x.T - now, x));
            foreach (var j in _force)
            {
                if (j.T <= now || j.T >= now + Horizon)
                    continue;
                res.RemoveAll(o => o.When > t + j.T - now + 0.1f);
                foreach (var x in all)
                    if (x.T > j.Jump!.Value && j.T - now + x.T - j.Jump.Value is < Horizon and var d)
                        res.Add((t + d, x));
            }
            return res;
        }
    }

    // ---------------------------------------------------------------- looking ahead
    public readonly record struct Call(float When, uint Action, float Share, bool Buster, float Chance, int Source);

    private List<Pull> _past = [];
    private Library? _lib;
    private Func<uint, (float Share, bool Buster)>? _sizeOf; // sizes known from other pulls and duties (HitSizes)
    private readonly Dictionary<uint, (float Share, bool Buster, HashSet<uint> Names)> _big = [];

    // casts that announce a hit: hit action -> cast ids (HitSizes links)
    public void Prepare(List<Pull> past, Library? lib, IReadOnlyDictionary<uint, uint>? links, Func<uint, (float Share, bool Buster)>? sizeOf)
    {
        _past = past;
        _lib = lib;
        _sizeOf = sizeOf;
        _big.Clear();
        _small.Clear();
        foreach (var g in past.SelectMany(p => p.Hits).GroupBy(h => h.A))
        {
            var shares = g.Select(h => h.Share).Order().ToList();
            var names = new HashSet<uint> { g.Key };
            if (links != null)
                foreach (var (cast, action) in links)
                    if (action == g.Key)
                        names.Add(cast);
            // what always goes off together with it carries its moment in the library too
            var count = new Dictionary<uint, int>();
            var total = 0;
            foreach (var p in past)
                foreach (var h in p.Hits)
                    if (h.A == g.Key)
                    {
                        ++total;
                        foreach (var x in p.Acts.Where(x => x.T >= h.T - 1.5f && x.T <= h.T + 0.9f).Select(x => x.A).Distinct())
                            count[x] = count.GetValueOrDefault(x) + 1;
                    }
            if (total >= 2)
                foreach (var (x, n) in count)
                    if (n >= 0.8f * total)
                        names.Add(x);
            _big[g.Key] = (shares[shares.Count / 2], g.Count(h => h.Buster) * 2 > g.Count(), names);
        }
    }

    public void Feed(float t, uint action, bool start) => _lib?.Feed(t, action, start);

    private readonly HashSet<uint> _small = []; // went off this pull without being a big hit

    // a hit just landed in this pull: from now on its next ones are known too (a first pull teaches its own second half)
    public void Landed(Pull cur, uint action, float share, bool buster, float at)
    {
        if (share < Big)
        {
            _small.Add(action);
            return;
        }
        if (_big.ContainsKey(action))
            return;
        var names = new HashSet<uint> { action };
        foreach (var x in cur.Acts)
            if (x.T >= at - 0.7f && x.T <= at + 0.5f)
                names.Add(x.A);
        _big[action] = (share, buster, names);
    }

    // earlier pulls at the same point: the longest run of last casts that matches, gaps included
    private List<(Pull P, float At)> Match(Pull cur, float now)
    {
        var tok = cur.Tok;
        var spots = new List<(Pull, float)>();
        for (var n = Math.Min(Depth, tok.Count); n > 0; --n)
        {
            var after = now - tok[^1].T;
            foreach (var g in _past)
            {
                var k = g.Tok;
                for (var j = n - 1; j < k.Count; ++j)
                {
                    var ok = true;
                    for (var m = 0; m < n && ok; ++m)
                        ok = k[j - m].A == tok[^(1 + m)].A && (m == n - 1 || MathF.Abs(k[j - m].T - k[j - m - 1].T - (tok[^(1 + m)].T - tok[^(2 + m)].T)) <= 3);
                    if (!ok || j + 1 < k.Count && after > k[j + 1].T - k[j].T + 1.5f || g.End - k[j].T < after + 3)
                        continue;
                    spots.Add((g, k[j].T + after));
                }
            }
            if (spots.Count > 0)
                return spots;
        }
        return spots;
    }

    // when do these attacks come next, from earlier pulls alone? (Lessons: attacks that hurt you before, dodgeable ones
    // included, which Ahead does not list). One entry per attack, the next landing within 'horizon' seconds.
    public List<(float When, uint Action, float Chance)> Watch(Pull cur, float now, IReadOnlyCollection<uint> ids, float horizon)
    {
        var res = new List<(float When, uint Action, float Chance)>();
        if (ids.Count == 0 || _past.Count == 0)
            return res;
        var spots = Match(cur, now);
        foreach (var a in ids)
        {
            var l = new List<float>();
            foreach (var (p, at) in spots)
                foreach (var s in p.Spots)
                    if (s.A == a && s.T - at is > 0 and var d && d < horizon)
                    {
                        l.Add(d);
                        break; // the next one only (they are in order)
                    }
            if (l.Count == 0 || l.Count < 0.5f * spots.Count)
                continue;
            l.Sort();
            res.Add((now + l[l.Count / 2], a, l.Count / (float)spots.Count));
        }
        res.Sort((x, y) => x.When.CompareTo(y.When));
        return res;
    }

    public List<Call> Ahead(Pull cur, float now)
    {
        var res = new List<Call>();
        var spots = Match(cur, now);
        var mem = new Dictionary<uint, List<Call>>();
        if (spots.Count > 0)
        {
            var seen = new Dictionary<(uint A, int Nth), List<float>>();
            foreach (var (p, at) in spots)
            {
                var nth = new Dictionary<uint, int>();
                foreach (var h in p.Hits)
                    if (h.T - at is > 0 and < Horizon and var d)
                    {
                        var i = nth.GetValueOrDefault(h.A);
                        nth[h.A] = i + 1;
                        if (!seen.TryGetValue((h.A, i), out var l))
                            seen[(h.A, i)] = l = [];
                        l.Add(d);
                    }
            }
            foreach (var ((a, _), l) in seen)
            {
                var chance = l.Count / (float)spots.Count;
                if (chance < 0.5f || !_big.TryGetValue(a, out var b))
                    continue;
                l.Sort();
                var mid = l.Count % 2 == 1 ? l[l.Count / 2] : (l[l.Count / 2 - 1] + l[l.Count / 2]) / 2;
                if (!mem.TryGetValue(a, out var ml))
                    mem[a] = ml = [];
                ml.Add(new(now + mid, a, b.Share, b.Buster, chance, 2));
            }
        }
        var lib = new Dictionary<uint, List<Call>>();
        if (_lib is { Synced: true })
            foreach (var (when, e) in _lib.Ahead(now))
            {
                var ids = e.Ids;
                var chance = 0.9f;
                uint hit = 0;
                (float Share, bool Buster) size = default;
                foreach (var (a, b) in _big)
                    if (Array.Exists(ids, b.Names.Contains))
                        (hit, size) = (a, (b.Share, b.Buster));
                var small = false;
                if (hit == 0 && _sizeOf != null)
                    foreach (var id in ids)
                        if (_sizeOf(id) is { Share: > 0 } s)
                        {
                            if (s.Share >= Big) (hit, size) = (id, s);
                            else small = true;
                        }
                // never landed on us yet: cactbot's word for it, with a typical size (a guess, so a lower chance)
                if (hit == 0 && !small && e.Mark != '-' && ids.Length > 0 && !Array.Exists(ids, _small.Contains))
                    (hit, size, chance) = (ids[0], e.Mark switch { 'R' => (0.45f, false), 'b' => (0.6f, true), _ => (0.25f, false) }, 0.6f);
                if (hit == 0)
                    continue;
                if (!lib.TryGetValue(hit, out var ll))
                    lib[hit] = ll = [];
                if (!ll.Any(c => MathF.Abs(c.When - when) < 1.5f)) // a cast's start and its hit are two entries
                    ll.Add(new(when, hit, size.Share, size.Buster, chance, 1));
            }
        foreach (var a in mem.Keys.Union(lib.Keys))
        {
            var m = mem.GetValueOrDefault(a);
            var l = lib.GetValueOrDefault(a);
            res.AddRange(m != null && (spots.Count >= 2 || l == null) ? m : l!);
        }
        res.Sort((x, y) => x.When.CompareTo(y.When));
        return res;
    }
}
