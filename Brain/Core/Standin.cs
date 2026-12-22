// Standin: a boss fight VBM has no module for. What do the cast bars and the head markers say, and which fight is this?
//
// New duties have no module for a while. Without one VBM still draws what a cast bar covers, and nothing else: no raidwide, no tankbuster, no spread, and
// for a stack it even says "get out". This class reads those from the game's own files, so it works on the very first pull:
//
//   which boss   an enemy of boss rank (or with 50 times your HP) that fights you in a duty and has no VBM module. It gets a name
//                of its own (KeyOf), and with that name everything that needs one starts to work: boss memory, learned spots,
//                lessons, the pull log, learned signs (Signals.cs)
//   cast bars    a big circle without a drawn area = a hit on the whole party; a single target cast at one of you = a tankbuster;
//                a circle cast at one of you = a spread, unless a stack marker says otherwise
//   head markers the game names its marker files by kind, seconds and size ("tank_lockonae_6m_5s", "com_share3_7s")
//
// A real module always wins: with one, nothing here says a word.
using System.Globalization;
using System.Text.RegularExpressions;
using BossMod;

namespace AfterimageBrain;

public sealed partial class Standin : IDisposable
{
    public enum Kind : byte { Party, Tank, Spread, Stack, Line } // Line = a stack in a line: said, not steered

    public sealed class Read
    {
        public Kind Kind;
        public DateTime Seen, At;
        public int Slot = -1;          // who it is aimed at
        public float Radius;           // 0 = unknown: no zone
        public uint Action;            // 0 = a head marker
        public Actor? By;              // the caster
    }

    // ---------------------------------------------------------------- which boss
    private const float Rest = 8;      // seconds out of combat that end a fight, the same as FightMemory's
    private const float ManyTimes = 50; // max HP against yours
    private readonly WorldState _ws;
    private readonly EventSubscriptions _subs;
    private readonly List<Read> _reads = [];
    private DateTime _next, _fought;
    private uint _zone;
    public Actor? Boss { get; private set; }
    public string Key { get; private set; } = ""; // "" = no fight of ours
    public IReadOnlyList<Read> Reads => _reads;

    public static Func<Actor, bool> HasModule = Registered; // testers switch the modules off here

    public Standin(WorldState ws)
    {
        _ws = ws;
        _subs = new(
            ws.Actors.CastStarted.Subscribe(Started),
            ws.Actors.CastFinished.Subscribe(Finished),
            ws.Actors.CastEvent.Subscribe(Landed),
            ws.Actors.IconAppeared.Subscribe(Marked));
    }

    public void Dispose() => _subs.Dispose();

    private static readonly BossModuleConfig _cfg = Service.Config.Get<BossModuleConfig>();
    private static bool Registered(Actor a) => BossModuleRegistry.FindByOID(a.OID) is { } i && !_cfg.DisabledModules.Contains(i.ModuleType.ToString()) && !_cfg.DisabledCategories.Contains(i.Category)
        && (!i.Incomplete || _cfg.AllowIncompleteModules);

    private static readonly Dictionary<uint, byte> _ranks = [];
    private static byte Rank(uint oid) => _ranks.TryGetValue(oid, out var r) ? r : _ranks[oid] = Service.LuminaRow<Lumina.Excel.Sheets.BNpcBase>(oid)?.Rank ?? 0;

    // "N" + zone + the name in one word; a recording made under it is found again when a real module turns up (FightMemory.Load)
    public static string KeyOf(uint zone, Actor boss)
    {
        var name = "";
        var up = true;
        foreach (var ch in boss.Name)
            if (char.IsAsciiLetterOrDigit(ch))
            {
                name += up ? char.ToUpperInvariant(ch) : ch;
                up = false;
            }
            else if (ch != '\'')
                up = true;
        return string.Create(CultureInfo.InvariantCulture, $"N{zone}{(name.Length > 0 && !char.IsAsciiDigit(name[0]) ? name : $"Boss{boss.OID:X}")}");
    }

    private bool Fighting()
    {
        for (var i = 0; i < PartyState.MaxPartySize; ++i)
            if (_ws.Party[i] is { IsDead: false, InCombat: true })
                return true;
        return false;
    }

    // called every frame while no real module is active: the fight's name, "" = none. Looks four times a second
    public string Look()
    {
        var now = _ws.CurrentTime;
        if (_ws.CurrentZone != _zone)
            (_zone, Boss, Key, _next) = (_ws.CurrentZone, null, "", default);
        if (now < _next && (_next - now).TotalSeconds < 1)
            return Key;
        _next = now.AddSeconds(0.25);
        if (Key.Length > 0)
        {
            if (Fighting())
                _fought = now;
            else if ((now - _fought).TotalSeconds > Rest)
                Forget();
            if (Boss is { } was && _ws.Actors.Find(was.InstanceID) is { } same)
                Boss = same;
            if (Boss is not { IsDestroyed: false, IsDead: false } && Main() is { } then)
                Boss = then; // the next phase is another enemy: the same fight
            return Key;
        }
        if (Main() is { } best)
            (Boss, Key, _fought) = (best, KeyOf(_zone, best), now);
        return Key;
    }

    private Actor? Main()
    {
        if (_ws.CurrentCFCID == 0 || _ws.IsPvPArea || _ws.Party.Player() is not { InCombat: true, HPMP.MaxHP: > 0 } me)
            return null;
        Actor? best = null;
        foreach (var a in _ws.Actors)
        {
            if (a is not { Type: ActorType.Enemy, IsAlly: false, IsTargetable: true, InCombat: true, IsDead: false } || Rank(a.OID) is not (2 or 6) && a.HPMP.MaxHP < ManyTimes * me.HPMP.MaxHP)
                continue;
            if (!a.AggroPlayer && _ws.Party.FindSlot(a.TargetID) < 0)
                continue; // somebody else's fight
            if (HasModule(a))
                return null; // its own module may be about to start
            if (best == null || a.HPMP.MaxHP > best.HPMP.MaxHP || a.HPMP.MaxHP == best.HPMP.MaxHP && a.OID < best.OID)
                best = a;
        }
        return best;
    }

    public void Forget() => (Boss, Key) = (null, "");

    // ---------------------------------------------------------------- what the game's files say about an attack
    public readonly record struct Facts(int Type, float Range, bool Omen, uint Vfx);
    private static readonly Dictionary<uint, Facts> _facts = [];
    public static Facts Of(uint action)
    {
        if (_facts.TryGetValue(action, out var f))
            return f;
        return _facts[action] = Service.LuminaRow<Lumina.Excel.Sheets.Action>(action) is { } d ? new(d.CastType, d.EffectRange, d.Omen.RowId != 0, d.VFX.RowId) : default;
    }

    private const uint GazeVfx = 25;    // "look away": hits nobody who does (7% of such casts hit)
    private const float Wide = 30;      // from this range on a circle is the whole party (VBM's own line)

    // slot = the party member it is cast at (-1 = nobody), none = it is cast at nothing at all
    public static Kind? KindOf(uint action, int slot, bool none)
    {
        var f = Of(action);
        if (slot >= 0)
            return f.Type == 1 ? Kind.Tank : f.Type is 2 or 5 && !f.Omen && f.Range is > 0 and < Wide ? Kind.Spread : null;
        return f.Type is 2 or 5 && f.Range >= Wide && f.Vfx != GazeVfx && (!f.Omen || f.Type == 2 && none || FirstSight.Fades(action)) ? Kind.Party : null;
    }

    // ---------------------------------------------------------------- what the game calls its head markers
    public readonly record struct Marker(Kind Kind, float Seconds, float Radius);
    [GeneratedRegex(@"tank_?(lock|laser)|laser2tank")] private static partial Regex TankName();
    [GeneratedRegex(@"target_ae|tag_ae|trg_ae|tgae|loc0\dsp_\d\da|lockon_s\d_")] private static partial Regex SpreadName();
    [GeneratedRegex(@"(?:^|_)(\d{1,2})s(?:ec)?(?:_|$)|_(\d{1,2})sec|_s(\d{1,2})(?=\D|$)|_s(\d)0\d(?=\D|$)|_(\d)s\d?[a-z]|sp_0(\d)a|tank(\d{1,2})sec")] private static partial Regex SecondsName();
    [GeneratedRegex(@"(?:_|ae)(\d{1,2})m(?:\d*s)?(?:_|$)|loc0(\d)sp")] private static partial Regex RadiusName();

    private static float Number(Match m)
    {
        for (var i = 1; i < m.Groups.Count; ++i)
            if (m.Groups[i].Success)
                return float.Parse(m.Groups[i].ValueSpan, CultureInfo.InvariantCulture);
        return 0;
    }

    public static Marker? MarkerOf(string file)
    {
        var n = file.ToLowerInvariant();
        Kind kind;
        if (TankName().IsMatch(n))
            kind = Kind.Tank;
        else if (n.Contains("share", StringComparison.Ordinal))
            kind = n.Contains("laser", StringComparison.Ordinal) ? Kind.Line : Kind.Stack;
        else if (SpreadName().IsMatch(n))
            kind = Kind.Spread;
        else
            return null;
        var secs = Number(SecondsName().Match(n));
        var size = Number(RadiusName().Match(n));
        return new(kind, secs is >= 2 and <= 12 ? secs : 5, size is > 0 and < 25 ? size : kind is Kind.Spread or Kind.Stack ? 6 : 0);
    }

    private static readonly Dictionary<uint, Marker?> _markers = [];
    private static Marker? MarkerOf(uint icon) => _markers.TryGetValue(icon, out var m) ? m : _markers[icon] = Service.LuminaRow<Lumina.Excel.Sheets.Lockon>(icon) is { } row ? MarkerOf(row.IconName.ToString()) : null;

    // ---------------------------------------------------------------- reading
    private static bool Foe(Actor a) => !a.IsAlly && a.Type is ActorType.Enemy or ActorType.Helper;
    private const int Most = 64;

    private void Started(Actor a)
    {
        if (!Foe(a) || a.CastInfo is not { } ci || ci.Action.Type != ActionType.Spell || ci.NPCTotalTime < Signals.Soonest || _ws.CurrentCFCID == 0)
            return;
        var slot = _ws.Party.FindSlot(ci.TargetID);
        if (KindOf(ci.Action.ID, slot, _ws.Actors.Find(ci.TargetID) == null) is not { } kind)
            return;
        var f = Of(ci.Action.ID);
        Add(new() { Kind = kind, Seen = _ws.CurrentTime, At = _ws.FutureTime(ci.NPCRemainingTime), Slot = slot, Action = ci.Action.ID, By = a,
            Radius = kind == Kind.Spread ? f.Range + (f.Type == 5 ? a.HitboxRadius : 0) : 0 });
    }

    // with a real module nobody empties the list: what is over goes when there is no room left
    private void Add(Read r)
    {
        if (_reads.Count >= Most)
            Tidy();
        if (_reads.Count < Most)
            _reads.Add(r);
    }

    private void Tidy()
    {
        var now = _ws.CurrentTime;
        for (var i = _reads.Count - 1; i >= 0; --i)
            if ((now - _reads[i].At).TotalSeconds > 0.7 || (_reads[i].At - now).TotalSeconds > 60 || _reads[i].By is { IsDestroyed: true })
                _reads.RemoveAt(i);
    }

    private void Finished(Actor a)
    {
        // broken off: nothing comes of it. One that ran to its end lands a moment later
        for (var i = _reads.Count - 1; i >= 0; --i)
            if (_reads[i].By == a && (_reads[i].At - _ws.CurrentTime).TotalSeconds > 0.7)
                _reads.RemoveAt(i);
    }

    private void Marked(Actor a, uint icon, ulong target)
    {
        if (_ws.CurrentCFCID == 0 || MarkerOf(icon) is not { } m)
            return;
        var slot = _ws.Party.FindSlot(a.InstanceID);
        if (slot < 0)
            slot = _ws.Party.FindSlot(target);
        if (slot >= 0)
            Add(new() { Kind = m.Kind, Seen = _ws.CurrentTime, At = _ws.FutureTime(m.Seconds), Slot = slot, Radius = m.Radius });
    }

    private void Landed(Actor a, ActorCastEvent ev)
    {
        if (_reads.Count == 0 || !Foe(a) || ev.Action.Type != ActionType.Spell)
            return;
        var id = ev.Action.ID;
        var slot = _ws.Party.FindSlot(ev.MainTargetID);
        for (var i = _reads.Count - 1; i >= 0; --i)
            if (_reads[i] is var r && Math.Abs((r.At - _ws.CurrentTime).TotalSeconds) < 1.5
                && (r.Action != 0 ? r.Action == id && r.By == a : slot >= 0 && r.Slot == slot && Of(id).Type != 1 == (r.Kind != Kind.Tank || r.Radius > 0) && !HitSizes.IsAutoAttack(id)))
                _reads.RemoveAt(i);
    }

    // ---------------------------------------------------------------- telling VBM
    private readonly List<(Read R, Read? Cast)> _show = [];

    // adds what the bars and markers say for the player in this slot; 'known' = what earlier landings taught (null = nothing)
    public void Fill(AIHints hints, int slot, Actor me, Signals.Watch? known)
    {
        Tidy();
        if (_reads.Count == 0)
            return;
        int told = hints.PredictedDamage.Count, vbm = hints.ForbiddenZones.Count;
        _show.Clear();
        foreach (var r in _reads)
        {
            if (r.Slot >= 0 && _ws.Party[r.Slot] is not { IsDead: false })
                continue;
            if (r.Action == 0)
            {
                Read? cast = null; // the marker says what it is, the cast bar when and how big
                foreach (var c in _reads)
                    if (c.Action != 0 && c.Slot == r.Slot && c.Kind != Kind.Party && (Math.Abs((c.Seen - r.Seen).TotalSeconds) < 1.2 || Math.Abs((c.At - r.At).TotalSeconds) < 1))
                        cast = c;
                _show.Add((r, cast));
            }
            else if (r.Kind == Kind.Party || !Explained(r))
            {
                if (r.Kind == Kind.Party && known?.Of(r.Action) is { Harmless: true })
                    continue; // it has landed before and hurt nobody: a push, a riddle, a show
                _show.Add((r, null));
            }
        }
        int stacks = 0;
        ulong stacked = 0;
        foreach (var (r, _) in _show)
            if (r.Kind == Kind.Stack && (stacked >> r.Slot & 1) == 0)
                (stacked, stacks) = (stacked | 1ul << r.Slot, stacks + 1);
        var mine = false;
        foreach (var (r, _) in _show)
            mine |= r.Kind == Kind.Spread && r.Slot == slot;
        foreach (var (r, cast) in _show)
        {
            var at = cast?.At ?? r.At;
            var radius = cast is { Radius: > 0 } ? cast.Radius : r.Radius;
            switch (r.Kind)
            {
                case Kind.Party:
                    Tell(hints, Everyone(), at, AIHints.PredictedDamageType.Raidwide);
                    break;
                case Kind.Tank:
                    Tell(hints, One(r.Slot), at, AIHints.PredictedDamageType.Tankbuster);
                    if (radius > 0 && r.Slot != slot && !Drawn(hints, vbm, cast ?? r))
                        hints.AddForbiddenZone(new AOEShapeCircle(radius), _ws.Party[r.Slot]!.Position, default, at, (cast ?? r).By?.InstanceID ?? 0);
                    break;
                case Kind.Spread:
                    Tell(hints, One(r.Slot), at, AIHints.PredictedDamageType.Raidwide);
                    if (radius <= 0)
                        break;
                    if (r.Slot != slot)
                    {
                        if (!Drawn(hints, vbm, cast ?? r))
                            hints.AddForbiddenZone(new AOEShapeCircle(radius), _ws.Party[r.Slot]!.Position, default, at, (cast ?? r).By?.InstanceID ?? 0);
                    }
                    else
                        for (var i = 0; i < PartyState.MaxPartySize; ++i) // yours: away from everyone, as VBM's own modules do it
                            if (i != slot && _ws.Party[i] is { IsDead: false } p && (p.Position - me.Position).LengthSq() < 1600)
                                hints.AddForbiddenZone(new AOEShapeCircle(radius), p.Position, default, at);
                    break;
                case Kind.Stack or Kind.Line:
                    if (cast?.By is { } by)
                        for (var i = hints.ForbiddenZones.Count - 1; i >= 0; --i)
                            if (hints.ForbiddenZones[i].tag == by.InstanceID)
                                hints.ForbiddenZones.RemoveAt(i); // VBM without a module says "get out" to a stack
                    vbm = Math.Min(vbm, hints.ForbiddenZones.Count);
                    Tell(hints, Everyone(), at, AIHints.PredictedDamageType.Shared);
                    if (r.Kind == Kind.Stack && stacks == 1 && !mine && r.Slot != slot && radius > 0 && _ws.Party[r.Slot] is { } with)
                        hints.AddForbiddenZone(ShapeDistance.InvertedCircle(with.Position, MathF.Max(1, radius - 0.5f)), at);
                    break;
            }
        }
        if (hints.ForbiddenZones.Count != vbm)
            hints.ForbiddenZones.Sort((l, r) => l.activation.CompareTo(r.activation)); // VBM keeps both sorted (AIHints.Normalize)
        if (hints.PredictedDamage.Count > told)
            hints.PredictedDamage.Sort((l, r) => l.Activation.CompareTo(r.Activation));
    }

    // a marker on the same player says what this cast is
    private bool Explained(Read cast)
    {
        foreach (var r in _reads)
            if (r.Action == 0 && r.Slot == cast.Slot && (Math.Abs((cast.Seen - r.Seen).TotalSeconds) < 1.2 || Math.Abs((cast.At - r.At).TotalSeconds) < 1))
                return true;
        return false;
    }

    // VBM draws the circles casts make by itself (all but the one aimed at you)
    private static bool Drawn(AIHints hints, int vbm, Read r)
    {
        if (r.By is { } by)
            for (var i = 0; i < hints.ForbiddenZones.Count; ++i)
                if (hints.ForbiddenZones[i].tag == by.InstanceID)
                    return true;
        return false;
    }

    private BitMask Everyone()
    {
        BitMask m = default;
        for (var i = 0; i < PartyState.MaxPartySize; ++i)
            if (_ws.Party[i] is { IsDead: false })
                m.Set(i);
        return m;
    }

    private static BitMask One(int slot)
    {
        BitMask m = default;
        m.Set(slot);
        return m;
    }

    // one warning a hit: the same people within 1.5 s are told once, a new one of the same kind joins the one that is there
    private static void Tell(AIHints hints, BitMask who, DateTime at, AIHints.PredictedDamageType type)
    {
        for (var i = 0; i < hints.PredictedDamage.Count; ++i)
        {
            var d = hints.PredictedDamage[i];
            var apart = Math.Abs((d.Activation - at).TotalSeconds);
            if (apart < 1.5 && (who & ~d.Players).None())
                return;
            if (apart < 0.5 && d.Type == type)
            {
                hints.PredictedDamage[i] = new(d.Players | who, d.Activation, type, d.Hits, d.LastHit);
                return;
            }
        }
        hints.AddPredictedDamage(who, at, type);
    }
}
