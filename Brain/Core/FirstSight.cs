// FirstSight: what an attack is, before it has ever hit anyone here.
//
// What is learned from landings needs a few of them, and learns nothing from an attack everyone always handles alike. Two signs in
// the game's own files held up on every recording:
//
//   Fades   the game draws its falling-impact marker for it (omen gl_shipimpact*): it hurts less the further away you are.
//           49 attacks of 49 bosses carry it; until landings here say better, stay out of the nearest 24 yalms
//   Hides   an attack one can hide from. Its row in the game's own table gives it away (cast type 6, or one unnamed column that
//           is off for them and on for 98% of the attacks on the whole room), or VBM's or cactbot's authors say so. WHERE to hide
//           is read from the others: most of them stand behind one kind of object seconds before it lands
//
// Tried and left out: ordinary floor warnings VBM does not show (its authors leave them out on purpose: two of three people inside
// were not hit), following the crowd on ordinary attacks, moving away because the others do, cactbot's other advice.
using System.Collections.Concurrent;
using System.Reflection;
using BossMod;

namespace AfterimageBrain;

public static class FirstSight
{
    [Flags] public enum Sign : byte { None = 0, Fades = 1, Hides = 2 }

    public const float Ring = 24;     // how far an attack that fades is taken to hurt badly
    public const float Enough = 0.6f; // this share of the others behind one kind of object: that is where to hide
    public static float Need(int others) => others < 5 ? 1 : Enough; // two of three is chance, in a party of four it takes all of them
    public const float Half = 2, Behind = 0.5f, Reach = 10; // the strip behind an object

    private static readonly ConcurrentDictionary<uint, Sign> _signs = [];
    public static Func<uint, Sign?>? Test; // testers
    public static bool Off;                // testers: as before v13

    public static Sign Of(uint action)
    {
        if (Off)
            return Sign.None;
        if (Test?.Invoke(action) is { } t)
            return t;
        if (_signs.TryGetValue(action, out var s))
            return s;
        try { return _signs[action] = Read(action); }
        catch { return Sign.None; } // the game's table cannot be read right now
    }
    public static bool Fades(uint action) => (Of(action) & Sign.Fades) != 0;
    public static bool Hides(uint action) => (Of(action) & Sign.Hides) != 0;

    private static Sign Read(uint action)
    {
        if (Service.LuminaRow<Lumina.Excel.Sheets.Action>(action) is not { } row)
            return Sign.None;
        var omen = row.Omen.ValueNullable is { RowId: not 0 } o ? o.Path.ToString() : "";
        var res = Sign.None;
        if (omen.StartsWith("gl_shipimpact", StringComparison.Ordinal))
            res |= Sign.Fades;
        if (row.EffectRange >= Measured.Room && (row.CastType == 6 || row.CastType == 2 && Column is { } c && Bit(c, row) == false || _listed.Contains(action)))
            res |= Sign.Hides;
        return res;
    }

    // hide-behind attacks by VBM's and BossMod Reborn's modules and cactbot's triggers (Apache-2.0, numbers only) that the table does not give away
    private static readonly HashSet<uint> _listed = [667, 1074, 1384, 1390, 3103, 5658, 5922, 14710, 14756, 23586, 25680, 27836];

    // ---- the unnamed column. A later game version may move it, so it is looked for by what it says about attacks that are known
    private static readonly uint[] _hide = [6492, 6493, 6744, 12689, 16627, 18482, 20194, 23588, 24077, 25702, 29599, 30283, 31364, 42285, 43330];
    private static readonly uint[] _room = [1884, 8086, 12649, 15716, 18428, 20235, 22642, 25685, 27687, 30284, 32266, 35575, 37161, 39777, 41809, 43672, 45489, 47386, 50049];
    private static readonly Lazy<PropertyInfo?> _column = new(Find);
    public static PropertyInfo? Column => _column.Value;
    public static void Warm() => Task.Run(() => Service.PluginLog.Information($"[Afterimage] first sight: the column that tells hiding places is {Column?.Name ?? "not found, cast type 6 and the list only"}"));
    private static bool? Bit(PropertyInfo p, object row)
    {
        try { return p.GetValue(row) as bool?; }
        catch { return null; }
    }
    private static PropertyInfo? Find()
    {
        try
        {
            object[] Rows(uint[] ids) => [.. ids.Select(i => Service.LuminaRow<Lumina.Excel.Sheets.Action>(i)).Where(r => r != null).Select(r => (object)r!.Value)];
            object[] hide = Rows(_hide), room = Rows(_room);
            if (hide.Length < 10 || room.Length < 10)
                return null;
            foreach (var p in typeof(Lumina.Excel.Sheets.Action).GetProperties())
                if (p.PropertyType == typeof(bool) && hide.All(r => Bit(p, r) == false) && room.All(r => Bit(p, r) == true))
                    return p;
        }
        catch { }
        return null;
    }

    // ---- where the others hide
    public readonly record struct Spot(uint Oid, float Share, int Behind, int All);

    // the kind of object most of them stand behind, seen from the attack; things = (kind, place), at most a dozen of a kind
    public static Spot Crowd(float x, float z, IReadOnlyList<(float X, float Z)> others, IReadOnlyList<Measured.Thing> things)
    {
        var best = new Spot(0, 0, 0, others.Count);
        if (others.Count < 3)
            return best;
        for (var i = 0; i < things.Count; ++i)
        {
            var oid = things[i].Oid;
            var before = false;
            for (var k = 0; k < i && !before; ++k)
                before = things[k].Oid == oid;
            if (before)
                continue;
            var n = 0;
            foreach (var (px, pz) in others)
                for (var k = i; k < things.Count; ++k)
                    if (things[k].Oid == oid && Shaded(x, z, things[k].X, things[k].Z, px, pz))
                    {
                        ++n;
                        break;
                    }
            if (n > best.Behind)
                best = new(oid, n / (float)others.Count, n, others.Count);
        }
        return best;
    }

    public static bool Shaded(float x, float z, float tx, float tz, float px, float pz)
    {
        float ux = tx - x, uz = tz - z;
        var len = MathF.Sqrt(ux * ux + uz * uz);
        if (len < 2)
            return false;
        (ux, uz) = (ux / len, uz / len);
        float vx = px - x, vz = pz - z;
        var past = vx * ux + vz * uz - len;
        return past is >= -0.5f and <= Reach && MathF.Abs(vx * uz - vz * ux) <= Half;
    }

    // ---- what everyone always does about it, though nobody ever got hurt: from earlier landings
    // Hides: the same kind of object had most of them behind it, two times or more, and nobody behind it was struck
    public static Measured.Shade? Habit(IReadOnlyList<Measured.Landing> rows)
    {
        if (rows.Count < 2 || !Hides(rows[^1].Action))
            return null;
        var votes = new Dictionary<uint, (int Times, int Saved, int Lost, float Near)>();
        foreach (var l in rows)
        {
            var c = Crowd(l.X, l.Z, [.. l.Who.Select(w => (w.X, w.Z))], l.Things);
            if (c.Share < Need(l.Who.Count))
                continue;
            var v = votes.TryGetValue(c.Oid, out var had) ? had : (0, 0, 0, 99f);
            foreach (var w in l.Who)
                foreach (var t in l.Things)
                    if (t.Oid == c.Oid && Shaded(l.X, l.Z, t.X, t.Z, w.X, w.Z))
                    {
                        if (l.Struck(w)) ++v.Item3;
                        else ++v.Item2;
                        v.Item4 = MathF.Min(v.Item4, MathF.Sqrt((t.X - l.X) * (t.X - l.X) + (t.Z - l.Z) * (t.Z - l.Z)));
                        break;
                    }
            votes[c.Oid] = (v.Item1 + 1, v.Item2, v.Item3, v.Item4);
        }
        foreach (var (oid, v) in votes)
            if (v.Times >= 2 && v.Times * 4 >= rows.Count * 3 && v.Lost * 10 <= v.Saved)
                return new(oid, Half, Behind, MathF.Max(0, v.Near - 1), v.Saved, v.Lost);
        return null;
    }

    // Fades: from where on was nobody hurt badly? Ring while nothing is known, less as soon as people were fine closer by, more
    // when they were not. 0 = no need to move
    public static float RingOf(IReadOnlyList<Measured.Landing> rows)
    {
        var hits = new List<(float D, float S)>();
        var pushed = 0;
        foreach (var l in rows)
        {
            pushed += l.Pushes ? 1 : 0;
            foreach (var s in l.Who)
                if (l.Silent ? s.Fell : s.Hit)
                    hits.Add((MathF.Sqrt((s.X - l.X) * (s.X - l.X) + (s.Z - l.Z) * (s.Z - l.Z)), l.Silent ? 1 : s.Share));
        }
        if (pushed * 2 > rows.Count)
            return 0; // VBM handles those its own way
        var n = hits.Count;
        if (n < 3)
            return Ring;
        hits.Sort();
        var away = hits.Skip(n - Math.Max(3, n / 3)).Select(h => h.S).Order().ToList();
        var calm = MathF.Max(1.8f * away[away.Count / 2], 0.25f);
        int odd = 0, allow = n / 25;
        for (var i = n - 1; i >= 0; --i)
            if (hits[i].S > calm && ++odd > allow)
                return n - 1 - i < 3 ? MathF.Max(Ring, hits[i].D + 1) is var r && r <= 35 ? r : Ring : hits[i].D + 1 is var d && d <= 35 ? d : 0;
        // nobody was hurt much, so where the closest of them stood is far enough
        return hits[0].D < 5 ? 0 : MathF.Min(Ring, hits[0].D);
    }
}
