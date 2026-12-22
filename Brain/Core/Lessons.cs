// Lessons: what THIS boss has done to YOU in earlier pulls (own recordings, BossMemory.Pull). An attack becomes a lesson when it
// killed you once, or hurt you in two of the pulls we remember. Guard is careful around lessons only (Module\AfterimageGuard.cs,
// "Learn"), and the Afterimage window says so.
namespace AfterimageBrain;

public static class Lessons
{
    public const float KillWindow = 3; // seconds from the hit to the death

    // Party: it usually hurts half of those it reaches or more, so standing elsewhere is not the answer
    public readonly record struct Lesson(uint Action, int Hurt, int Killed, int Pulls, bool Party, int Landings, int HitLandings)
    {
        // good enough to act on, not only to mention: it hurt you on half of its landings near you or more, over 4+ landings.
        // In the recordings such an attack hurt again on 61% of its warnings; the ones you mostly dodge on 4%
        public bool Sure => Landings >= 4 && HitLandings * 2 >= Landings;
        public float Weight => (Hurt + 2 * Killed) / (float)Math.Max(1, Pulls);
    }

    // the last attack that hurt you before you fell
    public static uint? Killer(BossMemory.Pull p, float at)
    {
        uint? k = null;
        var t = float.MinValue;
        foreach (var s in p.Spots)
            if (s.T <= at + 0.5f && at - s.T <= KillWindow && s.T > t && s.Who.Exists(w => w.Slot == 0 && w.Hurt))
                (k, t) = (s.A, s.T);
        return k;
    }

    private static int Count(IReadOnlyList<BossMemory.Pull> past, uint action, bool hurtOnly)
    {
        var n = 0;
        foreach (var p in past)
            foreach (var s in p.Spots)
                if (s.A == action && s.Who.Exists(w => w.Slot == 0 && (w.Hurt || !hurtOnly)))
                    ++n;
        return n;
    }

    // it hurt half of those it reached, two or more: a raidwide, a stack, a bad moment for everyone
    public static bool OnParty((float T, uint A, List<BossMemory.Stand> Who) s) => s.Who.Count(w => w.Hurt) is var h && h >= 2 && h * 2 >= s.Who.Count;

    private static bool HitsParty(IReadOnlyList<BossMemory.Pull> past, uint action)
    {
        int n = 0, many = 0;
        foreach (var p in past)
            foreach (var s in p.Spots)
                if (s.A == action && s.Who.Exists(w => w.Slot == 0 && w.Hurt) && ++n > 0 && OnParty(s))
                    ++many;
        return many * 2 > n;
    }

    // the worst first, five at most: careful about everything is careful about nothing
    public static List<Lesson> From(IReadOnlyList<BossMemory.Pull> past)
    {
        var hurt = new Dictionary<uint, (int Hurt, int Killed, int Pulls)>();
        foreach (var p in past)
        {
            var killers = new HashSet<uint>();
            foreach (var (t, slot) in p.Deaths)
                if (slot == 0 && Killer(p, t) is { } k)
                    killers.Add(k);
            foreach (var g in p.Spots.Where(s => s.Who.Exists(w => w.Slot == 0)).GroupBy(s => s.A))
            {
                var (h, d, n) = hurt.GetValueOrDefault(g.Key);
                hurt[g.Key] = (h + (g.Any(s => s.Who.Exists(w => w.Slot == 0 && w.Hurt)) ? 1 : 0), d + (killers.Contains(g.Key) ? 1 : 0), n + 1);
            }
        }
        return [.. hurt.Where(x => x.Value.Killed > 0 || x.Value.Hurt >= 2).Select(x => new Lesson(x.Key, x.Value.Hurt, x.Value.Killed, x.Value.Pulls, HitsParty(past, x.Key), Count(past, x.Key, false), Count(past, x.Key, true)))
            .Where(l => l.Hurt * 3 >= l.Pulls || l.Killed > 0) // not something you nearly always dodge
            .OrderByDescending(l => l.Weight).Take(5)];
    }
}
