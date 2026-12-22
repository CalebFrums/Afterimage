using System.Globalization;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Afterimage;

public sealed partial class View
{
    private static readonly CultureInfo _inv = CultureInfo.InvariantCulture;
    private static string Pct(float v) => (v * 100).ToString("0", _inv) + "%";

    // ---------------------------------------------------------------- now
    private void Now(ref Paint p)
    {
        var l = sight.Live;
        if (l.Boss.Length == 0 && sight.Radar == null)
        {
            Rest(ref p, l);
            return;
        }
        var boss = l.Boss.Length > 0 ? l.Boss : sight.Radar?.Boss?.Name ?? "";
        var list = MathF.Min(_size.Y * 0.36f, (40 + 34 * Math.Max(2, l.Coming.Count)) * _k);
        if (!sight.Solid)
            list = _size.Y - Top - 104 * _k; // no arena: the list gets its room
        var hero = new Vector2(_size.X, _size.Y - Top - list);
        var at = _pos + new Vector2(0, Top);
        var low = _size.Y < 500 * _k;
        var big = Headline(ref p, at + new Vector2(24 * _k, 0), boss, _size.X - 48 * _k, low ? 44 : 68, 0.92f * In, true);
        var under = big + 4 * _k;
        var band = sight.Radar == null ? 0 : (low ? 34 : 42) * _k; // what to do now stands in its own strip, never in front of the fight
        if (!Arena(ref p, at + new Vector2(0, under + band), hero - new Vector2(0, under + band + 6 * _k)))
            Emblem(ref p, _mark, at + hero * new Vector2(0.5f, 0.58f), hero.Y * 0.62f);
        if (sight.Radar is { } radar)
        {
            Alert(ref p, at + new Vector2(0.18f * _size.X, under), 0.64f * _size.X, low ? 30 : 36, Advice.Of(radar));
            Tips(ref p, at + new Vector2(24 * _k, under + 6 * _k), radar);
        }

        // what it knows, under the slab
        var y = at.Y + hero.Y - 4 * _k;
        var x = _pos.X + 24 * _k;
        if (l.Mood.Length > 0)
        {
            var start = x;
            Pill(ref p, ref x, y, l.Mood, 14.5f, l.Mood is "Braced" or "Wary", l.Mood == "Braced" ? _c.Bad : l.Mood == "Wary" ? _c.Warn : _c.Soft);
            if (ImGui.IsItemHovered())
                Tip(l.Why + (l.Lessons.Count == 0 ? "" : "\n\nWhat this boss has done to you:\n" + string.Join("\n", l.Lessons.Select(s => $"{s.Name}: hurt you in {s.Hurt} of {s.Pulls} pulls{(s.Killed == 0 ? "" : $", killed you in {s.Killed}")}{(s.Party ? " (hits the party)" : "")}"))));
            x += 6 * _k;
        }
        var known = $"{l.Earlier} earlier pull{(l.Earlier == 1 ? "" : "s")} remembered{(l.Timeline ? ", written timeline" : "")}{(l.Ready ? "" : ", still loading")}";
        if (l.Seconds > 0)
            known = $"{Clock(l.Seconds)}   {known}{(l.Overs > 0 ? $", you took over {l.Overs}x" : "")}";
        Say(ref p, new(x, y + 3 * _k), _f.Fit(known, 15 * _k, _pos.X + _size.X - 24 * _k - x), 15, _c.Soft);

        using var sheet = Sheet("next", y + 32 * _k, 8);
        if (sheet.Open)
        {
            var q = Inner();
            if (l.Coming.Count == 0 && sight.Radar is { Next.Count: > 0 } next)
                foreach (var n in next.Next)
                {
                    if (!Row(ref q, 34))
                        continue;
                    When(ref q, n.In);
                    Cell(ref q, 0.085f, 0.9f, n.Name, null, 17);
                }
            else if (l.Coming.Count == 0)
            {
                Row(ref q, 30, false);
                Say(ref q, new(_rowX, _rowY - 26 * _k), "Nothing big known in the next 30 seconds.", 16, _c.Soft);
            }
            // too narrow for every word: how sure it is goes first, then the bar; both are still in the tooltip
            Columns([new("", 200), new("", 110, 2), new("", 74), new("", 52), new("", 78, 3)]);
            foreach (var n in l.Coming)
            {
                if (!Row(ref q, 34))
                    continue;
                When(ref q, n.In);
                var over = Cell(ref q, 50 * _k / _rowW, _cols[0].To, n.Name, null, 17);
                var col = n.Size >= 0.8f ? _c.Bad : n.Size >= 0.5f ? _c.Warn : _c.Ink;
                if (Shown(1))
                    Bar(ref q, _cols[1].From, _cols[1].To - _cols[1].From - 14 * _k / _rowW, n.Size, col);
                over |= Cell(ref q, 2, Pct(n.Size) + " HP", col);
                over |= Cell(ref q, 3, n.Tank ? "tank" : "party", _c.Soft);
                over |= Cell(ref q, 4, Pct(n.Sure) + " sure", _c.Soft);
                if (over)
                    Tip($"{n.Name}: about {Pct(n.Size)} of your HP, {(n.Tank ? "on the tank" : "on the party")}. {Pct(n.Sure)} sure: how often this came when Afterimage expected it.");
            }
        }
    }

    private void When(ref Paint q, float secs)
    {
        var s = secs.ToString("0", _inv);
        q.DL.AddText(_f.Label, 29 * _k, new(_rowX, _rowY - _rowH + 2 * _k), Col(secs < 5 ? _c.Warn : _c.Ink, secs < 5 ? 1 : 0.8f), s);
        Tag(ref q, new(_rowX + Fonts.Width(_f.Label, 29 * _k, s) + 3 * _k, _rowY - _rowH + 14 * _k), "s", 14, _c.Soft);
    }

    private void Bar(ref Paint p, float from, float width, float share, Vector3 col)
    {
        // twenty small blocks
        var (a, w, h) = (new Vector2(_rowX + from * _rowW, _rowY - _rowH / 2 + 4.5f * _k), width * _rowW / 20, 9 * _k);
        using var o = new Spray(p, 20);
        for (var i = 0; i < 20; ++i)
        {
            var c = i < 20 * share - 0.25f ? Col(col, 0.55f + 0.45f * i / MathF.Max(1, 20 * share)) : Col(_c.Line, 0.28f);
            o.Add(a.X + (i + 0.5f) * w, a.Y, w - 1.6f * _k, h, c, c);
        }
    }

    // no boss: Afterimage, the last bosses you met behind him, and what there is to say about the last pull
    private void Rest(ref Paint p, Live l)
    {
        var at = _pos + new Vector2(0, Top);
        var room = _size - new Vector2(0, Top);
        var big = Headline(ref p, at + new Vector2(20 * _k, room.Y * 0.03f), "Afterimage", _size.X - 40 * _k, MathF.Min(190, 0.25f * room.Y / _k), 0.92f * In, true);
        if (sight.Solid)
            Company(ref p);
        else
            Emblem(ref p, _mark, at + new Vector2(room.X * 0.5f, room.Y * 0.05f + big * 0.62f + room.Y * 0.17f), MathF.Min(room.Y * 0.52f, room.X * 0.42f));
        var (x, w) = (_pos.X + _size.X * 0.13f, _size.X * 0.74f);
        var foot = l.There ? $"No boss in front of you. {sight.Pulls.FightsKnown} bosses remembered." : sight.Module().In ? "The VBM module is in place but not running. It loads with VBM: check that VBM is installed and switched on." : "One step left: Settings, VBM module, Install.";
        var said = sight.Voice && sight.Pulls.Remarks is [.., var last] && last.Pull == sight.Pulls.Pulls[^1] ? last : null;
        // it ends above the lower edge, however many lines it takes
        var tall = 1.4f * _k * (15 * Wrap(foot, 15, w).Count + (said == null ? 0 : 18 * Wrap(said.Text, 18, w).Count + 14)) + (said == null ? 0 : 10 * _k);
        var y = MathF.Min(at.Y + room.Y * 0.835f, _pos.Y + _size.Y - tall - 10 * _k);
        _saysAt = y;
        if (said is { } r)
        {
            var y0 = y;
            y = Prose(ref p, new(x, y), r.Text, 18, _c.Ink, w, In, true);
            y = Prose(ref p, new(x, y + 2 * _k), $"{r.Who}, on {r.Pull.Name}, {Day(r.Pull.Day)}", 14, _c.Soft, w, In, true) + 8 * _k;
            if (ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(new(x, y0), new(x + w, y)))
                Tip($"{r.Who}: {r.Basis}");
        }
        Prose(ref p, new(x, y), foot, 15, l.There ? _c.Soft : _c.Warn, w, 1, true);
        ImGui.SetCursorScreenPos(new(x, _pos.Y + _size.Y - 40 * _k));
    }

    // ---------------------------------------------------------------- the other pages: a headline, an emblem, a list
    private float Band(ref Paint p, string title, Lazy<Cloud> emblem, string text)
    {
        var at = _pos + new Vector2(24 * _k, Top + 12 * _k);
        var small = _size.X < 640 * _k || _size.Y < 500 * _k;
        var size = Headline(ref p, at, title, _size.X * 0.58f, small ? 46 : 62, 0.92f * In, false);
        var px = (small ? 76 : 104) * _k;
        Emblem(ref p, emblem, new(_pos.X + _size.X - 0.62f * px - 34 * _k, Top + _pos.Y + 0.56f * px), px);
        var y = at.Y + MathF.Max((small ? 44 : 56) * _k, size * 1.06f);
        return MathF.Max(y + 26 * _k, Prose(ref p, new(at.X + 2 * _k, y), text, 15, _c.Soft, _size.X - 1.24f * px - 74 * _k)) + 12 * _k;
    }

    private void PullsPage(ref Paint p)
    {
        var pulls = sight.Pulls.Pulls;
        var top = Band(ref p, "Pulls", _glass, pulls.Count == 0 ? "No pulls written down yet. Every boss pull of 20 seconds or more appears here." : "Tell Afterimage how it did. Pulls marked bad go to the top of \"Needs work\".");
        if (pulls.Count == 0)
            return;
        using var sheet = Sheet("pulls", top);
        if (sheet.Open)
        {
            var q = Inner();
            // no room for all of them: what goes is in the tooltip of the name
            Heads(ref q, [new("Fight", 150), new("Job", 46, 1), new("Result", 74), new("You", 82), new("Party", 72, 2), new("Took over", 84, 3), new("How was it?", (PillWidth("Good", 13) + PillWidth("Bad", 13)) / _k)]);
            for (var i = pulls.Count - 1; i >= Math.Max(0, pulls.Count - 40); --i)
                PullRow(ref q, pulls[i], i);
        }
        }

    private void PullRow(ref Paint q, PullLog.Pull p, int i)
    {
        if (!Row(ref q, 36))
            return;
        if (Cell(ref q, 0, p.Name, null, 17))
            Tip($"{p.Name}\n{Day(p.Day)}, {Clock(p.Seconds)}{(_left == 0 ? "" : $", {p.Job}. Deaths of the others: {p.PartyDeaths?.ToString(_inv) ?? "?"}. Took over: {p.Overs}x")}{(sight.Voice && sight.Pulls.Remarks.Find(r => r.Pull == p) is { } said ? $"\n{said.Text}" : "")}");
        Cell(ref q, 1, p.Job, _c.Soft);
        Cell(ref q, 2, p.Won ? "won" : p.BossLeft >= 0.995f ? "lost" : $"{Pct(p.BossLeft)} left", p.Won ? _c.Good : null);
        if (Cell(ref q, 3, p.Deaths > 0 ? $"died {p.Deaths}x" : p.Hurts > 0 ? $"hurt {p.Hurts}x" : "clean", p.Deaths > 0 ? _c.Bad : p.Hurts > 0 ? null : _c.Good) && p.Hits is { Count: > 0 } hits)
            Tip(string.Join("\n", hits.Select(h => $"{(h.Name.Length > 0 ? h.Name : "an attack without a name")}: hurt you {h.Hurt}x{(h.Killed > 0 ? $", killed you {h.Killed}x" : "")}{(h.Party ? " (hits the party)" : "")}")));
        if (Cell(ref q, 4, p.PartyDeaths switch { null => "?", 0 => "all up", var n => $"{n} died" }, p.PartyDeaths > 0 ? _c.Bad : _c.Soft))
            Tip(p.PartyDeaths == null ? "This pull was written down before party deaths were counted." : $"Deaths of the others in your party: {p.PartyDeaths}.");
        if (Cell(ref q, 5, p.Overs == 0 ? "-" : $"{p.Overs}x, {p.OverSeconds} s", _c.Soft) && p.Why.Length > 0)
            Tip($"While this was coming: {p.Why}\nHurt during or right after: {p.OverHurt}x");
        ImGui.PushID(i);
        var r = sight.Pulls.Rating(p);
        var (x, y) = (_rowX + _cols[6].From * _rowW, _rowY - _rowH + 6 * _k);
        if (Pill(ref q, ref x, y, "Good", 13, r == true, _c.Good))
            sight.Rate(p, true);
        if (Pill(ref q, ref x, y, "Bad", 13, r == false, _c.Bad))
            sight.Rate(p, false);
        ImGui.PopID();
    }

    private void TroublePage(ref Paint p)
    {
        var list = sight.Pulls.Troubles;
        var gaps = sight.Gaps;
        var top = Band(ref p, "Needs work", _skull, list.Count == 0 ? "Nothing yet. Deaths, hits, take-overs and pulls you mark as bad are counted here." : "Worst first, per pull. Further down: where VBM said safe and was wrong.");
        if (list.Count == 0 && gaps.Count == 0)
            return;
        using var sheet = Sheet("trouble", top);
        if (sheet.Open)
        {
            var q = Inner();
            if (list.Count > 0)
                Heads(ref q, [new("Fight", 150), new("Pulls", 92), new("You died", 60), new("Hurt", 48), new("Took over", 60, 2), new("Marked bad", 60, 1)]);
            foreach (var x in list.Take(40))
            {
                if (!Row(ref q, 34))
                    continue;
                if (Cell(ref q, 0, x.Name, null, 17))
                    Tip($"{x.Name}\nYou took over {x.Overs}x. Marked bad {x.Bad}x.");
                Cell(ref q, 1, $"{x.Pulls} ({x.Won} won)", _c.Soft);
                Cell(ref q, 2, $"{x.Deaths}", x.Deaths > 0 ? _c.Bad : _c.Soft);
                Cell(ref q, 3, $"{x.Hurts}");
                Cell(ref q, 4, $"{x.Overs}");
                Cell(ref q, 5, $"{x.Bad}", x.Bad > 0 ? _c.Bad : _c.Soft);
            }
            if (gaps.Count > 0)
            {
                Row(ref q, 50, false);
                Tag(ref q, new(_rowX, _rowY - 32 * _k), "Where VBM said safe and was wrong", 22, _c.Ink);
                Lines(ref q, "Once earlier fights prove the shape of such an attack, Afterimage marks it itself.");
                Columns([new("", 140), new("", 120, 1), new("", 60), new("", 150)]);
                foreach (var g in gaps.Take(40))
                {
                    if (!Row(ref q, 32))
                        continue;
                    var over = Cell(ref q, 0, g.Name, null, 17);
                    over |= Cell(ref q, 1, g.Fight, _c.Soft);
                    Cell(ref q, 2, $"{g.Hits} hit{(g.Hits == 1 ? "" : "s")}");
                    over |= Cell(ref q, 3, g.Mended ? "marked now" : g.State, g.Mended ? _c.Good : _c.Soft);
                    if (over)
                        Tip($"{g.Name}, {g.Fight}\n{(g.Mended ? "Afterimage marks it now." : g.State)}");
                }
            }
        }
    }

    private void JobsPage(ref Paint p)
    {
        var jobs = sight.Pulls.Jobs;
        var top = Band(ref p, "Jobs", _sword, jobs.Count == 0 ? "No pulls written down yet." : "How each job is doing with you, from the same pulls.");
        using var sheet = Sheet("jobs", top);
        if (sheet.Open)
        {
            var q = Inner();
            if (jobs.Count > 0)
                Heads(ref q, [new("Job", 50), new("Pulls", 100), new("Deaths a pull", 60), new("Hurt in 10 min", 60), new("You steered", 60, 2), new("Good / bad", 60, 1)]);
            foreach (var j in jobs)
            {
                if (!Row(ref q, 34))
                    continue;
                Cell(ref q, 0, j.Job, null, 17);
                Cell(ref q, 1, $"{j.Pulls} ({j.Won} won)", _c.Soft);
                Cell(ref q, 2, j.DeathsPerPull.ToString("0.0", _inv));
                Cell(ref q, 3, j.HurtsPer10Min.ToString("0.0", _inv));
                Cell(ref q, 4, Pct(j.OverShare));
                Cell(ref q, 5, $"{j.Good} / {j.Bad}", _c.Soft);
            }
        }
    }

    // a remark under a heading: as many lines as it needs
    private void Lines(ref Paint q, string text)
    {
        foreach (var part in Wrap(text, 15, _rowW))
            if (Row(ref q, 20, false))
                Say(ref q, new(_rowX, _rowY - _rowH - 2 * _k), part, 15, _c.Soft);
        Row(ref q, 6, false);
    }

    // small print beside a switch: one line, or two smaller ones
    private void Two(ref Paint q, string text, float y, float width)
    {
        if (_f.Width(text, 14 * _k) <= width)
        {
            Say(ref q, new(_rowX, y), text, 14, _c.Soft);
            return;
        }
        var parts = Wrap(text, 12, width);
        for (var i = 0; i < Math.Min(2, parts.Count); ++i)
            Say(ref q, new(_rowX, y - 3 * _k + 13 * i * _k), i == 1 && parts.Count > 2 ? _f.Fit(parts[1] + " " + parts[2], 12 * _k, width) : parts[i], 12, _c.Soft);
    }

    private void SettingsPage(ref Paint p)
    {
        var top = Band(ref p, "Settings", _gear, "Nothing here changes how it plays.");
        using var sheet = Sheet("settings", top);
        if (sheet.Open)
        {
            var q = Inner();
            void Option(ref Paint q, string name, string text, ref bool on, string yes = "On", string no = "Off")
            {
                Row(ref q, 52);
                var y = _rowY - _rowH;
                Tag(ref q, new(_rowX, y + 6 * _k), name, 19, _c.Ink);
                var x = _rowX + _rowW - MathF.Max(PillWidth("Locked", 14) + PillWidth("Free", 14), PillWidth(yes, 14) + PillWidth(no, 14));
                Two(ref q, text, y + 28 * _k, x - _rowX - 14 * _k);
                ImGui.PushID(name);
                var set = on;
                if (Pill(ref q, ref x, y + 13 * _k, yes, 14, on)) set = true;
                if (Pill(ref q, ref x, y + 13 * _k, no, 14, !on)) set = false;
                ImGui.PopID();
                if (set == on)
                    return;
                on = set;
                sight.Save();
            }
            // the half that watches the fight is a module for VBM; it is put into VBM's folder only when you say so
            var (put, state) = sight.Module();
            Row(ref q, 52);
            Tag(ref q, new(_rowX, _rowY - _rowH + 6 * _k), "VBM module", 19, put ? _c.Ink : _c.Warn);
            var right = _rowX + _rowW - PillWidth("Install", 14) - PillWidth("Remove", 14);
            Two(ref q, state, _rowY - _rowH + 28 * _k, right - _rowX - 14 * _k);
            if (Pill(ref q, ref right, _rowY - _rowH + 13 * _k, "Install", 14, put))
                sight.PutModule(true);
            if (Pill(ref q, ref right, _rowY - _rowH + 13 * _k, "Remove", 14, false))
                sight.PutModule(false);
            Row(ref q, 52);
            Tag(ref q, new(_rowX, _rowY - _rowH + 6 * _k), "Colours", 19, _c.Ink);
            var at = _rowX + _rowW;
            foreach (var c in Theme.All)
                at -= PillWidth(c.Name, 14);
            Two(ref q, "Teal, red, or neon.", _rowY - _rowH + 28 * _k, at - _rowX - 14 * _k);
            for (var i = 0; i < Theme.All.Length; ++i)
                if (Pill(ref q, ref at, _rowY - _rowH + 13 * _k, Theme.All[i].Name, 14, _c == Theme.All[i]))
                {
                    sight.Mood = i;
                    sight.Save();
                }
            Option(ref q, "Radar in fights", "Opens by itself when there is a boss and goes when the fight is over.", ref sight.Auto);
            Option(ref q, "Radar place", "Locked, every click goes through it. Free, you can drag it and pull its corner.", ref sight.Locked, "Locked", "Free");
            Option(ref q, "Turn with the camera", "Left on the map is left on your screen. Off = north is up.", ref sight.Follow);
            Option(ref q, "Job names", "The job under everybody of your party on the radar, up to 14 people.", ref sight.Tags);
            Option(ref q, "3D", "The arena, Afterimage and everything else made of points.", ref sight.Solid);
            Option(ref q, "Motion", "It glitters, drifts, follows the mouse, and the picture tears now and then.", ref sight.Motion);
            Option(ref q, "Comments", "A remark on your last pull. Only in this window, never in chat.", ref sight.Voice);
            Option(ref q, "Open after a pull", "This window opens by itself once a boss pull is over.", ref sight.OpenAfterPull);
            Row(ref q, 12, false);
            foreach (var line in new[]
            {
                "The dots on VBM's radar have their own switch in VBM's settings: \"Afterimage: learned spots on the radar\".",
                $"This window takes {sight.Ms.ToString("0.00", _inv)} ms a frame while it is open{(sight.RadarMs > 0 ? $", the radar in fights {sight.RadarMs.ToString("0.00", _inv)} ms" : "")}.",
                $"Files: {PullLog.LiveDir}",
            })
                foreach (var part in Wrap(line, 14, _rowW))
                    if (Row(ref q, 21, false))
                        Say(ref q, new(_rowX, _rowY - _rowH), part, 14, _c.Soft);
        }
    }
}
