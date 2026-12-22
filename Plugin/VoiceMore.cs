using System.Globalization;

namespace Afterimage;

// More things worth a comment, most of them from what Guard v8 writes down: who fell when and to what, how close it got,
// and the attacks VBM showed nothing for. Same rules as Voice.cs: only what the log proves, silent where a column is missing.
public static partial class Voice
{
    private static readonly Dictionary<string, string> JobNames = new()
    {
        ["PLD"] = "Paladin", ["WAR"] = "Warrior", ["DRK"] = "Dark Knight", ["GNB"] = "Gunbreaker", ["WHM"] = "White Mage", ["SCH"] = "Scholar", ["AST"] = "Astrologian", ["SGE"] = "Sage",
        ["MNK"] = "Monk", ["DRG"] = "Dragoon", ["NIN"] = "Ninja", ["SAM"] = "Samurai", ["RPR"] = "Reaper", ["VPR"] = "Viper", ["BRD"] = "Bard", ["MCH"] = "Machinist", ["DNC"] = "Dancer",
        ["BLM"] = "Black Mage", ["SMN"] = "Summoner", ["RDM"] = "Red Mage", ["PCT"] = "Pictomancer", ["BLU"] = "Blue Mage", ["GLA"] = "Gladiator", ["MRD"] = "Marauder", ["CNJ"] = "Conjurer",
        ["PGL"] = "Pugilist", ["LNC"] = "Lancer", ["ROG"] = "Rogue", ["ARC"] = "Archer", ["THM"] = "Thaumaturge", ["ACN"] = "Arcanist",
    };
    private static string Job(string j) => JobNames.TryGetValue(j, out var n) ? n : "";
    private static bool Healer(string j) => j is "WHM" or "SCH" or "AST" or "SGE" or "CNJ";
    private static bool Tank(string j) => j is "PLD" or "WAR" or "DRK" or "GNB" or "GLA" or "MRD";
    private static string Who(PullLog.Fall f) => f.Me ? "you" : Job(f.Job) is { Length: > 0 } n ? "the " + n : "someone";
    private static string Secs(int s) => s <= 0 ? "the same second" : Times(s, "second");
    private static string Days(int d) => Times(d, "day");

    private static void More(List<Fact> res, IReadOnlyList<PullLog.Pull> pulls, int at, List<PullLog.Pull> past)
    {
        var p = pulls[at];
        var fight = p.Name;
        var prev = past.Count > 0 ? past[^1] : null;
        var known = p.BossLeft < 0.995f;
        var left = Percent(p.BossLeft);
        var them = p.People == 0 ? "allies" : "others";

        // ---- VBM showed nothing there, and it landed on you: the computer's mistake, not yours
        if (p.Misses?.Where(m => m.Name.Length > 0 && m.Hurt + m.Killed > 0).OrderByDescending(m => m.Killed).ThenByDescending(m => m.Hurt).FirstOrDefault() is { } miss)
        {
            var a = miss.Name;
            var before = past.Count(q => q.Misses?.Any(m => m.Name == a && m.Hurt + m.Killed > 0) == true);
            var tally = before > 0 ? $", in {before + 1} pulls so far" : "";
            if (miss.Killed > 0)
                res.Add(new("safe-killed", 104, "Analyst", $"{a} killed you on a spot VBM had not marked{tally}",
                [
                    $"{a} killed you on ground that was marked safe. That one is on the computer. Written down.",
                    $"The map said safe. {a} disagreed. My side of the ledger, not yours.",
                    $"{a}: no warning, no marking, one death. I am keeping this one to work on.",
                    $"You did nothing wrong at {a}. VBM showed nothing there. I have it now.",
                    $"Marked safe, and it was not: {a}. Filed as our mistake.",
                    $"{a} came without a marking. You could not have known. Next time I might.",
                ]));
            else
                res.Add(new("safe-hurt", 87, "Analyst", $"{a} hit you hard on a spot VBM had not marked{tally}",
                [
                    $"{a} hit you where VBM showed nothing. Not your fault. Noted.",
                    $"VBM has a gap at {a}. You found it with your face.",
                    $"The ground was marked safe, then {a} landed. I am collecting evidence.",
                    $"No marking for {a}, but plenty of damage. I wrote down where it hit.",
                    $"{a} is missing from the module, or arrives early. Either way it is on my list.",
                    $"Safe spot, said the module. {a} had other plans.",
                    $"I would not blame you for {a}. Nothing was drawn there.",
                ]));
        }

        // ---- its own correction held
        else if (p.Misses?.FirstOrDefault(m => m.Shown > 0 && m.Name.Length > 0 && m.Hurt + m.Killed == 0) is { } mended && past.Count(q => q.Misses?.Any(m => m.Name == mended.Name && m.Hurt + m.Killed > 0) == true) is >= 1 and var cost)
            res.Add(new("mended", 85, "Analyst", $"{mended.Name} hit you on an unmarked spot in {cost} earlier pulls; this time Afterimage marked it itself, and it did not hit you",
            [
                $"I marked {mended.Name} myself this time. It missed you.",
                $"{mended.Name} used to slip through. Not any more, I closed that one.",
                $"VBM still draws {mended.Name} its way. I draw it mine. It did not touch you.",
                $"One repair, one test: {mended.Name}. It held.",
            ], true, $"My own marking for {mended.Name} held, by the way."));

        var fell = p.Fallen;
        if (fell is { Count: > 0 })
        {
            var first = fell[0];
            var mine = fell.Where(f => f.Me).ToList();

            // ---- one attack took several at once
            var sweep = fell.Where(f => f.Name.Length > 0).GroupBy(f => f.Name).Select(g => (Name: g.Key, All: g.Where(f => f.At - g.First().At <= 2).ToList())).OrderByDescending(x => x.All.Count).FirstOrDefault();
            if (sweep.All is { Count: >= 3 } took)
                res.Add(new("sweep", p.Won ? 63 : 90, "Tactician", $"{sweep.Name} brought down {took.Count} within 2 seconds at {Clock(took[0].At)}{(took.Exists(f => f.Me) ? ", you among them" : "")}",
                [
                    $"{sweep.Name} took {Word(took.Count)} at once, {Clock(took[0].At)} in.",
                    $"{Cap(Word(took.Count))} down to one {sweep.Name}. That is a mechanic, not bad luck.",
                    $"{Clock(took[0].At)}, {sweep.Name}, {Word(took.Count)} down. That is the moment to look at.",
                    $"One {sweep.Name}, {Word(took.Count)} deaths. Worth a word before the next pull.",
                    $"{sweep.Name} went through {Word(took.Count)} of you in one go.",
                    $"If I had to pick one moment: {sweep.Name} at {Clock(took[0].At)}. {Cap(Word(took.Count))} at once.",
                ]));

            // ---- how a lost pull came apart
            if (!p.Won && fell.Count >= 3 && fell.Skip(1).Count(f => f.At - first.At <= 20) is >= 2 and var quick && sweep.All is not { Count: >= 3 })
                res.Add(new("domino", 77, "Tactician", $"{Who(first)} fell first at {Clock(first.At)}{(first.Name.Length > 0 ? $" to {first.Name}" : "")}, {quick} more within 20 seconds",
                [
                    $"{Cap(Who(first))} fell first, at {Clock(first.At)}. {Cap(Word(quick))} more within twenty seconds.",
                    $"It held until {Clock(first.At)}. Then {Who(first)}, then {Word(quick)} more.",
                    $"First {Who(first)}, {Clock(first.At)}. The rest went quickly. Look at the first one.",
                    $"{Clock(first.At)}: {Who(first)}. After that, {Word(quick)} more in twenty seconds. Wipes start small.",
                    $"The pull ended at {Clock(p.Seconds)}. It started to go at {Clock(first.At)}, with {Who(first)}.",
                ]));

            // ---- you went down soon after a healer or tank did
            if (mine.Count > 0 && fell.LastOrDefault(f => !f.Me && (Healer(f.Job) || Tank(f.Job)) && mine[0].At - f.At is > 0 and <= 20) is { } pillar && Job(pillar.Job) is { Length: > 0 } role)
                res.Add(new("pillar", 79, "Analyst", $"the {role} fell at {Clock(pillar.At)}, you at {Clock(mine[0].At)}",
                [
                    $"The {role} fell at {Clock(pillar.At)}, you {Secs(mine[0].At - pillar.At)} later. I doubt that is a coincidence.",
                    $"You went down {Secs(mine[0].At - pillar.At)} after the {role}. Hard to hold that against you.",
                    $"{Clock(pillar.At)} the {role}, {Clock(mine[0].At)} you. In that order.",
                    $"Your death has a preface: the {role}, {Secs(mine[0].At - pillar.At)} earlier.",
                    $"The {role} went down first. You lasted {Secs(mine[0].At - pillar.At)} more. I would start there.",
                ]));

            // ---- the last one standing
            if (!p.Won && fell.Count >= 4 && fell[^1].Me && fell[^1].At - fell[^2].At is >= 4 and var alone)
                res.Add(new("last-up", 71, "Quiet one", $"you were the last of {fell.Count} to fall, {alone} seconds after the one before",
                [
                    $"Last one standing, for {Secs(alone)}. Noted with respect.",
                    $"You outlived everyone by {Secs(alone)}. It did not help, but it was noted.",
                    $"Everyone else was down. You kept going for {Secs(alone)}.",
                    $"The last to fall, {Secs(alone)} after the rest. Stubborn. I approve.",
                ]));

            // ---- first to go, early
            if (mine.Count > 0 && first.Me && fell.Count >= 2 && !p.Won)
                res.Add(new("you-first", 58, "Tactician", $"you were the first of {fell.Count} to fall, at {Clock(first.At)}",
                [
                    $"You were the first to go, at {Clock(first.At)}. The rest followed.",
                    $"First one down at {Clock(first.At)}: you. It happens to everyone. This time it was you.",
                    $"It started with you at {Clock(first.At)}. Stay up through that moment and it is a different pull.",
                    $"{Clock(first.At)}, and you were down before anyone else. That is the part to change.",
                ]));

            // ---- more than one death of yours
            if (mine.Count >= 2)
            {
                var named = mine.Select(f => f.Name).Where(n => n.Length > 0).Distinct().ToList();
                res.Add(new("twice", 75, "Deadpan", $"you fell {Times(mine.Count, "time")}: {string.Join(", ", mine.Select(f => Clock(f.At) + (f.Name.Length > 0 ? " " + f.Name : "")))}",
                named.Count >= 2 ?
                [
                    $"{Cap(Word(mine.Count))} deaths, {Word(named.Count)} causes: {string.Join(" and ", named.Take(2))}{(named.Count > 2 ? " among them" : "")}.",
                    $"{named[0]}, then {named[1]}. The floor and you are getting close.",
                    $"Raised once, and then {named[1]}. Somebody got you up for that.",
                    $"First {named[0]}, later {named[1]}. At least you were thorough.",
                ] :
                [
                    $"{Cap(Word(mine.Count))} deaths in one pull. The healers know your name now.",
                    $"Down at {Clock(mine[0].At)}, down again at {Clock(mine[1].At)}. The part in between was good.",
                    $"You fell {Times(mine.Count, "time")}. Getting up is the part that counts.",
                    $"{string.Join(", ", mine.Select(f => Clock(f.At)))}. That is {Word(mine.Count)} dates with the floor.",
                ]));
            }

            // ---- nobody saw what did it
            if (mine.Count > 0 && mine.TrueForAll(f => f.Name.Length == 0 && f.Id == 0))
                res.Add(new("unseen", 61, "Analyst", $"you fell at {Clock(mine[0].At)} without a hard hit in the 3 seconds before",
                [
                    $"No hard hit before your death at {Clock(mine[0].At)}. Damage over time, or a ledge.",
                    $"Something slow got you at {Clock(mine[0].At)}: no big hit in the seconds before. Or the edge of the floor.",
                    $"Cause of death unknown. Nothing heavy landed on you before {Clock(mine[0].At)}. I do not guess.",
                    $"I have no culprit for {Clock(mine[0].At)}. Bleeding, or falling. Nothing hit you hard.",
                ]));

            // ---- the same moment again
            if (mine.Count > 0 && 1 + Row(past, q => q.Fallen?.FirstOrDefault(f => f.Me) is { } f && Math.Abs(f.At - mine[0].At) <= 8) is >= 2 and var moment && mine[0].At >= 15)
                res.Add(new("same-time", 81, "Old hand", $"you fell at about {Clock(mine[0].At)} in the last {moment} pulls of {fight}",
                [
                    $"Around {Clock(mine[0].At)} again. {Cap(Word(moment))} pulls, one moment.",
                    $"{Clock(mine[0].At)}. You have been here before. Same time, same ending.",
                    $"Set an alarm for {Clock(mine[0].At - 5)}. {Cap(Word(moment))} pulls in a row ended for you right after it.",
                    $"The clock says {Clock(mine[0].At)}, for the {Nth(moment)} pull running. Save something for it.",
                    $"Whatever happens at {Clock(mine[0].At)}, it has worked {Word(moment)} times now.",
                ]));

            // ---- one attack keeps finding someone else
            foreach (var g in fell.Where(f => !f.Me && f.Name.Length > 0).GroupBy(f => f.Name))
                if (1 + Row(past, q => q.Fallen?.Any(f => !f.Me && f.Name == g.Key) == true) is >= 2 and var again)
                {
                    res.Add(new("theirs-again", 62, "Old hand", $"{g.Key} brought down someone else of the party in the last {again} pulls of {fight}",
                    [
                        $"{g.Key} took {Who(g.First())} down. {Cap(Word(again))} pulls in a row that it found somebody.",
                        $"{g.Key} again, and not on you: {Who(g.First())}. A word before the pull might save a raise.",
                        $"Somebody falls to {g.Key} every time. {Cap(Word(again))} pulls now. This time it was {Who(g.First())}.",
                        $"{Cap(Word(again))} pulls, and {g.Key} always gets one of the {them}.",
                    ]));
                    break;
                }

            // ---- one cause among the others, named
            if (p.Won && fell.Count(f => !f.Me) == 1 && fell.First(f => !f.Me) is { Name.Length: > 0 } one)
                res.Add(new("theirs", 64, "Analyst", $"won; {Who(one)} fell once, at {Clock(one.At)}, to {one.Name}",
                [
                    $"Won. {one.Name} got {Who(one)} at {Clock(one.At)}. {(mine.Count == 0 ? "Everyone else stayed up." : "And you, but that is another line.")}",
                    $"One mark on a good pull: {Who(one)}, {one.Name}, {Clock(one.At)}.",
                    $"The boss fell, and so did {Who(one)}, to {one.Name}. One of those was the plan.",
                    $"{one.Name} took {Who(one)} at {Clock(one.At)}. The win did not mind.",
                    $"{Cap(Who(one))} fell to {one.Name}. Still a win, and I still wrote it down.",
                ]));
            else if (p.Won && fell.Count(f => !f.Me) is >= 3 and var lots && mine.Count == 0)
                res.Add(new("survivor", 65, "Quiet one", $"won; the {them} fell {lots} times, you never",
                [
                    $"{Cap(Word(lots))} deaths around you, none of them yours. Won.",
                    $"The {them} fell {Word(lots)} times. You did not. Somebody has to do the standing.",
                    $"Messy, but down. {Cap(Word(lots))} deaths, and you stayed on your feet.",
                    $"You stood through all of it. {Cap(Word(lots))} times somebody else did not.",
                ], true));
        }

        // ---- what kills you here, over the whole log
        var causes = past.Append(p).Where(q => q.Hits != null).SelectMany(q => q.Hits!).Where(h => h.Killed > 0 && h.Name.Length > 0).GroupBy(h => h.Name).Select(g => (g.Key, N: g.Sum(h => h.Killed))).OrderByDescending(x => x.N).ToList();
        if (p.Deaths > 0 && causes.Count >= 2 && causes.Sum(x => x.N) is >= 5 and var total && causes[0].N * 2 >= total && p.Hits?.Any(h => h.Killed > 0 && h.Name == causes[0].Key) == true)
            res.Add(new("share", 80, "Analyst", $"{causes[0].Key}: {causes[0].N} of your {total} named deaths in {fight}",
            [
                $"{causes[0].Key} is behind {causes[0].N} of your {total} deaths here. Solve one thing, solve half the fight.",
                $"{causes[0].N} of {total} deaths in {fight} have the same name: {causes[0].Key}.",
                $"If {causes[0].Key} did not exist, you would have {total - causes[0].N} deaths here instead of {total}.",
                $"The numbers are clear: {causes[0].Key}, {causes[0].N} times out of {total}.",
            ]));

        // ---- it was close
        if (p.Low is { Share: <= 0.10f and > 0 } low)
            res.Add(new("scare", low.Share <= 0.04f ? 69 : 59, "Deadpan", $"your lowest HP without dying: {Percent(low.Share)} at {Clock(low.At)}{(low.Name.Length > 0 ? $", after {low.Name}" : "")}",
            low.Name.Length > 0 ?
            [
                $"{low.Name} left you with {Percent(low.Share)}. A rounding error of a life.",
                $"{Percent(low.Share)} HP after {low.Name}. I looked away for a moment.",
                $"You lived through {low.Name} with {Percent(low.Share)} HP. Buy the healer a drink.",
                $"{Clock(low.At)}, {low.Name}, {Percent(low.Share)} HP. Alive is alive.",
                $"{low.Name} was {Percent(low.Share)} short of a different comment.",
            ] :
            [
                $"{Percent(low.Share)} HP at {Clock(low.At)}. Alive is alive.",
                $"Down to {Percent(low.Share)} at {Clock(low.At)}, and back. That was close.",
                $"Lowest point: {Percent(low.Share)} HP. I have seen paper cuts with more margin.",
                $"You ran on {Percent(low.Share)} HP for a moment. I would not make it a habit.",
            ]));

        // ---- the party compared with last time
        if (p.PartyDeaths is { } now && prev?.PartyDeaths is { } then)
        {
            if (now == 0 && then >= 2 && (p.Won || p.Seconds >= prev.Seconds))
                res.Add(new("party-better", 60, "Coach", $"none of the {them} fell; it was {then} in the pull before",
                [
                    $"None of the {them} fell. Last pull it was {Word(then)}.",
                    $"From {Word(then)} deaths around you to none. The group is learning.",
                    $"The {them} all stayed up this time. Last pull there were {Word(then)} deaths.",
                    $"No raises needed for the {them}. Last pull it was {Word(then)} deaths.",
                ], true, $"None of the {them} fell this time, though."));
            else if (now >= then + 3 && !p.Won)
                res.Add(new("party-worse", 49, "Tactician", $"the {them} fell {now} times, {then} in the pull before",
                [
                    $"{Cap(Times(now, "death"))} among the {them}, {Word(then)} the pull before. That one got away early.",
                    $"The {them} fell {Word(now)} times. The pull before: {Word(then)}. Not every pull is a lesson.",
                    $"{Cap(Word(now))} down against {Word(then)} last time. Shake it off.",
                ]));
        }
        if (prev is { Deaths: >= 2 } && p.Deaths == 0 && (p.Won || p.Seconds >= prev.Seconds))
            res.Add(new("comeback", 63, "Coach", $"no death of yours; {prev.Deaths} in the pull before",
            [
                $"{Cap(Word(prev.Deaths))} deaths last pull, none this time. That is how it is done.",
                $"You stayed up. Last pull you did not, {Word(prev.Deaths)} times over.",
                $"Zero deaths, after {Word(prev.Deaths)}. I am updating my opinion.",
            ], true, "You stayed up this time, though."));

        // ---- your part was clean, the pull was not
        if (!p.Won && known && p is { Deaths: 0, Hurts: 0, Hits.Count: 0 } && p.Seconds >= 45)
            res.Add(new("not-you", 56, "Quiet one", $"lost at {left}; you did not die and took no hit of 35% or more",
            [
                $"Lost at {left}. No heavy hit on you, though. This one was not yours.",
                $"Nothing hard landed on you, and it still ended at {left}. Some pulls are like that.",
                $"Your side was clean. {left} left all the same.",
                "If everyone took as little as you did, this comment might be about a win.",
                "You were not hit hard once. I checked, because the result says otherwise.",
                $"{left} left, and not one heavy hit on you. Look elsewhere for this one.",
            ]));

        // ---- over before it began
        if (!p.Won && p.Seconds is >= 5 and <= 30)
            res.Add(new("short", 53, "Deadpan", $"over after {Clock(p.Seconds)}",
            [
                $"{Clock(p.Seconds)}. I had barely opened the file.",
                $"{Clock(p.Seconds)}. Let us call that a rehearsal.",
                $"Over after {Clock(p.Seconds)}. The boss is confused too.",
                $"That was {Word(p.Seconds)} seconds. Shortest paperwork I have.",
                $"{Clock(p.Seconds)} on the clock. We do not have to talk about it.",
            ]));

        // ---- where the pulls are heading
        var tries = past.Where(q => q.BossLeft < 0.995f).Append(p).TakeLast(4).ToList();
        if (known && !p.Won && tries.Count == 4 && tries.TrueForAll(q => !q.Won))
        {
            var line = string.Join(", ", tries.Select(q => Percent(q.BossLeft)));
            if (Enumerable.Range(1, 3).All(i => tries[i].BossLeft <= tries[i - 1].BossLeft - 0.02f))
                res.Add(new("rising", 89, "Coach", $"boss HP left in the last four pulls: {line}",
                [
                    $"{line}. I like where that line is going.",
                    $"Four pulls, each further than the last: {line}.",
                    $"{line}. At this rate I will need a new comment soon.",
                    $"The last four: {line}. That is not luck.",
                ], true, $"The trend is good, though: {line}."));
            else if (Enumerable.Range(1, 3).All(i => tries[i].BossLeft >= tries[i - 1].BossLeft + 0.02f))
                res.Add(new("sinking", 64, "Coach", $"boss HP left in the last four pulls: {line}",
                [
                    $"{line}. Wrong direction. Five minutes of nothing might fix that.",
                    $"The last four: {line}. That is what tired looks like in numbers.",
                    $"{line}. You know this fight better than that. Take a breath.",
                ]));
        }

        // ---- wins, one after the other, whatever the boss
        var clearRun = 0;
        for (var i = at; i >= 0 && pulls[i].Won; --i)
            ++clearRun;
        var alive = 0;
        for (var i = at; i >= 0 && pulls[i].Deaths == 0; --i)
            ++alive;
        if (clearRun >= 5 && clearRun % 5 == 0)
            res.Add(new("run", 73, "Old hand", $"{clearRun} logged pulls in a row won, on any boss",
            [
                $"{Cap(Word(clearRun))} bosses in a row, no loss in between.",
                $"That makes {Word(clearRun)} wins running. I did not want to say it earlier.",
                $"{Cap(Word(clearRun))} pulls, {Word(clearRun)} wins. You are making this look like paperwork.",
                $"The last loss is {Word(clearRun)} pulls ago.",
            ], true));
        if (alive >= 10 && alive % 10 == 0)
            res.Add(new("alive", 70, "Old hand", $"{alive} logged pulls in a row without a death of yours",
            [
                $"{Cap(Word(alive))} pulls without dying. The floor misses you.",
                $"You have not died in {Word(alive)} pulls. I counted twice.",
                $"{Cap(Word(alive))} pulls on your feet. Do not look down.",
                $"No death of yours in the last {Word(alive)} pulls. Good habit.",
            ], true));

        // ---- round numbers
        if (at + 1 is var count && count % 50 == 0 && pulls.Count < 700) // the file drops its older half when it gets long
            res.Add(new("round", 91, "Night watch", $"{count} pulls in the log, {pulls.Take(at + 1).Count(q => q.Won)} of them won",
            [
                $"Pull number {count} on file. {pulls.Take(at + 1).Count(q => q.Won)} of them wins.",
                $"{count} pulls logged. I remember every one. That is not a threat.",
                $"That was number {count}. {pulls.Take(at + 1).Count(q => q.Won)} wins so far, and one very patient computer.",
            ], p.Won));

        // ---- a boss you have not seen for a while, a job you have not brought here
        if (prev != null && Time(p.Day) is { } today && Time(prev.Day) is { } last && (today.Date - last.Date).Days is >= 7 and var gone)
            res.Add(new("long-ago", 57, "Old hand", $"the last logged pull of {fight} was {gone} days ago",
            p.Won ?
            [
                $"{Cap(Days(gone))} since the last {fight}. You did not forget much.",
                $"First {fight} in {Days(gone)}, and it is down. Like riding a chocobo.",
                $"{fight} waited {Days(gone)} for this. It should have stayed home.",
                $"{Cap(Days(gone))} away from {fight}, and still a win.",
            ] :
            [
                $"{Cap(Days(gone))} since the last {fight}. A little rust is allowed.",
                $"First {fight} in {Days(gone)}. The boss kept practising, apparently.",
                $"{Cap(Days(gone))} is a long time between pulls of {fight}. Give it one more.",
            ], p.Won));
        if (past.Count >= 2 && Job(p.Job) is { Length: > 0 } job && past.TrueForAll(q => q.Job != p.Job))
            res.Add(new("new-job", 54, "Tactician", $"first logged pull of {fight} as {job}, {past.Count} on other jobs before",
            [
                $"First time you bring a {job} here. {(p.Won ? "It worked." : "New angle, same boss.")}",
                $"{fight} as {job}: new in the log. I am starting a fresh page.",
                $"{job} this time. {fight} had not seen that one from you yet.",
                $"New job, known boss. {(p.Won ? $"The {job} passes." : $"The {job} gets another try.")}",
            ], p.Won));
        else if (p.Won && Job(p.Job) is { Length: > 0 } j2 && past.Where(q => q.Won && q.Job == p.Job).ToList() is { Count: >= 2 } same && past.Exists(q => q.Won && q.Job != p.Job) && p.Seconds < past.Where(q => q.Won).Min(q => q.Seconds) - 5)
            res.Add(new("best-job", 66, "Analyst", $"fastest win of {fight}, as {j2}: {Clock(p.Seconds)}",
            [
                $"Your fastest {fight} so far belongs to the {j2}: {Clock(p.Seconds)}.",
                $"{Clock(p.Seconds)} as {j2}. None of your other jobs has done it faster.",
                $"The {j2} holds the record here now: {Clock(p.Seconds)}.",
            ], true));

        // ---- how long it took, compared with the last win
        if (p.Won && past.LastOrDefault(q => q.Won) is { } lastWin)
        {
            if (p.Seconds >= lastWin.Seconds * 1.25f && p.Seconds - lastWin.Seconds >= 30)
                res.Add(new("slower", 38, "Analyst", $"{Clock(p.Seconds)}, the last win took {Clock(lastWin.Seconds)}",
                [
                    $"{Clock(p.Seconds - lastWin.Seconds)} longer than the last win. A win is a win.",
                    $"{Clock(p.Seconds)} this time, {Clock(lastWin.Seconds)} last time. The scenic route.",
                    $"Down, but it took {Clock(p.Seconds - lastWin.Seconds)} more than last time.",
                ]));
            else if (past.Count(q => q.Won && Math.Abs(q.Seconds - p.Seconds) <= 5) >= 2)
                res.Add(new("steady", 45, "Quiet one", $"{Clock(p.Seconds)}, within 5 seconds of {past.Count(q => q.Won && Math.Abs(q.Seconds - p.Seconds) <= 5)} earlier wins",
                [
                    $"{Clock(p.Seconds)}. Almost to the second, as always.",
                    $"{Clock(p.Seconds)}, like the others. You have become a clock.",
                    $"Same boss, same time: {Clock(p.Seconds)}. Consistency is a skill.",
                ], true));
        }

        // ---- the hour
        if (Time(p.Day) is { Hour: >= 1 and < 5 } hour && !(at > 0 && Time(pulls[at - 1].Day) is { Hour: >= 1 and < 5 } h0 && (hour - h0).TotalHours < 6))
            res.Add(new("late", 47, "Night watch", $"it was {hour.ToString("HH:mm", CultureInfo.InvariantCulture)}",
            [
                $"{hour.ToString("HH:mm", CultureInfo.InvariantCulture)}. My hours. Yours too, apparently.",
                $"It is {hour.ToString("HH:mm", CultureInfo.InvariantCulture)}. The city sleeps. You pull bosses.",
                $"{hour.ToString("HH:mm", CultureInfo.InvariantCulture)}, and still pulling. I do not sleep. What is your excuse?",
                $"After midnight everything counts double. Not really. {hour.ToString("HH:mm", CultureInfo.InvariantCulture)}, by the way.",
            ]));

        // ---- day after day
        var dates = past.Append(p).Select(q => Time(q.Day)?.Date).OfType<DateTime>().Distinct().ToList();
        if (prev != null && Time(prev.Day)?.Date != Time(p.Day)?.Date && Enumerable.Range(1, dates.Count - 1).TakeWhile(i => (dates[^i] - dates[^(i + 1)]).Days == 1).Count() + 1 is >= 3 and var daily)
            res.Add(new("days", 44, "Night watch", $"{fight} on {daily} days in a row",
            [
                $"The {Nth(daily)} day in a row with {fight}. You two should talk.",
                $"{fight} again, {Word(daily)} days running. I admire the routine.",
                $"Day {Word(daily)} of {fight}. I have a chair here by now.",
            ]));
    }
}
