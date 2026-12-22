// Signals: what announces an attack that has no cast bar? Learned from our own earlier pulls of the same boss.
//
// VBM and the game's files can show an attack
// once it has a cast bar; what comes without one is only known to somebody who has seen it before.
//
//   record   every sign the game gives in a fight (casts, landings, enemies appearing, animation states, markers, tethers, floor
//            effects) and every attack that lands: where, and who was hit
//   learn    sign X was followed by attack A after d seconds, nearly every time. Two kinds:
//              own   the enemy that gave the sign is the one that attacks: it goes off where that enemy stands
//              any   anyone's sign; the places count when they were the same after every such sign
//   expect   the sign is seen again: the attack is due in d seconds. What it does (party, tank, a place) comes from the landings
//
// Files: %APPDATA%\vbm\afterimage\fights\signs\<fight>.sig, one deflated block a pull (the format of BossMemory.Files), safe to delete.
using System.Globalization;
using System.IO.Compression;
using System.Text;
using BossMod;

namespace AfterimageBrain;

public static class Signals
{
    public const float Soonest = 1.5f, Latest = 15, Steady = 0.4f; // seconds from sign to attack, and how even it has to be
    public const int Keep = 8;                                     // earlier pulls learned from
    private const float Often = 0.8f;                              // share of the signs that have to be followed by it
    private const int Best = 3;                                    // signs kept for one attack

    // K: S cast started, L landed, N appeared, E animation state, I marker, T tether, M floor effect
    public readonly record struct Key(char K, uint A, uint B);
    public readonly record struct Sig(float T, Key Key, int Who);
    // one landing. Moved = the enemy walked or turned in the last moments before it: where it stood says nothing. Mask = slots hit; In/Out = people inside / outside the shape of the game's files; Target = slot it was aimed at or -1
    public readonly record struct Land(float T, uint A, int Who, float X, float Z, float Rot, bool AtActor, int Target, bool Tank, byte Mask, byte Alive, byte InHit, byte InSpared, byte OutHit, float Share, bool Thrown, bool Cast, bool Moved);

    // ---------------------------------------------------------------- one pull
    public sealed class Take
    {
        public string Day = "";
        public float End;
        public readonly List<Sig> Sigs = [];
        public readonly List<Land> Lands = [];

        public string Save()
        {
            var c = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.Append(c, $"R\t{Day}\t{End:0.0}\n");
            foreach (var s in Sigs)
                sb.Append(c, $"{s.Key.K}\t{s.T:0.0#}\t{s.Key.A}\t{s.Key.B}\t{s.Who}\n");
            foreach (var l in Lands)
                sb.Append(c, $"+\t{l.T:0.0#}\t{l.A}\t{l.Who}\t{l.X:0.0}\t{l.Z:0.0}\t{l.Rot:0}\t{(l.AtActor ? 1 : 0) | (l.Tank ? 2 : 0) | (l.Thrown ? 4 : 0) | (l.Cast ? 8 : 0) | (l.Moved ? 16 : 0)}\t{l.Target}\t{l.Mask}\t{l.Alive}\t{l.InHit}\t{l.InSpared}\t{l.OutHit}\t{l.Share:0.##}\n");
            return sb.ToString();
        }

        public static Take? Load(string text)
        {
            var c = CultureInfo.InvariantCulture;
            Take? t = null;
            try
            {
                foreach (var line in text.Split('\n'))
                {
                    var f = line.Split('\t');
                    if (f[0] == "R" && f.Length >= 3)
                        t = new() { Day = f[1], End = float.Parse(f[2], c) };
                    else if (t == null || f[0].Length != 1)
                        continue;
                    else if (f[0] == "+" && f.Length >= 15)
                    {
                        var b = int.Parse(f[7], c);
                        t.Lands.Add(new(float.Parse(f[1], c), uint.Parse(f[2], c), int.Parse(f[3], c), float.Parse(f[4], c), float.Parse(f[5], c), float.Parse(f[6], c), (b & 1) != 0, int.Parse(f[8], c), (b & 2) != 0,
                            byte.Parse(f[9], c), byte.Parse(f[10], c), byte.Parse(f[11], c), byte.Parse(f[12], c), byte.Parse(f[13], c), float.Parse(f[14], c), (b & 4) != 0, (b & 8) != 0, (b & 16) != 0));
                    }
                    else if (f.Length >= 5 && f[0] != "+")
                        t.Sigs.Add(new(float.Parse(f[1], c), new(f[0][0], uint.Parse(f[2], c), uint.Parse(f[3], c)), int.Parse(f[4], c)));
                }
            }
            catch (FormatException) { return null; }
            catch (OverflowException) { return null; }
            return t;
        }
    }

    // ---------------------------------------------------------------- what an attack does, from its landings
    public sealed class Tally
    {
        public int Volleys, Party, Hurt, OnTank, Aimed, InHit, InSpared, OutHit, Thrown;
        public float Share; // sum over the volleys: of max HP, for the one it hit hardest
        public void Add(Tally o)
        {
            Volleys += o.Volleys; Party += o.Party; Hurt += o.Hurt; OnTank += o.OnTank; Aimed += o.Aimed;
            InHit += o.InHit; InSpared += o.InSpared; OutHit += o.OutHit; Thrown += o.Thrown; Share += o.Share;
        }
        public bool Harmless => Volleys > 0 && Hurt == 0;
        public bool HitsParty => Hurt > 0 && Party * 2 >= Hurt;
        public bool HitsTank => Aimed > 0 && OnTank >= 0.8f * Volleys;
        // worth a warning: it hurts nearly every time, and then nearly always the party (or the tank). An attack that mostly
        // hurt nobody, or once this many and once that, was a false alarm 9 times in 10
        public bool Warns => Hurt >= 0.9f * Volleys && (HitsTank && !HitsParty || Party >= 0.9f * Hurt);
        public float Size => Hurt > 0 ? Share / Hurt : 0;
        public bool HitsPlace => Aimed * 2 <= Volleys && !HitsParty;
        // the shape holds: people inside are hit, people outside are not, and it does not throw them about
        public bool Exact(int least) => InHit >= least && InSpared <= 0.25f * (InHit + InSpared) && OutHit <= 0.2f * (InHit + OutHit) && Thrown * 2 <= Math.Max(1, Hurt);
        public bool Wrong => InHit + InSpared >= 3 && !Exact(0);
    }

    // landings of one attack within a second are one volley. Fed one by one while a pull runs, or all at once
    public sealed class Counter(Dictionary<uint, Tally> to)
    {
        private readonly Dictionary<uint, (float T, int Mask, int Alive, Tally One)> _open = [];
        private readonly List<uint> _done = [];

        public void Add(in Land l)
        {
            var had = _open.TryGetValue(l.A, out var v);
            if (had && l.T - v.T > 1)
            {
                Close(l.A, v);
                had = false;
            }
            var one = had ? v.One : new();
            one.InHit += l.InHit; one.InSpared += l.InSpared; one.OutHit += l.OutHit;
            one.Aimed += l.Target >= 0 ? 1 : 0; one.OnTank += l.Tank ? 1 : 0; one.Thrown += l.Thrown ? 1 : 0;
            one.Share = MathF.Max(one.Share, l.Share);
            _open[l.A] = had ? (v.T, v.Mask | l.Mask, Math.Max(v.Alive, l.Alive), one) : (l.T, l.Mask, l.Alive, one);
        }

        // everything older than a second is over
        public void Flush(float now)
        {
            _done.Clear();
            foreach (var (a, v) in _open)
                if (now - v.T > 1)
                {
                    Close(a, v);
                    _done.Add(a);
                }
            foreach (var a in _done)
                _open.Remove(a);
        }

        private void Close(uint a, (float T, int Mask, int Alive, Tally One) v)
        {
            v.One.Volleys = 1;
            v.One.Hurt = v.Mask != 0 ? 1 : 0;
            v.One.Party = v.Alive >= 3 && System.Numerics.BitOperations.PopCount((uint)v.Mask) >= 0.6f * v.Alive ? 1 : 0;
            v.One.Aimed = v.One.Aimed > 0 ? 1 : 0;
            v.One.OnTank = v.One.OnTank > 0 ? 1 : 0;
            v.One.Thrown = v.One.Thrown > 0 ? 1 : 0;
            if (!to.TryGetValue(a, out var had))
                to[a] = had = new();
            had.Add(v.One);
        }
    }

    public static void Count(Dictionary<uint, Tally> to, IEnumerable<Land> lands)
    {
        var c = new Counter(to);
        foreach (var l in lands)
            c.Add(l);
        c.Flush(float.MaxValue);
    }

    // ---------------------------------------------------------------- what follows what
    public sealed class Rule
    {
        public uint Action;
        public float Delay;
        public int Seen;                                            // how often it came true
        public List<(float X, float Z, float Rot)> Places = [];     // "any" only: where it went off every time
    }

    public sealed class Rules
    {
        public readonly Dictionary<Key, List<Rule>> Own = [], Any = [];
        public readonly Dictionary<uint, Tally> Acts = [];
        public int Pulls, Count;
    }

    private static bool Alike((float X, float Z, float Rot) a, (float X, float Z, float Rot) b)
        => MathF.Abs(a.X - b.X) < 1.2f && MathF.Abs(a.Z - b.Z) < 1.2f && MathF.Abs(MathF.IEEERemainder(a.Rot - b.Rot, 360)) < 6;

    // least = how often a sign must have come true (2 while learning from the running pull alone)
    public static Rules Learn(IReadOnlyList<Take> past, int least = 1)
    {
        var res = new Rules { Pulls = past.Count };
        foreach (var p in past)
            Count(res.Acts, p.Lands);
        Follow(past, true, least, res.Own);
        Follow(past, false, least, res.Any);
        res.Count = res.Own.Values.Sum(l => l.Count) + res.Any.Values.Sum(l => l.Count);
        return res;
    }

    private static void Follow(IReadOnlyList<Take> past, bool own, int least, Dictionary<Key, List<Rule>> to)
    {
        var seen = new Dictionary<Key, List<float>>(); // seconds left in the pull after each sign: too few, and it says nothing
        var after = new Dictionary<(Key, uint), List<(float D, List<(float, float, float)>? At)>>();
        var last = new Dictionary<Key, float>();
        var first = new Dictionary<uint, float>();
        foreach (var p in past)
        {
            var lands = new Dictionary<int, List<Land>>();
            foreach (var l in p.Lands)
                if (!l.Cast && (!own || l.AtActor && !l.Moved))
                {
                    if (!lands.TryGetValue(own ? l.Who : 0, out var list))
                        lands[own ? l.Who : 0] = list = [];
                    list.Add(l);
                }
            last.Clear();
            foreach (var s in p.Sigs)
            {
                if (s.T > p.End - Soonest)
                    continue;
                if (!own)
                {
                    if (last.TryGetValue(s.Key, out var t) && s.T - t < 1)
                        continue; // many at once are one sign
                    last[s.Key] = s.T;
                }
                if (!seen.TryGetValue(s.Key, out var left))
                    seen[s.Key] = left = [];
                left.Add(p.End - s.T);
                if (!lands.TryGetValue(own ? s.Who : 0, out var list))
                    continue;
                int lo = 0, hi = list.Count;
                while (lo < hi)
                {
                    var mid = (lo + hi) / 2;
                    if (list[mid].T < s.T + Soonest) lo = mid + 1; else hi = mid;
                }
                first.Clear();
                for (var i = lo; i < list.Count && list[i].T <= s.T + Latest; ++i)
                {
                    var l = list[i];
                    if (!first.TryGetValue(l.A, out var t0))
                    {
                        first[l.A] = l.T;
                        if (!after.TryGetValue((s.Key, l.A), out var d))
                            after[(s.Key, l.A)] = d = [];
                        d.Add((l.T - s.T, own ? null : []));
                        t0 = l.T;
                    }
                    if (!own && l.Target < 0 && l.T - t0 < 0.5f)
                        after[(s.Key, l.A)][^1].At!.Add((l.X, l.Z, l.Rot));
                }
            }
        }
        var best = new Dictionary<uint, List<(float Score, float Far, Key K, Rule R)>>();
        foreach (var ((k, a), d) in after)
        {
            var sorted = d.Select(x => x.D).Order().ToList();
            var mid = sorted[sorted.Count / 2];
            var ok = d.Where(x => MathF.Abs(x.D - mid) <= Steady).ToList();
            var chances = 0;
            foreach (var left in seen[k])
                if (left > mid + Steady)
                    ++chances;
            var rate = MathF.Min(1, ok.Count / (float)Math.Max(1, chances));
            if (rate < Often || ok.Count < least)
                continue;
            var r = new Rule { Action = a, Delay = mid, Seen = ok.Count };
            if (!own)
                foreach (var at in ok[0].At!)
                    if (!r.Places.Exists(q => Alike(q, at)) && ok.TrueForAll(x => x.At!.Exists(q => Alike(q, at))))
                        r.Places.Add(at);
            if (!best.TryGetValue(a, out var l))
                best[a] = l = [];
            l.Add((rate * ok.Count / (ok.Count + 0.5f), MathF.Abs(mid - 4), k, r));
        }
        foreach (var l in best.Values)
        {
            // for a place the best three signs that name one, for the moment the best three at all
            var order = l.OrderByDescending(x => x.Score).ThenBy(x => x.Far).ThenBy(x => x.K.K).ThenBy(x => x.K.A).ThenBy(x => x.K.B).ToList();
            foreach (var x in order.Take(Best).Union(own ? [] : order.Where(x => x.R.Places.Count > 0).Take(Best)))
            {
                if (!to.TryGetValue(x.K, out var rules))
                    to[x.K] = rules = [];
                rules.Add(x.R);
            }
        }
    }

    // ---------------------------------------------------------------- files: [int length][deflated text] ..., like BossMemory.Files
    public static class Files
    {
        private const int MaxBlock = 4 << 20;
        public static string PathOf(string dir, string fight) => Path.Combine(dir, string.Concat(fight.Where(ch => char.IsAsciiLetterOrDigit(ch) || ch == '_')) + ".sig");

        private static List<(long At, int Len)> Blocks(FileStream f)
        {
            var res = new List<(long, int)>();
            Span<byte> n = stackalloc byte[4];
            for (long at = 0; at + 4 <= f.Length;)
            {
                f.Seek(at, SeekOrigin.Begin);
                f.ReadExactly(n);
                var len = BitConverter.ToInt32(n);
                if (len is <= 0 or > MaxBlock || at + 4 + len > f.Length)
                    break;
                res.Add((at + 4, len));
                at += 4 + len;
            }
            return res;
        }

        // appends; a file with more than three times the pulls we learn from is cut back to the newest ones
        public static void Append(string path, Take t)
        {
            using var ms = new MemoryStream();
            using (var z = new DeflateStream(ms, CompressionLevel.SmallestSize, true))
                z.Write(Encoding.ASCII.GetBytes(t.Save()));
            using var f = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read);
            var blocks = Blocks(f);
            var end = blocks.Count > 0 ? blocks[^1].At + blocks[^1].Len : 0; // a block cut off by a crash would hide what comes after it
            if (blocks.Count >= 3 * Keep)
            {
                var from = blocks[^(Keep - 1)].At - 4;
                var rest = new byte[end - from];
                f.Seek(from, SeekOrigin.Begin);
                f.ReadExactly(rest);
                f.Seek(0, SeekOrigin.Begin);
                f.Write(rest);
                end = rest.Length;
            }
            f.SetLength(end);
            f.Seek(0, SeekOrigin.End);
            f.Write(BitConverter.GetBytes((int)ms.Length));
            ms.WriteTo(f);
        }

        public static List<Take> Read(string path, int last)
        {
            var res = new List<Take>();
            if (!File.Exists(path))
                return res;
            using var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var blocks = Blocks(f);
            foreach (var (at, len) in blocks.Skip(Math.Max(0, blocks.Count - last)))
            {
                var buf = new byte[len];
                f.Seek(at, SeekOrigin.Begin);
                f.ReadExactly(buf);
                try
                {
                    using var z = new DeflateStream(new MemoryStream(buf), CompressionMode.Decompress);
                    using var r = new StreamReader(z, Encoding.ASCII);
                    if (Take.Load(r.ReadToEnd()) is { } t)
                        res.Add(t);
                }
                catch (InvalidDataException) { } // one damaged pull is skipped
            }
            return res;
        }
    }

    // ---------------------------------------------------------------- one world: records, and expects
    public sealed class Due
    {
        public uint A;
        public DateTime At;
        public Actor? By;                   // "own": goes off where this one stands
        public Rule Rule = null!;
        public AOEShape? Shape;
        public Tally? What;
        public bool Marked;                 // we drew it, VBM did not
    }

    public sealed class Watch : IDisposable
    {
        private readonly WorldState _ws;
        private readonly EventSubscriptions _subs;
        private readonly Dictionary<ulong, int> _who = [];
        private readonly Dictionary<ulong, (uint A, DateTime At)> _began = [];
        private readonly Dictionary<(uint, int), float> _landed = [];
        private readonly Dictionary<Key, float> _seen = [];
        private readonly Dictionary<ulong, (WPos P, float Rot, DateTime Walked, DateTime Turned)> _stood = [];
        private DateTime _start, _looked;
        private Counter _count = new([]);
        public Rules Known = new();
        public Take? Cur { get; private set; }
        public readonly Dictionary<uint, Tally> Mine = [];  // this pull's own landings
        public readonly List<Due> Dues = [];
        public float Now => (float)(_ws.CurrentTime - _start).TotalSeconds;

        public Watch(WorldState ws)
        {
            _ws = ws;
            _subs = new(
                ws.Actors.CastStarted.Subscribe(a =>
                {
                    if (Foe(a) && a.CastInfo is { } ci && ci.Action.Type == ActionType.Spell)
                    {
                        _began[a.InstanceID] = (ci.Action.ID, _ws.CurrentTime);
                        Sign(new('S', ci.Action.ID, 0), a);
                    }
                }),
                ws.Actors.CastEvent.Subscribe(Landed),
                ws.FrameStarted.Subscribe(_ => Stand()),
                ws.Actors.Added.Subscribe(a => { if (Thing(a)) Sign(new('N', a.OID, 0), a); }),
                ws.Actors.Removed.Subscribe(a => { _who.Remove(a.InstanceID); _began.Remove(a.InstanceID); _stood.Remove(a.InstanceID); }),
                ws.Actors.IconAppeared.Subscribe((a, icon, _) => Sign(new('I', icon, 0), a)),
                ws.Actors.Tethered.Subscribe(a => Sign(new('T', a.Tether.ID, 0), a)),
                ws.Actors.TimelineStateChanged.Subscribe((a, s1, s2) => { if (Thing(a)) Sign(new('E', a.OID, (uint)s1 << 16 | s2), a); }),
                ws.MapEffect.Subscribe(e => Sign(new('M', e.Index, e.State), null)));
        }

        public void Dispose() => _subs.Dispose();

        private static bool Foe(Actor a) => !a.IsAlly && a.Type is ActorType.Enemy or ActorType.Helper;
        private static bool Thing(Actor a) => !a.IsAlly && a.Type is not (ActorType.Player or ActorType.Pet or ActorType.Chocobo);

        public void Begin(string day)
        {
            _start = _ws.CurrentTime;
            Cur = new() { Day = day };
            _who.Clear(); _stood.Clear(); _landed.Clear(); _seen.Clear(); Dues.Clear(); Mine.Clear();
            _count = new(Mine);
        }

        public Take? End(float at)
        {
            var t = Cur;
            Cur = null;
            Dues.Clear();
            if (t != null)
                t.End = MathF.Min(at, Now);
            return t;
        }

        // who walks or turns: looked at four times a second
        private void Stand()
        {
            var now = _ws.CurrentTime;
            if (Cur == null || (now - _looked).TotalSeconds is < 0.25 and >= 0)
                return;
            _looked = now;
            foreach (var a in _ws.Actors)
                if (Foe(a))
                    _stood[a.InstanceID] = !_stood.TryGetValue(a.InstanceID, out var s) ? (a.Position, a.Rotation.Deg, now, now)
                        : (a.Position, a.Rotation.Deg, (a.Position - s.P).LengthSq() > 0.05f ? now : s.Walked, MathF.Abs(MathF.IEEERemainder(a.Rotation.Deg - s.Rot, 360)) > 3 ? now : s.Turned);
        }

        private bool Moved(Actor a, bool round)
        {
            if (!_stood.TryGetValue(a.InstanceID, out var s))
                return true;
            var now = _ws.CurrentTime;
            return (now - s.Walked).TotalSeconds < 1.25 || (a.Position - s.P).LengthSq() > 1 || !round && ((now - s.Turned).TotalSeconds < 1.25 || MathF.Abs(MathF.IEEERemainder(a.Rotation.Deg - s.Rot, 360)) > 8);
        }

        private int Who(Actor a)
        {
            if (!_who.TryGetValue(a.InstanceID, out var i))
                _who[a.InstanceID] = i = _who.Count + 1;
            return i;
        }

        private void Sign(Key k, Actor? by)
        {
            if (Cur is not { } c || c.Sigs.Count > 20000)
                return;
            var now = Now;
            c.Sigs.Add(new(now, k, by == null ? 0 : Who(by)));
            if (Known.Own.TryGetValue(k, out var own) && by != null)
                foreach (var r in own)
                    Expect(r, by);
            if (Known.Any.TryGetValue(k, out var any) && (!_seen.TryGetValue(k, out var last) || now - last >= 1))
                foreach (var r in any)
                    Expect(r, null);
            if (!_seen.TryGetValue(k, out var l2) || now - l2 >= 1)
                _seen[k] = now;
        }

        private void Expect(Rule r, Actor? by)
        {
            var at = _ws.FutureTime(r.Delay);
            foreach (var d in Dues)
                if (d.A == r.Action && d.By == by && Math.Abs((d.At - at).TotalSeconds) < 0.7 && (by != null || d.Rule.Places.Count > 0 || r.Places.Count == 0))
                    return; // another sign said so already
            var what = Of(r.Action);
            Dues.Add(new() { A = r.Action, At = at, By = by, Rule = r, What = what, Shape = Repairs.ShapeOfAction(r.Action, by?.HitboxRadius ?? _ws.Party.Player()?.HitboxRadius ?? 0.5f) });
        }

        // everything known about an attack: earlier pulls, and what this one has shown
        public Tally? Of(uint action)
        {
            _count.Flush(Now);
            var (k, m) = (Known.Acts.GetValueOrDefault(action), Mine.GetValueOrDefault(action));
            if (k == null || m == null)
                return k ?? m;
            var t = new Tally();
            t.Add(k);
            t.Add(m);
            return t;
        }

        private void Landed(Actor a, ActorCastEvent ev)
        {
            if (!Foe(a) || ev.Action.Type != ActionType.Spell)
                return;
            var id = ev.Action.ID;
            var cast = _began.Remove(a.InstanceID, out var b) && b.A == id && (_ws.CurrentTime - b.At).TotalSeconds >= Soonest;
            if (Cur is not { } c || HitSizes.IsAutoAttack(id) || c.Lands.Count > 20000)
                return;
            var now = Now;
            for (var i = Dues.Count - 1; i >= 0; --i)
                if (Dues[i] is var d && d.A == id && d.By == a && Math.Abs((d.At - _ws.CurrentTime).TotalSeconds) < 1.5)
                    Dues.RemoveAt(i);
            var type = Repairs.CastTypeOf(id);
            if (type != 1)
            {
                int mask = 0, alive = 0, inHit = 0, inSpared = 0, outHit = 0;
                float share = 0;
                var thrown = false;
                var shape = Repairs.ShapeOfAction(id, a.HitboxRadius);
                var at = type == 2 ? new WPos(ev.TargetPos.X, ev.TargetPos.Z) : a.Position;
                var target = _ws.Party.FindSlot(ev.MainTargetID);
                for (var i = 0; i < PartyState.MaxPartySize; ++i)
                {
                    if (_ws.Party[i] is not { } p || p.HPMP.MaxHP == 0)
                        continue;
                    var dmg = 0;
                    var was = false;
                    foreach (var t in ev.Targets)
                        if (t.ID == p.InstanceID)
                            foreach (var e in t.Effects)
                            {
                                if (!e.AtSource && e.Type is ActionEffectType.Damage or ActionEffectType.BlockedDamage or ActionEffectType.ParriedDamage)
                                    (dmg, was) = (dmg + e.DamageHealValue, true);
                                thrown |= e.Type is ActionEffectType.Knockback or ActionEffectType.Attract1 or ActionEffectType.Attract2 or ActionEffectType.AttractCustom1 or ActionEffectType.AttractCustom2 or ActionEffectType.AttractCustom3;
                            }
                    if (p.IsDead && !was)
                        continue;
                    ++alive;
                    if (was)
                        mask |= 1 << i;
                    share = MathF.Max(share, dmg / (float)p.HPMP.MaxHP);
                    if (shape == null || target >= 0)
                        continue;
                    var inside = shape.Check(p.Position, at, ev.Rotation);
                    if (inside) { if (was) ++inHit; else ++inSpared; }
                    else if (was) ++outHit;
                }
                c.Lands.Add(new(now, id, Who(a), at.X, at.Z, type is 2 or 5 or 10 ? 0 : ev.Rotation.Deg, (at - a.Position).LengthSq() < 1.5f, target, target >= 0 && _ws.Party[target]?.Role == Role.Tank, (byte)mask, (byte)alive, (byte)inHit, (byte)inSpared, (byte)outHit, share, thrown, cast, Moved(a, type is 2 or 5 or 10)));
                _count.Add(c.Lands[^1]);
            }
            var key = (id, Who(a));
            if (!_landed.TryGetValue(key, out var was2) || now - was2 >= 0.2f)
                Sign(new('L', id, 0), a);
            _landed[key] = now;
        }

        // the places an expected attack covers now
        public static IEnumerable<(WPos From, Angle Rot)> At(Due d)
        {
            if (d.By is { } by)
                yield return (by.Position, by.Rotation);
            else
                foreach (var (x, z, rot) in d.Rule.Places)
                    yield return (new(x, z), rot.Degrees());
        }

        public void Tidy()
        {
            var now = _ws.CurrentTime;
            for (var i = Dues.Count - 1; i >= 0; --i)
                if (Dues[i] is var d && ((now - d.At).TotalSeconds > 0.6 || d.By is { } by && (by.IsDead || by.IsDestroyed)))
                    Dues.RemoveAt(i);
        }

        // adds what is expected and not shown yet. sure = inside a real module: only what has proven itself. ground = zones too.
        // Returns zones added
        public int Fill(AIHints hints, Actor me, bool sure, bool ground = true)
        {
            if (Dues.Count == 0)
                return 0;
            Tidy();
            var now = _ws.CurrentTime;
            int vbm = hints.ForbiddenZones.Count, added = 0, told = hints.PredictedDamage.Count;
            foreach (var d in Dues)
            {
                d.Marked = false;
                if (d.What is not { } w || w.Harmless)
                    continue;
                if (w.HitsParty || w.HitsTank)
                {
                    if (!w.Warns || sure && (d.Rule.Seen < 2 || w.Size < 0.1f))
                        continue;
                    var type = w.HitsParty ? AIHints.PredictedDamageType.Raidwide : AIHints.PredictedDamageType.Tankbuster;
                    BitMask who = default;
                    foreach (var (i, p) in _ws.Party.WithSlot())
                        if (w.HitsParty || p.Role == Role.Tank)
                            who.Set(i);
                    var known = false;
                    for (var i = 0; i < hints.PredictedDamage.Count && !known; ++i)
                        known = Math.Abs((hints.PredictedDamage[i].Activation - d.At).TotalSeconds) < 1.5 && (hints.PredictedDamage[i].Players & who).Any();
                    if (!known)
                        hints.AddPredictedDamage(who, d.At, type);
                    continue;
                }
                if (!ground || !Draws(d, w, sure))
                    continue;
                foreach (var (from, rot) in At(d))
                {
                    if (Shows(hints, vbm, d, from, rot) || sure && !Repairs.Watch.WayOut(hints, d.Shape!, from, rot, me.Position))
                        continue;
                    hints.AddForbiddenZone(d.Shape!, from, rot, d.At, d.By?.InstanceID ?? 0);
                    d.Marked = true;
                    ++added;
                }
            }
            if (added > 0)
                hints.ForbiddenZones.Sort((l, r) => l.activation.CompareTo(r.activation)); // VBM keeps both sorted (AIHints.Normalize)
            if (hints.PredictedDamage.Count > told)
                hints.PredictedDamage.Sort((l, r) => l.Activation.CompareTo(r.Activation));
            return added;
        }

        // good enough to walk away from? From its second time on
        public static bool Draws(Due d, Tally w, bool sure) => d.Shape != null && w.HitsPlace && !w.Wrong && d.Rule.Seen >= 2 && (!sure || w.Exact(3)) && (d.By != null || d.Rule.Places.Count > 0);

        private static bool Shows(AIHints hints, int count, Due d, WPos from, Angle rot)
        {
            int seen = 0, n = 0;
            foreach (var p in Repairs.Points(d.Shape!, from, rot))
            {
                ++n;
                for (var i = 0; i < count; ++i)
                    if (Math.Abs((hints.ForbiddenZones[i].activation - d.At).TotalSeconds) < 1.5 && hints.ForbiddenZones[i].shape.Distance(p) <= 0)
                    {
                        ++seen;
                        break;
                    }
            }
            return seen * 2 >= n;
        }
    }
}
