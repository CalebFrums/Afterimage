// Repairs: where VBM called a spot safe and it was not, and what Afterimage may do about it.
//
// The rule: a correction moves nobody before it has proven itself on fights already played.
//
//   watch   every enemy attack with a cast that lands: who stood inside the shape the game's own files give it, who outside,
//           who was hit, and did VBM show a zone or predict damage there just before
//   prove   Proof.Why: empty = proven. It hits who stands inside, spares who stands outside, VBM did not show it, and it is
//           no knockback, no whole-party hit and not aimed at a player (standing elsewhere is not the answer to those)
//   mend    while a proven attack is being cast and VBM still shows nothing there, Guard adds the zone itself
//   doubt   every later landing counts too, so a correction that turns out wrong takes itself back
//
// What went before ships in Repairs.seed.tsv (measured on recorded pulls); what is seen in game is
// added in %APPDATA%\vbm\afterimage\repairs.tsv, a table anyone can read, the unproven gaps with their reason included.
// Attacks without a cast are only written down: nothing announces them early enough.
using System.Globalization;
using BossMod;

namespace AfterimageBrain;

public static class Repairs
{
    public sealed class Proof
    {
        public uint Action;
        public string Name = "";
        public int Landings, InHit, InSpared, OutHit, OutSpared; // in / out of the shape; closer than 1y to its edge counts for neither
        public int Unshown;   // hit inside while VBM showed nothing there
        public int Drawn;     // ... though VBM did draw this attack, only smaller: its author's choice (Hobbes' Impact covers the platform)
        public int OutZoned;  // outside, and VBM had a zone on that spot: it wants you elsewhere (towers, stacks)
        public int Many;      // landings that hit 60% of the party or more
        public int Thrown;    // hits that push or pull
        public int Aimed;     // landings aimed at a player: not in the numbers above
        public int NoCast;    // landings without a cast: not in the numbers above either
        public int Blind;     // ... and how often one of those took 35%+ of someone's HP on a spot VBM showed nothing on
        public float Share;   // sum of HP shares of the hits inside

        public void Add(Proof o)
        {
            Landings += o.Landings; InHit += o.InHit; InSpared += o.InSpared; OutHit += o.OutHit; OutSpared += o.OutSpared;
            Unshown += o.Unshown; Drawn += o.Drawn; OutZoned += o.OutZoned; Many += o.Many; Thrown += o.Thrown; Aimed += o.Aimed; NoCast += o.NoCast; Blind += o.Blind; Share += o.Share;
            if (Name.Length == 0)
                Name = o.Name;
        }

        public const string Blunt = "no cast to see it coming", TooFew = "not seen often enough yet", Spares = "often spares people inside its shape", Beyond = "also hits outside its shape";
        // "" = proven. The first reason that speaks against it otherwise
        public string Why()
        {
            if (NoCast > Landings)
                return Blunt;
            if (Aimed > Landings)
                return "aimed at a player";
            if (Thrown > 0 && Thrown * 2 >= InHit)
                return "it pushes or pulls, VBM handles those its own way";
            if (Many * 2 > Landings)
                return "hits most of the party wherever they stand";
            if (Unshown * 2 < InHit)
                return "VBM mostly shows it";
            if (Drawn * 2 > Unshown)
                return "VBM draws it its own way";
            if (Landings < 2 || InHit < 3 || OutSpared + OutHit < 3)
                return TooFew;
            if (InSpared > 0.2f * (InHit + InSpared))
                return Spares;
            if (OutHit > 0.05f * (OutHit + OutSpared))
                return Beyond;
            if (OutZoned > 0.2f * (OutHit + OutSpared))
                return "VBM wants people inside it";
            if (Share < 0.1f * InHit)
                return "too weak to matter";
            return "";
        }

        public string Line(string fight, string state) => string.Create(CultureInfo.InvariantCulture,
            $"{fight}\t{Action}\t{Name}\t{Landings}\t{InHit}\t{InSpared}\t{OutHit}\t{OutSpared}\t{Unshown}\t{Drawn}\t{OutZoned}\t{Many}\t{Thrown}\t{Aimed}\t{NoCast}\t{Blind}\t{Share:0.00}\t{state}");

        public static (string Fight, Proof P)? Parse(string line)
        {
            var f = line.Split('\t');
            if (line.StartsWith('#') || f.Length < 17)
                return null;
            var n = new int[13];
            for (var i = 0; i < 13; ++i)
                if (!int.TryParse(f[3 + i], NumberStyles.Integer, CultureInfo.InvariantCulture, out n[i]) || n[i] < 0)
                    return null;
            if (!uint.TryParse(f[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var a) || !float.TryParse(f[16], NumberStyles.Float, CultureInfo.InvariantCulture, out var share) || !float.IsFinite(share))
                return null;
            return (f[0], new() { Action = a, Name = f[2], Landings = n[0], InHit = n[1], InSpared = n[2], OutHit = n[3], OutSpared = n[4], Unshown = n[5], Drawn = n[6], OutZoned = n[7], Many = n[8], Thrown = n[9], Aimed = n[10], NoCast = n[11], Blind = n[12], Share = share });
        }
    }

    public static Proof Copy(Proof p)
    {
        var res = new Proof { Action = p.Action, Name = p.Name };
        res.Add(p);
        return res;
    }

    private static bool Mendable(string why) => why.Length == 0 || why is Proof.TooFew or Proof.Spares or Proof.Beyond or Proof.Blunt;

    public static Func<string, IEnumerable<Proof>>? TestSeed; // testers: only what was known before the replay

    private const string Head = "# Afterimage: attacks that hit people on spots VBM had not marked. Written by Afterimage Guard after every pull; safe to delete (it starts over).\n" +
        "# state: 'corrected' = proven, Guard marks it itself while it is cast; anything else = why it does not (yet). The counts are what was seen in game; the state also counts the older recordings.\n" +
        "# fight\taction\tname\tlandings\tinside+hit\tinside+spared\toutside+hit\toutside+spared\thit where VBM showed nothing\t... of an attack VBM draws smaller\toutside but in a VBM zone\thit most of the party\tpushed\taimed at a player\twithout a cast\thard hits without a cast where VBM showed nothing\tsum of HP shares\tstate\n";

    public static Dictionary<uint, Proof> Load(string fight, string? file, params string[] older) // older = the boss's former names (Names.cs)
    {
        var res = new Dictionary<uint, Proof>();
        void Take(Proof p)
        {
            if (res.TryGetValue(p.Action, out var had))
                had.Add(p);
            else
                res[p.Action] = p;
        }
        foreach (var name in older.Append(fight))
            foreach (var p in Seed(name))
                Take(p);
        try
        {
            if (file != null && File.Exists(file))
                foreach (var l in File.ReadLines(file))
                    if (Proof.Parse(l) is { } x && (x.Fight == fight || older.Contains(x.Fight)))
                        Take(x.P);
        }
        catch { }
        return res;
    }

    private static IEnumerable<Proof> Seed(string fight)
    {
        if (TestSeed != null)
            return TestSeed(fight);
        var res = new List<Proof>();
        try
        {
            using var s = typeof(Repairs).Assembly.GetManifestResourceStream("Repairs.seed.tsv");
            if (s != null)
            {
                using var r = new StreamReader(s);
                while (r.ReadLine() is { } l)
                    if (l.StartsWith(fight + "\t", StringComparison.Ordinal) && Proof.Parse(l) is { } x)
                        res.Add(x.P);
            }
        }
        catch { }
        return res;
    }

    // everything known, the shipped recordings and the file together, for the Afterimage window: "fight, action, name, hits on spots
    // VBM showed nothing on, state" a line; what cannot be mended by standing elsewhere is left out
    public static string Table(string? file)
    {
        var all = new Dictionary<(string, uint), Proof>();
        void Take(string? l)
        {
            if (l == null || Proof.Parse(l) is not { } x)
                return;
            var fight = Names.Newest(x.Fight);
            if (all.TryGetValue((fight, x.P.Action), out var had))
                had.Add(x.P);
            else
                all[(fight, x.P.Action)] = x.P;
        }
        try
        {
            using var s = typeof(Repairs).Assembly.GetManifestResourceStream("Repairs.seed.tsv");
            if (s != null)
            {
                using var r = new StreamReader(s);
                while (r.ReadLine() is { } l)
                    Take(l);
            }
            if (file != null && File.Exists(file))
                foreach (var l in File.ReadLines(file))
                    Take(l);
        }
        catch { }
        var sb = new System.Text.StringBuilder();
        foreach (var ((fight, a), p) in all.OrderByDescending(x => x.Value.Why().Length == 0).ThenByDescending(x => x.Value.Unshown + x.Value.Blind).ThenBy(x => x.Key))
            if (p.Why() is var why && Mendable(why) && p.Unshown + p.Blind > 0 && (p.Blind > 0 || p.Share >= 0.1f * p.InHit)) // a scratch is no gap
                sb.Append(CultureInfo.InvariantCulture, $"{fight}\t{a}\t{p.Name}\t{p.Unshown + p.Blind}\t{(why.Length == 0 ? "corrected" : why)}\n");
        return sb.ToString();
    }

    // adds one pull to the file. 'all' = everything known about this fight, this pull included (for the state)
    public static void Save(string file, string fight, IEnumerable<Proof> pull, IReadOnlyDictionary<uint, Proof> all)
    {
        var rows = new List<(string Fight, Proof P, string State)>();
        if (File.Exists(file))
            foreach (var l in File.ReadLines(file))
                if (Proof.Parse(l) is { } x)
                    rows.Add((x.Fight, x.P, l.Split('\t') is { Length: > 17 } f ? f[17] : ""));
        foreach (var p in pull)
        {
            var known = all.GetValueOrDefault(p.Action) ?? p;
            if (known.Unshown == 0 && known.Blind == 0)
                continue; // VBM shows it, or nobody was ever hit: not a gap
            var i = rows.FindIndex(r => r.Fight == fight && r.P.Action == p.Action);
            if (i < 0)
            {
                i = rows.Count;
                rows.Add((fight, new() { Action = p.Action, Name = p.Name }, ""));
            }
            rows[i].P.Add(p);
            rows[i] = (fight, rows[i].P, known.Why() is { Length: > 0 } no ? no : "corrected");
        }
        rows.Sort((x, y) => (x.State != "corrected", x.Fight, x.P.Action).CompareTo((y.State != "corrected", y.Fight, y.P.Action)));
        var tmp = file + ".tmp";
        File.WriteAllText(tmp, Head + string.Concat(rows.Select(r => r.P.Line(r.Fight, r.State) + "\n")));
        File.Move(tmp, file, true);
    }

    // ---------------------------------------------------------------- the shape of an attack from the game's own files
    // (the same reading as VBM's AIHintsBuilder.GuessShape; null = single target, or nothing certain)
    public static AOEShape? ShapeOf(Lumina.Excel.Sheets.Action data, float hitbox)
    {
        float r = data.EffectRange, w = data.XAxisModifier * 0.5f;
        if (r <= 0)
            return null;
        switch (data.CastType)
        {
            case 2: return new AOEShapeCircle(r);
            case 5: return new AOEShapeCircle(r + hitbox);
            case 3: return Cone(data) is { } a3 ? new AOEShapeCone(r + hitbox, a3) : null;
            case 13: return Cone(data) is { } a13 ? new AOEShapeCone(r, a13) : null;
            case 4: return w > 0 ? new AOEShapeRect(r + hitbox, w) : null;
            case 12: return w > 0 ? new AOEShapeRect(r, w) : null;
            case 11: return w > 0 ? new AOEShapeCross(r, w) : null;
            case 10: return Utils.GuessDonutInner(data, out var inner) && inner is > 0 and var i && i < r ? new AOEShapeDonut(i, r) : null;
            default: return null; // 8 = charges: they end where their target stands
        }
    }

    // the same by id, remembered (Signals and Standin ask every frame)
    private static readonly Dictionary<(uint, float), AOEShape?> _shapes = [];
    private static readonly Dictionary<uint, int> _types = [];
    public static AOEShape? ShapeOfAction(uint action, float hitbox)
    {
        if (_shapes.TryGetValue((action, hitbox), out var s))
            return s;
        if (_shapes.Count > 4000)
            _shapes.Clear();
        return _shapes[(action, hitbox)] = Service.LuminaRow<Lumina.Excel.Sheets.Action>(action) is { CastType: not 1 } data ? ShapeOf(data, hitbox) : null;
    }
    public static int CastTypeOf(uint action)
        => _types.TryGetValue(action, out var t) ? t : _types[action] = Service.LuminaRow<Lumina.Excel.Sheets.Action>(action)?.CastType ?? 1;

    private static Angle? Cone(Lumina.Excel.Sheets.Action data)
    {
        if (data.Omen.ValueNullable is not { RowId: not 0 } omen)
            return null;
        var path = omen.Path.ToString();
        var pos = path.IndexOf("fan", StringComparison.Ordinal);
        return pos >= 0 && pos + 6 <= path.Length && int.TryParse(path.AsSpan(pos + 3, 3), out var deg) && deg is > 0 and <= 360 ? (deg * 0.5f).Degrees() : null;
    }

    // a few points inside a shape, to ask whether VBM shows it
    public static WPos[] Points(AOEShape shape, WPos from, Angle rot)
    {
        WPos P(float forward, float side) => from + rot.ToDirection() * forward + rot.ToDirection().OrthoL() * side;
        switch (shape)
        {
            case AOEShapeCircle c:
                var o = c.Radius * 0.65f;
                return [from, P(o, 0), P(-o, 0), P(0, o), P(0, -o)];
            case AOEShapeDonut d:
                var m = (d.InnerRadius + MathF.Min(d.OuterRadius, d.InnerRadius + 10)) * 0.5f;
                return [P(m, 0), P(-m, 0), P(0, m), P(0, -m)];
            case AOEShapeCross x:
                var l = MathF.Min(x.Length, 30) * 0.5f;
                return [from, P(l, 0), P(-l, 0), P(0, l), P(0, -l)];
            case AOEShapeRect r:
                var len = MathF.Min(r.LengthFront, 40);
                return [P(len * 0.15f, 0), P(len * 0.4f, r.HalfWidth * 0.5f), P(len * 0.4f, -r.HalfWidth * 0.5f), P(len * 0.65f, 0), P(len * 0.85f, 0)];
            case AOEShapeCone k:
                var far = MathF.Min(k.Radius, 30) * 0.6f;
                WPos At(float t) => from + (rot + k.HalfAngle * t).ToDirection() * far;
                return [from + rot.ToDirection() * (far * 0.4f), At(0), At(0.6f), At(-0.6f)];
            default:
                return [from];
        }
    }

    // ---------------------------------------------------------------- one fight
    // counted against one attack in this pull, for the Afterimage window
    public sealed class Slip { public int Hurt, Killed, Others, Shown; public float At = -99; }

    public sealed class Watch(WorldState ws)
    {
        private sealed class Shot { public uint A; public Actor By = null!; public DateTime At; public AOEShape Shape = null!; public bool Aimed, Shown, Drawn; }

        private readonly Dictionary<ulong, Shot> _live = [];
        private readonly (float T, byte Zone, byte Warn)[] _looks = new (float, byte, byte)[4];
        private int _look;
        private float _lookAt = -9;
        public Dictionary<uint, Proof> Known = [];              // earlier fights, and this one
        public readonly Dictionary<uint, Proof> Pull = [];      // this pull only
        public readonly Dictionary<uint, Slip> Slips = [];
        public uint LastMark { get; private set; }
        public readonly List<(AOEShape Shape, WPos From, Angle Rot)> Marks = []; // what Guard marks itself this frame (radar)
        public static Action<uint, Proof, bool, bool, bool, float>? OnLanding;   // testers: action, this landing, you inside, you hit, corrected, HP share

        public void Reset()
        {
            _live.Clear(); Pull.Clear(); Slips.Clear(); Marks.Clear();
            Array.Fill(_looks, (-9f, (byte)0, (byte)0));
            _lookAt = -9;
        }

        private static AOEShape? Shape(uint action, Actor by) => ShapeOfAction(action, by.HitboxRadius);

        public void Started(Actor a, ActorCastInfo ci)
        {
            if (Shape(ci.Action.ID, a) is { } shape)
                _live[a.InstanceID] = new() { A = ci.Action.ID, By = a, At = ws.FutureTime(ci.NPCRemainingTime), Shape = shape, Aimed = ws.Party.FindSlot(ci.TargetID) >= 0 };
        }

        private (WPos From, Angle Rot)? Place(Shot s)
        {
            if (s.By.CastInfo is not { } ci || ci.Action.ID != s.A)
                return null;
            var target = ci.TargetID == s.By.InstanceID ? null : ws.Actors.Find(ci.TargetID);
            return (target?.Position ?? ci.LocXZ, ci.Rotation);
        }

        // Guard, every frame: four looks a second at what VBM shows where everyone stands
        public void Look(AIHints hints, float now)
        {
            if (now - _lookAt is >= 0 and < 0.24f)
                return;
            _lookAt = now;
            byte zone = 0, warn = 0;
            var t = ws.CurrentTime;
            for (var i = 0; i < PartyState.MaxPartySize; ++i)
                if (ws.Party[i] is { IsDead: false } p)
                {
                    foreach (var (sdf, act, _) in hints.ForbiddenZones)
                    {
                        if ((act - t).TotalSeconds >= 2)
                            continue;
                        if (sdf.Distance(p.Position) <= 0)
                        {
                            zone |= (byte)(1 << i);
                            break;
                        }
                    }
                    foreach (var d in hints.PredictedDamage)
                        if (d.Players[i] && (d.Activation - t).TotalSeconds < 2.5)
                        {
                            warn |= (byte)(1 << i);
                            break;
                        }
                }
            foreach (var s in _live.Values)
                if (!s.Aimed && (s.At - t).TotalSeconds is < 1 and > -0.3 && Place(s) is { } at)
                    s.Drawn = Shows(hints, hints.ForbiddenZones.Count, s, at.From, at.Rot);
            _looks[_look] = (now, zone, warn);
            _look = (_look + 1) % _looks.Length;
        }

        // has VBM a zone for this attack itself?
        private static bool Shows(AIHints hints, int count, Shot s, WPos from, Angle rot)
        {
            int seen = 0, n = 0;
            foreach (var p in Points(s.Shape, from, rot))
            {
                ++n;
                for (var i = 0; i < count; ++i)
                    if (Math.Abs((hints.ForbiddenZones[i].activation - s.At).TotalSeconds) < 1.5 && hints.ForbiddenZones[i].shape.Distance(p) <= 0)
                    {
                        ++seen;
                        break;
                    }
            }
            return seen * 2 >= n;
        }

        // standing inside: is there floor to walk out on? (a straight line; an attack over the whole platform is not dodged by walking)
        internal static bool WayOut(AIHints hints, AOEShape shape, WPos from, Angle rot, WPos me)
        {
            if (!shape.Check(me, from, rot))
                return true;
            for (var k = 0; k < 16; ++k)
            {
                var dir = (k * 22.5f).Degrees().ToDirection();
                for (var d = 1; d <= 30; ++d)
                {
                    var p = me + dir * d;
                    if (!hints.PathfindMapBounds.Contains(p - hints.PathfindMapCenter))
                        break;
                    if (!shape.Check(p, from, rot))
                        return true;
                }
            }
            return false;
        }

        // Guard, every frame after Look: marks proven attacks VBM does not show. Returns how many zones it added
        public int Mend(AIHints hints, bool act)
        {
            Marks.Clear();
            if (_live.Count == 0)
                return 0;
            var now = ws.CurrentTime;
            var zones = hints.ForbiddenZones;
            int vbm = zones.Count, added = 0;
            foreach (var (id, s) in _live)
            {
                if ((now - s.At).TotalSeconds > 2)
                {
                    _live.Remove(id); // the cast was broken off
                    continue;
                }
                if (s.Aimed || !act || !Known.TryGetValue(s.A, out var proof) || proof.Why().Length > 0 || Place(s) is not { } at)
                    continue;
                if (Shows(hints, vbm, s, at.From, at.Rot) || ws.Party.Player() is not { } me || !WayOut(hints, s.Shape, at.From, at.Rot, me.Position))
                    continue; // VBM shows it after all, or walking does not help
                hints.AddForbiddenZone(s.Shape, at.From, at.Rot, s.At, s.By.InstanceID);
                Marks.Add((s.Shape, at.From, at.Rot));
                s.Shown = true;
                LastMark = s.A;
                ++added;
            }
            if (added > 0)
                zones.Sort((l, r) => l.activation.CompareTo(r.activation)); // VBM keeps them sorted (AIHints.Normalize)
            return added;
        }

        public void Landed(Actor a, ActorCastEvent ev, float now)
        {
            var id = ev.Action.ID;
            _live.Remove(a.InstanceID, out var shot);
            if (shot != null && shot.A != id)
                shot = null;
            var look = -1;
            for (var i = 0; i < _looks.Length; ++i)
                if (now - _looks[i].T is >= 0.05f and <= 0.9f && (look < 0 || _looks[i].T > _looks[look].T))
                    look = i;
            if (look < 0)
                return; // nobody looked: no Guard in this preset
            Sdf? sdf = null;
            var bare = shot == null;
            var aimed = shot?.Aimed ?? false;
            if (shot != null && Place(shot) is { } at)
                sdf = shot.Shape.GetSdf(at.From, at.Rot);
            else if (shot == null && Service.LuminaRow<Lumina.Excel.Sheets.Action>(id) is { CastType: not 1 } data && ShapeOf(data, a.HitboxRadius) is { } own)
            {
                aimed = data.CastType == 2 && ws.Party.FindSlot(ev.MainTargetID) >= 0;
                sdf = data.CastType == 2 ? own.GetSdf(new(ev.TargetPos.X, ev.TargetPos.Z), default) : own.GetSdf(a.Position, ev.Rotation);
            }
            if (sdf is not { } shape)
                return;
            var one = new Proof { Action = id };
            int alive = 0, hit = 0;
            byte safeHurt = 0;
            bool meIn = false, meHit = false;
            float meShare = 0;
            for (var i = 0; i < PartyState.MaxPartySize; ++i)
            {
                if (ws.Party[i] is not { } p || p.HPMP.MaxHP == 0)
                    continue;
                float dmg = 0;
                bool was = false, pushed = false;
                foreach (var t in ev.Targets)
                    if (t.ID == p.InstanceID)
                        foreach (var e in t.Effects)
                        {
                            if (!e.AtSource && e.Type is ActionEffectType.Damage or ActionEffectType.BlockedDamage or ActionEffectType.ParriedDamage)
                                (dmg, was) = (dmg + e.DamageHealValue, true);
                            pushed |= e.Type is ActionEffectType.Knockback or ActionEffectType.Attract1 or ActionEffectType.Attract2 or ActionEffectType.AttractCustom1 or ActionEffectType.AttractCustom2 or ActionEffectType.AttractCustom3;
                        }
                if (p.IsDead && !was)
                    continue;
                ++alive;
                var share = dmg / p.HPMP.MaxHP;
                bool zone = (_looks[look].Zone >> i & 1) != 0, warn = (_looks[look].Warn >> i & 1) != 0;
                var d = shape.Distance(p.Position);
                if (was)
                {
                    ++hit;
                    if (!zone && !warn && share >= BossMemory.Hurt)
                        safeHurt |= (byte)(1 << i);
                }
                if (i == PartyState.PlayerSlot)
                    (meIn, meHit, meShare) = (d <= 0, was, share);
                if (d <= 0)
                {
                    if (was)
                    {
                        ++one.InHit;
                        one.Share += share;
                        one.Unshown += zone || warn ? 0 : 1;
                        one.Thrown += pushed ? 1 : 0;
                    }
                    else
                        ++one.InSpared;
                }
                else if (d > 1)
                {
                    if (was)
                        ++one.OutHit;
                    else
                        ++one.OutSpared;
                    one.OutZoned += zone ? 1 : 0;
                }
            }
            if (alive == 0)
                return;
            var many = hit >= 0.6f * alive && alive > 2;
            one.Many = many ? 1 : 0;
            one.Drawn = shot is { Drawn: true } ? one.Unshown : 0;
            if (bare || aimed)
                one = new() { Action = id, Aimed = aimed ? 1 : 0, NoCast = bare && !aimed ? 1 : 0, Blind = aimed || many ? 0 : System.Numerics.BitOperations.PopCount(safeHurt) };
            else
                one.Landings = 1;
            Count(Pull, one);
            Count(Known, one);
            if (!many && !aimed && (safeHurt != 0 || shot is { Shown: true }))
            {
                if (!Slips.TryGetValue(id, out var s))
                    Slips[id] = s = new();
                if ((safeHurt & 1) != 0)
                    (s.Hurt, s.At) = (s.Hurt + 1, now);
                s.Others += System.Numerics.BitOperations.PopCount((uint)safeHurt & ~1u);
                s.Shown += shot is { Shown: true } ? 1 : 0;
            }
            OnLanding?.Invoke(id, one, meIn, meHit, shot is { Shown: true }, meShare);
        }

        // you fell, and this was the hardest hit just before
        public void Killed(uint action, float now)
        {
            if (Slips.TryGetValue(action, out var s) && now - s.At is >= 0 and <= Lessons.KillWindow)
                ++s.Killed;
        }

        private static void Count(Dictionary<uint, Proof> to, Proof one)
        {
            if (!to.TryGetValue(one.Action, out var p))
                to[one.Action] = p = new() { Action = one.Action };
            p.Add(one);
        }
    }
}
