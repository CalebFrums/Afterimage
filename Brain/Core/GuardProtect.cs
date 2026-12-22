// Guard rule 3, protect: mitigation before a hit the boss module predicts on you (raidwide / tankbuster / shared), when
// nothing equal is already up. Only for melee and ranged DPS: tanks and healers have their own modules planning
// mitigation. Ready / active checks come from the caller (the live module asks the game; the
// replay scorer adds the mitigations Guard itself would have used).
using BossMod;

namespace AfterimageBrain;

public sealed partial class Guard
{
    public const float SmallHit = 0.12f; // share of max HP below which a known hit is left to the healers

    public enum MitKind { Personal, PartyBuff, EnemyDebuff, Shield }

    // Action / status ids are checked against the game's sheets at first use (Mit.Valid); Share is read from the tooltip
    // ("by N%" or "equal to N% of maximum HP"), so it follows the game's numbers.
    public sealed class Mit(string name, uint action, uint status, MitKind kind, bool onTarget, float lastsAtLeast)
    {
        public readonly string Name = name;
        public readonly uint Action = action, Status = status;
        public readonly MitKind Kind = kind;
        public readonly bool OnTarget = onTarget;
        public readonly float Lasts = lastsAtLeast; // seconds the status lasts (shortest version)
        public float Share; // damage reduction share, or barrier share of max HP for Shield
        public string Tooltip = "";
        public bool Valid;
    }

    public static readonly Mit[] Catalog =
    [
        new("Third Eye", 7498, 1232, MitKind.Personal, false, 4),
        new("Tengentsu", 36962, 3853, MitKind.Personal, false, 4),
        new("Shade Shift", 2241, 488, MitKind.Shield, false, 20),
        new("Troubadour", 7405, 1934, MitKind.PartyBuff, false, 15),
        new("Feint", 7549, 1195, MitKind.EnemyDebuff, true, 10),
    ];
    public static readonly uint[] PartyBuffStatuses = [1934, 1951, 1826]; // Troubadour, Tactician, Shield Samba
    public static readonly uint[] EnemyDebuffStatuses = [1195, 1203, 1193]; // Feint, Addle, Reprisal
    private static bool _catalogChecked;

    public static void CheckCatalog()
    {
        if (_catalogChecked)
            return;
        _catalogChecked = true;
        foreach (var m in Catalog)
        {
            try
            {
                var a = Service.LuminaRow<Lumina.Excel.Sheets.Action>(m.Action);
                var s = Service.LuminaRow<Lumina.Excel.Sheets.Status>(m.Status);
                m.Valid = a?.Name.ToString() == m.Name && s?.Name.ToString() == m.Name;
                var desc = Service.LuminaRow<Lumina.Excel.Sheets.ActionTransient>(m.Action)?.Description.ToString() ?? "";
                var rx = m.Kind == MitKind.Shield ? new System.Text.RegularExpressions.Regex(@"(\d+)% of (?:your |the target's )?maximum HP") : new System.Text.RegularExpressions.Regex(@"by (\d+)%");
                var mm = rx.Match(desc);
                m.Share = mm.Success ? float.Parse(mm.Groups[1].Value) / 100 : 0.1f;
                m.Tooltip = mm.Success ? mm.Value : "(not found, 10% assumed)";
            }
            catch
            {
                m.Valid = false;
            }
        }
    }

    // In: seconds until the hit lands (the live module weaves early picks and lets only late ones delay the GCD)
    public readonly record struct Pick(Mit Mit, Actor Target, string Why, float In);

    // States another module is in the middle of, where ANY other action breaks it. Guard runs after
    // the job modules, so it has to respect them itself: a Ninja module strips everything but ninjutsu while a mudra / Ten Chi
    // Jin runs (an oGCD between mudras turns the ninjutsu into a rabbit, and Ten Chi Jin ends on any other action), Custom
    // SAM never presses Tengentsu while Meditate is channelling (any action ends it). Replaying 4 NIN dungeons, v2 would
    // have queued 3 of its 24 mitigations in the middle of a mudra / Ten Chi Jin.
    public const uint MudraStatus = 496, TenChiJinStatus = 1186, MeditateStatus = 1231;
    public static readonly uint[] PinnedStatuses = [MudraStatus, TenChiJinStatus, MeditateStatus];

    // what pins the player right now ("" = nothing). mudraPressedAgo: seconds since the client last started a 0.5s mudra GCD
    // (the Mudra status only arrives with the server's answer, about 0.44s at a normal round trip; NaN = unknown)
    public static string Pinned(Actor player, float mudraPressedAgo = float.NaN)
    {
        foreach (var s in player.Statuses)
            switch (s.ID)
            {
                case MudraStatus:
                    return "mudra";
                case TenChiJinStatus:
                    return "Ten Chi Jin";
                case MeditateStatus:
                    return "Meditate";
            }
        return mudraPressedAgo < 1.0f ? "mudra (waiting for the server)" : "";
    }

    // seconds since a mudra-length GCD (0.5s) started, while it runs (NaN otherwise): the client starts it at the press, a
    // round trip before the Mudra status shows. Callers keep the press time to cover the rest of the round trip.
    public static float MudraGcdElapsed(WorldState ws, Actor player)
    {
        if (player.Class != Class.NIN)
            return float.NaN;
        var gcd = ws.Client.Cooldowns[ActionDefinitions.GCDGroup];
        return gcd.Total > 0 && gcd.Total <= 0.6f && gcd.Remaining > 0 ? gcd.Elapsed : float.NaN;
    }

    // the next predicted hit on us: (type, seconds until it lands), or null
    public static (AIHints.PredictedDamageType Type, float In)? NextPredicted(DateTime now, AIHints hints, int slot, float within = 3)
    {
        (AIHints.PredictedDamageType, float)? best = null;
        foreach (var p in hints.PredictedDamage)
        {
            if (!p.Players[slot])
                continue;
            var at = (float)(p.Activation - now).TotalSeconds;
            if (at < 0 || at > within)
                continue;
            if (best == null || at < best.Value.Item2)
                best = (p.Type, at);
        }
        return best;
    }

    // what to use now for the next predicted hit (empty = nothing). minLead / maxLead: only act when the hit lands that
    // many seconds from now (an ability lands about 0.5s after the press with a normal round trip; Third Eye lasts 4s)
    public List<Pick> Protect(DateTime now, AIHints hints, Actor player, int slot, Actor? enemy, Func<Mit, bool> ready, Func<uint, Actor, float, bool> statusUntil,
        float minLead = 0.5f, float maxLead = 2.5f, float mudraPressedAgo = float.NaN, Func<float, bool, float?>? sizeOf = null)
    {
        var res = new List<Pick>();
        if (player.IsDead || player.Role is Role.Tank or Role.Healer)
            return res;
        if (Pinned(player, mudraPressedAgo).Length > 0)
            return res; // a mudra / Ten Chi Jin / Meditate in progress: any press now would break it (see Pinned)
        CheckCatalog();
        if (NextPredicted(now, hints, slot) is not { } hit || hit.In < minLead || hit.In > maxLead)
            return res;
        var until = hit.In + 0.3f;
        var partyUp = PartyBuffStatuses.Any(s => statusUntil(s, player, until));
        var enemyUp = enemy != null && EnemyDebuffStatuses.Any(s => statusUntil(s, enemy, until));
        var onlyUs = hit.Type is AIHints.PredictedDamageType.Tankbuster or AIHints.PredictedDamageType.Shared;
        // How hard it hits, when it has been seen (share of max HP; null = unknown, act as before).
        // Damage-taken-up stacks make it bigger for us (about 20% each). A known small hit (under SmallHit) is not worth a
        // 90-120s cooldown; Third Eye / Tengentsu (15s) is always fine.
        var size = sizeOf?.Invoke(hit.In, hit.Type == AIHints.PredictedDamageType.Tankbuster);
        var mine = size * (1 + 0.2f * Math.Min(Vulnerability.Stacks(player), 5));
        var small = mine < SmallHit;
        var after = player.PendingHPRatio + player.HPMP.Shield / (float)Math.Max(1, player.HPMP.MaxHP) - (mine ?? 0); // sizes are before shields
        var sizeNote = size is { } sz ? $", about {sz * 100:f0}% of max HP" : "";
        foreach (var m in Catalog)
        {
            if (!m.Valid || !ready(m) || small && m.Kind != MitKind.Personal)
                continue;
            switch (m.Kind)
            {
                case MitKind.Personal:
                    if (!statusUntil(m.Status, player, until))
                        res.Add(new(m, player, $"{hit.Type} in {hit.In:f1}s", hit.In));
                    break;
                case MitKind.PartyBuff:
                    if (hit.Type == AIHints.PredictedDamageType.Raidwide && !partyUp)
                        res.Add(new(m, player, $"raidwide in {hit.In:f1}s{sizeNote}, no party mitigation up", hit.In));
                    break;
                case MitKind.EnemyDebuff:
                    if (enemy != null && !enemyUp && player.DistanceToHitbox(enemy) <= 10)
                        res.Add(new(m, enemy, $"{hit.Type} in {hit.In:f1}s{sizeNote}, nothing on {enemy.Name}", hit.In));
                    break;
                case MitKind.Shield:
                    if (!statusUntil(m.Status, player, until) && (onlyUs || (mine != null ? after < 0.35f : player.PendingHPRatio < 0.6f)))
                        res.Add(new(m, player, $"{hit.Type} in {hit.In:f1}s{sizeNote}{(onlyUs ? "" : $" at {player.PendingHPRatio * 100:f0}% HP")}", hit.In));
                    break;
            }
        }
        // one personal mit is enough: Tengentsu replaces Third Eye from Lv82 (same cooldown)
        if (res.Count(p => p.Mit.Kind == MitKind.Personal) > 1)
            res.RemoveAll(p => p.Mit.Name == "Third Eye");
        return res;
    }

    // v6, "Learn": an attack that hurt this player in earlier pulls lands in 'inSec' seconds and the boss module predicts no
    // damage: their own defensive only (Third Eye / Tengentsu, Shade Shift), never a party cooldown. The caller passes only
    // "sure" lessons (Lessons.Lesson.Sure): on replays half or more of those were followed by a hit of 35%+.
    public List<Pick> ProtectLesson(Actor player, float inSec, string why, Func<Mit, bool> ready, Func<uint, Actor, float, bool> statusUntil, float minLead = 0.5f, float maxLead = 2.5f, float mudraPressedAgo = float.NaN)
    {
        var res = new List<Pick>();
        if (player.IsDead || player.Role is Role.Tank or Role.Healer || inSec < minLead || inSec > maxLead || Pinned(player, mudraPressedAgo).Length > 0)
            return res;
        CheckCatalog();
        foreach (var m in Catalog)
            if (m.Valid && (m.Kind is MitKind.Personal or MitKind.Shield) && ready(m) && !statusUntil(m.Status, player, inSec + 0.3f))
                res.Add(new(m, player, why, inSec));
        if (res.Count(p => p.Mit.Kind == MitKind.Personal) > 1)
            res.RemoveAll(p => p.Mit.Name == "Third Eye");
        return res;
    }

    // helpers for callers that ask the game directly
    public static bool ReadyNow(WorldState ws, Actor player, Mit m)
    {
        if (ActionDefinitions.Instance[new ActionID(ActionType.Spell, m.Action)] is not { } def || !def.AllowedClasses[(int)player.Class] || player.Level < def.MinLevel)
            return false;
        if (m.Name == "Third Eye" && player.Level >= 82)
            return false; // the game shows Tengentsu instead
        var g = def.MainCooldownGroup;
        return g >= 0 && g < ws.Client.Cooldowns.Length && ws.Client.Cooldowns[g].Remaining <= 0.1f;
    }

    public static bool StatusUntil(DateTime now, uint sid, Actor a, float seconds)
    {
        foreach (var s in a.Statuses)
            if (s.ID == sid && (s.ExpireAt == default || (s.ExpireAt - now).TotalSeconds >= seconds))
                return true;
        return false;
    }
}
