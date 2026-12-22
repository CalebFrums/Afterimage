using System.Globalization;

namespace Afterimage;

// One dry comment after a boss pull, from pulls.tsv and nothing else. It never plays and never leaves this window.
// It collects every fact it can prove about the pull, takes the most interesting one (a kind of remark it made a moment ago
// counts for less), lets the voice that fits that fact speak, and picks a line that voice has not used lately. A pull with a
// death nobody saw the cause of gets no cause, and a line with missing numbers gets no comment.
// Worked out from the log alone, so the same log always gives the same remarks. No Dalamud types here.
public static partial class Voice
{
    // Text: the comment. Who: the voice. Basis: the counted facts behind it (tooltip). Line: which template (never twice in a row)
    public sealed record Remark(PullLog.Pull Pull, string Text, string Who, string Basis, string Kind, string Line);

    private sealed record Fact(string Kind, int Weight, string Who, string Basis, string[] Lines, bool Good = false, string Tail = "");

    private const int Memory = 12; // lines not used again for this many remarks, when the voice has another

    // remarks for the newest 'count' pulls, oldest first
    public static List<Remark> Remarks(IReadOnlyList<PullLog.Pull> pulls, int count = 40)
    {
        var res = new List<Remark>();
        // start a little earlier than needed, so the first one shown already knows what was said before it
        for (var i = Math.Max(0, pulls.Count - count - Memory); i < pulls.Count; ++i)
            if (Say(pulls, i, res) is { } r)
                res.Add(r);
        var from = pulls.Count > count ? pulls[^count].Day : "";
        return [.. res.Where(r => string.CompareOrdinal(r.Pull.Day, from) >= 0)];
    }

    private static Remark? Say(IReadOnlyList<PullLog.Pull> pulls, int at, List<Remark> said)
    {
        var facts = Facts(pulls, at);
        if (facts.Count == 0)
            return null;
        int Worth(Fact f)
        {
            var w = f.Weight;
            for (var back = 1; back <= 3 && back <= said.Count; ++back)
                if (said[^back].Kind == f.Kind)
                    w -= 18 / back;
            return w;
        }
        foreach (var f in facts.OrderByDescending(Worth))
        {
            // the line used longest ago, never the one just said; the pull's own time breaks ties
            var last = said.Count > 0 ? said[^1].Line : "";
            var start = Seed(pulls[at].Key) % f.Lines.Length;
            string? best = null;
            var bestAge = -1;
            for (var k = 0; k < f.Lines.Length; ++k)
            {
                var line = f.Lines[(start + k) % f.Lines.Length];
                var id = f.Kind + (start + k) % f.Lines.Length;
                if (id == last)
                    continue;
                var age = Memory;
                for (var back = 1; back <= Memory && back <= said.Count; ++back)
                    if (said[^back].Line == id)
                    {
                        age = back;
                        break;
                    }
                if (age > bestAge)
                    (best, bestAge) = (id + "|" + line, age);
            }
            if (best == null)
                continue;
            var cut = best.IndexOf('|');
            var text = best[(cut + 1)..];
            // fair: bad news with something good in the same pull says both
            if (!f.Good && facts.Find(x => x.Good && x.Tail.Length > 0) is { } g)
                text += " " + g.Tail;
            return new(pulls[at], text, f.Who, f.Basis, f.Kind, best[..cut]);
        }
        return null;
    }

    private static int Seed(string s)
    {
        var h = 17;
        foreach (var c in s)
            h = unchecked(h * 31 + c);
        return h & 0x7fffffff;
    }

    // ---------------------------------------------------------------- what is true about this pull
    private static List<Fact> Facts(IReadOnlyList<PullLog.Pull> pulls, int at)
    {
        var p = pulls[at];
        var res = new List<Fact>();
        if (p.Seconds <= 0 || p.Fight.Length == 0 || p.BossLeft is < 0 or > 1)
            return res;
        var past = new List<PullLog.Pull>(); // this fight, oldest first
        for (var i = 0; i < at; ++i)
            if (pulls[i].Boss == p.Boss)
                past.Add(pulls[i]);
        var m = past.Count + 1;
        var known = p.BossLeft < 0.995f;     // 100% left = the boss's HP was never seen moving: say nothing about it
        var left = Percent(p.BossLeft);
        var fight = p.Name;
        var losing = 0;                      // pulls in a row without a kill, this one included
        if (!p.Won)
        {
            losing = 1;
            for (var i = past.Count - 1; i >= 0 && !past[i].Won; --i)
                ++losing;
        }
        // after a long losing run it stops being dry about deaths
        string Dry(string other) => losing >= 5 ? "Coach" : other;

        // ---- what killed you
        if (p.Hits is { } hits)
        {
            var killer = hits.Where(h => h.Killed > 0 && h.Name.Length > 0).OrderByDescending(h => h.Killed).FirstOrDefault();
            if (killer != null)
            {
                var a = killer.Name;
                var row = 1 + Row(past, q => q.Hits?.Any(h => h.Name == killer.Name && h.Killed > 0) == true);
                var all = 1 + past.Count(q => q.Hits?.Any(h => h.Name == killer.Name && h.Killed > 0) == true);
                var seen = 1 + past.Count(q => q.Hits != null);
                if (row >= 2)
                    res.Add(new("killer-again", 100, Dry("Deadpan"), $"{a} killed you in the last {row} pulls of {fight}", losing >= 5
                        ? [
                            $"{a}, {Word(row)} pulls in a row. That is one problem to solve, not {Word(row)}.",
                            $"Still {a}. {Cap(Word(row))} times running. Everything else can wait.",
                            $"{a} again. {Cap(Word(row))} in a row. Fix that one first, the rest later.",
                            $"{Cap(Word(row))} pulls, and {a} ends each of them. Watch it once without attacking. It costs nothing.",
                            $"{a}. We both know that one by now. One clean dodge and this list gets shorter.",
                            $"I have {Word(row)} entries that say {a}. Somewhere in there is a pattern. Look at the start of the cast.",
                        ]
                        : [
                            $"{a} again. That's {Word(row)} pulls in a row.",
                            $"{a}, for the {Nth(row)} pull running. It has found a routine.",
                            $"{Cap(Word(row))} pulls, one culprit: {a}.",
                            $"Cause of death: {a}. I could have copied it from the last report.",
                            $"{a}. Same as last time. At least it is easy to file.",
                            $"{a} has {Word(row)} in a row now. I would not call it a rivalry yet.",
                            $"It was {a}. It was {a} last time. I see a theme.",
                            $"I kept the form from last time and changed the date. {a}.",
                            $"{a} sends its regards. Again.",
                            $"Another one for {a}. It must think you like it.",
                        ]));
                else if (all >= 2)
                    res.Add(new("killer-known", 78, "Old hand", $"{a} killed you in {all} of {seen} pulls of {fight}",
                    [
                        $"{a} got you. That makes {all} of {seen} pulls here.",
                        $"You and {a} have met before: {all} of {seen} pulls.",
                        $"{a}, an old acquaintance. {all} of the {seen} pulls on file.",
                        $"{a} is back. {all} of {seen}, for the record.",
                        $"{a} does this now and then. {all} of {seen} pulls.",
                        $"Not every pull, but {all} of {seen}: {a}.",
                        $"{a} remembered you. {all} times in {seen} pulls.",
                        $"You had {a} under control for a while. {all} of {seen} now.",
                    ]));
                else
                    res.Add(new("killer-new", 74, "Tactician", $"{a} killed you, for the first time in {seen} logged pulls of {fight}",
                    [
                        $"{a} got you. First time it shows up here. Noted.",
                        $"New entry: {a}. It goes on the list.",
                        $"{a} took you down. I have it on file now.",
                        $"{a}. That one was not on the list before.",
                        $"{a}, a first. Now I know to look for it.",
                        $"I had nothing on {a} until now. Thank you for the data.",
                        $"{a} is new to my records. It made an impression.",
                        $"First death to {a} here. Once is an accident.",
                    ]));
            }

            // ---- what keeps hurting you, raidwides and stacks left out: nobody dodges those
            var again = hits.Where(h => h is { Killed: 0, Party: false, Hurt: > 0, Id: not 0, Name.Length: > 0 })
                .Select(h => (h.Name, Row: 1 + Row(past, q => q.Hits?.Any(x => x.Name == h.Name && x.Hurt > 0) == true))).OrderByDescending(x => x.Row).FirstOrDefault();
            if (again.Row >= 3)
                res.Add(new("hurt-again", 66, Dry("Deadpan"), $"{again.Name} hit you hard in the last {again.Row} pulls of {fight}",
                [
                    $"{again.Name} connected again. {Cap(Word(again.Row))} pulls in a row now.",
                    $"{again.Name} has landed in {Word(again.Row)} straight pulls. It is consistent, I will give it that.",
                    $"You survived {again.Name} for the {Nth(again.Row)} pull running. It keeps trying.",
                    $"{again.Name}, {Word(again.Row)} pulls straight. Worth a different spot next time.",
                    $"{again.Name} found you again. That is {Word(again.Row)} in a row, and none of them fatal. Yet.",
                    $"The healer knows {again.Name} by name too. {Cap(Word(again.Row))} pulls running.",
                    $"{again.Name}: {Word(again.Row)} pulls, {Word(again.Row)} hits. You two have an arrangement.",
                    $"Still taking {again.Name}. {Cap(Word(again.Row))} pulls now. It is avoidable, or I would not mention it.",
                ]));
            var own = hits.Where(h => h is { Party: false, Hurt: > 0, Id: not 0, Name.Length: > 0 }).ToList();
            if (own.Count >= 3)
                res.Add(new("many", 56, "Tactician", $"hard hits only on you or a few: {string.Join(", ", own.Select(h => $"{h.Name} x{h.Hurt}"))}",
                [
                    $"{Cap(Word(own.Count))} different attacks found you. {own[0].Name} is the one to look at first.",
                    $"Hit by {own[0].Name}, {own[1].Name} and {own[2].Name}. Pick one to fix. I would start with {own[0].Name}.",
                    $"{own[0].Name}, {own[1].Name}, {own[2].Name}. Variety is not the goal here.",
                    $"You collected {Word(own.Count)} kinds of damage. {own[0].Name} was the most generous.",
                    $"{Cap(Word(own.Count))} names on the list today, {own[0].Name} at the top.",
                    $"I would sort it like this: {own[0].Name} first, then {own[1].Name}, then {own[2].Name}.",
                ]));

            // ---- what stopped hurting you: it did so in the last two pulls or more, and this pull went at least as far
            foreach (var h in past.Count >= 2 && past[^1].Hits is { } lastHits ? lastHits.Where(h => h is { Party: false, Id: not 0, Name.Length: > 0 } && (h.Hurt > 0 || h.Killed > 0)) : [])
            {
                var run = Row(past, q => q.Hits?.Any(x => x.Name == h.Name && (x.Hurt > 0 || x.Killed > 0)) == true);
                if (run < 2 || hits.Any(x => x.Name == h.Name) || !p.Won && p.Seconds < past.TakeLast(run).Max(q => q.Seconds))
                    continue;
                res.Add(new("fixed", 86, "Coach", $"{h.Name} hit or killed you in the {run} pulls before this one, and not in this one",
                [
                    $"{h.Name} got you {Word(run)} pulls in a row. Not this time.",
                    $"No damage worth noting from {h.Name}, after {Word(run)} pulls of it. That is progress.",
                    $"{h.Name} landed nothing hard this time. It had {Word(run)} pulls in a row before this.",
                    $"{h.Name} missed its appointment. After {Word(run)} pulls, that is a first.",
                    $"I had a line ready for {h.Name}. You made me throw it away. Good.",
                    $"The run of {h.Name} is over at {Word(run)}. You ended it.",
                    $"{Cap(Word(run))} pulls of {h.Name}, then nothing. You figured it out.",
                ], true, $"{h.Name} did not get you this time, though."));
                break;
            }
        }

        // ---- how far it got
        if (p.Won)
        {
            var wins = past.Count(q => q.Won);
            if (wins == 0 && past.Count > 0)
                res.Add(new("first-win", 120, "Coach", $"first win in {m} logged pulls of {fight}",
                [
                    $"{fight} is down, {Word(m)} pulls into the log.",
                    $"Down on logged pull {Word(m)}. That is the one that counts.",
                    $"There it is. {Cap(Word(past.Count))} {(past.Count == 1 ? "pull" : "pulls")} of practice, one of results.",
                    $"{fight}, first win. I am marking the page.",
                    $"It took {Word(m)} pulls. {fight} will not be the same boss from now on.",
                    $"First one down. All {Word(m)} pulls were part of it.",
                ], true));
            else if (losing == 0 && past.Count >= 2 && !past[^1].Won && !past[^2].Won)
                res.Add(new("back", 84, "Coach", $"won again after {Row(past, q => !q.Won)} lost pulls of {fight}",
                [
                    $"{fight} went down again. {Cap(Word(Row(past, q => !q.Won)))} misses, then this.",
                    $"Back on track with {fight}.",
                    $"{fight} had {Word(Row(past, q => !q.Won))} good pulls in a row. That is over.",
                    $"You took it back. {Cap(Word(Row(past, q => !q.Won)))} losses, one answer.",
                ], true));
            if (wins >= 2 && past.Where(q => q.Won).Min(q => q.Seconds) is var best && p.Seconds <= best * 0.95f)
                res.Add(new("fastest", 64, "Analyst", $"{Clock(p.Seconds)} against a best of {Clock(best)} in {wins} earlier wins",
                [
                    $"{Clock(p.Seconds)}. Your fastest {fight} in the log. The old best was {Clock(best)}.",
                    $"{Clock(best - p.Seconds)} faster than your best {fight} so far.",
                    $"New best time: {Clock(p.Seconds)}, down from {Clock(best)}.",
                    $"{Clock(p.Seconds)}. The old record had {Clock(best)}. It had it coming.",
                    $"{fight} in {Clock(p.Seconds)}. I checked: never faster.",
                ], true));
            if (p.Deaths > 0)
                res.Add(new("won-dead", 60, "Deadpan", $"won, with {Times(p.Deaths, "death")} of yours",
                [
                    "The boss fell. So did you. Still counts.",
                    $"A win, with {Times(p.Deaths, "death")} on your side of the ledger.",
                    $"Won, {Times(p.Deaths, "death")} included.",
                    "You were on the floor for part of it. The boss is there for good.",
                    $"The score: boss zero, you one, floor {Word(p.Deaths)}.",
                    $"It fell. {Cap(Times(p.Deaths, "death"))} of yours on the way, and nobody will remember that but me.",
                ]));
            // the others count too: a win where somebody else fell is not "clean"
            if (p.PartyDeaths is > 0 and var fell)
                res.Add(new("others", 61, "Analyst", $"won; the others in your party died {Times(fell, "time")}, you {(p.Deaths == 0 ? "never" : Times(p.Deaths, "time"))}",
                [
                    $"Won, with {Times(fell, "death")} among the others.",
                    $"{Cap(Times(fell, "death"))} elsewhere in the party, and still a win.",
                    $"The boss fell. The others fell {Times(fell, "time")} on the way.",
                    $"A win with {Times(fell, "gap")} in the line. It held.",
                    $"Not spotless: {Times(fell, "death")} around you. Won all the same.",
                ]));
            else if (p.Deaths == 0 && p.Hits is { Count: 0 } && p.Hurts == 0)
            {
                res.Add(new("clean", 58, "Quiet one", $"won, you did not die, no hit of 35% or more of your HP{(p.PartyDeaths == 0 ? ", nobody in the party died" : "")}",
                [
                    "Clean. Nothing hard landed on you.",
                    "You stayed up, no heavy hits. Nothing to add.",
                    "I had notes ready. Did not need them.",
                    "Uneventful. I mean that as a compliment.",
                    $"{fight}, start to finish, without a scratch worth logging.",
                    "Nothing to report. That is the best report.",
                    "I looked for something to criticise. Twice.",
                    $"{fight} never really touched you.",
                    "Good pull. That is all.",
                    "If they all went like this I would be out of work.",
                ], true));
                if (Row(past, q => q is { Won: true, Deaths: 0, Hurts: 0, Hits.Count: 0, PartyDeaths: null or 0 }) is >= 2 and var run)
                    res.Add(new("clean-run", 62, "Old hand", $"{run + 1} clean wins of {fight} in a row",
                    [
                        $"{Cap(Word(run + 1))} clean ones in a row. {fight} has run out of ideas.",
                        $"Clean again. {fight} has not landed a hard hit on you in {Word(run + 1)} pulls.",
                        $"{fight}, {Word(run + 1)} clean ones running. You could write the guide.",
                        $"That is {Word(run + 1)} without a hard hit. {fight} should be worried about its job.",
                        $"{Cap(Word(run + 1))} times {fight}, {Word(run + 1)} times nothing to say.",
                    ], true));
            }
            if (wins >= 4)
                res.Add(new("known", 44, "Old hand", $"{wins + 1} wins in {m} logged pulls of {fight}",
                [
                    $"{fight} again. {wins + 1} wins in {m} pulls.",
                    $"Win number {wins + 1} here. You know the way.",
                    $"{fight}, {wins + 1} for {m}. I have stopped taking notes. Not really.",
                    $"{fight} went down. It does that. {wins + 1} times by now.",
                    $"{wins + 1} wins against {fight}. It keeps coming back. So do you.",
                    $"Another {fight} for the pile. That makes {wins + 1}.",
                    $"{fight} knows how this ends. {wins + 1} of {m}.",
                ], true));
        }
        else if (known)
        {
            var before = past.Where(q => q.BossLeft < 0.995f).ToList();
            if (before.Count > 0 && before.Min(q => q.BossLeft) is var best && best > 0.015f && p.BossLeft <= best - 0.03f)
                res.Add(new("best", 94, "Coach", $"{left} left, the best of {before.Count} earlier pulls of {fight} was {Percent(best)}",
                [
                    $"Best pull on record: {left} left. It was {Percent(best)} before.",
                    $"{left} left. That beats your old best of {Percent(best)}.",
                    $"New mark for {fight}: {left} left, from {Percent(best)}. Keep that one.",
                    $"Further than ever: {left}. The old line was at {Percent(best)}.",
                    $"{Percent(best)} was the best until today. Now it is {left}.",
                    $"Nobody asks how the pull felt. The number says {left}, and that is your best.",
                ], true, $"Still your best pull: {left} left."));
            var wall = 1 + Row(past, q => q is { Won: false, BossLeft: < 0.995f } && MathF.Abs(q.BossLeft - p.BossLeft) <= 0.03f);
            if (wall >= 3)
                res.Add(new("wall", 82, "Analyst", $"the last {wall} pulls of {fight} ended within 3% of {left}",
                [
                    $"{Cap(Word(wall))} pulls, all over at about {left}. Start there.",
                    $"About {left} left, {Word(wall)} pulls running. That is where the problem lives.",
                    $"{left} again. The first part is solved. This part is not.",
                    $"{Cap(Word(wall))} pulls stopped at the same door, around {left}. Try the handle.",
                    $"Everything before {left} works. {Cap(Word(wall))} pulls agree on that.",
                ]));
            if (p.BossLeft <= 0.05f)
                res.Add(new("close", 80, "Deadpan", $"{left} of the boss left",
                [
                    $"{left} left. Close enough to be annoying.",
                    $"{left}. The boss noticed too.",
                    $"{left} short. I would not change much.",
                    $"{left} left. A little more of everything and we would be talking about something else.",
                    $"The boss walked away with {left}. It will not do that twice.",
                    $"{left}. I am not going to say it. You know.",
                ]));
            if (losing >= 4)
                res.Add(new("streak", 48, "Coach", $"{losing} pulls of {fight} in a row without a win",
                [
                    $"{Cap(Word(losing))} pulls without a win. {left} left on this one. The log is getting useful.",
                    $"Pull {Word(losing)} of this run, {left} left. A short break costs less than another early one.",
                    $"{left} left. {Cap(Word(losing))} tries in, and every one of them is on file.",
                    $"{Cap(Word(losing))} in a row. {left} this time. It only has to work once.",
                    $"{left} left, try {Word(losing)}. Stubborn is a strategy.",
                ]));
            res.Add(new("lost", 20, "Analyst", $"{left} left after {Clock(p.Seconds)}",
            [
                $"{left} left after {Clock(p.Seconds)}.",
                $"{Clock(p.Seconds)} in, {left} to go.",
                $"Over at {Clock(p.Seconds)} with {left} left. Logged.",
                $"{left} to go when it ended, {Clock(p.Seconds)} in.",
                $"{Clock(p.Seconds)} of work, {left} of boss remaining.",
                $"That one stopped at {left}. Next one starts at 100.",
                $"{left} left. Not today. Not this pull, anyway.",
            ]));
        }

        // ---- getting hit less
        if (past.Count > 0 && past[^1] is { } prev && p.Hurts <= prev.Hurts - 3 && p.Seconds >= prev.Seconds * 0.95f)
            res.Add(new("fewer", 54, "Coach", $"{p.Hurts} heavy hits, {prev.Hurts} in the pull before",
            [
                $"{Cap(Times(p.Hurts, "heavy hit"))}, down from {Word(prev.Hurts)} last pull.",
                $"You took {Times(p.Hurts, "heavy hit")}. Last pull it was {Word(prev.Hurts)}. Better.",
                $"From {Word(prev.Hurts)} heavy hits to {Word(p.Hurts)}. The healer may not say it, so I will.",
                $"{Cap(Word(prev.Hurts))} heavy hits last time, {Word(p.Hurts)} now. The armour thanks you.",
                $"Fewer bruises: {Word(p.Hurts)} instead of {Word(prev.Hurts)}.",
            ], true, $"{Cap(Times(p.Hurts, "heavy hit"))}, though, down from {Word(prev.Hurts)}."));

        // ---- when you steered
        if (p.Overs >= 3 && p.OverHurt * 2 >= p.Overs)
            res.Add(new("steer-hurt", 57, "Analyst", $"you took over the movement {p.Overs} times, {p.OverHurt} of them with a heavy hit during or right after",
            [
                $"You took over {Word(p.Overs)} times. {Cap(Word(p.OverHurt))} of those ended in a hit.",
                $"{Cap(Word(p.OverHurt))} of your {Word(p.Overs)} take-overs ran into something. Mark the pull bad if I was the reason.",
                $"{Cap(Word(p.Overs))} take-overs, {Word(p.OverHurt)} heavy hits with them. One of us is misreading this fight.",
                $"You steered {Word(p.Overs)} times. {Cap(Word(p.OverHurt))} went badly. I am not saying it was you.",
                $"Of {Word(p.Overs)} times at the wheel, {Word(p.OverHurt)} ended with a dent.",
            ]));
        else if (p.Overs >= 4 && p.OverHurt == 0)
            res.Add(new("steer-good", 46, "Analyst", $"you took over the movement {p.Overs} times and took no heavy hit during or right after",
            [
                $"You took over {Word(p.Overs)} times and nothing hit you for it. Good calls.",
                $"{Cap(Word(p.Overs))} take-overs, zero regrets.",
                $"You steered {Word(p.Overs)} times. All of them worked. I am taking notes.",
                $"{Cap(Word(p.Overs))} times you knew better, and you did.",
                $"You overruled the machine {Word(p.Overs)} times and got away with all of them.",
            ], true));

        More(res, pulls, at, past);

        // ---- the evening
        var sitting = 1;
        for (var i = at; i > 0 && Time(pulls[i].Day) is { } b && Time(pulls[i - 1].Day) is { } a0 && b - a0 is var gap && gap >= TimeSpan.Zero && gap < TimeSpan.FromMinutes(45); --i)
            ++sitting;
        if (sitting >= 20 && sitting % 10 == 0 && Time(pulls[at - sitting + 1].Day) is { } began)
            res.Add(new("sitting", 76, "Night watch", $"{sitting} pulls with less than 45 minutes between them, since {began:HH:mm}",
            [
                $"Pull {sitting} since {began.ToString("HH:mm", CultureInfo.InvariantCulture)}. Water is also a cooldown.",
                $"{sitting} pulls in one sitting. I do not get tired. You might.",
                $"That was number {sitting} without a real break. Just counting.",
                $"{sitting} pulls since {began.ToString("HH:mm", CultureInfo.InvariantCulture)}. The bosses take turns. You do not.",
                $"{sitting} in a row. Stand up once. I will hold the chair.",
            ]));

        if (past.Count == 0)
            res.Add(new("first", 40, "Tactician", $"no earlier pull of {fight} in the log",
            [
                $"First entry for {fight}. Now there is something to compare with.",
                $"{fight}: no earlier pulls in my log. This one is the baseline.",
                $"{fight} is new on this list. I am paying attention.",
                $"Nice to meet you, {fight}. I have opened a file.",
                $"{fight}, page one. {(p.Won ? "A good first line." : "It gets easier from here.")}",
                $"I had nothing on {fight}. Now I have {Clock(p.Seconds)} of it.",
            ], p.Won));
        if (p.Won)
            res.Add(new("won", 22, "Quiet one", $"won in {Clock(p.Seconds)}",
            [
                $"{fight} down in {Clock(p.Seconds)}.",
                $"Done in {Clock(p.Seconds)}. Next.",
                $"{Clock(p.Seconds)}, boss down. No complaints.",
                $"Win logged. {Clock(p.Seconds)}.",
                $"{fight}, {Clock(p.Seconds)}. On to the next.",
                $"Down. {Clock(p.Seconds)}. I barely sat down.",
                $"{Clock(p.Seconds)} from hello to goodbye.",
                $"{fight} is done. {Clock(p.Seconds)}, nothing worth arguing about.",
            ], true));
        return res;
    }

    // how many of the newest pulls in a row fit
    private static int Row(List<PullLog.Pull> past, Func<PullLog.Pull, bool> fits)
    {
        var n = 0;
        for (var i = past.Count - 1; i >= 0 && fits(past[i]); --i)
            ++n;
        return n;
    }

    private static readonly string[] Words = ["zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve"];
    private static readonly string[] Nths = ["", "first", "second", "third", "fourth", "fifth", "sixth", "seventh", "eighth", "ninth", "tenth", "eleventh", "twelfth"];
    private static string Word(int n) => n >= 0 && n < Words.Length ? Words[n] : n.ToString(CultureInfo.InvariantCulture);
    private static string Nth(int n) => n > 0 && n < Nths.Length ? Nths[n] : n + (n % 100 is >= 11 and <= 13 ? "th" : (n % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" });
    private static string Cap(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];
    private static string Times(int n, string what) => n == 0 ? $"no {what}s" : $"{Word(n)} {what}{(n == 1 ? "" : "s")}";
    private static string Percent(float v) => $"{MathF.Max(v > 0 ? 1 : 0, MathF.Round(100 * v)):0}%";
    private static string Clock(int s) => $"{s / 60}:{s % 60:00}";
    private static DateTime? Time(string d) => DateTime.TryParseExact(d, "yyyyMMddHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t) ? t : null;
}
