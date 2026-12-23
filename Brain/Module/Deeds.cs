using AfterimageBrain;

namespace BossMod.Autorotation.Custom;

// What everybody did last, and what hit them last, so the figures in the Afterimage window move when the real people do. Listens only
// while the window asks (RadarFeed.Read), and stops by itself when nobody asked for a while or a newer version of this DLL took over.
public static class Deeds
{
    public const int Row = 5;   // seconds since the last action, what kind, which action, seconds since the last hard hit, how hard (share of their health)
    public const float Long = 99;
    // 1 a blow, 2 a spell, 3 an ability of their own, 4 a limit break, 5 something for a friend, 6 brings somebody back, 7 an enemy's ordinary hit
    private struct Last
    {
        public DateTime At, HurtAt;
        public uint Action;
        public byte Kind;
        public float Hurt;
    }
    private static readonly Dictionary<ulong, Last> _last = [];
    private static readonly Dictionary<uint, (byte Kind, bool Raise)> _kinds = [];
    private static readonly List<EventSubscription> _subs = [];
    private static WorldState? _ws;
    private static long _asked;
    public static Func<bool> Ours = () => true;

    public static void Ask(WorldState ws)
    {
        _asked = Environment.TickCount64;
        if (ReferenceEquals(ws, _ws))
            return;
        Stop();
        _ws = ws;
        _subs.Add(ws.Actors.CastEvent.Subscribe(On));
    }

    public static void Stop()
    {
        foreach (var s in _subs)
            s.Dispose();
        _subs.Clear();
        _last.Clear();
        _ws = null;
    }

    public static void Add(Actor a, DateTime now, List<float> to)
    {
        if (!_last.TryGetValue(a.InstanceID, out var l))
        {
            to.AddRange((ReadOnlySpan<float>)[Long, 0, 0, Long, 0]);
            return;
        }
        float Ago(DateTime at) => at == default ? Long : (float)Math.Clamp((now - at).TotalSeconds, 0, Long);
        to.AddRange((ReadOnlySpan<float>)[Ago(l.At), l.Kind, l.Action, Ago(l.HurtAt), l.Hurt]);
    }

    private static void On(Actor a, ActorCastEvent ev)
    {
        if (_ws is not { } ws)
            return;
        if (!Service.IsMock && Environment.TickCount64 - _asked > 10000 || !Ours())
        {
            Stop();
            return;
        }
        try
        {
            if (ev.Action.Type != ActionType.Spell)
                return;
            var friend = ws.Party.FindSlot(a.InstanceID) >= 0;
            if (!friend && (a.Type != ActorType.Enemy || a.IsAlly))
                return;
            if (_last.Count > 200)
                _last.Clear();
            var id = ev.Action.ID;
            if (Kind(a, ev, friend) is var kind && kind > 0)
            {
                _last.TryGetValue(a.InstanceID, out var l);
                (l.At, l.Action, l.Kind) = (ws.CurrentTime, id, kind);
                _last[a.InstanceID] = l;
            }
            if (friend)
                return;
            foreach (var t in ev.Targets)
            {
                if (ws.Party.FindSlot(t.ID) is var slot && slot < 0 || ws.Party[slot] is not { } p || p.HPMP.MaxHP == 0)
                    continue;
                var dmg = 0;
                foreach (var e in t.Effects)
                    if (e.Type is ActionEffectType.Damage or ActionEffectType.BlockedDamage or ActionEffectType.ParriedDamage)
                        dmg += e.DamageHealValue;
                var share = dmg / (float)p.HPMP.MaxHP;
                if (share < 0.06f)
                    continue;
                _last.TryGetValue(t.ID, out var h);
                (h.HurtAt, h.Hurt) = (ws.CurrentTime, MathF.Min(1, share));
                _last[t.ID] = h;
            }
        }
        catch
        {
            Stop(); // only pictures hang on this
        }
    }

    private static byte Kind(Actor a, ActorCastEvent ev, bool friend)
    {
        var id = ev.Action.ID;
        if (!friend)
            return HitSizes.IsAutoAttack(id) ? (byte)7 : (byte)1;
        if (!_kinds.TryGetValue(id, out var k))
        {
            // the game's own table: 2 spell, 3 weaponskill, 4 ability, 9 and 15 limit breaks; 1 = auto-attack, too many to show
            var row = Service.LuminaRow<Lumina.Excel.Sheets.Action>(id);
            _kinds[id] = k = row is { } r ? (r.ActionCategory.RowId switch { 2 => (byte)2, 3 => (byte)1, 4 => (byte)3, 9 or 15 => (byte)4, _ => (byte)0 }, r.DeadTargetBehaviour == 1) : ((byte)0, false);
        }
        if (k.Raise)
            return 6;
        // for themselves or somebody else of the party
        return k.Kind is 2 or 3 && ev.MainTargetID != a.InstanceID && _ws!.Party.FindSlot(ev.MainTargetID) >= 0 ? (byte)5 : k.Kind;
    }
}
