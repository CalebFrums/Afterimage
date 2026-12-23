using System.Runtime.CompilerServices;
using System.Numerics;

namespace Afterimage;

// Everybody in the fight as a moving model: who gets which looks, how they glide between two answers of the radar, what they do.
// Every pull deals new looks; during a pull everybody keeps theirs. Up to 24 players and a dozen enemies.
public sealed partial class View
{
    private sealed class Player
    {
        public Puppet? Body;
        public Radar.Body Now;
        public Vector2 At;              // in the world: x, z. Where they are drawn
        public Vector2 True;            // where they are: the same, but for those who are not on the floor (Hold)
        public float Away;              // 1 = not here yet
        public Radar.Deed Deed = Radar.Deed.None;
        public float Turn, Speed, Run, Veer, Cast, Charge, Down, Stride, Wait, Time, Big, Dash, Brace, Tired, Hurt, Pain, Rise;
        public Motions.Move? Do, Next;  // what they do right now, what comes after it
        public float Into, Long = 0.7f;   // how far through it; how long it takes, for those who have no moves of the library
        public int Way, NextWay, Style, Fall, Flinch;
        public double Did = -9, HurtAt = -9, ShedAt = -9, Calm = -9, Party = -1;    // when they last did something, were hit, had nothing to do; when they cheer
        public bool Was, Dead;
        public readonly float[] Last = [.. Enumerable.Repeat(float.NaN, Motions.Count)];
        public double Seen, Came = -9, Drawn = -9;
        public readonly Still Still = new();
        public int Look, Job;
        public Shape Shape;             // what they are turned into
        public Vector2 Off, Want;       // moved aside on the screen, so that nobody stands inside somebody else
        public float High;              // pixels
        public bool Open = true;        // could be hit a moment ago (enemies)
    }

    private readonly Dictionary<int, Player> _players = [];
    private readonly List<(float Deep, Player Who)> _order = [];
    private int[] _deck = [];
    private int _dealt;
    private uint _luck;
    private string _troupeOf = "";
    private float _lastSecs = -1;
    private Radar? _radarOf;
    private bool _won;

    private void Deal(string boss)
    {
        _luck = sight.Luck();
        _troupeOf = boss;
        _players.Clear();
        _won = false;
        _dealt = 0;
        _deck = Shuffled(Wardrobe.Looks, _luck | 1);
        _models.Clear();
    }

    private static int[] Shuffled(int n, uint seed)
    {
        int[] deck = [.. Enumerable.Range(0, n)];
        var dice = new Dice(seed);
        for (var i = n - 1; i > 0; --i)
        {
            var j = Math.Min(i, (int)(dice.Next() * (i + 1)));
            (deck[i], deck[j]) = (deck[j], deck[i]);
        }
        return deck;
    }

    // which body a boss gets: from a deck of all there are, so none comes back before all the others had their turn, and never twice in
    // a row. During a pull it keeps it; a second boss in the same fight gets the next one
    private readonly Dictionary<int, int> _models = [];
    private int[] _bosses = [];
    private int _bossNext;
    private int Model(int key)
    {
        if (_models.TryGetValue(key, out var known))
            return known;
        if (_bossNext >= _bosses.Length)
        {
            var last = _bosses.Length > 0 ? _bosses[^1] : -1;
            _bosses = Shuffled(Wardrobe.Bosses.Length, _luck * 7 | 1);
            if (_bosses[0] == last)
                (_bosses[0], _bosses[^1]) = (_bosses[^1], _bosses[0]);
            _bossNext = 0;
        }
        return _models[key] = _bosses[_bossNext++];
    }

    private static float Round(float a) { a %= MathF.Tau; return a > MathF.PI ? a - MathF.Tau : a < -MathF.PI ? a + MathF.Tau : a; }

    // new answers in, everybody a little further on their way
    [MethodImpl(Warm.Hot)]
    private void Rehearse()
    {
        if (sight.Radar is not { } r)
            return;
        if (!ReferenceEquals(r, _radarOf))
        {
            _radarOf = r;
            var boss = r.Boss?.Name ?? "";
            // a new pull: another boss, or the clock of the same one started again
            if (_deck.Length == 0 || boss.Length > 0 && _troupeOf.Length > 0 && boss != _troupeOf && r.Seconds < 5 || r.Seconds >= 0 && r.Seconds < _lastSecs - 5)
                Deal(boss);
            else if (_troupeOf.Length == 0)
                _troupeOf = boss;
            var starts = _lastSecs < 0.05f && r.Seconds is >= 0.05f and < 3;
            _lastSecs = r.Seconds;
            if (starts)
                foreach (var p in _players.Values)
                    if (p.Now.Has(Radar.Is.Boss))
                        Roar(p);
            for (var n = 0; n < r.People.Count; ++n)
            {
                var b = r.People[n];
                if (!_players.TryGetValue(b.Key, out var p))
                {
                    var late = b.Has(Radar.Is.Foe) && !b.Has(Radar.Is.Dead) && r.Seconds > 3;
                    if (late) // somebody new comes into the fight: light on the floor where they stand
                    {
                        Hoop1(new(b.X, b.Z), 0.3f * b.Ring, b.Ring + 0.05f * _span, 0.6f, _c.Boss);
                        Burst(new(b.X, b.Z), 0.02f * _span, 14, _c.Lost, 0.30f, 0.02f, 0.7f, 0, 0.03f);
                        Drop(b.X, b.Z, b.Ring, 0.8f);
                    }
                    _players[b.Key] = p = new() { Open = b.Has(Radar.Is.Targetable), True = new(b.X, b.Z), At = Held(b, new(b.X, b.Z), out var out0), Away = out0, Turn = b.Turn, Time = 3 * Dice.Of(b.Id, 3), Wait = 2.5f * Dice.Of(b.Id, 4), Down = b.Has(Radar.Is.Dead) ? 1 : 0, Look = b.Has(Radar.Is.Foe) ? 0 : _deck[_dealt++ % _deck.Length], Came = _clock };
                }
                (p.Now, p.Seen, p.Deed) = (b, _clock, r.Deeds[n]);
                if (b.Has(Radar.Is.Boss) && b.Has(Radar.Is.Targetable))
                    _bossAt = p.At;
                Turned(p, b);
                Heard(p, r.Told);
            }
            // the boss is down: they cheer, one after the other
            if (!_won && r.Boss is { } boss2 && (boss2.Has(Radar.Is.Dead) || boss2.Health <= 0) && _players.Count > 1)
            {
                _won = true;
                foreach (var p in _players.Values)
                    p.Party = _clock + 0.4 + 1.3 * Dice.Of(p.Now.Id, 11);
            }
            if (r.Boss is { Health: > 0.5f })
                _won = false;
            if (_players.Count > r.People.Count)
                foreach (var (key, p) in _players)
                    if (_clock - p.Seen > (p.Now.Has(Radar.Is.Foe) ? 0.4 : 20))
                        _players.Remove(key);
        }
        var made = 0;
        foreach (var p in _players.Values)
        {
            var b = p.Now;
            if ((p.Body == null || p.Job != b.Job && !b.Has(Radar.Is.Foe)) && made < 1) // one a frame: nobody notices that the others come a moment later
            {
                var seed = _luck * 31 + (uint)b.Id;
                p.Body = !b.Has(Radar.Is.Foe) && !Shapes.OwnBody(p.Shape) ? Wardrobe.Changed(seed, p.Shape, 280) : b.Has(Radar.Is.Boss) ? Wardrobe.Foe(seed, 1000, Model(b.Key)) : b.Has(Radar.Is.Foe) ? Wardrobe.Add(seed, 280) : Wardrobe.Mate(seed, p.Look, b.Job, b.Has(Radar.Is.Alliance) ? 70 : 280);
                (p.Job, made) = (b.Job, made + 1);
            }
            var to = new Vector2(b.X, b.Z);
            var was = p.True;
            var far = Vector2.Distance(p.True, to);
            p.True = far > 14 ? to : p.True + (to - p.True) * MathF.Min(1, _dt * 11);
            p.At = Held(b, p.True, out var away);
            p.Away += (away - p.Away) * MathF.Min(1, _dt * 6);
            var speed = far > 14 || _dt <= 0 ? 0 : Vector2.Distance(p.True, was) / _dt;
            p.Speed += (speed - p.Speed) * MathF.Min(1, _dt * 9);
            p.Turn += Round(b.Turn - p.Turn) * MathF.Min(1, _dt * 10);
            float Go(float a, bool on, float fast) => a + ((on ? 1 : 0) - a) * MathF.Min(1, _dt * fast);
            var foe = b.Has(Radar.Is.Foe);
            var dead = b.Has(Radar.Is.Dead);
            if (far > 14 && _clock - p.Came > 1)
                p.Came = _clock - 0.15;     // gone from there, here again: the picture has to find itself
            if (dead != p.Dead)
            {
                p.Dead = dead;
                Fell(p, dead);
                (p.Do, p.Next, p.Into) = (null, null, 0);
                if (dead)
                    p.Fall = (int)(3 * Dice.Of(b.Id, (int)_clock));
                else if (_clock - p.Came > 1)
                    p.Rise = 1;             // brought back
            }
            p.Down = Go(p.Down, dead, dead ? 5 : 3);
            p.Dash = Go(p.Dash, p.Speed > (foe ? 22 : 13) && !dead, 16);
            p.Run = Go(p.Run, p.Speed > 1.2f && !dead, 8);
            var casts = b.Has(Radar.Is.Casting) && b.CastLeft > 0;
            if (casts && !p.Was)
                p.Style = Style(p, b);
            if (!casts && p.Was && foe && p.Charge > 0.85f) // it lets go
            {
                Drop(p.At.X, p.At.Y, 0.8f * b.Ring, 1.1f);
                Hoop1(p.At, b.Ring, b.Ring + 0.16f * _span, 0.55f, _c.Lost, 0.7f);
            }
            // back from where nobody could hit it: that is an entrance
            if (b.Has(Radar.Is.Boss) && b.Has(Radar.Is.Targetable) != p.Open && (p.Open = !p.Open) && r.Seconds > 3 && !dead)
                Roar(p);
            p.Was = casts;
            p.Cast = Go(p.Cast, casts, 7);
            p.Charge = casts && b.CastLong > 0 ? Math.Clamp(1 - b.CastLeft / b.CastLong, 0, 1) : p.Charge;
            if (!sight.Motion || p.Shape == Shape.Stone && !dead)
                continue;                   // a stone does not breathe
            p.Time += _dt;
            // the legs go where they go, the eyes stay on the enemy: backwards, sideways
            var step = p.True - was;
            if (p.Speed > 1 && step.LengthSquared() > 1e-8f)
            {
                var veer = Round(p.Turn - MathF.Atan2(step.X, step.Y));
                var back = MathF.Abs(veer) > 1.75f;
                p.Veer += Round((back ? Round(veer + MathF.PI) : veer) - p.Veer) * MathF.Min(1, _dt * 9);
                var leg = (int)MathF.Floor(p.Stride / MathF.PI);
                p.Stride += _dt * (back ? -1 : 1) * Math.Clamp(1.9f * p.Speed, 5, 13);
                if (p.Speed > 2 && (int)MathF.Floor(p.Stride / MathF.PI) != leg && p.Away < 0.3f && !b.Has(Radar.Is.Alliance)) // a foot comes down
                    Drop(p.At.X, p.At.Y, foe ? 0.7f * b.Ring : 0.022f * _span, b.Has(Radar.Is.Boss) ? 0.50f : foe ? 0.25f : b.Has(Radar.Is.Me) ? 0.30f : 0.20f);
            }
            p.Hurt = MathF.Max(0, p.Hurt - _dt * 2.6f);
            if (_clock < p.HurtAt + 0.09 && p.Hurt < p.Pain)
                p.Hurt = MathF.Min(p.Pain, p.Hurt + _dt * 16 * p.Pain);
            p.Rise = MathF.Max(0, p.Rise - _dt / 1.5f);
            p.Brace = Go(p.Brace, !foe && !dead && Coming(r, b.Has(Radar.Is.Me)), 9);
            p.Tired = Go(p.Tired, !foe && !dead && b.Health is > 0 and < 0.22f && p.Speed < 1 && !casts && p.Into <= 0, 3);
            Perform(p, dead);
            // a boss near its end smokes
            if (b.Has(Radar.Is.Boss) && !dead && b.Health is > 0 and < 0.15f && Dice.Of((int)(p.Time * 30), b.Id) > 0.93f)
                Burst(p.At, 0.55f * p.Big, 1, _c.Lost, 0.14f, 0.02f, 0.9f, 0, 0.02f);
        }
    }

    // players a step behind the rim at most; enemies may stand well behind it, as many a boss does
    private Vector2 Held(in Radar.Body b, Vector2 at, out float away)
    {
        at = Hold(at, b.Has(Radar.Is.Foe) ? 0.35f * _span : 1, out var beyond);
        away = b.Has(Radar.Is.Foe) ? 0 : Math.Clamp(beyond / 3, 0, 1);
        return at;
    }

    // ---------------------------------------------------------------- what the floor and the air say about it
    private Vector2? _bossAt;

    // somebody is a toad now, or themselves again
    private void Turned(Player p, in Radar.Body b)
    {
        var shape = b.Has(Radar.Is.Foe) ? Shape.None : sight.Shapes.GetValueOrDefault(b.Id);
        if (shape == p.Shape)
            return;
        if (!Shapes.OwnBody(shape) || !Shapes.OwnBody(p.Shape))
            p.Body = null;
        (p.Shape, p.Do, p.Next, p.Into, p.Came) = (shape, null, null, 0, _clock - 0.1);
        Burst(p.At, 0.05f * _span, 22, _puff, 0.10f, 0.13f, 0.7f, 0, 0.02f);
        Hoop1(p.At, 0.2f, 0.085f * _span, 0.45f, _puff, 0.9f);
        Drop(p.At.X, p.At.Y, 0.03f * _span, 0.7f);
    }

    private void Fell(Player p, bool dead)
    {
        var (b, foe) = (p.Now, p.Now.Has(Radar.Is.Foe));
        if (b.Has(Radar.Is.Alliance) || _clock - p.Came < 0.5)
            return;
        if (!dead)
        {
            Hoop1(p.At, 0.4f, 0.10f * _span, 0.8f, _c.Safe);
            Burst(p.At, 0, 12, _c.Safe, 0.32f, 0.02f, 0.9f, 0, 0.03f);
            return;
        }
        var boss = b.Has(Radar.Is.Boss);
        Drop(p.At.X, p.At.Y, foe ? b.Ring : 0.025f * _span, foe ? 1.2f : 0.8f);
        Hoop1(p.At, foe ? 0.5f * b.Ring : 0.3f, boss ? 0.45f * _span : 0.10f * _span, boss ? 1.1f : 0.6f, foe ? _c.Lost : _c.Danger);
        Burst(p.At, 0.7f * p.Big, boss ? 64 : foe ? 18 : 12, foe ? _c.Lost : ToneOf(b with { Who = b.Who & ~Radar.Is.Dead }), boss ? 0.34f : 0.20f, boss ? 0.16f : 0.06f, boss ? 1.6f : 1.0f, 0.02f, boss ? 0.06f : 0.02f);
    }

    private void Roar(Player p)
    {
        if (p.Body == null || p.Dead)
            return;
        var how = Dice.Of(p.Now.Id, (int)_clock);
        Begin(p, Motions.Arrivals[(int)(how * 0.999f * Motions.Arrivals.Length)], p.Body.Rig == Rig.Machine && how > 0.8f ? 3 : p.Body.Rig == Rig.Beast && how > 0.8f ? 5 : Feats.Enter + (int)(how * 1.249f * Feats.Entrances) % Feats.Entrances);
        Drop(p.At.X, p.At.Y, p.Now.Ring, 1.1f);
        Hoop1(p.At, p.Now.Ring, p.Now.Ring + 0.22f * _span, 0.8f, _c.Boss, 0.8f);
    }

    private void Fire(Player p, in Radar.Deed d)
    {
        var b = p.Now;
        if (b.Has(Radar.Is.Foe))
        {
            var hard = d.Kind != 7;
            Drop(p.At.X + 0.6f * b.Ring * MathF.Sin(p.Turn), p.At.Y + 0.6f * b.Ring * MathF.Cos(p.Turn), 0.6f * b.Ring, hard ? 0.7f : 0.25f);
            return;
        }
        if (d.Kind is not (1 or 2 or 4 or 7) || b.Has(Radar.Is.Alliance) || _bossAt is not { } at || p.Body is not { Rig: Rig.Human } body || !(Motions.Magic(body.Arm) || body.Arm is Arm.Bow or Arm.Gun or Arm.Chakrams) || Vector2.Distance(at, p.At) < 0.03f * _span)
            return;
        _shots[_shotAt++ % _shots.Length] = new() { From = p.At, To = at, Up = 0.55f * p.Big, UpTo = 0.05f * _span, Born = _clock + 0.16, Tone = ToneOf(b) };
    }

    // a hard one for everybody, or a tankbuster for you, within the next second
    private static bool Coming(Radar r, bool me)
    {
        foreach (var c in r.Calls)
            if (c.In is > 0 and < 1.0f && (c.What == 2 || c.What == 1 && c.Mine && me))
                return true;
        return false;
    }

    private static int Style(Player p, in Radar.Body b)
    {
        var n = 17;
        foreach (var c in b.Casts)
            n = n * 31 + c;
        n &= 0xFFFF;
        // who fights with a blade does not wave their arms: gathers it, points, plants the blade
        return p.Body is { Rig: Rig.Human } body && !Motions.Magic(body.Arm) && !b.Has(Radar.Is.Foe) ? Motions.Calm(n) : n % Motions.Cast.Length;
    }

    // new word of what they did
    private void Heard(Player p, bool told)
    {
        var d = p.Deed;
        var now = _clock - d.Ago;
        if (d.HurtAgo < 0.6f && _clock - d.HurtAgo > p.HurtAt + 0.25)
        {
            (p.HurtAt, p.Pain, p.Flinch) = (_clock - d.HurtAgo, Math.Clamp(2.2f * d.Hurt, 0.25f, 1), (int)(3.99f * Dice.Of(p.Now.Id, (int)(9 * _clock))));
            if (p.Now.Has(Radar.Is.Boss) && p.Body != null && _clock > p.ShedAt + 1.4)
                Sheds(p, p.Body.Shed);
            if (!p.Now.Has(Radar.Is.Foe) && !p.Now.Has(Radar.Is.Alliance) && d.Hurt > 0.04f)
            {
                Burst(p.At, 0.5f * p.Big, 3 + (int)(9 * p.Pain), _hot, 0.10f, 0.09f, 0.45f, 0.35f, 0.01f);
                Drop(p.At.X, p.At.Y, 0.024f * _span, 0.25f + 0.55f * p.Pain);
                if (p.Pain > 0.6f)
                    Hoop1(p.At, 0.3f, 0.07f * _span, 0.4f, _hot, 0.8f);
            }
        }
        if (!told || d.Kind == 0 || d.Ago > 0.7f || now < p.Did + 0.2 || p.Body == null)
            return;
        p.Did = now;
        Fire(p, d);
        var foe = p.Now.Has(Radar.Is.Foe);
        var move = Motions.Of(p.Body.Arm, d.Kind, d.Action, foe, !foe && Role(p.Now.Job) == 0);
        var way = Feats.Strike(p.Body.Rig, d.Kind, d.Action);
        // something small in between waits until the blow has landed
        if (p.Into > 0 && p.Do != null && p.Into < Lands(p) + 0.08f && d.Kind == 3)
            (p.Next, p.NextWay) = (move, way);
        else
            Begin(p, move, way);
    }

    private static void Begin(Player p, Motions.Move move, int way)
        => (p.Do, p.Way, p.Into, p.Next, p.Long) = (move, way, 0.04f, null, p.Body is { Rig: Rig.Human } ? move.Seconds : Feats.Takes(p.Body?.Rig ?? Rig.Beast, way));
    private static float Lands(Player p) => p.Body is { Rig: Rig.Human } || p.Body == null ? p.Do?.Land ?? 0.5f : Feats.Lands(p.Body.Rig, p.Way);

    // the blow of a boss comes down: what it leaves on the floor for a moment
    private void Landed(Player p)
    {
        var mark = p.Body is not { } body ? Feats.Mark.None : body.Rig != Rig.Human ? Feats.Leaves(body.Rig, p.Way)
            : p.Do == Motions.Smash || p.Do == Motions.Stomp || p.Do == Motions.Split || p.Do == Motions.Judge || p.Do == Motions.Drop || p.Do == Motions.Descend ? Feats.Mark.Cracks : p.Do == Motions.Barge || p.Do == Motions.Hammer ? Feats.Mark.Dust : Feats.Mark.None;
        if (mark == Feats.Mark.None)
            return;
        var (sin, cos) = MathF.SinCos(p.Turn);
        var at = p.At + (mark == Feats.Mark.Ring || p.Way >= Feats.Enter ? 0 : 0.75f) * p.Now.Ring * new Vector2(sin, cos);
        if (mark == Feats.Mark.Dust)
            Burst(at, 0, 9, _puff, 0.05f, 0.16f, 0.6f, 0.05f, 0.03f);
        else
            _scars[_scarAt++ % _scars.Length] = new() { At = at, Turn = p.Turn, Size = Math.Clamp(p.Now.Ring, 0.06f * _span, 0.14f * _span), Kind = mark, Born = _clock, Seed = (int)(97 * _clock) };
    }

    // what comes off a boss when it is hit: a few specks, not more
    private void Sheds(Player p, Shed what)
    {
        p.ShedAt = _clock;
        var high = 0.7f * p.Big;
        switch (what)
        {
            case Shed.Embers: Burst(p.At, high, 3, _c.Lost, 0.16f, 0.03f, 0.9f, 0, 0.02f); break;
            case Shed.Feathers: Burst(p.At, high, 3, _puff, 0.03f, 0.06f, 1.3f, 0.03f, 0.03f); break;
            case Shed.Bolts: Burst(p.At, high, 3, _fighter, 0.12f, 0.10f, 0.6f, 0.35f, 0.01f); break;
            case Shed.Drops: Burst(p.At, high, 3, _c.Boss, 0.08f, 0.07f, 0.6f, 0.30f, 0.01f); break;
            default: Burst(p.At, high, 3, _puff, 0.02f, 0.04f, 0.8f, 0.10f, 0.03f); break;
        }
    }

    private void Perform(Player p, bool dead)
    {
        if (p.Into > 0)
        {
            var was = p.Into;
            p.Into += _dt / p.Long;
            if (p.Now.Has(Radar.Is.Boss) && Lands(p) is var land && was < land && p.Into >= land)
                Landed(p);
            if (p.Next is { } next && p.Do != null && p.Into > Lands(p) + 0.16f)
                Begin(p, next, p.NextWay);
            else if (p.Into >= 1)
                (p.Into, p.Do) = (0, null);
            // who starts to run, stops looking at their weapon
            if (p.Speed > 1.5f && p.Do is { } idle && (p.Body?.Rig == Rig.Human ? idle.Id >= Motions.Idle[0].Id : Feats.Rests(p.Way)) && p.Into is > 0.15f and < 0.8f)
                p.Into = 0.8f;
        }
        var b = p.Now;
        if (dead || p.Body == null || p.Into > 0 || p.Cast > 0.2f || p.Run > 0.3f)
        {
            p.Calm = _clock;
            return;
        }
        var foe = b.Has(Radar.Is.Foe);
        var human = p.Body.Rig == Rig.Human;
        if (!foe && p.Party > 0 && _clock > p.Party)
        {
            p.Party = _clock > p.Party + 6 ? -1 : _clock + 1.5 + 2 * Dice.Of(b.Id, (int)_clock); // a few times, then it is good
            Begin(p, Motions.Joy[(b.Id + (int)_clock) % Motions.Joy.Length], 0);
            return;
        }
        // an older Guard does not say who does what: then everybody has their own beat
        if (sight.Radar is { Told: false } && b.Has(Radar.Is.Fighting))
        {
            if ((p.Wait -= _dt) >= 0)
                return;
            p.Wait = 1.4f + 0.5f * Dice.Of((int)(p.Time * 10), b.Id);
            var any = (uint)(p.Time * 10);
            Begin(p, Motions.Of(p.Body.Arm, 1, any, foe, false), Feats.Strike(p.Body.Rig, 1, any));
            return;
        }
        if (p.Body.Rig == Rig.Critter)
            return;             // they hop about by themselves
        // nothing to do for a while: they look about, stretch, shift their weight
        if (_clock - p.Calm < 1.5 + 5 * Dice.Of(b.Id, (int)(p.Time / 5)) || b.Has(Radar.Is.Alliance))
            return;
        var pick = Dice.Of((int)(p.Time * 7), b.Id);
        var rest = foe ? Motions.Proud : Motions.Idle;
        Begin(p, rest[(int)(pick * 0.999f * rest.Length)], human ? 0 : Feats.Idle(p.Body.Rig, pick));
        p.Calm = _clock;
    }

    // tank, healer, the others
    private static bool Afar(int job) => job is 5 or 7 or 23 or 25 or 26 or 27 or 31 or 35 or 36 or 38 or 42;
    private static int Role(int job) => job switch { 1 or 3 or 19 or 21 or 32 or 37 => 0, 6 or 24 or 28 or 33 or 40 => 1, _ => 2 };
    private static readonly Ramp _tank = new(new(0.03f, 0.07f, 0.26f), new(0.20f, 0.38f, 1.0f), new(0.70f, 0.82f, 1)), _healer = new(new(0.02f, 0.18f, 0.10f), new(0.16f, 0.78f, 0.42f), new(0.70f, 1, 0.82f)),
        _fighter = new(new(0.13f, 0.15f, 0.18f), new(0.70f, 0.77f, 0.86f), new(1, 1, 1)), _shooter = new(new(0.13f, 0.04f, 0.24f), new(0.62f, 0.34f, 1), new(0.90f, 0.80f, 1)), _puff = new(new(0.10f, 0.12f, 0.13f), new(0.60f, 0.68f, 0.72f), new(1, 1, 1)),
        _rot = new(new(0.08f, 0.09f, 0.03f), new(0.42f, 0.46f, 0.20f), new(0.80f, 0.84f, 0.50f)), _gone = new(new(0.07f, 0.07f, 0.08f), new(0.30f, 0.30f, 0.33f), new(0.62f, 0.62f, 0.66f));
    private Ramp ToneOf(in Radar.Body b) => b.Has(Radar.Is.Dead) ? _gone : b.Has(Radar.Is.Foe) ? _c.Boss : sight.Shapes.Count > 0 && sight.Shapes.GetValueOrDefault(b.Id) is Shape.Stone or Shape.Zombie ? sight.Shapes[b.Id] == Shape.Stone ? _gone : _rot
        : b.Has(Radar.Is.Me) ? _c.You : Role(b.Job) switch { 0 => _tank, 1 => _healer, _ => Afar(b.Job) ? _shooter : _fighter };

    // how big they are on this floor, in yalms. Players: as tall as a body is that stands in the hitbox it has in the game (half a yalm
    // around the middle), but never so small that nobody sees any more what they do
    private const float Manly = 3.6f;   // how many times the radius of the hitbox a body is tall
    private static float Box(in Radar.Body b) => b.Ring is > 0.1f and < 3 ? b.Ring : 0.5f;
    // . They grow with the map
    private float Height(in Radar.Body b, float yalm) => b.Has(Radar.Is.Boss) ? Math.Clamp(1.5f * b.Ring, 0.25f * _span, 0.33f * _span) : b.Has(Radar.Is.Foe) ? Math.Clamp(1.4f * b.Ring, 0.15f * _span, 0.22f * _span)
        : MathF.Max(Manly * Box(b), (b.Has(Radar.Is.Me) ? 60 : b.Has(Radar.Is.Alliance) ? 27 : _order.Count > 14 ? 44 : 52) * Math.Clamp(yalm * _span / 380, 0.72f, 1.6f) / yalm);

    private bool _small;    // drawn in the radar window, not in the big one
    private int _fresh;     // figures worked out anew in this frame
    [MethodImpl(Warm.Hot)]
    private void Everybody(ref Paint p, in Pose pose)
    {
        _order.Clear();
        _fresh = 0;
        pose.On(default, out var yalm); // pixels
        foreach (var w in _players.Values)
        {
            if (w.Seen < _clock - 1.0 || w.Body == null)
                continue;
            // enemies first, then the other alliances, then your party: what you look for is never behind something big
            var b = w.Now;
            _order.Add((pose.Part(On(w.At.X, w.At.Y, 0), Quaternion.Identity).At.Z + (b.Has(Radar.Is.Boss) ? 3000 : b.Has(Radar.Is.Foe) ? 2000 : b.Has(Radar.Is.Alliance) ? 1000 : 0), w));
        }
        foreach (var (_, w) in _order)
        {
            var h = Height(w.Now, yalm) * (w.Shape == Shape.Small ? 0.6f : w.Shape != Shape.None && !Shapes.OwnBody(w.Shape) ? 1.15f : 1) * w.Body!.Fit;
            w.Big = w.Big <= 0 ? h : w.Big + (h - w.Big) * MathF.Min(1, _dt * 4);
            w.High = w.Big * yalm * (w.Body.Tall / 1.8f);
        }
        _order.Sort((a, b) => b.Deep.CompareTo(a.Deep));
        Spread(pose);
        // light at the feet first: nobody's lies on somebody else's body
        foreach (var (_, w) in _order)
            Feet(ref p, pose, w);
        Threads(ref p, pose);
        Lap("feet");
        var foes = true;
        foreach (var (_, w) in _order)
        {
            if (foes && !w.Now.Has(Radar.Is.Foe))
            {
                foes = false;
                Through(ref p, pose);
            }
            if (!w.Now.Has(Radar.Is.Me))
                Actor(ref p, pose, w);
        }
        if (foes)
            Through(ref p, pose);
        if (sight.Tags && _order.Count <= 14)
            Names(ref p);
        foreach (var (_, w) in _order)
            if (w.Now.Has(Radar.Is.Me)) // last: you are never hidden behind anybody
                Actor(ref p, pose, w);
    }

    // a boss may be big: the edge of a danger zone behind it shows through, thin, so that nobody has to guess where it ends
    [MethodImpl(Warm.Hot)]
    private void Through(ref Paint p, in Pose pose)
    {
        if (sight.Radar is not { Edges.Count: > 0 } r)
            return;
        Span<Vector4> box = stackalloc Vector4[8];
        var n = 0;
        foreach (var (_, w) in _order)
            if (w.Now.Has(Radar.Is.Foe) && n < box.Length)
            {
                var foot = pose.On(On(w.At.X, w.At.Y, 0)) + w.Off;
                box[n++] = new(foot.X - 0.62f * w.High, foot.Y - 1.15f * w.High, foot.X + 0.62f * w.High, foot.Y + 0.15f * w.High);
            }
        if (n == 0)
            return;
        foreach (var e in r.Edges)
        {
            ref readonly var z = ref r.Zones[e.Of];
            if (z.Kind is Radar.Kind.Border or Radar.Kind.Floor)
                continue;
            var (a, b) = (pose.On(On(e.Ax, e.Az, 0)), pose.On(On(e.Bx, e.Bz, 0)));
            var mid = (a + b) / 2;
            for (var i = 0; i < n; ++i)
                if (mid.X > box[i].X && mid.X < box[i].Z && mid.Y > box[i].Y && mid.Y < box[i].W)
                {
                    var (ramp, strong) = ToneOf(z);
                    var d = b - a;
                    var side = new Vector2(-d.Y, d.X) * (0.65f * _k / MathF.Max(0.5f, d.Length()));
                    var c = Paint.Col(Vector3.Lerp(ramp.Mid, ramp.Light, 0.6f), MathF.Min(1, 0.72f * strong) * In);
                    p.Quad(a - side, b - side, b + side, a + side, c, c, c, c);
                    break;
                }
        }
    }

    // people who stand in one spot (a stack) would be one heap: everybody steps aside on the picture until they can be told apart. Rings
    // and dots stay where they really are, a thread leads there; you never move
    private readonly List<Player> _near = [];
    [MethodImpl(Warm.Hot)]
    private void Spread(in Pose pose)
    {
        _near.Clear();
        foreach (var (_, w) in _order)
            if (!w.Now.Has(Radar.Is.Boss) && !w.Now.Has(Radar.Is.Alliance))
                _near.Add(w);
        var n = _near.Count;
        if (n > 24)
            return;
        Span<Vector2> at = stackalloc Vector2[n], home = stackalloc Vector2[n];
        for (var i = 0; i < n; ++i)
            (home[i], at[i]) = (pose.On(On(_near[i].At.X, _near[i].At.Y, 0)), pose.On(On(_near[i].At.X, _near[i].At.Y, 0)) + _near[i].Want);
        for (var round = 0; round < 10; ++round)
        {
            for (var i = 0; i < n; ++i)
                at[i] += (home[i] - at[i]) * 0.06f; // always on the way back
            for (var i = 0; i < n; ++i)
                for (var j = i + 1; j < n; ++j)
                {
                    var (a, b) = (_near[i], _near[j]);
                    // side by side they need their shoulders' width; behind each other, room for head and chest
                    var room = new Vector2(0.30f, 0.32f) * (a.High + b.High) * (a.Dead || b.Dead ? 0.6f : 1);
                    var d = (at[j] - at[i]) / room;
                    var len = d.Length();
                    if (len >= 1)
                        continue;
                    if (len < 0.05f)
                        d = new Vector2(MathF.Cos(2.4f * j + a.Now.Id), 0.6f * MathF.Sin(2.4f * j + a.Now.Id)) * (len = 0.05f);
                    var (fixedA, fixedB) = (a.Now.Has(Radar.Is.Me) || a.Now.Has(Radar.Is.Foe), b.Now.Has(Radar.Is.Me) || b.Now.Has(Radar.Is.Foe));
                    if (fixedA && fixedB)
                        continue;
                    var push = d / len * (1 - len) * room * 0.55f;
                    if (!fixedA)
                        at[i] -= push * (fixedB ? 1.6f : 1);
                    if (!fixedB)
                        at[j] += push * (fixedA ? 1.6f : 1);
                }
        }
        var ease = MathF.Min(1, _dt * 7);
        for (var i = 0; i < n; ++i)
        {
            var w = _near[i];
            w.Want = w.Now.Has(Radar.Is.Me) || w.Now.Has(Radar.Is.Foe) ? default : at[i] - home[i];
            // never out of the picture
            var end = home[i] + w.Want;
            end = Vector2.Clamp(end, _pos + new Vector2(0.2f * w.High), _pos + _size - new Vector2(0.2f * w.High, 4 * _k));
            w.Want = end - home[i];
            w.Off += ((w.Want.Length() < 2 ? default : w.Want) - w.Off) * ease;
        }
    }

    // from where they are to where they are drawn
    private void Threads(ref Paint p, in Pose pose)
    {
        using var pen = new Pen(p, 4 * _near.Count, 6 * _near.Count);
        foreach (var w in _near)
        {
            if (w.Off.LengthSquared() < 25 * _k * _k)
                continue;
            var home = pose.On(On(w.At.X, w.At.Y, 0.006f * _span));
            var c = Col(ToneOf(w.Now).Mid, 0.75f * In);
            pen.Line(home, home + w.Off, 1.2f * _k, c, c);
        }
    }

    // the job of everybody in your party, small, at their feet
    private static readonly Dictionary<int, string> _jobs = new() { [1] = "GLA", [2] = "PGL", [3] = "MRD", [4] = "LNC", [5] = "ARC", [6] = "CNJ", [7] = "THM", [19] = "PLD", [20] = "MNK", [21] = "WAR", [22] = "DRG", [23] = "BRD", [24] = "WHM", [25] = "BLM", [26] = "ACN", [27] = "SMN", [28] = "SCH", [29] = "ROG", [30] = "NIN", [31] = "MCH", [32] = "DRK", [33] = "AST", [34] = "SAM", [35] = "RDM", [36] = "BLU", [37] = "GNB", [38] = "DNC", [39] = "RPR", [40] = "SGE", [41] = "VPR", [42] = "PCT" };
    private void Names(ref Paint p)
    {
        foreach (var w in _near)
        {
            var b = w.Now;
            if (b.Has(Radar.Is.Foe) || b.Has(Radar.Is.Me) || !_jobs.TryGetValue(b.Job, out var name))
                continue;
            var size = Math.Clamp(0.26f * w.High / _k, 12, 16);
            var wide = TagWidth(name, size);
            var at = _last3D.On(On(w.At.X, w.At.Y, 0)) + w.Off + new Vector2(-wide / 2, -1 * _k);
            at = new(MathF.Round(at.X), MathF.Round(at.Y));
            var c = ToneOf(b);
            // a small black plate with a bar in the colour of the role: to be read at a glance
            p.DL.AddRectFilled(at + new Vector2(-4, 1) * _k, at + new Vector2(wide + 2 * _k, 0.98f * size * _k), Col(Vector3.Zero, 0.78f * In));
            p.DL.AddRectFilled(at + new Vector2(-4, 1) * _k, at + new Vector2(-2.4f * _k, 0.98f * size * _k), Col(c.Mid, In));
            p.DL.AddText(_f.Label, size * _k, at, Col(Vector3.Lerp(c.Mid, c.Light, 0.75f), In), name);
        }
    }

    [MethodImpl(Warm.Hot)]
    private void Feet(ref Paint p, in Pose pose, Player w)
    {
        var b = w.Now;
        if (b.Has(Radar.Is.Alliance))
            return;
        var (foe, me) = (b.Has(Radar.Is.Foe), b.Has(Radar.Is.Me));
        var In = this.In * (1 - 0.4f * w.Away);
        var tone = ToneOf(b);
        var floor = On(w.At.X, w.At.Y, 0.006f * _span);
        var foot = pose.On(floor, out var scale);
        var r = foe ? MathF.Max(b.Ring, 0.03f * _span) : Box(b);     // the real hitbox
        p.Glow(foot, foe ? new Vector2(1.7f, 1.15f) * r * scale : Vector2.Max(new Vector2(2.4f, 1.7f) * r * scale, new Vector2(9, 6) * _k), tone.Mid, (foe ? 0.42f : me ? 0.60f : 0.36f) * In, 16);
        // a ring: for players as much of it as they have health, for enemies their hitbox
        var n = foe ? 64 : Math.Clamp((int)(r * scale / _k * 3), 12, 28);
        using var o = new Spray(p, n + 1);
        if (me)
            o.Add(foot.X, foot.Y + 1.5f * _k, 3 * _k, 3 * _k, tone.At(In), tone.At(In)); // the very spot: what the game asks when a zone goes off
        for (var i = 0; i < n; ++i)
        {
            if (foe && i % 8 > 6)
                continue;
            var full = foe || i < b.Health * n - 0.01f;
            var (sin, cos) = MathF.SinCos(MathF.Tau * i / n + (foe ? 0.25f * (float)_time : 0));
            var c = full ? (!foe && b.Health < 0.35f ? _c.Danger : tone).At((me ? 0.85f : 0.62f) * In) : tone.At(0.14f * In);
            var q = pose.On(floor + new Vector3(sin, 0, cos) * r);
            var s = (foe ? 1.8f : me ? 2.3f : 1.5f) * _k;
            o.Add(q.X, q.Y + s / 2, s, s, c, c);
        }
        if (!me)
            return;
        // you: four marks that turn around the ring, as nobody else has them
        var mark = Col(Vector3.Lerp(tone.Mid, tone.Light, 0.4f), 0.95f * In);
        for (var i = 0; i < 4; ++i)
        {
            var a = MathF.Tau * i / 4 + 0.8f * (float)_time;
            Vector2 S(float far, float side) => _last3D.On(floor + new Vector3(MathF.Sin(a + side), 0, MathF.Cos(a + side)) * far);
            var (r0, r1) = (r + 0.010f * _span, r + 0.030f * _span);
            p.DL.AddTriangleFilled(S(r0, 0), S(r1, 0.35f), S(r1, -0.35f), mark);
        }
    }

    // a hologram that has just come up is not steady yet, and every now and then one of them tears
    private float Torn(int id, double age)
    {
        if (!sight.Motion)
            return 0;
        if (age < 0.5)
            return 1.2f * (1 - (float)age / 0.5f);
        var beat = (int)(_time * 2.2) * 31 + id;
        return Dice.Of(beat, 83) > 0.975f && _time * 2.2 % 1 < 0.35 ? 0.35f + 0.5f * Dice.Of(beat, 84) : 0;
    }

    [MethodImpl(Warm.Hot)]
    private void Actor(ref Paint p, in Pose pose, Player w)
    {
        var b = w.Now;
        var (foe, me, ally) = (b.Has(Radar.Is.Foe), b.Has(Radar.Is.Me), b.Has(Radar.Is.Alliance));
        var body = w.Body!;
        // upright enough to see their faces, although the floor is seen from high above
        var turn = Quaternion.Concatenate(Q(_yaw - w.Turn, 0, 0), Q(0, 0.55f * _pitch, 0));
        var spot = pose.Part(On(w.At.X, w.At.Y, 0), Quaternion.Identity);
        var own = new Pose(spot.At, turn, pose.Size * w.Big / 1.8f, pose.Mid + w.Off, pose.Focal);
        own.On(new(0, 1, 0), out var metre);
        var px = metre * body.Tall;
        var feet = own.On(default);
        // whoever moves gets the frames; who only stands and breathes needs few. Never more than three a frame, so none is slower than the others
        var busy = w.Into > 0 || w.Run > 0.05f || w.Cast > 0.05f || w.Hurt > 0 || w.Rise > 0 || w.Dash > 0.05f || w.Brace is > 0.02f and < 0.98f || w.Down is > 0.02f and < 0.98f || _clock - w.Came < 0.7;
        var rest = (ally ? busy ? 0.14 : 0.28 : me ? busy ? 0.032 : 0.055 : foe ? busy ? 0.045 : 0.070 : busy ? 0.064 : 0.125) * (_order.Count > 12 ? 1.25 : 1);
        if (!w.Still.Empty && (_clock - w.Drawn < rest || _fresh >= 3 && _clock - w.Drawn < 2 * rest))
        {
            Lap("people");
            w.Still.Show(p.DL, feet);
            Lap("shown again");
        }
        else
        {
            ++_fresh;
            Lap("people");
            var ease = 1 - MathF.Exp(-(float)Math.Min(1, _clock - w.Drawn) * 26);
            w.Drawn = _clock;
            var (v0, i0) = (p.DL.VtxBuffer.Size, p.DL.IdxBuffer.Size);
            Figure.Draw(ref p, own, body, new() { Time = w.Time, Run = w.Run, Stride = w.Stride, Veer = w.Veer, Cast = w.Cast, Style = w.Style, Charge = w.Charge, Do = w.Do, At = w.Into, Way = w.Way, Dash = w.Dash, Brace = w.Brace, Tired = w.Tired, Hurt = w.Hurt, Rise = w.Rise, Down = w.Down, Fall = w.Fall, Flinch = w.Flinch, Last = w.Last, Ease = ease },
               
                new() { Tone = ToneOf(b), Glow = foe ? _c.Lost : me ? _c.Edge : _fighter, Key = foe || ally ? 0 : me ? 1 : 0.85f, Bright = In * (ally ? 0.75f : 1) * (w.Down > 0.5f ? 0.8f : 1) * (1 - 0.4f * w.Away), Grains = ally ? 0.4f : Math.Clamp(px / 230, 0.20f, 1), Rim = (me ? 1.35f : foe ? 1.25f : ally ? 0.7f : 1.0f) * Math.Clamp(px / (60 * _k), 0.55f, 1) * _k, Simple = ally, Hush = me ? 0.5f * _hush : _hush, Glitch = MathF.Max(Torn(b.Id, _clock - w.Came), w.Hurt > 0.45f && !foe ? 0.5f * w.Hurt : 0) });
            Lap("drawn");
            w.Still.Keep(p.DL, v0, i0, feet);
            Lap("kept");
        }
        if (ally)
            return;
        // what VBM thinks of them right now: a mark over the head
        var top = own.On(new(0, body.Tall + 0.32f, 0));
        var mark = b.Has(Radar.Is.Dead) ? default : b.Means switch { Radar.Kind.Danger => _c.Bad, Radar.Kind.Vulnerable => new(1, 0.25f, 0.85f), Radar.Kind.Marked => _c.Warn, _ => default };
        if (me && !b.Has(Radar.Is.Dead))
            mark = _c.You.Light;
        if (mark == default || foe)
            return;
        var h = (me ? 8.5f : 4.5f) * _k;
        top.Y -= 2 * _k * (1 + Wave(4));
        if (me) // two of them, one behind the other: nobody else has that
        {
            var up = new Vector2(0, -0.95f * h);
            p.DL.AddTriangleFilled(top + up + new Vector2(-h, -h) * 0.9f - new Vector2(2, 2) * _k, top + up + new Vector2(h, -h) * 0.9f + new Vector2(2, -2) * _k, top + up + new Vector2(0, 2.6f * _k), 0xE0000000);
            p.DL.AddTriangleFilled(top + up + new Vector2(-h, -h) * 0.9f, top + up + new Vector2(h, -h) * 0.9f, top + up, Col(_c.You.Mid, 0.75f * In));
        }
        p.DL.AddTriangleFilled(top + new Vector2(-h, -h) * 0.9f - new Vector2(1.5f, 1.5f) * _k, top + new Vector2(h, -h) * 0.9f + new Vector2(1.5f, -1.5f) * _k, top + new Vector2(0, 2.2f * _k), 0xE0000000);
        p.DL.AddTriangleFilled(top + new Vector2(-h, -h) * 0.9f, top + new Vector2(h, -h) * 0.9f, top, Col(mark, In));
    }

    // ---------------------------------------------------------------- no fight: the last bosses you met, each as another creature
    private readonly Dictionary<string, Puppet> _statues = [];
    private void Statue(ref Paint p, string name, Vector2 foot, float metre, float turn, bool beaten)
    {
        if (_luck == 0)
            _luck = sight.Luck();
        if (!_statues.TryGetValue(name, out var body))
        {
            var seed = _luck;
            foreach (var c in name)
                seed = seed * 33 + c;
            _statues[name] = body = Wardrobe.Foe(seed, 1000);
        }
        // Beaten: on their knees, heads down, held by burning chains. All they do is breathe, and pull at them now and then.
        // Not beaten: they stand and look at him.
        var t = (float)_time;
        var beat = (0.11f * t + body.Mood) % 1;
        var pull = beaten && beat < 0.10f ? MathF.Sin(MathF.PI * beat / 0.10f) : 0;
        var act = new Act { Time = 0.55f * t };
        if (beaten)
        {
            act.Hurt = 0.10f * pull;
            switch (body.Rig)
            {
                case Rig.Human: (act.Do, act.At) = (Motions.Beaten, 0.5f); break;
                case Rig.Beast: (act.At, act.Way, act.Cast, act.Style) = (0.5f, 11, 0.55f, 2); break;
                default: act.Down = 0.42f; break;
            }
        }
        else if (body.Rig == Rig.Human)
            (act.Do, act.At) = (Motions.Watch[(int)(3.99f * body.Mood) % Motions.Watch.Length], 0.5f);
        var pose = new Pose(default, Quaternion.Concatenate(Q(turn + 0.05f * Wave(0.3f, 9 * body.Mood) + 0.06f * pull + 0.08f * _lean.X, 0, 0), Q(0, -0.12f, 0)), 1, foot, Pose.Far * metre);
        Span<Vector2> held = stackalloc Vector2[2];
        if (beaten)
        {
            Span<Bone> b = stackalloc Bone[Puppet.Count];
            Moves.Set(body, act, b);
            (held[0], held[1]) = body.Rig == Rig.Human
                ? (pose.On(b[Puppet.ForeL].On(new(0, -0.9f * body.Fore, 0))), pose.On(b[Puppet.ForeR].On(new(0, -0.9f * body.Fore, 0))))
                : (pose.On(b[Puppet.Chest].On(new(0.8f * body.Wide, 0.05f, 0))), pose.On(b[Puppet.Chest].On(new(-0.8f * body.Wide, 0.05f, 0))));
        }
        Figure.Draw(ref p, pose, body, act, new() { Tone = _c.Boss, Glow = _c.Lost, Bright = (beaten ? 0.62f : 1) * In, Grains = Math.Clamp(metre / 90, 0.3f, 1), Rim = 1.25f * _k, Bare = beaten, Glitch = beaten ? 0 : Torn((int)(100 * body.Mood), 9) });
        if (beaten)
            for (var i = 0; i < 2; ++i)
                Chain(ref p, held[i], foot + new Vector2((i == 0 ? 1 : -1) * MathF.Sign(held[0].X - held[1].X) * 1.55f * metre, (body.Rig == Rig.Human ? -2.75f : 0.10f) * metre), pull, i + 10 * body.Mood);
        else
        {
            // sparks leave them: these are not done yet
            using var o = new Spray(p, 10);
            for (var i = 0; i < 10; ++i)
            {
                var (a, c) = (Dice.Of(i, 60 + (int)(90 * body.Mood)), Dice.Of(i, 61 + (int)(90 * body.Mood)));
                var go = (a + t * (0.05f + 0.12f * c)) % 1;
                var ink = _c.Lost.At((0.30f + 0.65f * c) * MathF.Sin(MathF.PI * go) * In);
                o.Add(foot.X + (c - 0.5f + 0.12f * MathF.Sin(5 * go + i)) * 1.3f * metre, foot.Y - (0.1f + 2.6f * go) * metre, (1 + c) * _k, (2 + 7 * a * go) * _k, ink, ink & 0xFFFFFF);
            }
        }
    }

    // a chain of light from a wrist to somewhere outside; it hangs a little, and is pulled tight when they tear at it
    private void Chain(ref Paint p, Vector2 from, Vector2 to, float pull, float shift)
    {
        const int n = 16;
        var t = (float)_time;
        var slack = (0.10f - 0.08f * pull) * Vector2.Distance(from, to);
        var way = (to - from) / n;
        var side = Vector2.Normalize(new Vector2(-way.Y, way.X));
        using var o = new Pen(p, 4 * 2 * n + 16, 6 * 2 * n + 24);
        var at = from;
        for (var i = 1; i <= n; ++i)
        {
            var f = i / (float)n;
            var next = from + way * i + new Vector2(0, slack * 4 * f * (1 - f)) + side * (pull * 2.2f * _k * MathF.Sin(40 * t + 3 * i));
            // links: a long one, a gap, a long one; light runs along them
            var run = MathF.Pow(MathF.Max(0, MathF.Sin(MathF.Tau * (f - 0.45f * t + 0.1f * shift))), 12);
            var fade = (1 - f) * (1 - f) * 0.85f + 0.10f;
            var col = Paint.Col(Vector3.Lerp(_c.Lost.Mid, _c.Lost.Light, run), fade * (0.55f + 0.45f * run) * In);
            o.Line(at, Vector2.Lerp(at, next, 0.78f), (i % 2 == 0 ? 2.4f : 1.3f) * _k, col, col);
            at = next;
        }
        o.Glow(from, new Vector2(7, 7) * _k, Paint.Col(_c.Lost.Mid, 0.55f * In));
    }
}
