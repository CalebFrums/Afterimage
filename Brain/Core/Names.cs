// Every name a boss has gone by. What Afterimage learns is filed under the name of the boss's module, and that name can change: VBM finishes
// an unfinished module (A22Belias -> A22BeliasTheGigas), an author renames one, a boss without a module gets one.
// The number of the enemy (OID) stays, so this keeps "OID, name" for every module there is; whoever loads what was learned asks here for
// the older names too. Nothing is moved or renamed on disk: old files stay where they are and are read along.
//   shipped: Core\Names.seed.tsv (bosses with two names when it was made)     live: %APPDATA%\vbm\afterimage\names.tsv (only grows)
using System.Globalization;
using System.IO;
using BossMod;

namespace AfterimageBrain;

public static class Names
{
    private const string Head = "# Afterimage: every name the module of a boss has had, oldest first, so that what was learned under an old name is found again. " +
        "Written by Afterimage Guard; safe to delete (names from before are then forgotten).\n# enemy id\tname\n";

    private sealed record Maps(Dictionary<string, string[]> Older, Dictionary<string, string> Newest);
    private static Maps _maps = new([], []);
    private static readonly object _lock = new();
    private static int _seen; // what the last look saw, so the same thing is not worked out twice
    private static string? _file;

    public static bool Looked => _seen != 0;

    // the older names of this fight's boss, oldest first; empty = none, or two bosses share a name and one cannot tell whose is whose
    public static string[] Older(string fight) => _maps.Older.TryGetValue(fight, out var o) ? o : [];

    // what this fight is called today
    public static string Newest(string fight) => _maps.Newest.GetValueOrDefault(fight, fight);

    // the modules VBM knows now; to be called on the game's thread, the rest can happen next to it
    public static KeyValuePair<uint, BossModuleRegistry.Info>[] Registered() => [.. BossModuleRegistry.RegisteredModules];

    public static void Look(string? file, KeyValuePair<uint, BossModuleRegistry.Info>[] registered, uint alone = 0, string key = "")
        => Look(file, [.. registered.Select(r => (r.Key, r.Value.ModuleType.Name))], alone, key);

    // 'alone' = the enemy of a fight without a module and the name such a fight goes by
    public static void Look(string? file, List<(uint Oid, string Name)> registered, uint alone, string key)
    {
        lock (_lock)
        {
            var hash = new HashCode();
            foreach (var (oid, name) in registered)
            {
                hash.Add(oid);
                hash.Add(name);
            }
            hash.Add(alone);
            hash.Add(key);
            if (hash.ToHashCode() is var h && h == _seen && file == _file)
                return;

            var rows = new List<(uint Oid, string Name)>();
            var had = new HashSet<(uint, string)>();
            void Take(uint oid, string name)
            {
                if (oid != 0 && name.Length > 0 && had.Add((oid, name)))
                    rows.Add((oid, name));
            }
            foreach (var (oid, name) in Seed())
                Take(oid, name);
            var kept = new HashSet<(uint, string)>();
            var there = false;
            try
            {
                if (file != null && File.Exists(file))
                {
                    there = true;
                    foreach (var l in File.ReadLines(file))
                        if (Parse(l) is { } x)
                        {
                            kept.Add(x);
                            Take(x.Oid, x.Name);
                        }
                }
            }
            catch { }
            var now = new Dictionary<uint, string>();
            foreach (var (oid, name) in registered)
            {
                now[oid] = name;
                Take(oid, name);
            }
            if (alone != 0 && key.Length > 0)
            {
                now.TryAdd(alone, key);
                Take(alone, key);
            }
            _maps = Work(rows, now);
            (_seen, _file) = (h, file);

            try
            {
                if (file != null && rows.Exists(r => !kept.Contains(r)))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                    File.AppendAllText(file, (there ? "" : Head) + string.Concat(rows.Where(r => !kept.Contains(r)).Select(r => string.Create(CultureInfo.InvariantCulture, $"{r.Oid:X}\t{r.Name}\n"))));
                }
            }
            catch { } // the next look tries again only when something changed: what is known now still counts
        }
    }

    private static Maps Work(List<(uint Oid, string Name)> rows, Dictionary<uint, string> now)
    {
        var owners = rows.GroupBy(r => r.Name).ToDictionary(g => g.Key, g => g.Count());
        var res = new Maps([], []);
        foreach (var g in rows.GroupBy(r => r.Oid))
        {
            var newest = now.GetValueOrDefault(g.Key) ?? g.Last().Name;
            if (owners[newest] > 1)
                continue; // a name for several enemies: their files are one already
            string[] older = [.. g.Select(r => r.Name).Where(n => n != newest && owners[n] == 1)];
            if (older.Length == 0)
                continue;
            res.Older[newest] = older;
            foreach (var n in older)
                res.Newest[n] = newest;
        }
        return res;
    }

    private static (uint Oid, string Name)? Parse(string line)
        => line.Split('\t') is { Length: 2 } f && uint.TryParse(f[0], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var oid) && f[1].Trim() is { Length: > 0 } name ? (oid, name) : null;

    public static Func<IEnumerable<(uint, string)>>? TestSeed; // testers
    private static List<(uint Oid, string Name)> Seed()
    {
        if (TestSeed != null)
            return [.. TestSeed()];
        var res = new List<(uint, string)>();
        try
        {
            using var s = typeof(Names).Assembly.GetManifestResourceStream("Names.seed.tsv");
            if (s != null)
            {
                using var r = new StreamReader(s);
                while (r.ReadLine() is { } l)
                    if (Parse(l) is { } x)
                        res.Add(x);
            }
        }
        catch { }
        return res;
    }
}
