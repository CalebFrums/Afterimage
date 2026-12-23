using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace Afterimage;

// The files Afterimage keeps next to its fight recordings. No Dalamud types here.
public sealed partial class PullLog(string dir)
{
    public static string LiveDir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "vbm", "afterimage");

    // what hurt you hard (35%+ of your HP) or killed you; Party = it mostly hit half the party or more; Id 0 = auto-attacks
    public sealed record Hit(uint Id, int Hurt, int Killed, bool Party, string Name);

    // one death in the party, in order. Id 0 without a name = no hard hit in the 3 seconds before it
    public sealed record Fall(int At, string Job, bool Me, uint Id, string Name);
    // the least HP you had without dying within 5 seconds, and the last attack that hit you before it
    public sealed record Scare(float Share, int At, string Name);
    // an attack that hit where VBM showed nothing; Shown = how often Afterimage's own correction was drawn for it in that pull
    public sealed record Miss(uint Id, int Hurt, int Killed, int Others, int Shown, string Name);

    // PartyDeaths: how often the others fell; null = written before that was counted
    // Hits: null = an old line without that column, or one that cannot be read: nothing is known, not "nothing happened"
    public sealed record Pull(string Day, string Fight, string Job, int Seconds, float BossLeft, int Deaths, int Hurts, int Overs, int OverSeconds, int OverHurt, string Why, IReadOnlyList<Hit>? Hits = null, int? PartyDeaths = null,
        IReadOnlyList<Fall>? Fallen = null, Scare? Low = null, int? People = null, IReadOnlyList<Miss>? Misses = null)
    {
        public string Key => Day + " " + Fight;
        public bool Won => BossLeft <= 0.015f;
        public string Name { get; } = Pretty(Fight);
        public string Boss { get; init; } = Fight; // the same for one boss, whatever its module was called that day
    }

    public sealed record Trouble(string Name, int Pulls, int Won, int Deaths, int Hurts, int Overs, int Bad, float Score);
    public sealed record JobCard(string Job, int Pulls, int Won, float DeathsPerPull, float HurtsPer10Min, float OverShare, int Good, int Bad);

    public List<Pull> Pulls { get; private set; } = []; // oldest first
    public List<Voice.Remark> Remarks { get; private set; } = []; // what Afterimage has to say about the newest pulls
    public List<Trouble> Troubles { get; private set; } = [];
    public List<JobCard> Jobs { get; private set; } = [];
    public int FightsKnown { get; private set; }
    private Dictionary<string, bool> _ratings = [];
    private DateTime _pullsAt = DateTime.MaxValue;

    private string PullsPath => Path.Combine(dir, "pulls.tsv");
    private string RatingsPath => Path.Combine(dir, "ratings.tsv");
    private string NamesPath => Path.Combine(dir, "names.tsv");
    public DateTime Written => File.GetLastWriteTimeUtc(PullsPath); // a missing file has a fixed old date

    public bool? Rating(Pull p) => _ratings.TryGetValue(p.Key, out var g) ? g : null;

    public void Rate(Pull p, bool good)
    {
        _reading = null; // what is being read does not know this yet
        _pullsAt = DateTime.MaxValue;
        _ratings[p.Key] = good;
        Directory.CreateDirectory(dir);
        File.AppendAllText(RatingsPath, $"{p.Day}\t{p.Fight}\t{(good ? "good" : "bad")}\n");
        Sum();
    }

    // Reads again only what changed. From a window (wait = false) the reading happens on another thread and the answer is taken over one
    // of the next times: hundreds of file names and a long table once stood in the way of a frame.
    public void Refresh(bool wait = true)
    {
        if (_reading is { IsCompleted: true } done)
        {
            _reading = null;
            if (done.IsCompletedSuccessfully)
                Take(done.Result);
        }
        if (wait)
            Take(Read(_pullsAt));
    }

    public void Begin()
    {
        var at = _pullsAt;
        _reading ??= Task.Run(() => Read(at));
    }

    private sealed record News(DateTime PullsAt, List<Pull>? Pulls, Dictionary<string, bool> Ratings, int Fights, List<Voice.Remark> Remarks);
    private Task<News>? _reading;

    private News Read(DateTime pullsAt)
    {
        var at = Written;
        List<Pull>? pulls = null;
        Dictionary<string, bool> ratings = [];
        List<Voice.Remark> remarks = [];
        var fights = 0;
        if (at != pullsAt)
        {
            var newest = Renamed(Lines(NamesPath));
            pulls = [.. Lines(PullsPath).Select(Parse).OfType<Pull>().Select(p => newest.TryGetValue(p.Fight, out var b) ? p with { Boss = b } : p)];
            foreach (var f in Lines(RatingsPath).Select(l => l.Split('\t')))
                if (f.Length >= 3)
                    ratings[f[0] + " " + f[1]] = f[2] == "good";
            var folder = Path.Combine(dir, "fights");
            fights = Directory.Exists(folder) ? Directory.GetFiles(folder, "*.pbf").Select(f => Path.GetFileNameWithoutExtension(f)).Select(f => newest.GetValueOrDefault(f, f)).Distinct().Count() : 0;
            remarks = Voice.Remarks(pulls);
        }
        return new(at, pulls, ratings, fights, remarks);
    }

    // Afterimage\Core\Names.cs: "enemy id, name" a line, oldest first -> what a former name is called now; a name two bosses share says nothing
    internal static Dictionary<string, string> Renamed(IEnumerable<string> lines)
    {
        var rows = lines.Select(l => l.Split('\t')).Where(f => f.Length == 2 && f[0].Length > 0 && f[1].Length > 0 && f[0][0] != '#').ToList();
        var shared = rows.GroupBy(f => f[1]).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet();
        var res = new Dictionary<string, string>();
        foreach (var g in rows.GroupBy(f => f[0]))
            if (g.Last()[1] is var now && !shared.Contains(now))
                foreach (var f in g)
                    if (f[1] != now && !shared.Contains(f[1]))
                        res[f[1]] = now;
        return res;
    }

    private void Take(News n)
    {
        if (n.Pulls != null)
        {
            (_pullsAt, Pulls, _ratings, FightsKnown, Remarks) = (n.PullsAt, n.Pulls, n.Ratings, n.Fights, n.Remarks);
            Sum();
        }
    }

    private void Sum()
    {
        Troubles = [.. Pulls.GroupBy(p => p.Boss).Select(g =>
        {
            int deaths = g.Sum(p => p.Deaths), hurts = g.Sum(p => p.Hurts), overs = g.Sum(p => p.Overs), bad = g.Count(p => Rating(p) == false);
            // per pull, so a fight you did twenty times is not "worse" for that alone
            return new Trouble(g.Last().Name, g.Count(), g.Count(p => p.Won), deaths, hurts, overs, bad, (3f * deaths + hurts + 0.25f * overs + 4 * bad) / g.Count());
        }).Where(t => t.Score > 0).OrderByDescending(t => t.Score)];
        Jobs = [.. Pulls.GroupBy(p => p.Job).Select(g =>
        {
            float n = g.Count(), secs = MathF.Max(1, g.Sum(p => p.Seconds));
            return new JobCard(g.Key, g.Count(), g.Count(p => p.Won), g.Sum(p => p.Deaths) / n, 600 * g.Sum(p => p.Hurts) / secs, g.Sum(p => p.OverSeconds) / secs, g.Count(p => Rating(p) == true), g.Count(p => Rating(p) == false));
        }).OrderByDescending(j => j.Pulls)];
    }

    private static IEnumerable<string> Lines(string path)
    {
        try
        {
            if (!File.Exists(path))
                return [];
            using var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite); // the module may be writing
            using var r = new StreamReader(f);
            return r.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.TrimEnd('\r')).ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    //  0 day  1 fight  2 job  3 zone  4 seconds  5 boss HP left  6 deaths  7 hurt  8 take-overs  9 seconds of them  10 of them hurt  11 why
    // 12 what hurt or killed you: id:hurt:killed:party:name;...
    // 13 (since Guard v7) how often the others in your party died
    // since Guard v8:
    // 14 who fell, in order: seconds:job:1 if you:id:name;...     15 your least HP without dying: share:seconds:id:name
    // 16 other people (not Duty Support) in the party             17 hit where VBM showed nothing: id:hurt you:killed you:hurt others:times Afterimage showed it:name;...
    private static Pull? Parse(string line)
    {
        var f = line.Split('\t');
        var c = CultureInfo.InvariantCulture;
        return f.Length >= 12 && int.TryParse(f[4], c, out var secs) && float.TryParse(f[5], c, out var low) && int.TryParse(f[6], c, out var deaths)
            && int.TryParse(f[7], c, out var hurts) && int.TryParse(f[8], c, out var overs) && int.TryParse(f[9], c, out var overSecs) && int.TryParse(f[10], c, out var overHurt)
            ? new(f[0], f[1], f[2], secs, low, deaths, hurts, overs, overSecs, overHurt, f[11], f.Length >= 13 ? ParseHits(f[12]) : null, f.Length >= 14 && int.TryParse(f[13], c, out var others) ? others : null,
                f.Length >= 15 ? ParseAll(f[14], 5, h => new Fall(int.Parse(h[0], c), h[1], h[2] == "1", uint.Parse(h[3], c), h[4])) : null,
                f.Length >= 16 ? ParseAll(f[15], 4, h => new Scare(float.Parse(h[0], c), int.Parse(h[1], c), h[3]))?.FirstOrDefault() : null,
                f.Length >= 17 && int.TryParse(f[16], c, out var people) ? people : null,
                f.Length >= 18 ? ParseAll(f[17], 6, h => new Miss(uint.Parse(h[0], c), int.Parse(h[1], c), int.Parse(h[2], c), int.Parse(h[3], c), int.Parse(h[4], c), h[5])) : null) : null;
    }

    // "a:b:c;a:b:c"; one damaged entry = nothing is known
    private static List<T>? ParseAll<T>(string text, int fields, Func<string[], T> make)
    {
        try { return [.. text.Split(';', StringSplitOptions.RemoveEmptyEntries).Select(part => part.Split(':', fields)).Select(h => h.Length == fields ? make(h) : throw new FormatException())]; }
        catch (Exception ex) when (ex is FormatException or OverflowException) { return null; }
    }

    private static List<Hit>? ParseHits(string text)
    {
        var res = new List<Hit>();
        foreach (var part in text.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var h = part.Split(':', 5);
            if (h.Length < 5 || !uint.TryParse(h[0], CultureInfo.InvariantCulture, out var id) || !int.TryParse(h[1], CultureInfo.InvariantCulture, out var hurt) || !int.TryParse(h[2], CultureInfo.InvariantCulture, out var killed))
                return null;
            // the game uses several ids for one attack you know by name (Retribute is two, Big Burst is three)
            var same = h[4].Length > 0 ? res.FindIndex(x => x.Name == h[4]) : -1;
            if (same < 0)
                res.Add(new(id, hurt, killed, h[3] == "1", h[4]));
            else
                res[same] = res[same] with { Hurt = res[same].Hurt + hurt, Killed = res[same].Killed + killed, Party = res[same].Hurt >= hurt ? res[same].Party : h[3] == "1" };
        }
        return [.. res.OrderByDescending(x => x.Killed).ThenByDescending(x => x.Hurt)];
    }

    // "D022Kahderyor" -> "Kahderyor", "Ex3Sphene" -> "Sphene (extreme)", "RM02NHoneyBLovely" -> "Honey B Lovely"
    public static string Pretty(string module)
    {
        var m = Prefix().Match(module);
        var rest = m.Success && m.Length < module.Length ? module[m.Length..] : module;
        var name = Words().Replace(rest, " ").Trim();
        return module.StartsWith("Ex", StringComparison.Ordinal) && m.Success ? name + " (extreme)" : m.Value.StartsWith("RM", StringComparison.Ordinal) && m.Value.EndsWith('S') ? name + " (savage)" : name;
    }

    [GeneratedRegex(@"^(RM\d+(?:[NS](?=[A-Z]))?|Ex\d+|[A-Z]\d+[NS](?=[A-Z])|[A-Z]\d+)")]
    private static partial Regex Prefix();
    [GeneratedRegex(@"(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])")]
    private static partial Regex Words();
}
