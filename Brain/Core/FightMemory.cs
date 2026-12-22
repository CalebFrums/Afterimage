// FightMemory: the part of BossMemory.cs that lives in the game. It writes our own small recording of every boss pull, loads
// the earlier pulls of the boss in front of us (and only those), and answers "what lands next?" for every module.
//
// It rides on HitSizes.Observe, which Guard calls each frame.
//   recordings  %APPDATA%\vbm\afterimage\fights\<boss module>.pbf (BossMemory.Files); written off the game's thread when a
//               pull ends; VBM's own replays are never touched
//   signs       %APPDATA%\vbm\afterimage\fights\signs\<fight>.sig (Core\Signals.cs), only for bosses VBM has no module for
//   library     Timelines.bin, embedded; one duty is unpacked when its boss appears
// A boss without a module gets its name from Core\Standin.cs; under it everything here works as for any other boss, and once a
// second Guard says whether the stand-in may also speak (Speaks). When a real module turns up later, it inherits those pulls.
// Testers publish with their own folder (or none) and may switch writing off.
using System.Globalization;
using System.Runtime.CompilerServices;
using BossMod;

namespace AfterimageBrain;

public sealed class FightMemory
{
    public const string AheadKey = "Afterimage.BossMemory.Ahead";
    private const string OwnerKey = "Afterimage.BossMemory.Owner";
    public const float MinPull = 20; // shorter pulls teach nothing

    public static FightMemory? Instance { get; private set; }
    public static Action<string>? OnNote; // testers and the log
    public static string? Before;         // testers: only pulls from before this moment (yyyyMMddHHmmss), so nothing is judged with its own future

    public const string ArenaKey = "Afterimage.Arena";   // Func<int, object[]?>: the floor, when it is not the one the asker has
    public const string RimKey = "Afterimage.Rim";       // Func<int, float[][]?>: the outline of that floor (ArenaShape.Rim)
    public const string SceneKey = "Afterimage.Scene";   // Func<float[]?>: who stands where, and the spots for the next attack
    public const string RepairsKey = "Afterimage.Repairs"; // Func<string>: where VBM's "safe" was wrong, and what became of it (Repairs.Table)
    public const string StatusKey = "Afterimage.Status"; // Func<string>: what the Afterimage window shows (tab-separated lines)
    public static Actor? Boss;           // Guard's: the fight module's main enemy
    public static AIHints? Hints;        // Guard's: holds where the automatic movement wants to go
    public static DateTime Speaks;       // Guard's: its stand-in option was on at this moment
    public static DateTime Warns;        // Guard's: its option for learned warnings next to a module was on at this moment
    public static ArenaShape? Floor;     // Guard's: the floor as VBM draws it now (null = nobody looks)
    public static Func<float, float, bool>? Gone; // the radar's: no ground there any more, whatever VBM draws (asks the game)

    private readonly string? _dir;
    private readonly bool _write;
    private readonly string _token = Guid.NewGuid().ToString("N");
    private readonly ConditionalWeakTable<WorldState, Session> _sessions = new();
    private Task _io = Task.CompletedTask; // file work, one after another

    public static FightMemory Publish(string? dir, bool write)
    {
        var fm = Instance is { Owner: true } cur && cur._dir == dir && cur._write == write ? cur : new FightMemory(dir, write);
        Instance = fm;
        AppDomain.CurrentDomain.SetData(OwnerKey, fm._token);
        AppDomain.CurrentDomain.SetData(AheadKey, new Func<object, float, float[]?>(fm.Ahead));
        AppDomain.CurrentDomain.SetData(StatusKey, new Func<string>(fm.Status));
        AppDomain.CurrentDomain.SetData(ArenaKey, new Func<int, object[]?>(fm.Arena));
        AppDomain.CurrentDomain.SetData(RimKey, new Func<int, float[][]?>(fm.Rim));
        AppDomain.CurrentDomain.SetData(SceneKey, new Func<float[]?>(fm.Scene));
        AppDomain.CurrentDomain.SetData(RepairsKey, new Func<string>(() => { fm.LookNames(); return Measured.Table(fm.RoomDir) + Repairs.Table(fm.RepairFile); }));
        HitSizes.AfterObserve = fm.Tick;
        HitSizes.Landed = fm.OnLanded;
        HitSizes.Nameless = fm.Nameless;
        HitSizes.Older = Names.Older;
        return fm;
    }

    public static string LiveDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "vbm", "afterimage", "fights");

    private FightMemory(string? dir, bool write) => (_dir, _write) = (dir, write);
    private bool Owner => AppDomain.CurrentDomain.GetData(OwnerKey) as string == _token;

    public Session? Of(WorldState ws) => _sessions.TryGetValue(ws, out var s) ? s : null;

    // ---------------------------------------------------------------- one world
    public sealed class Session
    {
        private readonly FightMemory _m;
        private readonly WorldState _ws;
        private readonly List<EventSubscription> _subs = [];
        private string _fight = "";
        private uint _zone;
        private DateTime _start;
        private Task<Files>? _loading;
        public readonly Standin Stand;        // reads cast bars and markers where VBM has no module (Core\Standin.cs)
        public readonly Signals.Watch Signs;  // what announces an attack without a cast bar (Core\Signals.cs)
        public bool Alone { get; private set; } // this fight has no module
        public readonly Repairs.Watch Repair; // where VBM said safe and was wrong (Core\Repairs.cs)
        public readonly Measured.Watch Room;  // how far a room-wide attack really hurts, what gives cover (Core\Measured.cs)
        private readonly List<(float T, uint A, bool Start)> _early = []; // events before the files were read
        private readonly BossMemory _mem = new();
        private List<BossMemory.Call> _calls = [];
        private float _callsAt = -1;
        private int _callsTok;

        public BossMemory.Pull? Cur { get; private set; }
        public DangerMap? Map { get; private set; }
        public List<Lessons.Lesson> Lessons { get; private set; } = []; // what this boss has done to you (Core\Lessons.cs)
        public bool Ready { get; private set; }
        public int PastPulls { get; private set; }
        public bool HasLibrary { get; private set; }
        public float Now => (float)(_ws.CurrentTime - _start).TotalSeconds;

        public Session(FightMemory m, WorldState ws)
        {
            (_m, _ws, Repair) = (m, ws, new(ws));
            (Stand, Signs, Room) = (new(ws), new(ws), new(ws));
            _subs.Add(ws.Actors.CastStarted.Subscribe(OnCastStart));
            _subs.Add(ws.Actors.CastEvent.Subscribe(OnCastEvent));
            _subs.Add(ws.Actors.IsDeadChanged.Subscribe(OnDead));
            _subs.Add(ws.FrameStarted.Subscribe(_ => OnFrame()));
        }

        public void Stop()
        {
            foreach (var s in _subs)
                s.Dispose();
            _subs.Clear();
            Stand.Dispose();
            Signs.Dispose();
        }

        private static bool Foe(Actor a) => !a.IsAlly && a.Type is ActorType.Enemy or ActorType.Helper;

        private bool Recording()
        {
            if (Cur == null)
                return false;
            if (_m.Owner)
                return true;
            Stop(); // a reloaded DLL took over
            return false;
        }

        private void OnCastStart(Actor a)
        {
            if (Cur == null || !Foe(a) || a.CastInfo is not { } ci || ci.Action.Type != ActionType.Spell || !Recording())
                return;
            Cur.Cast(Now, ci.Action.ID);
            Repair.Started(a, ci);
            Room.Started(a, ci);
            Feed(ci.Action.ID, true);
        }

        private void OnCastEvent(Actor a, ActorCastEvent ev)
        {
            if (Cur == null || !Foe(a) || ev.Action.Type != ActionType.Spell || !Recording())
                return;
            var id = ev.Action.ID;
            Cur.Act(Now, id);
            Feed(id, false);
            Repair.Landed(a, ev, Now);
            Room.Landed(a, ev);
            if (ev.Targets.Count == 0)
                return;
            var auto = HitSizes.IsAutoAttack(id);
            Took(auto ? 0 : id, ev);
            if (auto)
                return;
            // where everyone stood, and who it hurt
            Span<float> share = stackalloc float[PartyState.MaxPartySize];
            foreach (var t in ev.Targets)
            {
                var slot = _ws.Party.FindSlot(t.ID);
                if (slot is < 0 or >= PartyState.MaxPartySize || _ws.Party[slot] is not { } p || p.HPMP.MaxHP == 0)
                    continue;
                var dmg = 0;
                foreach (var e in t.Effects)
                    if (e.Type is ActionEffectType.Damage or ActionEffectType.BlockedDamage or ActionEffectType.ParriedDamage)
                        dmg += e.DamageHealValue;
                share[slot] = MathF.Max(share[slot], dmg / (float)p.HPMP.MaxHP);
            }
            var who = new List<BossMemory.Stand>(PartyState.MaxPartySize);
            for (var i = 0; i < PartyState.MaxPartySize; ++i)
                if (_ws.Party[i] is { IsDead: false } p)
                    who.Add(new((byte)i, (byte)p.Role, p.Position.X, p.Position.Z, share[i] >= BossMemory.Hurt));
            Cur.Spot(Now, id, who);
        }

        // hits on the party in the last seconds, to name what brought someone down (0 = auto-attacks)
        private readonly List<(float T, int Slot, uint A, float Share)> _took = [];
        private readonly List<Fall> _fallen = [];
        private (float Share, float At, uint A) _low = (1, 0, 0), _lowest = (1, 0, 0); // your least HP: just now, and lived through
        private int _people;                                                           // other players in the party (Duty Support does not count)
        private readonly Dictionary<uint, int> _killers = [];
        private void Took(uint id, ActorCastEvent ev)
        {
            _took.RemoveAll(m => m.T < Now - AfterimageBrain.Lessons.KillWindow);
            foreach (var t in ev.Targets)
            {
                var slot = _ws.Party.FindSlot(t.ID);
                if (slot is < 0 or >= PartyState.MaxPartySize || _ws.Party[slot] is not { IsDead: false } p || p.HPMP.MaxHP == 0)
                    continue;
                var dmg = 0;
                foreach (var e in t.Effects)
                    if (e.Type is ActionEffectType.Damage or ActionEffectType.BlockedDamage or ActionEffectType.ParriedDamage)
                        dmg += e.DamageHealValue;
                if (dmg > 0)
                    _took.Add((Now, slot, id, dmg / (float)p.HPMP.MaxHP));
            }
        }

        private void OnDead(Actor a)
        {
            // the once-a-second look (Boss below) misses the last second of a kill: 2% left was a win
            if (Cur != null && a.IsDead && (Alone ? Stand.Boss : FightMemory.Boss)?.InstanceID == a.InstanceID)
                _bossLow = 0;
            List<BossMemory.Stand>? stood = null;
            var silent = Cur != null && a.IsDead ? Room.Fell(a, out stood) : 0; // an instant kill deals no damage: nothing else would name it
            if (Cur != null && stood != null)
                Cur.Spot(Now, silent, stood);
            if (Cur != null && a.IsDead && _ws.Party.FindSlot(a.InstanceID) is >= 0 and < PartyState.MaxPartySize and var slot)
            {
                Cur.Died(Now, slot);
                // the hardest hit of the last 3 s; nothing hard enough (damage over time, a fall): left unnamed
                (uint A, float Share) worst = default;
                foreach (var m in _took)
                    if (m.Slot == slot && m.T >= Now - AfterimageBrain.Lessons.KillWindow && m.Share > worst.Share)
                        worst = (m.A, m.Share);
                if (silent != 0)
                    worst = (silent, 1);
                var seen = worst.Share >= 0.15f;
                _fallen.Add(new(Now, a.Class.ToString(), slot == PartyState.PlayerSlot, seen, worst.A));
                if (slot == PartyState.PlayerSlot)
                {
                    ++_deaths;
                    _low = (1, 0, 0); // that was no close call
                    if (seen)
                    {
                        _killers[worst.A] = _killers.GetValueOrDefault(worst.A) + 1;
                        Repair.Killed(worst.A, Now);
                    }
                }
            }
        }

        // ---- did you walk another way than the automatic movement wanted? (it gives way to your keys)
        private WPos? _was;
        private float _wasAt, _bossLow = 1;
        private int _deaths;
        private float _bossAt;
        private (float From, float Last, WPos At, WPos End, uint Next)? _over;

        private const float Rest = 8; // seconds without anyone of the party in combat (scenes between phases are shorter)
        private float _fought;        // the last moment someone was
        private bool _standing;       // at that moment or within the second after it, a player (not a Duty Support ally) was alive
        private bool Standing()
        {
            for (var i = 0; i < PartyState.MaxPartySize; ++i)
                if (_ws.Party[i] is { IsDead: false, Type: ActorType.Player })
                    return true;
            return false;
        }
        private bool Fighting()
        {
            for (var i = 0; i < PartyState.MaxPartySize; ++i)
                if (_ws.Party[i] is { IsDead: false, InCombat: true })
                    return true;
            return false;
        }

        private void OnFrame()
        {
            if (Cur == null)
                return;
            var now = Now;
            if (now - _wasAt < 0.1f && now >= _wasAt)
                return; // ten looks a second are plenty
            if (FightMemory.Floor is { } floor)
                Cur.Floor(now, floor);
            // a wipe: the same boss stands there again, so only the end of the fighting ends the pull (v6; v5 ran several
            // tries into one). The next look at the boss reads the earlier pulls again, this one included.
            if (Fighting())
                _fought = now;
            else if (now - _fought > Rest)
            {
                Finish();
                _fight = "";
                return;
            }
            if (now - _fought < 1)
                _standing = Standing();
            Lowest(now);
            var (was, wasAt) = (_was, _wasAt);
            _wasAt = now;
            _was = null;
            if (!_m.Owner || _ws.Party.Player() is not { IsDead: false } p)
                return;
            _was = p.Position;
            // Hints still hold the last frame's plan here; null = automatic movement is off, zero = "stay"
            if (was is not { } w || now - wasAt > 0.5f || FightMemory.Hints?.ForcedMovement is not { } wish)
            {
                CloseOver(now);
                return;
            }
            var step = p.Position - w;
            var speed = step.Length() / (now - wasAt);
            var want = new WDir(wish.X, wish.Z);
            if (speed is > 2 and < 12 && (want.LengthSq() < 0.01f || step.Normalized().Dot(want.Normalized()) < 0.5f)) // 60+ degrees off
            {
                if (_over is { } o)
                    _over = (o.From, now, o.At, p.Position, o.Next);
                else
                    _over = (wasAt, now, w, p.Position, Coming(now));
            }
            else if (_over is { } o && now - o.Last > 0.5f)
                CloseOver(now);
        }

        // how close it got: your least HP that you were still alive 5 seconds after
        private float _allLow; // when most of the party was that low: some attacks take everyone to 1 HP on purpose, no close call
        private void Lowest(float now)
        {
            if (_low.Share < 0.15f && now - _low.At < 2)
            {
                int with = 0, others = 0;
                for (var i = 0; i < PartyState.MaxPartySize; ++i)
                    if (i != PartyState.PlayerSlot && _ws.Party[i] is { IsDead: false } o && o.HPMP.MaxHP > 0)
                    {
                        ++others;
                        if (o.HPMP.CurHP < 0.15f * o.HPMP.MaxHP)
                            ++with;
                    }
                if (others > 0 && with * 2 >= others)
                    (_allLow, _low) = (now, (1, 0, 0));
            }
            if (_allLow > 0 && now - _allLow is >= 0 and < 10)
                return; // until they are healed up again
            if (_low.Share < 1 && now - _low.At > 5)
            {
                if (_low.Share < _lowest.Share)
                    _lowest = _low;
                _low = (1, 0, 0);
            }
            if (_ws.Party.Player() is not { IsDead: false } me || me.HPMP.MaxHP == 0 || me.HPMP.CurHP == 0)
                return;
            var share = me.HPMP.CurHP / (float)me.HPMP.MaxHP;
            if (share >= _low.Share)
                return;
            uint by = 0;
            foreach (var m in _took)
                if (m.Slot == PartyState.PlayerSlot && m.T >= now - AfterimageBrain.Lessons.KillWindow)
                    by = m.A;
            _low = (share, now, by);
        }

        private void CloseOver(float now)
        {
            if (_over is { } o && o.Last - o.From >= 0.4f)
                Cur?.Overs.Add(new(o.From, o.Last - o.From, o.Next, o.At.X, o.At.Z, o.End.X, o.End.Z, false));
            _over = null;
        }

        private uint Coming(float now)
        {
            foreach (var c in Calls())
                if (c.When > now && c.When - now < 8)
                    return c.Action;
            return Cur!.Tok[^1] is { A: not 0 } last && now - last.T < 8 ? last.A : 0;
        }

        private void Feed(uint a, bool start)
        {
            if (Ready)
                _mem.Feed(Now, a, start);
            else
                _early.Add((Now, a, start));
        }

        public void Landed(uint action, bool buster, float share)
        {
            if (Cur == null)
                return;
            var t = MathF.Max(0, Now - BossMemory.HitDelay);
            Cur.Hit(t, action, share, buster);
            if (Ready)
                _mem.Landed(Cur, action, share, buster, t);
        }

        public void Tick(string fight)
        {
            if (fight != _fight || _ws.CurrentZone != _zone)
            {
                Finish();
                (_fight, _zone) = (fight, _ws.CurrentZone);
                (Ready, PastPulls, HasLibrary, Map) = (false, 0, false, null);
                (Lessons, _watch, _watchIds) = ([], [], []);
                Repair.Known = [];
                Repair.Reset();
                Room.Known = new();
                Room.Reset();
                _loading = null;
                Alone = fight.Length > 0 && fight == Stand.Key;
                Room.Real = !Alone;
                if (!Alone)
                    Stand.Forget();
                Signs.Known = new();
                if (fight.Length > 0)
                    _loading = _m.Load(fight, _zone, Alone ? "" : Former(fight), Alone ? Stand.Boss?.OID ?? 0 : 0);
            }
            if (_fight.Length == 0)
                return;
            if (Cur == null && _ws.Party.Player() is { InCombat: true })
            {
                _start = _ws.CurrentTime;
                _early.Clear();
                (_calls, _callsAt, _callsTok) = ([], -1, 0);
                (_was, _wasAt, _over, _deaths, _bossLow, _fought, _standing) = (null, 0, null, 0, 1, 0, true);
                _took.Clear();
                _killers.Clear();
                _fallen.Clear();
                Repair.Reset();
                Room.Reset();
                (_low, _lowest, _people, _allLow) = ((1, 0, 0), (1, 0, 0), 0, 0);
                Cur = new() { Fight = _fight, Zone = _zone, Day = DateTime.Now.ToString("yyyyMMddHHmmss") };
                Signs.Begin(Cur.Day);
                Room.Day = Cur.Day;
            }
            if (Cur != null && Now - _bossAt is > 1 or < 0)
            {
                _bossAt = Now;
                Boss();
                var n = 0;
                for (var i = 0; i < PartyState.MaxPartySize; ++i)
                    if (i != PartyState.PlayerSlot && _ws.Party[i] is { Type: ActorType.Player })
                        ++n;
                _people = Math.Max(_people, n);
            }
            if (!Ready && _loading is { IsCompleted: true })
            {
                var (past, lib, proofs, signs, rooms) = _loading.IsCompletedSuccessfully ? _loading.Result : new([], null, [], new(), new());
                Signs.Known = signs;
                foreach (var (a, p) in Repair.Pull) // what this pull has shown so far
                    if (proofs.TryGetValue(a, out var had))
                        had.Add(p);
                    else
                        proofs[a] = Repairs.Copy(p);
                Repair.Known = proofs;
                Room.Learned(rooms);
                _loading = null;
                (PastPulls, HasLibrary) = (past.Count, lib != null);
                _mem.Prepare(past, lib, HitSizes.Instance?.AllLinks(), id => HitSizes.Instance?.Known(id) ?? default);
                Lessons = AfterimageBrain.Lessons.From(past);
                _watchIds = [.. Lessons.Select(l => l.Action)];
                Map = new(past); // dots on the radar only (Module\RadarMarks.cs); it does not steer anyone
                foreach (var (t, a, s) in _early)
                    _mem.Feed(t, a, s);
                _early.Clear();
                Ready = true;
                if (Cur != null)
                    foreach (var h in Cur.Hits)
                        _mem.Landed(Cur, h.A, h.Share, h.Buster, h.T);
                OnNote?.Invoke($"{_fight}: {PastPulls} earlier pulls, {(HasLibrary ? "with" : "no")} timeline{(signs.Count > 0 ? $", {signs.Count} signs learned" : "")}{(Alone ? "; VBM has no module for this boss" : "")}");
            }
            // no module: say what the cast bars, the markers and the signs say. VBM has just worked out this frame's hints, and
            // the first of our modules to ask is early enough for all of them
            // next to a real module only the learned warnings, and only what it does not say itself: its warnings came true 96% of the
            // time, these 94%. No learned ground: "the same place again" pointed elsewhere 3 times in 4 there
            if (FightMemory.Hints is { } hints && (_ws.CurrentTime - (Alone ? Speaks : Warns)).TotalSeconds is >= 0 and < 1 && _ws.Party.Player() is { IsDead: false } me)
            {
                if (Alone)
                    Stand.Fill(hints, PartyState.PlayerSlot, me, Signs);
                Signs.Fill(hints, me, !Alone, Alone);
            }
        }

        // the name this boss had while VBM had no module for it
        private string Former(string fight)
        {
            foreach (var a in _ws.Actors)
                if (a.Type == ActorType.Enemy && BossModuleRegistry.FindByOID(a.OID)?.ModuleType.Name == fight)
                    return Standin.KeyOf(_zone, a);
            return "";
        }

        // calls still to come, soonest first; looked up again four times a second or when the boss does something new
        public List<BossMemory.Call> Calls()
        {
            if (!Ready || Cur == null)
                return [];
            var now = Now;
            if (_callsAt < 0 || now - _callsAt >= 0.25f || now < _callsAt || Cur.Tok.Count != _callsTok)
            {
                _calls = _mem.Ahead(Cur, now);
                (_callsAt, _callsTok) = (now, Cur.Tok.Count);
                // it has landed already (a little early): not to come any more
                _calls.RemoveAll(c => Cur.Hits.Exists(h => h.A == c.Action && c.When - h.T is > -3 and < 3));
            }
            return _calls;
        }

        // the attacks that hurt you before, due within 'horizon' seconds (looked up again four times a second)
        private List<(float When, uint Action, float Chance)> _watch = [];
        private uint[] _watchIds = [];
        private float _watchAt;
        public List<(float When, uint Action, float Chance)> Watch(float horizon)
        {
            if (!Ready || Cur == null || _watchIds.Length == 0)
                return [];
            var now = Now;
            if (now - _watchAt is >= 0.25f or < 0)
                (_watch, _watchAt) = (_mem.Watch(Cur, now, _watchIds, horizon), now);
            return _watch;
        }

        // the next attack within this many seconds that earlier pulls have places for (0 = none)
        public uint NextShown(float horizon)
        {
            if (Map is not { } map)
                return 0;
            var now = Now;
            foreach (var c in Calls())
                if (c.When - now > -0.3f && c.When - now <= horizon && map.Shows(c.Action))
                    return c.Action;
            return 0;
        }

        public float In(uint action)
        {
            foreach (var c in Calls())
                if (c.Action == action && c.When - Now is var d and > -0.3f)
                    return MathF.Max(0, d);
            return -1;
        }

        // the spots for it, as far as they still are floor
        private List<DangerMap.Mark> _spots = [];
        public List<DangerMap.Mark> Spots(uint next)
        {
            _spots.Clear();
            if (next != 0 && Map is { } map)
                foreach (var m in map.Marks(next, FightMemory.Floor))
                    if (FightMemory.Gone?.Invoke(m.X, m.Z) != true)
                        _spots.Add(m);
            return _spots;
        }

        private void Finish()
        {
            if (Cur is not { } p)
                return;
            p.End = MathF.Min(Now, _fought + 1); // not the walk back after a wipe
            CloseOver(p.End);
            if (_low.Share < _lowest.Share && _ws.Party.Player() is { IsDead: false })
                _lowest = _low; // the pull ended before the five seconds did, and you stand
            for (var i = 0; i < p.Overs.Count; ++i)
                p.Overs[i] = p.Overs[i] with { Hurt = p.HurtMe(p.Overs[i].T, p.Overs[i].T + p.Overs[i].Dur + 2) };
            Cur = null;
            var signs = Signs.End(p.End);
            Room.End();
            if (p.End >= MinPull && p.Tok.Count > 1)
            {
                foreach (var (a, x) in Repair.Pull)
                    x.Name = Clean(NameOf(a));
                _m.Store(p, [.. Repair.Pull.Values], Repair.Known, signs, [.. Room.Pull]);
                _m.Note(p, _ws.Party.Player()?.Class.ToString() ?? "", _deaths, !_standing && _bossLow < 0.02f ? 1 : _bossLow, _killers, _fallen, _lowest, _people, Repair.Slips); // one of several bosses fell, then you all did: not a win, how far is unknown
            }
        }

        // the PvE mind's read of the moment: how careful it is with this boss, and why (Guard's "Learn" acts on Due only)
        //   Fresh eyes  no earlier pull of this boss
        //   Steady      earlier pulls, nothing hurt you twice
        //   Wary        something here has hurt you before
        //   Braced      ... and it is about to land
        public (string Mood, string Why) Mind()
        {
            if (!Ready)
                return ("", "");
            if (PastPulls == 0)
                return ("Fresh eyes", "first pull of this boss I remember");
            if (Lessons.Count == 0)
                return ("Steady", $"{PastPulls} earlier pulls, nothing here has hurt you twice");
            if (Due(5) is { } d)
                return ("Braced", $"{NameOf(d.What.Action)} in {MathF.Max(0, d.In):f0}s, {Record(d.What)}");
            return ("Wary", $"{NameOf(Lessons[0].Action)} {Record(Lessons[0])}");
        }
        private static string Record(Lessons.Lesson l) => l.Killed > 0 ? $"killed you in {l.Killed} of {l.Pulls} pulls" : $"hurt you in {l.Hurt} of {l.Pulls} pulls";

        // the next attack that hurt you before, landing within 'horizon' seconds (null = none known)
        // sureOnly: only the ones that hit you on half of their landings or more (what Guard acts on)
        public (Lessons.Lesson What, float In)? Due(float horizon, bool sureOnly = false)
        {
            foreach (var (when, a, _) in Watch(8))
                if (when - Now is var t && t > -0.2f && t <= horizon)
                    foreach (var l in Lessons)
                        if (l.Action == a && (l.Sure || !sureOnly))
                            return (l, t);
            return null;
        }

        // the strongest living enemy's HP: how far the pull got
        private void Boss()
        {
            var boss = (Alone ? Stand.Boss : FightMemory.Boss) is { } main && _ws.Actors.Find(main.InstanceID) == main ? main : null;
            if (boss == null)
                foreach (var a in _ws.Actors)
                if (a.Type == ActorType.Enemy && !a.IsAlly && a.InCombat && a.HPMP.MaxHP > (boss?.HPMP.MaxHP ?? 0))
                    boss = a;
            if (boss != null)
                _bossLow = boss.IsDead ? 0 : MathF.Min(_bossLow, boss.HPMP.CurHP / (float)boss.HPMP.MaxHP);
        }

        // for the Afterimage window
        public string Status()
        {
            var sb = new System.Text.StringBuilder();
            sb.Append(CultureInfo.InvariantCulture, $"fight\t{_fight}\t{PastPulls}\t{(HasLibrary ? 1 : 0)}\t{(Ready ? 1 : 0)}\t{(Cur == null ? 0 : Now):0}\t{Cur?.Overs.Count ?? 0}\n");
            if (Mind() is { Mood.Length: > 0 } mind)
                sb.Append($"mind\t{mind.Mood}\t{mind.Why}\n");
            foreach (var l in Lessons)
                sb.Append(CultureInfo.InvariantCulture, $"lesson\t{NameOf(l.Action)}\t{l.Hurt}\t{l.Killed}\t{l.Pulls}\t{(l.Party ? 1 : 0)}\n");
            foreach (var c in Calls())
                if (Cur != null && c.When - Now is > -0.3f and < 30)
                    sb.Append(CultureInfo.InvariantCulture, $"next\t{MathF.Max(0, c.When - Now):0.0}\t{c.Share:0.00}\t{(c.Buster ? 1 : 0)}\t{c.Chance:0.00}\t{c.Source}\t{NameOf(c.Action)}\n");
            return sb.ToString();
        }
    }

    internal static string NameOf(uint a)
    {
        if (a == 0)
            return "";
        try { return new ActionID(ActionType.Spell, a).Name().Replace('\t', ' ') is { Length: > 0 } n ? n : $"#{a}"; } catch { return a.ToString(CultureInfo.InvariantCulture); }
    }

    // one line per pull for the Afterimage window: %APPDATA%\vbm\afterimage\pulls.tsv
    //   day, fight, job, zone, seconds, lowest boss HP, your deaths, moments you were hurt, times you took over, seconds of it,
    //   of those hurt, attacks you took over for (name:times, most first),
    //   v6: what hurt or killed you: "id:times it hurt you (35%+ of max HP):times it killed you:1 if it mostly hurt half the
    //   party or more (nothing you did wrong), else 0:name", most first, joined by ';'
    //   (id 0 = auto-attacks; a death without a hard hit before it is not in the list, only in "your deaths")
    //   v7: how often someone else of the party fell
    //   v8: who fell, in order: "second:job:1 if you:id:name;..." (id 0 without a name = no hard hit in the 3 s before); your least HP that
    //   you lived through: "share:second:id:name"; how many other players were in the party; attacks that hurt (35%+) someone
    //   on a spot VBM had not marked, or that Afterimage marked itself: "id:hurt you:killed you:hurt others:times marked:name;..."
    public readonly record struct Fall(float At, string Job, bool Me, bool Seen, uint A);
    public static Action<string>? OnPull; // testers
    private static string Clean(string n) => n.StartsWith('#') ? "" : n.Replace('\t', ' ').Replace(';', ',').Replace(':', ' ').Replace('\n', ' ').Replace('\r', ' ').Replace("  ", " ").Trim();
    private void Note(BossMemory.Pull p, string job, int deaths, float low, Dictionary<uint, int> killers, List<Fall> fallen, (float Share, float At, uint A) least, int people, Dictionary<uint, Repairs.Slip> slips)
    {
        string Named(uint a) => a == 0 ? "auto-attacks" : Clean(NameOf(a));
        var hurt = new Dictionary<uint, (int Hurt, int Killed, int Many)>();
        foreach (var s in p.Spots)
            if (s.Who.Exists(w => w.Slot == 0 && w.Hurt))
            {
                var (h, _, m) = hurt.GetValueOrDefault(s.A);
                hurt[s.A] = (h + 1, 0, m + (Lessons.OnParty(s) ? 1 : 0));
            }
        foreach (var (a, n) in killers)
            hurt[a] = (Math.Max(hurt.GetValueOrDefault(a).Hurt, a == 0 ? 0 : n), n, hurt.GetValueOrDefault(a).Many);
        var what = string.Join(";", hurt.OrderByDescending(x => x.Value.Killed).ThenByDescending(x => x.Value.Hurt).ThenBy(x => x.Key).Take(8)
            .Select(x => string.Create(CultureInfo.InvariantCulture, $"{x.Key}:{x.Value.Hurt}:{x.Value.Killed}:{(x.Value.Many * 2 > x.Value.Hurt ? 1 : 0)}:{Named(x.Key)}")));
        var why = string.Join(", ", p.Overs.GroupBy(o => o.Next).OrderByDescending(g => g.Count()).Take(4).Select(g => $"{(g.Key == 0 ? "nothing known" : NameOf(g.Key))} x{g.Count()}"));
        var fell = string.Join(";", fallen.Take(16).Select(f => string.Create(CultureInfo.InvariantCulture, $"{f.At:0}:{f.Job}:{(f.Me ? 1 : 0)}:{f.A}:{(f.Seen ? Named(f.A) : "")}")));
        var close = least.Share < 1 ? string.Create(CultureInfo.InvariantCulture, $"{least.Share:0.00}:{least.At:0}:{least.A}:{(least.A == 0 ? "" : Named(least.A))}") : "";
        var slip = string.Join(";", slips.Where(x => x.Value is { } v && v.Hurt + v.Killed + v.Others + v.Shown > 0).OrderByDescending(x => x.Value.Killed).ThenByDescending(x => x.Value.Hurt).ThenByDescending(x => x.Value.Shown).ThenByDescending(x => x.Value.Others).Take(8)
            .Select(x => string.Create(CultureInfo.InvariantCulture, $"{x.Key}:{x.Value.Hurt}:{x.Value.Killed}:{x.Value.Others}:{x.Value.Shown}:{Named(x.Key)}")));
        var line = string.Create(CultureInfo.InvariantCulture, $"{p.Day}\t{p.Fight}\t{job}\t{p.Zone}\t{p.End:0}\t{low:0.00}\t{deaths}\t{p.Spots.Count(s => s.Who.Exists(w => w.Slot == 0 && w.Hurt))}\t{p.Overs.Count}\t{p.Overs.Sum(o => o.Dur):0}\t{p.Overs.Count(o => o.Hurt)}\t{why}\t{what}\t{p.Deaths.Count(d => d.Slot != PartyState.PlayerSlot)}\t{fell}\t{close}\t{people}\t{slip}");
        OnPull?.Invoke(line);
        if (!_write || _dir is not { } dir || Service.IsMock)
            return;
        _io = _io.ContinueWith(_ =>
        {
            try
            {
                var path = Path.Combine(Path.GetDirectoryName(dir)!, "pulls.tsv");
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.AppendAllText(path, line + "\n");
                if (new FileInfo(path).Length > 200_000) // about 1000 pulls: keep the newer half
                {
                    var all = File.ReadAllLines(path);
                    File.WriteAllLines(path, all[(all.Length / 2)..]);
                }
            }
            catch { } // the window misses a line, nothing worse
        }, TaskScheduler.Default);
    }

    private string Status()
    {
        if (!Owner || _live is not { } w || !w.TryGetTarget(out var ws) || !_sessions.TryGetValue(ws, out var s))
            return "";
        return s.Status();
    }

    // the floor for the Afterimage window's 3D view, only when it is another one than 'have':
    // version, cell size, x0, z0 (in cells), width, height, centre x, centre z, one bit per cell (rows of x)
    private (ArenaShape? Shape, int Version) _arena;
    private object[]? Arena(int have)
    {
        if (!Owner || Floor is not { } f)
            return null;
        if (_arena.Shape == null || !ReferenceEquals(_arena.Shape, f))
            _arena = (f, _arena.Version + 1);
        return have == _arena.Version ? null : [_arena.Version, f.Cell, f.X0, f.Z0, f.W, f.H, f.Cx, f.Cz, f.Bits];
    }

    private float[][]? Rim(int version) => Owner && version == _arena.Version ? _arena.Shape?.Rim : null;

    // you x z, boss x z, seconds to the next attack with spots (-1 = none), then x z hurt(1|0) for every spot
    private float[]? Scene()
    {
        if (!Owner || _live is not { } w || !w.TryGetTarget(out var ws) || !_sessions.TryGetValue(ws, out var s) || ws.Party.Player() is not { } me)
            return null;
        var next = s.NextShown(8);
        var spots = s.Spots(next);
        var res = new float[5 + 3 * spots.Count];
        (res[0], res[1]) = (me.Position.X, me.Position.Z);
        (res[2], res[3]) = Boss is { IsDestroyed: false, IsDead: false } b ? (b.Position.X, b.Position.Z) : (float.NaN, float.NaN);
        res[4] = next == 0 ? -1 : s.In(next);
        for (var i = 0; i < spots.Count; ++i)
            (res[5 + 3 * i], res[6 + 3 * i], res[7 + 3 * i]) = (spots[i].X, spots[i].Z, spots[i].Bad ? 1 : 0);
        return res;
    }

    // ---------------------------------------------------------------- files, off the game's thread
    // for the window before the first fight; later every fight looks for itself (Load)
    private void LookNames()
    {
        try
        {
            if (!Names.Looked)
                Names.Look(NamesFile, Names.Registered());
        }
        catch { } // VBM is loading modules right now: the next time then
    }

    private string? RepairFile => _dir is { } dir ? Path.Combine(Path.GetDirectoryName(dir)!, "repairs.tsv") : null;

    private sealed record Files(List<BossMemory.Pull> Past, BossMemory.Library? Lib, Dictionary<uint, Repairs.Proof> Known, Signals.Rules Signs, Measured.Book Rooms);
    private string? NamesFile => _dir is { } dir && (_write || !Service.IsMock) ? Path.Combine(Path.GetDirectoryName(dir)!, "names.tsv") : null;
    private string? RoomDir => _dir is { } dir ? Path.Combine(Path.GetDirectoryName(dir)!, "measured") : null;
    private static string SignsOf(string dir) => Path.Combine(dir, "signs");

    // before = the name it had while VBM had no module for it
    // the names this boss had before (Names.cs); before = what its fights without a module went by, alone = its number when it has no module now
    private Task<Files> Load(string fight, uint zone, string before, uint alone)
    {
        var registered = Names.Registered();
        static bool Old(string day) => FightMemory.Before == null || string.CompareOrdinal(day, FightMemory.Before) < 0;
        Files Work()
        {
            BossMemory.Library? lib = null;
            try
            {
                using var s = typeof(FightMemory).Assembly.GetManifestResourceStream("Timelines.bin");
                if (s != null)
                    lib = BossMemory.Library.Load(s, zone);
            }
            catch { }
            List<BossMemory.Pull> past = [];
            string[] older = [];
            try
            {
                Names.Look(NamesFile, registered, alone, alone != 0 ? fight : "");
                older = [.. Names.Older(fight).Append(before).Where(n => n.Length > 0 && n != fight).Distinct()];
            }
            catch { }
            try
            {
                if (_dir != null)
                {
                    past = BossMemory.Files.Read(BossMemory.Files.PathOf(_dir, fight), Before == null ? BossMemory.KeepPulls : int.MaxValue);
                    if (past.Count < BossMemory.KeepPulls)
                        foreach (var n in older)
                            past.AddRange(BossMemory.Files.Read(BossMemory.Files.PathOf(_dir, n), Before == null ? BossMemory.KeepPulls : int.MaxValue));
                    past = [.. past.Where(p => Old(p.Day)).OrderBy(p => p.Day, StringComparer.Ordinal).TakeLast(BossMemory.KeepPulls)];
                }
            }
            catch { }
            var signs = new Signals.Rules();
            try
            {
                if (_dir != null)
                {
                    var takes = Signals.Files.Read(Signals.Files.PathOf(SignsOf(_dir), fight), Before == null ? Signals.Keep : int.MaxValue);
                    if (takes.Count < Signals.Keep)
                        foreach (var n in older)
                            takes.AddRange(Signals.Files.Read(Signals.Files.PathOf(SignsOf(_dir), n), Before == null ? Signals.Keep : int.MaxValue));
                    signs = Signals.Learn([.. takes.Where(t => Old(t.Day)).OrderBy(t => t.Day, StringComparer.Ordinal).TakeLast(Signals.Keep)]);
                }
            }
            catch { }
            return new(past, lib, Repairs.Load(fight, _write || !Service.IsMock ? RepairFile : null, older), signs, Measured.Load(fight, _write || !Service.IsMock ? RoomDir : null, older));
        }
        if (Service.IsMock)
            return Task.FromResult(Work()); // testers run faster than the disk: same answer every time
        var t = _io.ContinueWith(_ => Work(), TaskScheduler.Default);
        _io = t;
        return t;
    }

    private void Store(BossMemory.Pull p, List<Repairs.Proof> repairs, IReadOnlyDictionary<uint, Repairs.Proof> known, Signals.Take? signs, List<Measured.Landing> rooms)
    {
        if (!_write || _dir is not { } dir)
            return;
        void Work()
        {
            try
            {
                Directory.CreateDirectory(dir);
                BossMemory.Files.Append(BossMemory.Files.PathOf(dir, p.Fight), p);
            }
            catch { } // a lost pull is a lost lesson, nothing worse
            try
            {
                if (signs is { Lands.Count: > 1 })
                {
                    Directory.CreateDirectory(SignsOf(dir));
                    Signals.Files.Append(Signals.Files.PathOf(SignsOf(dir), p.Fight), signs);
                }
            }
            catch { }
            try { Repairs.Save(RepairFile!, p.Fight, repairs, known); } catch { }
            try { Measured.Save(RoomDir!, p.Fight, rooms, Names.Older(p.Fight)); } catch { }
        }
        if (Service.IsMock)
            Work();
        else
            _io = _io.ContinueWith(_ => Work(), TaskScheduler.Default);
    }

    // ---------------------------------------------------------------- hooks from HitSizes, and the answer for other modules
    private WeakReference<WorldState>? _live;
    private void Tick(WorldState ws, string fight)
    {
        if (Owner && !ws.IsPvPArea)
        {
            _sessions.GetValue(ws, w => new Session(this, w)).Tick(fight);
            if (_live == null || !_live.TryGetTarget(out var cur) || cur != ws)
                _live = new(ws);
        }
    }

    // the session is there from the first frame on: Tick makes it
    private string Nameless(WorldState ws) => Owner && !ws.IsPvPArea && _sessions.TryGetValue(ws, out var s) ? s.Stand.Look() : "";

    private void OnLanded(WorldState ws, uint action, bool buster, float share)
    {
        if (Owner && _sessions.TryGetValue(ws, out var s))
            s.Landed(action, buster, share);
    }

    public float[]? Ahead(object world, float horizon)
    {
        if (world is not WorldState ws || !_sessions.TryGetValue(ws, out var s))
            return null;
        var calls = s.Calls();
        if (calls.Count == 0)
            return null;
        var now = s.Now;
        var n = 0;
        foreach (var c in calls)
            if (c.When - now > -0.3f && c.When - now <= horizon)
                ++n;
        if (n == 0)
            return null;
        var res = new float[6 * n];
        n = 0;
        foreach (var c in calls)
            if (c.When - now > -0.3f && c.When - now <= horizon)
            {
                (res[n], res[n + 1], res[n + 2]) = (MathF.Max(0, c.When - now), c.Share, c.Buster ? 1 : 0);
                (res[n + 3], res[n + 4], res[n + 5]) = (c.Chance, c.Source, c.Action);
                n += 6;
            }
        return res;
    }
}
