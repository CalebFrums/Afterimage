// Guard: the corrective layer of Afterimage. It never adds damage; it answers three questions from VBM's own hints:
//  1. Hold: may an action that roots the player (limit break cast + its long lock, Ten Chi Jin) start now, or will a
//     forbidden zone go off on the player before it can move again? (also used mid-cast: cancel the limit break)
//  2. Leave early: copies of the zones due soon, a second earlier, so VBM's own pathfinding leaves them sooner
//     (on recorded pulls, leaving under 1s before a zone went off was hit 41-65% of the time, 1s+ only 15%)
//  3. Protect: is a big hit coming that cannot be dodged in time?
// Pure evaluator over (time, AIHints, player): used live by the Afterimage Guard module (Module\AfterimageGuard.cs).
using BossMod;

namespace AfterimageBrain;

public sealed partial class Guard
{
    public sealed class Options
    {
        // defaults = the variant chosen on 96 replays: caught all 3 limit-break deaths, 64 needless
        // holds in 457 presses (released after a median 2.5s); the learned next cast added 1 catch for 24 more needless
        // holds, so it is off; skipping already-active zones in the edge rule dropped 9 needless holds and no catch
        public float Margin = 0.5f; // seconds of slack on every timing
        public float EdgeReach = 6; // a zone whose edge is this close counts (moving AoEs, zones drawn during the lock)
        public bool UseEdge = true;
        public bool UseLearned = false; // the boss's next cast (learned order) is likely to put a zone on us
        public float LearnedThreat = 0.5f; // share of past casts of that kind whose zone covered or nearly covered us
        public float Speed = 6; // yalms per second on foot
        public bool EdgeIgnoresActive = true; // edge rule: skip zones already active (lingering puddles do not walk onto you)
    }

    public readonly record struct Verdict(bool Hold, string Why);

    public readonly Options Opt;
    public Guard(Options? opt = null) => Opt = opt ?? new();

    // ---------- lock-in actions ----------

    // measured on 96 NIN/BRD replays (server animation lock after the cast event): Big Shot 3.10s (n=235),
    // Bladedance 3.86s (n=10); other limit breaks assumed like Bladedance. Ten Chi Jin: 0.6s + three ninjutsu.
    public static float PostLockLb = 3.86f;
    public static readonly Dictionary<string, float> PostLockByName = new() { ["Big Shot"] = 3.1f, ["Bladedance"] = 3.86f };
    public static float TenChiJinLock = 4.0f;
    public const uint TenChiJin = 7403;
    private static readonly Dictionary<uint, (bool Lb, float Cast, float Post)> _acts = [];

    private static (bool Lb, float Cast, float Post) Info(uint actionId)
    {
        lock (_acts)
        {
            if (_acts.TryGetValue(actionId, out var v))
                return v;
            v = (false, 0, 0);
            try
            {
                if (Service.LuminaRow<Lumina.Excel.Sheets.Action>(actionId) is { } row && row.ActionCategory.RowId == 9)
                    v = (true, row.Cast100ms / 10f, PostLockByName.TryGetValue(row.Name.ToString(), out var p) ? p : PostLockLb);
            }
            catch
            {
            }
            _acts[actionId] = v;
            return v;
        }
    }

    public static bool IsLimitBreak(uint actionId) => Info(actionId).Lb;
    public static float PostLockOf(uint actionId) => Info(actionId).Post;

    // how long an action keeps the player in place from the moment it is pressed (seconds); null = not a lock-in action
    public static float? LockOf(uint actionId)
    {
        if (actionId == TenChiJin)
            return TenChiJinLock;
        var i = Info(actionId);
        return i.Lb ? i.Cast + i.Post : null;
    }

    // ---------- rule 1: hold ----------

    // may a lock of 'lockSec' seconds start now? (learned: what the boss usually casts next, and when; may be null)
    public Verdict CheckLock(DateTime now, AIHints hints, Actor player, float lockSec, Func<(float StartIn, float Threat, string Key)?>? learned = null)
    {
        if (player.IsDead)
            return new(false, "");
        var pos = player.Position;
        foreach (var (sdf, act, _) in hints.ForbiddenZones)
        {
            var at = act == default ? 0 : (float)(act - now).TotalSeconds;
            float d;
            try { d = sdf.Distance(pos); } catch { continue; }
            if (d > 1e6f)
                continue;
            if (d <= 0)
            {
                // some shapes (inverted / "stay inside the safe spot" zones) report huge depths: walking out takes at most 3s
                var escape = MathF.Min((-d + 0.5f) / Opt.Speed, 3);
                if (at <= lockSec + escape + Opt.Margin)
                    return new(true, at <= 0.05f ? "standing in an active zone" : $"in a zone that goes off in {at:f1}s (lock {lockSec:f1}s + {escape:f1}s to get out)");
            }
            else if (Opt.UseEdge && d <= Opt.EdgeReach && at <= lockSec + Opt.Margin && !(Opt.EdgeIgnoresActive && at <= 0.05f))
                return new(true, $"a zone {d:f1}y away goes off in {MathF.Max(0, at):f1}s, inside the {lockSec:f1}s lock");
        }
        if (Opt.UseLearned && learned?.Invoke() is { } nx && nx.StartIn <= lockSec && nx.Threat >= Opt.LearnedThreat)
            return new(true, $"the boss usually casts {nx.Key} in {nx.StartIn:f1}s, and its zone reached you {nx.Threat * 100:f0}% of the time");
        return new(false, "");
    }

    // ---------- rule 2: leave early ----------

    // seconds until the soonest zone containing 'pos' goes off (0 = active now), NaN = in no zone
    public static float InZoneAt(DateTime now, AIHints hints, WPos pos)
    {
        var best = float.NaN;
        foreach (var (sdf, act, _) in hints.ForbiddenZones)
        {
            var at = act == default ? 0 : MathF.Max(0, (float)(act - now).TotalSeconds);
            float d;
            try { d = sdf.Distance(pos); } catch { continue; }
            if (d <= 0 && d > -1e6f && (float.IsNaN(best) || at < best))
                best = at;
        }
        return best;
    }

    // adds a copy of every zone that goes off within 'horizon' seconds, activating 'lead' seconds earlier (never before
    // now), so VBM's pathfinding treats it as dangerous that much sooner; returns how many were added
    public static int AddEarlyZones(DateTime now, AIHints hints, float lead, float horizon)
    {
        var zones = hints.ForbiddenZones;
        var n = zones.Count;
        var added = 0;
        for (var i = 0; i < n; ++i)
        {
            var (sdf, act, src) = zones[i];
            if (act == default || act <= now || (act - now).TotalSeconds > horizon)
                continue;
            var early = act.AddSeconds(-lead);
            zones.Add((sdf, early > now ? early : now, src));
            ++added;
        }
        if (added > 0)
            zones.Sort((l, r) => l.Item2.CompareTo(r.Item2)); // VBM keeps them sorted by activation (AIHints.Normalize)
        return added;
    }

    // inside a zone that goes off within 'within' seconds: when, and the nearest safe spot (null = none reachable)
    public (float GoesOffIn, WPos? Safe, float SafeDist)? Stuck(DateTime now, AIHints hints, Actor player, BossModule? module, float within = 2.5f)
    {
        if (player.IsDead)
            return null;
        var at = InZoneAt(now, hints, player.Position);
        if (float.IsNaN(at) || at > within)
            return null;
        var safe = SafeSpot(now, hints, player.Position, module, at);
        return (at, safe?.Spot, safe?.Dist ?? -1);
    }

    // nearest point (rings of 1..15y, 24 directions) inside the arena and outside every zone that goes off before we
    // would get there plus a second and a half, reachable before 'deadline' seconds; null = none
    public (WPos Spot, float Dist)? SafeSpot(DateTime now, AIHints hints, WPos from, BossModule? module, float deadline)
    {
        var zones = hints.ForbiddenZones;
        for (var r = 1; r <= 15; ++r)
        {
            var arrive = r / Opt.Speed + 0.3f;
            if (arrive > deadline)
                return null;
            for (var k = 0; k < 24; ++k)
            {
                var p = from + new WDir(MathF.Sin(k * MathF.PI / 12), MathF.Cos(k * MathF.PI / 12)) * r;
                if (module != null && !module.InBounds(p))
                    continue;
                var ok = true;
                foreach (var (sdf, act, _) in zones)
                {
                    var at = act == default ? 0 : (float)(act - now).TotalSeconds;
                    if (at > arrive + 1.5f)
                        continue;
                    try
                    {
                        if (sdf.Distance(p) <= 0.5f)
                        {
                            ok = false;
                            break;
                        }
                    }
                    catch
                    {
                    }
                }
                if (ok)
                    return (p, r);
            }
        }
        return null;
    }

    // ---------- rule 3: protect ----------

    // a big hit we cannot avoid: a predicted raidwide / tankbuster / shared hit on us within 'within' seconds, or a
    // zone on us that goes off before we could reach safety
    public string Unavoidable(DateTime now, AIHints hints, Actor player, int slot, BossModule? module, float within = 2)
    {
        if (player.IsDead)
            return "";
        foreach (var p in hints.PredictedDamage)
            if (p.Players[slot] && (p.Activation - now).TotalSeconds <= within)
                return $"{p.Type} in {(p.Activation - now).TotalSeconds:f1}s";
        var at = InZoneAt(now, hints, player.Position);
        if (!float.IsNaN(at) && at <= within && SafeSpot(now, hints, player.Position, module, at) == null)
            return $"zone in {at:f1}s with no safe spot reachable";
        return "";
    }
}
