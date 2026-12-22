// DangerMap: where this boss's attacks hurt people in earlier pulls, learned from the whole party.
// Every earlier landing of an attack says of up to 8 players where they stood and whether it hurt (35%+ of max HP, or dead
// within 1.5s). On 161 replays, judged only with earlier pulls: standing where the map says "safe" was hurt 2% of the time,
// where it says "dangerous" 39%; another attack's map (control) told nothing (8% both). It is a warning, not a guide: the
// safest-looking spot it can name is barely better than where people stand anyway (6.1% against 8.3%).
namespace AfterimageBrain;

public sealed class DangerMap
{
    public const float Near = 3;
    private const int MaxStands = 160;
    private readonly Dictionary<uint, List<BossMemory.Stand>> _at = [];
    private readonly Dictionary<uint, List<int>> _on = []; // for each of those, the floor it was on (index into _floors, -1 = not written down)
    private readonly List<ArenaShape> _floors = [];
    private readonly HashSet<uint> _show = [];
    private readonly Dictionary<(uint, int), List<Mark>> _marks = [];
    private (ArenaShape? Shape, int Id) _now = (null, -1);

    public DangerMap(List<BossMemory.Pull> past)
    {
        foreach (var p in past)
            foreach (var s in p.Spots)
            {
                if (!_at.TryGetValue(s.A, out var l))
                    _at[s.A] = l = [];
                l.AddRange(s.Who);
                if (!_on.TryGetValue(s.A, out var on))
                    _on[s.A] = on = [];
                var id = p.FloorAt(s.T) is { } f ? IdOf(f, true) : -1;
                foreach (var _ in s.Who)
                    on.Add(id);
            }
        foreach (var (a, l) in _at.ToList())
        {
            if (l.Count > MaxStands)
            {
                _on[a].RemoveRange(0, l.Count - MaxStands);
                l.RemoveRange(0, l.Count - MaxStands);
            }
            // enough lessons, it does hurt, and it is not one that hits everybody wherever they stand
            var hurt = l.Count(x => x.Hurt);
            if (l.Count < 8 || hurt < 2 || hurt > 0.8f * l.Count)
                _at.Remove(a);
        }
        // for the radar: not the hits a tank takes for the party, and not the ones people stand together for on purpose
        // (4+ hurt at once within 6y of each other): a red spot there would send you away from where you belong
        foreach (var a in _at.Keys)
        {
            int landings = 0, shared = 0, hurt = 0, tanks = 0;
            foreach (var p in past)
                foreach (var s in p.Spots)
                    if (s.A == a)
                    {
                        ++landings;
                        var h = s.Who.Where(x => x.Hurt).ToList();
                        hurt += h.Count;
                        tanks += h.Count(x => x.Role == 1);
                        if (h.Count >= 4 && h.All(x => h.All(y => (x.X - y.X) * (x.X - y.X) + (x.Z - y.Z) * (x.Z - y.Z) <= 36)))
                            ++shared;
                    }
            if (shared * 3 < landings && tanks < 0.7f * hurt)
                _show.Add(a);
        }
    }

    // a 2y cell of the arena: people were hurt here (Bad) or came away fine
    public readonly record struct Mark(float X, float Z, bool Bad);

    public bool Shows(uint action) => _show.Contains(action);

    // floors this boss's fight has had, near-copies as one
    public int Floors => _floors.Count;
    private int IdOf(ArenaShape s, bool add)
    {
        var i = _floors.FindIndex(f => f.Same(s));
        if (i >= 0 || !add)
            return i >= 0 ? i : -2; // -2 = a floor never seen in the earlier pulls
        _floors.Add(s);
        return _floors.Count - 1;
    }

    // same rule as the replay test: at least 2 earlier players within 3y; over 40% hurt = bad, 10% or less = fine
    // now = the floor of this moment: nothing where there is no floor, and "fine" must have been learned on this same floor (or
    // on one that was not written down). "Bad" counts from any floor: on 103 replays bad spots learned on another
    // floor hurt as many people as the rest (42% / 44%), fine ones twice as many (23% / 11%). null = unknown: as before v7.
    public IReadOnlyList<Mark> Marks(uint action, ArenaShape? now = null)
    {
        if (!_show.Contains(action))
            return [];
        if (now == null)
            _now = (null, -1);
        else if (!ReferenceEquals(_now.Shape, now))
        {
            _now = (now, IdOf(now, false));
            _marks.Clear(); // the outline moved, if only by a slice
        }
        if (_marks.TryGetValue((action, _now.Id), out var res))
            return res;
        res = [];
        foreach (var (x, z) in _at[action].Select(s => (X: MathF.Round(s.X / 2) * 2, Z: MathF.Round(s.Z / 2) * 2)).Distinct())
        {
            if (now is { Cell: 2 } && !now.At(x, z)) // the coarser cells of very big arenas are off by a step at the edge: the radar asks VBM there
                continue;
            var (n, h) = Around(action, x, z);
            var (n1, h1) = _now.Id == -1 ? (n, h) : Around(action, x, z, _now.Id);
            if (n >= 2 && h > 0.4f * n || n1 >= 2 && h1 > 0.4f * n1)
                res.Add(new(x, z, true));
            else if (n1 >= 2 && h1 <= 0.1f * n1 && h <= 0.1f * n) // never a new "fine" where the other floor said maybe
                res.Add(new(x, z, false));
        }
        return _marks[(action, _now.Id)] = res;
    }

    public int Attacks => _at.Count;
    public IEnumerable<uint> Actions => _at.Keys;
    public bool Knows(uint action) => _at.ContainsKey(action);
    public IReadOnlyList<BossMemory.Stand> Stands(uint action) => _at.TryGetValue(action, out var l) ? l : [];

    // earlier players within 3y of this spot when the attack landed: how many, and how many of them were hurt
    // floor -1 = whatever the floor was then
    public (int Seen, int Hurt) Around(uint action, float x, float z, int floor = -1)
    {
        var (n, h) = (0, 0);
        if (_at.TryGetValue(action, out var l))
            for (var i = 0; i < l.Count; ++i)
            {
                var s = l[i];
                if (floor != -1 && _on[action][i] is var on && on != -1 && on != floor)
                    continue;
                if ((s.X - x) * (s.X - x) + (s.Z - z) * (s.Z - z) <= Near * Near)
                {
                    ++n;
                    if (s.Hurt)
                        ++h;
                }
            }
        return (n, h);
    }
}
