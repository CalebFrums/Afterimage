using AfterimageBrain;

namespace BossMod.Autorotation.Custom;

// Afterimage Guard: the corrective layer. It never adds damage; it only stops other modules
// (an automatic limit break, Ten Chi Jin) from rooting you where a forbidden zone is about to go
// off, and makes VBM's own movement leave zones that go off soon a second earlier.
// Place it in a preset AFTER the job / AI modules (it removes their queued actions) and BEFORE "Automatic movement"
// (its early zone copies must be there when movement plans); it runs in the Movement order.
public sealed class AfterimageGuard(RotationModuleManager manager, Actor player) : RotationModule(manager, player)
{
    public enum Track { Hold, Mine, EarlyDodge, Protect, Casts, Learn, Repair, Standin, Signs }
    public enum HoldMode { Automatic, Off }
    public enum MineMode { Leave, Cancel } // limit breaks YOU press
    public enum EarlyMode { Off, OneSecond, HalfSecond } // first option = default: off (see the Early track)
    public enum ProtectMode { Automatic, Off }
    public enum CastsMode { Automatic, Off }
    public enum LearnMode { Automatic, Off }
    public enum RepairMode { Automatic, Off, Proven }
    public enum StandinMode { Automatic, Off }
    public enum SignsMode { Automatic, Off }

    public const string BuildTag = "0.2.1";
    private static bool _loadLogged;

    // testers listen here; in game every event also goes to the Dalamud log
    public static Action<string>? OnEvent;
    public static bool Debug; // testers

    public static RotationModuleDefinition Definition()
    {
        // the vulnerability rule other modules read (Core\Vulnerability.cs); published whenever VBM registers this DLL,
        // whether or not Guard is in an active preset
        try { Vulnerability.Publish(); } catch { }
        // hit sizes (Core\HitSizes.cs), same idea; testers publish their own table
        if (!Service.IsMock)
            try { HitSizes.Publish(useLiveFile: true); } catch { }
        // what the boss does next, and our own small recordings of every pull (Core\FightMemory.cs)
        if (!Service.IsMock)
            try { FightMemory.Publish(FightMemory.LiveDir, true); FightMemory.OnNote = t => Service.PluginLog.Information($"[Afterimage] boss memory: {t}"); } catch { }
        // everything VBM's radar draws, for the Afterimage window (RadarFeed.cs)
        try { RadarFeed.Publish(); } catch { }
        if (!_loadLogged)
        {
            _loadLogged = true;
            try { Service.PluginLog.Information($"[Afterimage Guard] registered build {BuildTag}; vulnerability rule published ({Vulnerability.Count} statuses); hit sizes of {HitSizes.Instance?.Count ?? 0} attacks ({HitSizes.Instance?.LiveCount ?? 0} seen live)"); } catch { /* replay tester */ }
            if (!Service.IsMock)
                try { FirstSight.Warm(); } catch { }
            try { Guard.CheckCatalog(); } catch { } // read the mitigation tooltips now, not on the first combat frame (14 ms once)
        }
        var res = new RotationModuleDefinition("Afterimage Guard",
            "Stops actions that root you from walking you into known damage: holds limit breaks and Ten Chi Jin queued by other modules while a forbidden zone " +
            "would go off on you before you could move again (Big Shot roots 5.1s, Bladedance 6.9s), cancels such a limit break cast when " +
            "such a zone appears mid-cast, and (if you switch it on) makes the automatic movement leave zones that go off soon a second earlier. Never adds damage. " +
            "Limit breaks you press yourself are left alone (see Mine). Put it after the job / AI modules and before Automatic movement.",
            "AI", "CalebFrums", RotationModuleQuality.Ok, new BitMask(~0ul), 100, Order: RotationModuleOrder.Movement);

        res.Define(Track.Hold).As<HoldMode>("Hold", "Hold lock-ins", 100)
            .AddOption(HoldMode.Automatic, "Hold limit breaks / Ten Chi Jin while a zone on you (or a new zone whose edge is within 6y) goes off before the lock ends; cancel a limit break cast when one appears")
            .AddOption(HoldMode.Off, "Never hold");

        // many people press limit breaks by hand: Guard never removes a manual press, and by
        // default does not cancel a limit break cast it did not see a module queue
        res.Define(Track.Mine).As<MineMode>("Mine", "Your own limit breaks", 95)
            .AddOption(MineMode.Leave, "Never touch a limit break you pressed yourself")
            .AddOption(MineMode.Cancel, "Also cancel your own limit break cast when a zone would hit you before its lock ends");

        // off by default: on 96 recorded runs VBM's movement already planned to leave 1.5s+ early in 92% of zones and
        // this changed only 26 of 2044 plans; late exits came from actions' animation locks, not from late plans
        res.Define(Track.EarlyDodge).As<EarlyMode>("Early", "Leave zones early", 90)
            .AddOption(EarlyMode.Off, "Do not change the zones")
            .AddOption(EarlyMode.OneSecond, "Movement treats every zone due within 3s as dangerous 1s earlier")
            .AddOption(EarlyMode.HalfSecond, "... 0.5s earlier");
        // rule 3, for when you drive: DPS only (tanks and healers have their own modules planning mitigation)
        res.Define(Track.Protect).As<ProtectMode>("Protect", "Mitigate predicted hits", 80)
            .AddOption(ProtectMode.Automatic, "Before a raidwide / tankbuster the boss module predicts on you, when nothing equal is up: Third Eye / Tengentsu, Feint on the boss, Troubadour (raidwides), Shade Shift (busters, or a raidwide that would leave you under 35%). Hits Afterimage knows to be small get only Third Eye / Tengentsu. Never during a mudra, Ten Chi Jin or Meditate; woven early, only a hit under 1.2s away may delay your GCD. Skips an action another module in your preset has on Delay, and everything while a cooldown plan runs")
            .AddOption(ProtectMode.Off, "Never");

        // rule 4: casts queued by other modules while you stand in a zone that goes off before the cast and the walk out end
        res.Define(Track.Casts).As<CastsMode>("Casts", "No casts in due zones", 70)
            .AddOption(CastsMode.Automatic, "Drop a module's cast while you stand in a zone that would go off before you could finish it and walk out")
            .AddOption(CastsMode.Off, "Never");

        // the PvE mind (Core\Lessons.cs, FightMemory.Session.Mind): careful only around what has hurt YOU on this boss
        res.Define(Track.Learn).As<LearnMode>("Learn", "Learn from what hurt you", 60)
            .AddOption(LearnMode.Automatic, "When an attack that hurt you on at least half of its landings (4 or more, in earlier pulls of this boss) is about to land and VBM predicts no damage: Third Eye / Tengentsu or Shade Shift. A limit break or Ten Chi Jin another module wants waits until such an attack has landed, 8s at most. Never your own presses, never party cooldowns, follows Delay settings and cooldown plans")
            .AddOption(LearnMode.Off, "Never");

        // fills holes in VBM's modules (Core\Repairs.cs). Only attacks whose shape earlier fights have proven, only while they
        // are being cast and VBM shows nothing there; the automatic movement walks out of it like out of any other zone
        res.Define(Track.Repair).As<RepairMode>("Repair", "Mark what VBM misses", 50)
            .AddOption(RepairMode.Automatic, "An attack that in earlier fights hit those inside its shape, spared those outside, and was not marked by VBM: mark it yourself while it is being cast. Not for knockbacks, attacks on the whole party or attacks aimed at a player. It is written down either way (afterimage\\repairs.tsv). On a first encounter it goes by what the game's own files give away: attacks that weaken with distance (keep away) and attacks one can hide from (behind what most of the others hide behind)")
            .AddOption(RepairMode.Off, "Only write it down")
            .AddOption(RepairMode.Proven, "Like Automatic, but only what earlier landings of that very attack have proven: nothing on a first encounter");

        // bosses VBM has no module for (Core\Standin.cs, Core\Signals.cs)
        res.Define(Track.Standin).As<StandinMode>("Standin", "Bosses without a module", 45)
            .AddOption(StandinMode.Automatic, "In a duty, when VBM has no module for the boss: say what its cast bars and head markers mean (hits on the party, tankbusters, spreads, stacks), what announced its attacks in your earlier pulls, and show a radar with the floor. The automatic movement and your job modules use it like a module's own warnings. Never while a real module is active")
            .AddOption(StandinMode.Off, "Only remember the fight");
        res.Define(Track.Signs).As<SignsMode>("Signs", "Learned warnings", 43)
            .AddOption(SignsMode.Automatic, "With a boss module: when your earlier pulls show that a hit on the party or a tankbuster always follows a certain sign (a cast, a head marker, a tether, an animation), warn about it as well. Only where the module says nothing. It never marks ground there")
            .AddOption(SignsMode.Off, "Only write them down");
        return res;
    }

    private readonly Guard _guard = new();
    private readonly Guard _guardInZone = new(new() { UseEdge = false }); // casts: only zones you stand in
    private readonly Dictionary<string, DateTime> _lastLog = [];
    // a module (not you) has had a limit break queued, and Guard let it through, from _lbSince to _lbLast (AI modules re-queue
    // it every frame while the gauge is full, the cast included)
    private DateTime _lbSince, _lbLast;
    private DateTime _learnHeld, _learnHeldLast; // a lock-in waits for a known attack since / last
    private DateTime _mudraPressAt; // when the client last started a mudra's 0.5s GCD (NIN)
    // Protect: a hit this close (seconds) may delay the GCD; earlier ones wait for a weave window (Third Eye lasts 4s,
    // Feint 10s, so a weave anywhere in 0.5-2.5s still covers the hit)
    public static float LateLead = 1.2f;

    // Is a spell instant for us right now? Swiftcast, Dualcast and Triplecast make the next spell
    // instant; Seraphism turns Adloquium / Succor / Concitation into Manifestation / Accession (instant). Pending counts
    // (pressed, the status not back from the server yet). A module may
    // queue such a spell with cast time 0, which also means "not given".
    private static readonly uint[] InstantNextSpell = [167, 1249, 1211]; // Swiftcast, Dualcast, Triplecast
    private const uint SeraphismSID = 3884;
    private static readonly uint[] SeraphismInstant = [185, 186, 37013]; // Adloquium, Succor, Concitation
    private bool InstantNow(uint actionId)
    {
        bool Has(uint sid)
        {
            if (Player.FindStatus(sid) != null)
                return true;
            foreach (var p in Player.PendingStatuses)
                if (p.StatusId == sid)
                    return true;
            return false;
        }
        foreach (var sid in InstantNextSpell)
            if (Has(sid))
                return true;
        return Array.IndexOf(SeraphismInstant, actionId) >= 0 && Has(SeraphismSID);
    }

    private void Event(string key, string text)
    {
        var now = World.CurrentTime;
        if (_lastLog.TryGetValue(key, out var last) && (now - last).TotalSeconds < 3)
            return;
        _lastLog[key] = now;
        OnEvent?.Invoke(text);
        try { Service.PluginLog.Information($"[Afterimage Guard] {text}"); } catch { }
    }

    // Your settings win. Another module in your active presets that controls this action through
    // a track (VBM records each track's actions) and has it on Delay / Disabled / Never / Off: Guard does not press it either. Returns why, or null.
    private static readonly HashSet<string> HoldOptions = ["Delay", "Disabled", "Forbid", "Never", "Off"];
    private string? HeldByPreset(ActionID aid)
    {
        try
        {
            foreach (var preset in Manager.Presets)
            {
                for (var i = 0; i < preset.Modules.Count; ++i)
                {
                    var ms = preset.Modules[i];
                    if (ms.Type == typeof(AfterimageGuard))
                        continue;
                    var cfgs = ms.Definition.Configs;
                    StrategyValues? values = null;
                    for (var t = 0; t < cfgs.Count; ++t)
                    {
                        if (cfgs[t] is not StrategyConfigTrack ct || !ct.AssociatedActions.Contains(aid))
                            continue;
                        values ??= Service.IsMock ? preset.ActiveStrategyOverrides(i, Preset.Modifier.None) : preset.ActiveStrategyOverrides(i);
                        var v = values.Value.Values;
                        if (t < v.Length && v[t] is StrategyValueTrack tr && tr.Option >= 0 && tr.Option < ct.Options.Count && HoldOptions.Contains(ct.Options[tr.Option].InternalName))
                            return $"{ms.Definition.DisplayName} has {ct.DisplayName} on \"{ct.Options[tr.Option].InternalName}\" in {preset.Name}";
                    }
                }
            }
        }
        catch (Exception)
        {
            // never let a preset lookup break the module: act as before
        }
        return null;
    }

    // a lock-in waits for a known attack 8s at most, then it may go: some bosses never stop
    private bool LearnMayHold(DateTime now)
    {
        if ((now - _learnHeldLast).TotalSeconds > 15)
            _learnHeld = now;
        if ((now - _learnHeld).TotalSeconds > 8)
            return false;
        _learnHeldLast = now;
        return true;
    }

    // the cast began while (or within 1.5s after) a module had a limit break queued that Guard let through
    private bool ModuleStarted(ActorCastInfo ci, DateTime now)
    {
        var started = now.AddSeconds(-ci.ElapsedTime);
        var ok = _lbLast != default && _lbSince <= started.AddSeconds(0.3) && _lbLast >= started.AddSeconds(-1.5);
        if (Debug)
            OnEvent?.Invoke($"[debug] cast {ci.Action.Name()} started {(now - started).TotalSeconds:f2}s ago; module LB queued from {(now - _lbSince).TotalSeconds:f2}s to {(now - _lbLast).TotalSeconds:f2}s ago -> {ok}");
        return ok;
    }

    public override void Execute(StrategyValues strategy, ref Actor? primaryTarget, float estimatedAnimLockDelay, bool isMoving)
    {
        // a radar of our own while VBM has no module for the boss
        var standin = !World.IsPvPArea && strategy.Option(Track.Standin).As<StandinMode>() == StandinMode.Automatic;
        var stand = Afterimage.Keep(Bossmods, World, standin);
        stand?.Look(Hints, Player);
        (RadarFeed.Manager, RadarFeed.Hints, RadarFeed.Stand) = (Bossmods, Hints, stand);
        FightMemory.Floor = World.IsPvPArea ? null : stand != null ? stand.Ground.Settled ? ArenaShape.Now(stand) : null : ArenaShape.Now(Bossmods.ActiveModule); // which floor the fight is on
        if (Player.IsDead || World.IsPvPArea)
            return;
        var now = World.CurrentTime;
        FightMemory.Hints = Hints; // also read at the start of the next frame, when the automatic movement has written its wish
        if (standin)
            FightMemory.Speaks = now;
        if (strategy.Option(Track.Signs).As<SignsMode>() == SignsMode.Automatic)
            FightMemory.Warns = now;
        var fight = Bossmods.ActiveModule?.GetType().Name ?? "";
        HitSizes.Instance?.Observe(World, fight);
        FightMemory.Boss = Bossmods.ActiveModule?.PrimaryActor ?? stand?.PrimaryActor;
        LearnedSpots.Attach(Bossmods.ActiveModule ?? stand);
        FightMemory.Gone = LiveFloor.Gone;
        LiveFloor.Tick(Player.PosRot.XYZ(), Environment.TickCount64);

        // what does VBM show, and is a proven attack missing? Before everything else here, so the rules below see the zone
        if (FightMemory.Instance?.Of(World) is { Cur: not null } fightNow)
        {
            fightNow.Repair.Look(Hints, fightNow.Now);
            var mend = strategy.Option(Track.Repair).As<RepairMode>();
            var first = mend == RepairMode.Automatic; // also what only the game's own files say (Core\FirstSight.cs)
            if (fightNow.Repair.Mend(Hints, mend != RepairMode.Off) > 0)
                Event("repair" + fightNow.Repair.LastMark, $"marked {FightMemory.NameOf(fightNow.Repair.LastMark)}: VBM shows nothing there, earlier fights prove it hits");
            // attacks that cover the room: how far they really hurt, what really gives cover
            fightNow.Room.Look(Hints, fightNow.Now);
            if (fightNow.Room.Mend(Hints, mend != RepairMode.Off, first) > 0)
                Event("room" + fightNow.Room.LastMark, $"corrected {FightMemory.NameOf(fightNow.Room.LastMark)}: {fightNow.Room.LastWhy}");
        }

        // the next attack that hurt us on this boss before (only from our own earlier pulls)
        var memory = strategy.Option(Track.Learn).As<LearnMode>() == LearnMode.Automatic ? FightMemory.Instance?.Of(World) : null;

        if (strategy.Option(Track.Hold).As<HoldMode>() == HoldMode.Automatic)
        {
            // queued by other modules this frame: drop the lock-ins that would root us in a zone
            var entries = Hints.ActionsToExecute.Entries;
            for (var i = entries.Count - 1; i >= 0; --i)
            {
                var e = entries[i];
                if (e.Manual || e.Force || e.Action.Type != ActionType.Spell || Guard.LockOf(e.Action.ID) is not { } lockSec)
                    continue; // your own presses and plan entries are never touched
                var v = _guard.CheckLock(now, Hints, Player, lockSec);
                if (!v.Hold && memory?.Due(lockSec, true) is { What.Party: false } due && LearnMayHold(now))
                    v = new(true, $"{FightMemory.NameOf(due.What.Action)} lands in {due.In:f1}s and has {(due.What.Killed > 0 ? "killed" : "hurt")} you here before");
                if (!v.Hold)
                {
                    if (Guard.IsLimitBreak(e.Action.ID))
                    {
                        if ((now - _lbLast).TotalSeconds > 0.6)
                            _lbSince = now;
                        _lbLast = now;
                    }
                    continue;
                }
                entries.RemoveAt(i);
                Event("hold" + e.Action.ID, $"held {e.Action.Name()}: {v.Why}");
            }
            // a limit break already casting: cancel it when a zone would now hit us before its lock ends (by default only
            // when a module queued it just before the cast began; your own are left alone unless "Mine" says otherwise)
            if (Player.CastInfo is { } ci && ci.Action.Type == ActionType.Spell && Guard.IsLimitBreak(ci.Action.ID) && ci.RemainingTime > 0.4f
                && (strategy.Option(Track.Mine).As<MineMode>() == MineMode.Cancel || ModuleStarted(ci, now)))
            {
                var v = _guard.CheckLock(now, Hints, Player, ci.RemainingTime + Guard.PostLockOf(ci.Action.ID));
                if (v.Hold)
                {
                    Hints.WantCancelCast = true; // this VBM build (7.5.8.29) passes it to CancelCastTweak as "force": the cast is cancelled at once
                    Event("cancel", $"cancelled {ci.Action.Name()} ({ci.RemainingTime:f1}s of cast left): {v.Why}");
                }
            }
        }

        // the client started a mudra's 0.5s GCD: remember when, the Mudra status only shows a round trip later
        var mudraGcd = Guard.MudraGcdElapsed(World, Player);
        if (!float.IsNaN(mudraGcd))
            _mudraPressAt = now.AddSeconds(-mudraGcd);
        if (strategy.Option(Track.Protect).As<ProtectMode>() == ProtectMode.Automatic)
        {
            var enemy = Bossmods.ActiveModule?.PrimaryActor is { IsDead: false, IsTargetable: true } pa ? pa : World.Actors.Find(Player.TargetID) is { IsAlly: false, IsDead: false } tg ? tg : null;
            var mudraAgo = _mudraPressAt == default ? float.NaN : (float)(now - _mudraPressAt).TotalSeconds;
            var picks = _guard.Protect(now, Hints, Player, PartyState.PlayerSlot, enemy, m => Guard.ReadyNow(World, Player, m), (sid, a, secs) => Guard.StatusUntil(now, sid, a, secs),
                mudraPressedAgo: mudraAgo, sizeOf: (hitIn, buster) => HitSizes.Instance?.Predict(World, fight, hitIn, buster) is { } sz ? sz[0] : null);
            // a cooldown plan for this fight decides mitigation itself
            if (picks.Count > 0 && Manager.Planner?.Plan != null)
            {
                Event("protect-plan", $"left mitigation to the cooldown plan ({picks[0].Why})");
                picks.Clear();
            }
            // VBM sees no hit on us, our own memory does
            if (picks.Count == 0 && Manager.Planner?.Plan == null && memory?.Due(2.5f, true) is { } due && Guard.NextPredicted(now, Hints, PartyState.PlayerSlot, 4) == null)
                picks = _guard.ProtectLesson(Player, due.In, $"learned: {FightMemory.NameOf(due.What.Action)} in {due.In:f1}s has {(due.What.Killed > 0 ? "killed" : "hurt")} you here before",
                    m => Guard.ReadyNow(World, Player, m), (sid, a, secs) => Guard.StatusUntil(now, sid, a, secs), mudraPressedAgo: mudraAgo);
            foreach (var pk in picks)
            {
                var aid = new ActionID(ActionType.Spell, pk.Mit.Action);
                if (Hints.ActionsToExecute.Entries.Any(e => e.Action == aid))
                    continue;
                if (HeldByPreset(aid) is { } held)
                {
                    Event("protect-held" + pk.Mit.Action, $"left {pk.Mit.Name} alone: {held}");
                    continue;
                }
                // early picks go into free weave windows only (below High, and below your own oGCD presses); only a hit
                // that is close may delay the next GCD 
                var late = pk.In <= LateLead;
                Hints.ActionsToExecute.Push(aid, pk.Target, late ? ActionQueue.Priority.High + 100 : ActionQueue.Priority.Low + 1250);
                Event("protect" + pk.Mit.Action, $"queued {pk.Mit.Name}{(late ? " (now)" : " (weave)")}: {pk.Why}");
            }
        }

        if (strategy.Option(Track.Casts).As<CastsMode>() == CastsMode.Automatic)
        {
            var entries = Hints.ActionsToExecute.Entries;
            for (var i = entries.Count - 1; i >= 0; --i)
            {
                var e = entries[i];
                if (e.Manual || e.Force || e.Action.Type != ActionType.Spell || Guard.LockOf(e.Action.ID) != null)
                    continue;
                // instant right now (Swiftcast & co.) = no lock, whatever cast time the entry carries
                var cast = InstantNow(e.Action.ID) ? 0 : e.CastTime > 0 ? e.CastTime : ActionDefinitions.Instance[e.Action]?.CastTime ?? 0;
                if (cast <= 0)
                    continue;
                var v = _guardInZone.CheckLock(now, Hints, Player, cast);
                if (!v.Hold)
                    continue;
                entries.RemoveAt(i);
                Event("cast" + e.Action.ID, $"dropped {e.Action.Name()} ({cast:f1}s cast): {v.Why}");
            }
        }

        var lead = strategy.Option(Track.EarlyDodge).As<EarlyMode>() switch
        {
            EarlyMode.OneSecond => 1.0f,
            EarlyMode.HalfSecond => 0.5f,
            _ => 0f
        };
        if (lead > 0)
            Guard.AddEarlyZones(now, Hints, lead, 3);
    }
}
