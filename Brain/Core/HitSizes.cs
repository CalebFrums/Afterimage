// HitSizes: how hard each enemy attack hits, remembered across restarts and shared by every module.
//
// Why: a boss module says that a hit is coming, not how big it is. The same attack hits for nearly the same share of max HP every time (median spread 8% over 122 actions).
//
// What a sample is: share of max HP one landing of an action took, with known damage reduction on the target / source divided
// out (so a mitigated pull does not teach "this is small") and members carrying damage-taken-up stacks left out when possible.
//   raidwide sample = median over the non-tanks when 60%+ of the living party (3+) was hit within 0.4s by one action
//   buster sample   = the tank's share when only 1-2 members were hit and the worst hit one is a tank
// The last 9 samples of each action are kept; the size is their median.
//
// Sources: Core\HitSizes.seed.tsv (built from recorded pulls, embedded in the DLL) and
// %APPDATA%\vbm\afterimage-hitsizes.tsv (what the live game added; newer samples win). Testers never read or write that file.
//
// For other modules (AppDomain data, BCL types only, so hot reloads of any DLL cannot break it):
//   "Afterimage.HitSizes.Observe" = Action<object, string>                  (WorldState, fight name): call every frame
//   "Afterimage.HitSizes.Predict" = Func<object, string, float, bool, float[]?>  (WorldState, fight name, seconds until the
//        predicted hit, tankbuster?) -> [share of max HP, samples, confidence (2 = the cast is known, 1 = this fight's typical
//        hit), magic share 0..1], or null when nothing is known. Shares are unmitigated: callers add shields and stacks.
//   "Afterimage.HitSizes.Incoming" = Func<object, float[]?>  (WorldState) -> [seconds until it lands, share, samples, magic]
//        of the soonest enemy cast that (nearly) always ends in a raidwide, whether or not the boss module predicts it.
using System.Globalization;
using System.Runtime.CompilerServices;
using BossMod;

namespace AfterimageBrain;

public sealed class HitSizes
{
    public const string ObserveKey = "Afterimage.HitSizes.Observe";
    public const string PredictKey = "Afterimage.HitSizes.Predict";
    public const string IncomingKey = "Afterimage.HitSizes.Incoming";
    private const string OwnerKey = "Afterimage.HitSizes.Owner";
    public const int MaxSamples = 9;

    public sealed class Entry
    {
        public readonly List<float> Rw = [], Tb = []; // newest last
        public float Magic = -1;                      // share of magic hits (-1 = unknown)
    }

    public sealed class Table
    {
        public readonly Dictionary<uint, Entry> Actions = [];
        public readonly Dictionary<uint, uint> Links = [];                // cast id -> the action that does the damage (same source or name)
        public readonly Dictionary<string, HashSet<uint>> Fights = [];    // boss module name -> actions seen in it
        public readonly Dictionary<uint, (int Ends, int Hits)> Casts = []; // finished casts of it / how many ended in a raidwide

        public void AddCast(uint cast, bool hit)
        {
            var c = Casts.GetValueOrDefault(cast);
            Casts[cast] = c.Ends >= 200 ? (c.Ends / 2 + 1, c.Hits / 2 + (hit ? 1 : 0)) : (c.Ends + 1, c.Hits + (hit ? 1 : 0));
        }

        public void Add(uint action, bool buster, float share, bool magic, string fight)
        {
            if (!Actions.TryGetValue(action, out var e))
                Actions[action] = e = new();
            var list = buster ? e.Tb : e.Rw;
            list.Add(share);
            if (list.Count > MaxSamples)
                list.RemoveAt(0);
            e.Magic = e.Magic < 0 ? (magic ? 1 : 0) : e.Magic * 0.7f + (magic ? 0.3f : 0);
            if (fight.Length > 0)
            {
                if (!Fights.TryGetValue(fight, out var set))
                    Fights[fight] = set = [];
                set.Add(action);
            }
        }

        public string Save()
        {
            var sb = new System.Text.StringBuilder();
            string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
            foreach (var (id, e) in Actions.OrderBy(kv => kv.Key))
                sb.Append("A\t").Append(id).Append('\t').Append(string.Join(',', e.Rw.Select(F))).Append('\t').Append(string.Join(',', e.Tb.Select(F))).Append('\t').Append(F(e.Magic)).Append('\n');
            foreach (var (c, a) in Links.OrderBy(kv => kv.Key))
                sb.Append("L\t").Append(c).Append('\t').Append(a).Append('\n');
            foreach (var (c, v) in Casts.Where(kv => kv.Value.Hits > 0).OrderBy(kv => kv.Key))
                sb.Append("C\t").Append(c).Append('\t').Append(v.Ends).Append('\t').Append(v.Hits).Append('\n');
            foreach (var (f, set) in Fights.OrderBy(kv => kv.Key, StringComparer.Ordinal))
                sb.Append("F\t").Append(f).Append('\t').Append(string.Join(',', set.OrderBy(x => x))).Append('\n');
            return sb.ToString();
        }

        public static Table Load(string text)
        {
            var t = new Table();
            foreach (var line in text.Split('\n'))
            {
                var p = line.TrimEnd('\r').Split('\t');
                try
                {
                    float[] Floats(string s) => s.Length == 0 ? [] : [.. s.Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).Where(x => x is > 0 and < 20)];
                    if (p[0] == "A" && p.Length >= 5)
                    {
                        var e = new Entry { Magic = float.Parse(p[4], CultureInfo.InvariantCulture) };
                        e.Rw.AddRange(Floats(p[2]));
                        e.Tb.AddRange(Floats(p[3]));
                        t.Actions[uint.Parse(p[1])] = e;
                    }
                    else if (p[0] == "L" && p.Length >= 3)
                        t.Links[uint.Parse(p[1])] = uint.Parse(p[2]);
                    else if (p[0] == "C" && p.Length >= 4)
                        t.Casts[uint.Parse(p[1])] = (int.Parse(p[2]), int.Parse(p[3]));
                    else if (p[0] == "F" && p.Length >= 3)
                        t.Fights[p[1]] = [.. p[2].Split(',').Where(x => x.Length > 0).Select(uint.Parse)];
                }
                catch (FormatException) { } // a damaged line is skipped, the rest still counts
                catch (OverflowException) { }
            }
            return t;
        }
    }

    // ---------------------------------------------------------------- known damage reduction (share removed: physical, magic)
    private static readonly Dictionary<string, (float P, float M)> Reductions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Reprisal"] = (.10f, .10f), ["Feint"] = (.10f, .05f), ["Addle"] = (.05f, .10f),
        ["Troubadour"] = (.15f, .15f), ["Tactician"] = (.15f, .15f), ["Shield Samba"] = (.15f, .15f), ["Dismantled"] = (.10f, .10f),
        ["Dark Missionary"] = (.05f, .10f), ["Heart of Light"] = (.05f, .10f), ["Passage of Arms"] = (.15f, .15f),
        ["Sacred Soil"] = (.10f, .10f), ["Desperate Measures"] = (.10f, .10f), ["Fey Illumination"] = (0, .05f), ["Seraphic Illumination"] = (0, .05f),
        ["Temperance"] = (.10f, .10f), ["Collective Unconscious"] = (.10f, .10f), ["Kerachole"] = (.10f, .10f), ["Holos"] = (.10f, .10f),
        ["Taurochole"] = (.10f, .10f), ["Magick Barrier"] = (0, .10f), ["Sun Sign"] = (.10f, .10f), ["Exaltation"] = (.10f, .10f), ["Aquaveil"] = (.15f, .15f),
        ["Rampart"] = (.20f, .20f), ["Shadow Wall"] = (.30f, .30f), ["Shadowed Vigil"] = (.40f, .40f), ["Dark Mind"] = (.10f, .20f), ["Oblation"] = (.10f, .10f),
        ["Sentinel"] = (.30f, .30f), ["Guardian"] = (.40f, .40f), ["Holy Sheltron"] = (.15f, .15f), ["Sheltron"] = (.15f, .15f), ["Intervention"] = (.10f, .10f),
        ["Vengeance"] = (.30f, .30f), ["Damnation"] = (.40f, .40f), ["Bloodwhetting"] = (.10f, .10f), ["Raw Intuition"] = (.10f, .10f), ["Nascent Glint"] = (.10f, .10f),
        ["Nebula"] = (.30f, .30f), ["Great Nebula"] = (.40f, .40f), ["Camouflage"] = (.10f, .10f), ["Heart of Stone"] = (.15f, .15f), ["Heart of Corundum"] = (.15f, .15f),
        ["Third Eye"] = (.10f, .10f), ["Tengentsu"] = (.10f, .10f), ["Riddle of Earth"] = (.20f, .20f),
    };
    private static readonly Dictionary<uint, (float P, float M)> _reductionOf = [];
    private static (float P, float M) ReductionOf(uint sid)
    {
        if (_reductionOf.TryGetValue(sid, out var v))
            return v;
        try
        {
            var row = Service.LuminaRow<Lumina.Excel.Sheets.Status>(sid);
            v = row != null && Reductions.TryGetValue(row.Value.Name.ToString(), out var r) ? r : default;
        }
        catch { v = default; }
        return _reductionOf[sid] = v;
    }

    // what is left of a hit from this source on this target (1 = nothing up)
    public static float Remaining(Actor? source, Actor target, bool magic)
    {
        var left = 1f;
        foreach (var s in target.Statuses)
            if (s.ID != 0 && ReductionOf(s.ID) is var r && (r.P > 0 || r.M > 0))
                left *= 1 - (magic ? r.M : r.P);
        if (source != null)
            foreach (var s in source.Statuses)
                if (s.ID != 0 && ReductionOf(s.ID) is var r && (r.P > 0 || r.M > 0))
                    left *= 1 - (magic ? r.M : r.P);
        return MathF.Max(0.2f, left);
    }

    // ---------------------------------------------------------------- learning from one world
    public sealed class Learner
    {
        private readonly WorldState _ws;
        private readonly Action<uint, bool, float, bool, string> _sample;
        private readonly Action<uint, uint> _link;
        private readonly Action<uint, bool> _castDone;
        private readonly EventSubscription _sub;
        private readonly Dictionary<uint, Pending> _pending = [];
        private readonly List<(uint Cast, ulong Source, DateTime End, DateTime Seen, bool Hit)> _casts = [];
        public string Fight = "";

        private sealed class Pending
        {
            public DateTime First;
            public ulong Source;
            public string Fight = "";
            public int Alive;
            public bool Magic;
            public readonly Dictionary<ulong, (float Share, int Vuln, bool Tank, bool Known)> Hits = [];
        }

        public Learner(WorldState ws, Action<uint, bool, float, bool, string> sample, Action<uint, uint> link, Action<uint, bool> castDone)
        {
            (_ws, _sample, _link, _castDone) = (ws, sample, link, castDone);
            _sub = ws.Actors.CastEvent.Subscribe(OnCast);
        }

        public void Stop() => _sub.Dispose();

        // the party: slots 0-7, plus Duty Support allies when there is no other player
        private List<Actor> Party()
        {
            var res = new List<Actor>();
            var real = false;
            foreach (var (slot, a) in _ws.Party.WithSlot(excludeAlliance: true))
                real |= slot is > 0 and < PartyState.MaxPartySize && a.Type == ActorType.Player;
            foreach (var (slot, a) in _ws.Party.WithSlot(excludeAlliance: true))
                if ((slot < PartyState.MaxPartySize || !real) && a.HPMP.MaxHP > 0)
                    res.Add(a);
            return res;
        }

        private void OnCast(Actor src, ActorCastEvent ev)
        {
            if (src.IsAlly || src.Type is ActorType.Player or ActorType.Pet || ev.Action.Type != ActionType.Spell || ev.Action.ID <= 8 || _ws.IsPvPArea || IsAutoAttack(ev.Action.ID))
                return;
            List<Actor>? party = null;
            foreach (var tg in ev.Targets)
            {
                var dmg = 0;
                var magic = false;
                var landed = false;
                foreach (var e in tg.Effects)
                    if (!e.AtSource && !e.FromTarget && e.Type is ActionEffectType.Damage or ActionEffectType.BlockedDamage or ActionEffectType.ParriedDamage)
                    {
                        dmg += e.DamageHealValue;
                        magic |= e.DamageType == DamageType.Magic;
                        landed = true;
                    }
                if (!landed)
                    continue;
                party ??= Party();
                var who = party.FirstOrDefault(a => a.InstanceID == tg.ID);
                // The game reports damage AFTER shields (Arm and Hammer on a Dark Knight: 953 with a 6820 TBN up, 8717
                // without): a hit that got through ate the whole shield, so the shield goes back on top. Fully absorbed: it landed,
                // its size stays unknown. No damage and no shield: it missed or met an invulnerability.
                if (who == null || dmg <= 0 && who.HPMP.Shield <= 0)
                    continue;
                if (!_pending.TryGetValue(ev.Action.ID, out var p))
                    _pending[ev.Action.ID] = p = new() { First = _ws.CurrentTime, Source = src.InstanceID, Fight = Fight, Alive = party.Count(a => !a.IsDead) };
                p.Magic |= magic;
                // several hits on one member inside the window (multi-hit raidwides, one event each) count as one bigger hit
                var seen = p.Hits.TryGetValue(who.InstanceID, out var h);
                if (!seen)
                    h = (0, Vulnerability.Stacks(who), who.Role == Role.Tank, false);
                if (dmg > 0)
                {
                    var whole = dmg + (h.Known ? 0 : (float)who.HPMP.Shield); // the shield counts once
                    h = h with { Share = h.Share + whole / who.HPMP.MaxHP / Remaining(src, who, magic), Known = true };
                }
                p.Hits[who.InstanceID] = h;
            }
        }

        public void Update()
        {
            var now = _ws.CurrentTime;
            foreach (var a in _ws.Actors)
                if (!a.IsAlly && a.Type is not (ActorType.Player or ActorType.Pet) && a.CastInfo is { } ci && ci.IsSpell())
                {
                    var end = _ws.FutureTime(ci.NPCRemainingTime);
                    var i = _casts.Count - 1; // a plain loop: a lambda here cost 2 KB of garbage every frame
                    while (i >= 0 && !(_casts[i].Source == a.InstanceID && _casts[i].Cast == ci.Action.ID && Math.Abs((_casts[i].End - end).TotalSeconds) < 1))
                        --i;
                    if (i < 0)
                        _casts.Add((ci.Action.ID, a.InstanceID, end, now, false));
                    else
                        _casts[i] = (ci.Action.ID, a.InstanceID, end, now, _casts[i].Hit);
                }
            for (var i = _casts.Count - 1; i >= 0; --i)
            {
                var c = _casts[i];
                if ((now - c.End).TotalSeconds is <= 4 and > -120)
                    continue;
                _casts.RemoveAt(i);
                // only casts seen to their end (not interrupted, the caster did not die), with the party around
                if ((c.End - c.Seen).TotalSeconds < 0.6 && !_ws.IsPvPArea && (c.Hit || Party().Count(a => !a.IsDead && a.InCombat) >= 3))
                    _castDone(c.Cast, c.Hit);
            }
            if (_pending.Count == 0)
                return;
            foreach (var (action, p) in _pending.Where(kv => (now - kv.Value.First).TotalSeconds > 0.4 || now < kv.Value.First).ToList())
            {
                _pending.Remove(action);
                Finish(action, p);
            }
        }

        private void Finish(uint action, Pending p)
        {
            var n = p.Hits.Count;
            var all = p.Hits.Values.ToList();
            var raidwide = n >= 3 && n >= 0.6f * p.Alive;
            var buster = !raidwide && n <= 2 && p.Alive > 2 && all.OrderByDescending(h => h.Share).First().Tank;
            if (!raidwide && !buster)
                return;
            var pool = all.Where(h => h.Known && h.Tank == buster).ToList();
            // members with damage-taken-up stacks took more than the attack's own size: leave them out, or scale if all have some
            var clean = pool.Where(h => h.Vuln == 0).ToList();
            var shares = (clean.Count > 0 ? clean.Select(h => h.Share) : pool.Select(h => h.Share / (1 + 0.2f * Math.Min(h.Vuln, 5)))).OrderBy(x => x).ToList();
            if (shares.Count > 0)
            {
                var size = raidwide ? shares[shares.Count / 2] : shares[^1];
                if (size is < 0.01f or > 15)
                    return;
                _sample(action, buster, MathF.Round(size, 3), p.Magic, p.Fight);
            }
            // the cast that announced it, when another action id does the damage: same caster, or the same name
            for (var i = 0; i < _casts.Count; ++i)
            {
                var c = _casts[i];
                if (Math.Abs((p.First - c.End).TotalSeconds) >= 1.5 || c.Cast != action && c.Source != p.Source && !SameName(c.Cast, action))
                    continue;
                if (c.Cast != action)
                    _link(c.Cast, action);
                if (raidwide)
                    _casts[i] = c with { Hit = true };
            }
        }

        // auto-attack ids ("attack" 870, 872...) are shared by countless enemies: no size of their own
        private static readonly Dictionary<uint, bool> _autos = [];
        internal static bool IsAutoAttack(uint id)
        {
            if (_autos.TryGetValue(id, out var v))
                return v;
            try { v = Service.LuminaRow<Lumina.Excel.Sheets.Action>(id) is { } row && (row.ActionCategory.RowId == 1 || row.Name.ToString().Equals("attack", StringComparison.OrdinalIgnoreCase)); }
            catch { v = false; }
            return _autos[id] = v;
        }

        private static bool SameName(uint a, uint b)
        {
            try
            {
                var na = Service.LuminaRow<Lumina.Excel.Sheets.Action>(a)?.Name.ToString() ?? "";
                return na.Length > 0 && na == (Service.LuminaRow<Lumina.Excel.Sheets.Action>(b)?.Name.ToString() ?? "");
            }
            catch { return false; }
        }
    }

    // ---------------------------------------------------------------- the shared table
    private Table _seed = new(), _live = new();
    private readonly string? _livePath;
    private readonly string _token = Guid.NewGuid().ToString("N"); // a hot-reloaded DLL takes over: the old one stops learning
    private readonly ConditionalWeakTable<WorldState, Learner> _learners = new();
    private DateTime _savedAt = DateTime.UtcNow;
    private bool _dirty;
    private Task? _saving;
    public int Count => _seed.Actions.Keys.Union(_live.Actions.Keys).Count();
    public int LiveCount => _live.Actions.Count;

    public static HitSizes? Instance { get; private set; }

    // the live module calls this when VBM registers it; testers pass their own table text (null = the embedded seed)
    public static HitSizes Publish(string? seedText = null, bool useLiveFile = false)
    {
        // VBM may register the module more than once: keep what this DLL already learned
        var hs = seedText == null && Instance is { Owner: true } cur ? cur : new HitSizes(seedText ?? EmbeddedSeed(), useLiveFile);
        Instance = hs;
        AppDomain.CurrentDomain.SetData(OwnerKey, hs._token);
        AppDomain.CurrentDomain.SetData(ObserveKey, new Action<object, string>(hs.Observe));
        AppDomain.CurrentDomain.SetData(PredictKey, new Func<object, string, float, bool, float[]?>(hs.Predict));
        AppDomain.CurrentDomain.SetData(IncomingKey, new Func<object, float[]?>(hs.Incoming));
        return hs;
    }

    private HitSizes(string seed, bool useLiveFile)
    {
        _seed = Table.Load(seed);
        if (!useLiveFile)
            return;
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "vbm");
        if (!Directory.Exists(dir))
            return;
        _livePath = Path.Combine(dir, "afterimage-hitsizes.tsv");
        try
        {
            if (File.Exists(_livePath))
                _live = Table.Load(File.ReadAllText(_livePath));
        }
        catch { } // unreadable: start with the seed alone
    }

    private static string EmbeddedSeed()
    {
        using var s = typeof(HitSizes).Assembly.GetManifestResourceStream("HitSizes.seed.tsv");
        if (s == null)
            return "";
        using var r = new StreamReader(s);
        return r.ReadToEnd();
    }

    private bool Owner => AppDomain.CurrentDomain.GetData(OwnerKey) as string == _token;
    // a live frame carries this very moment's performance counter; VBM's replay viewer carries the recorded one
    private static bool Live(WorldState ws) => Math.Abs(System.Diagnostics.Stopwatch.GetTimestamp() - (long)ws.Frame.QPC) < System.Diagnostics.Stopwatch.Frequency * 2;

    // FightMemory.cs rides along: called once per observed frame, and for every measured hit
    public static Action<WorldState, string>? AfterObserve;
    public static Action<WorldState, uint, bool, float>? Landed;
    private WorldState? _observing;
    public static Func<string, string[]>? Older; // FightMemory's: what the same boss's module was called before (Names.cs)
    public static Func<WorldState, string>? Nameless; // FightMemory's: the name of a fight VBM has no module for, "" = none
    private static string NameOf(WorldState ws, string fight) => fight.Length > 0 ? fight : Nameless?.Invoke(ws) ?? "";

    private ulong _lastQpc;
    public void Observe(object world, string fight)
    {
        if (world is not WorldState ws || !Owner || !Service.IsMock && !Live(ws))
            return;
        var l = _learners.GetValue(ws, w => new Learner(w, OnSample, OnLink, OnCastDone));
        l.Fight = fight = NameOf(ws, fight);
        if (ws.Frame.QPC == _lastQpc)
            return; // several modules call every frame
        _lastQpc = ws.Frame.QPC;
        _observing = ws;
        l.Update();
        _observing = null;
        AfterObserve?.Invoke(ws, fight);
        // write out of combat, at most once a minute, off the game's thread
        if (_dirty && _livePath != null && (DateTime.UtcNow - _savedAt).TotalSeconds > 60 && ws.Party.Player() is { InCombat: false } && _saving is not { IsCompleted: false })
        {
            _dirty = false;
            _savedAt = DateTime.UtcNow;
            var text = _live.Save();
            var path = _livePath;
            _saving = Task.Run(() =>
            {
                try
                {
                    File.WriteAllText(path + ".tmp", text);
                    File.Move(path + ".tmp", path, true);
                }
                catch { } // next change tries again
            });
        }
    }

    private void OnSample(uint action, bool buster, float share, bool magic, string fight)
    {
        if (!Owner)
        {
            // a reloaded DLL took over: let go of the game's events
            foreach (var (_, l) in _learners)
                l.Stop();
            return;
        }
        _live.Add(action, buster, share, magic, fight);
        _dirty = true;
        if (_observing is { } ws)
            Landed?.Invoke(ws, action, buster, share);
    }

    // size of an attack whichever way it lands (0 = never seen), and every announcing cast we know of
    public (float Share, bool Buster) Known(uint action)
    {
        var (r, b) = (SizeOfCast(action, false), SizeOfCast(action, true));
        return r.N >= b.N ? (r.Share, false) : (b.Share, true);
    }

    public Dictionary<uint, uint> AllLinks()
    {
        var res = new Dictionary<uint, uint>(_seed.Links);
        foreach (var (c, a) in _live.Links)
            res[c] = a;
        return res;
    }

    private void OnLink(uint cast, uint action)
    {
        if (!Owner || _live.Links.TryGetValue(cast, out var a) && a == action)
            return;
        _live.Links[cast] = action;
        _dirty = true;
    }

    private void OnCastDone(uint cast, bool hit)
    {
        if (Owner)
            _live.AddCast(cast, hit); // written with the next sample; misses alone are not worth a file write
    }

    public static bool IsAutoAttack(uint id) => Learner.IsAutoAttack(id);

    // newest samples first: what the live game saw, filled up from the seed
    private (float Share, int N, float Magic) SizeOf(uint action, bool buster)
    {
        var l = _live.Actions.GetValueOrDefault(action);
        var s = _seed.Actions.GetValueOrDefault(action);
        var res = new List<float>(MaxSamples);
        foreach (var e in new[] { l, s })
        {
            var list = e == null ? null : buster ? e.Tb : e.Rw;
            for (var i = (list?.Count ?? 0) - 1; i >= 0 && res.Count < MaxSamples; --i)
                res.Add(list![i]);
        }
        if (res.Count == 0)
            return default;
        res.Sort();
        return (res[res.Count / 2], res.Count, l?.Magic is >= 0 ? l.Magic : s?.Magic ?? -1);
    }

    private (float Share, int N, float Magic) SizeOfCast(uint cast, bool buster)
    {
        var d = SizeOf(cast, buster);
        if (d.N > 0)
            return d;
        return _live.Links.TryGetValue(cast, out var a) || _seed.Links.TryGetValue(cast, out a) ? SizeOf(a, buster) : default;
    }

    // this fight's typical hit of that kind, for predictions no visible cast explains
    private (float Share, int N, float Magic) SizeOfFight(string fight, bool buster)
    {
        if (fight.Length == 0)
            return default;
        var ids = new HashSet<uint>();
        void Of(string name)
        {
            if (_live.Fights.TryGetValue(name, out var a))
                ids.UnionWith(a);
            if (_seed.Fights.TryGetValue(name, out var b))
                ids.UnionWith(b);
        }
        Of(fight);
        foreach (var name in Older?.Invoke(fight) ?? [])
            Of(name);
        var all = ids.Select(i => SizeOf(i, buster)).Where(x => x.N > 0 && x.Share >= 0.08f).OrderBy(x => x.Share).ToList();
        return all.Count == 0 ? default : (all[all.Count / 2].Share, all.Sum(x => x.N), all.Average(x => x.Magic));
    }

    // the soonest cast in progress that ends in a raidwide at least 80% of the time (seen 2+ times, 10%+ of max HP)
    public float[]? Incoming(object world)
    {
        if (world is not WorldState ws)
            return null;
        float[]? best = null;
        foreach (var a in ws.Actors)
        {
            if (a.IsAlly || a.Type is ActorType.Player or ActorType.Pet || a.CastInfo is not { } ci || !ci.IsSpell())
                continue;
            var l = _live.Casts.GetValueOrDefault(ci.Action.ID);
            var s = _seed.Casts.GetValueOrDefault(ci.Action.ID);
            var (ends, hits) = (l.Ends + s.Ends, l.Hits + s.Hits);
            if (hits < 2 || hits < 0.8f * ends)
                continue;
            var size = SizeOfCast(ci.Action.ID, false);
            var t = MathF.Max(0, ci.NPCRemainingTime);
            if (size.N >= 2 && size.Share >= 0.1f && (best == null || t < best[0]))
                best = [t, size.Share, size.N, size.Magic];
        }
        return best;
    }

    public float[]? Predict(object world, string fight, float hitIn, bool buster)
    {
        if (world is not WorldState ws)
            return null;
        (float Share, int N, float Magic) best = default;
        var bestOff = float.MaxValue;
        if (hitIn < 15)
            foreach (var a in ws.Actors)
            {
                if (a.IsAlly || a.CastInfo is not { } ci || !ci.IsSpell())
                    continue;
                // the hit lands with the cast's end or up to ~2s after it
                var off = hitIn - ci.NPCRemainingTime;
                if (off is < -0.7f or > 2.2f)
                    continue;
                var s = SizeOfCast(ci.Action.ID, buster);
                off = MathF.Abs(off);
                if (s.N > 0 && (off < bestOff - 0.2f || off < bestOff + 0.2f && s.Share > best.Share))
                    (best, bestOff) = (s, MathF.Min(off, bestOff));
            }
        if (best.N > 0)
            return [best.Share, best.N, 2, best.Magic];
        var f = SizeOfFight(NameOf(ws, fight), buster);
        return f.N > 0 ? [f.Share, f.N, 1, f.Magic] : null;
    }
}
