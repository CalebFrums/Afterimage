using System.Reflection;
using AfterimageBrain;

namespace BossMod.Autorotation.Custom;

// The radar for a boss VBM has no module for. VBM only opens its radar for a loaded module, so Guard loads
// this one while FightMemory's stand-in has a boss, and takes it away the moment a real module is active. It never "activates":
// VBM keeps its automatic hints, cooldown plans stay out of it, and nothing here moves the character. The radar's title is the
// name of this class.
public sealed class Afterimage : BossModule
{
    private static readonly MethodInfo? _unload = typeof(BossModuleManager).GetMethod("UnloadModule", BindingFlags.Instance | BindingFlags.NonPublic);
    private static bool _broken;
    private static Terrain? _last; // the floor outlives the actor: some bosses come back as another one
    private readonly string _key;
    public readonly Terrain Ground;

    private Afterimage(WorldState ws, Actor boss, FightMemory.Session s, Terrain ground) : base(new(ws, boss, null), ground.Center, ground.Bounds)
    {
        (_key, Ground) = (s.Stand.Key, ground);
        _comps?.Add(new Seen(this, s));
    }

    private static readonly FieldInfo? _components = typeof(BossModule).GetField("_components", BindingFlags.Instance | BindingFlags.NonPublic);
    private List<BossComponent>? _comps => _components?.GetValue(this) as List<BossComponent>;

    protected override bool CheckPull() => false;
    public override Actor? GetDefaultTarget(int slot) => null;
    protected override void DrawEnemies(int pcSlot, Actor pc)
    {
        foreach (var a in WorldState.Actors)
            if (a is { Type: ActorType.Enemy, IsAlly: false, InCombat: true })
                Arena.Actor(a, a == PrimaryActor ? ArenaColor.Enemy : ArenaColor.Object);
    }

    // Guard, every frame: one while it is wanted, none otherwise. Returns it
    public static Afterimage? Keep(BossModuleManager mgr, WorldState ws, bool on)
    {
        if (_broken)
            return null;
        try
        {
            var s = on && mgr.ActiveModule == null ? FightMemory.Instance?.Of(ws) : null;
            var boss = s is { Alone: true } && s.Stand.Boss is { IsDestroyed: false } b ? b : null;
            Afterimage? have = null;
            for (var i = mgr.LoadedModules.Count - 1; i >= 0; --i)
            {
                var m = mgr.LoadedModules[i];
                if (m is Afterimage x && boss != null && x.PrimaryActor == boss && x._key == s!.Stand.Key && have == null)
                    have = x;
                else if (m.GetType().Name == nameof(Afterimage)) // over, or an older copy of this DLL
                    Unload(mgr, i);
            }
            if (have == null && boss != null)
            {
                if (_last == null || _last.Key != s!.Stand.Key)
                    _last = new(s!.Stand.Key, boss.Position);
                mgr.LoadedModules.Add(have = new(ws, boss, s!, _last));
            }
            return have;
        }
        catch (Exception ex)
        {
            _broken = true; // a radar must never take the rest down
            Service.Log($"[Afterimage] radar without a module off: {ex.GetType().Name}: {ex.Message}");
            return null;
        }
    }

    private static void Unload(BossModuleManager mgr, int i)
    {
        if (_unload != null)
        {
            _unload.Invoke(mgr, [i]);
            return;
        }
        var m = mgr.LoadedModules[i];
        if (mgr.DrawnModule == m)
            mgr.DrawnModule = null;
        mgr.LoadedModules.RemoveAt(i);
        m.Dispose();
    }

    // the floor of this moment, for the radar and for the automatic movement
    public void Look(AIHints hints, Actor me)
    {
        if (_broken)
            return;
        try
        {
            Ground.Look(hints, PrimaryActor.Position, me.Position, WorldState.CurrentTime);
            if (!ReferenceEquals(Arena.Bounds, Ground.Bounds))
                (Arena.Center, Arena.Bounds) = (Ground.Center, Ground.Bounds);
        }
        catch (Exception ex)
        {
            _broken = true;
            Service.Log($"[Afterimage] floor without a module off: {ex.GetType().Name}: {ex.Message}");
        }
    }

    // ---------------------------------------------------------------- what is drawn and said
    private sealed class Seen(BossModule module, FightMemory.Session s) : BossComponent(module)
    {
        public override void DrawArenaBackground(int pcSlot, Actor pc)
        {
            foreach (var a in WorldState.Actors)
            {
                if (a.IsAlly || a.Type is ActorType.Player or ActorType.Pet || a.CastInfo is not { } ci || !ci.IsSpell() || Repairs.ShapeOfAction(ci.Action.ID, a.HitboxRadius) is not { } shape)
                    continue;
                var target = WorldState.Actors.Find(ci.TargetID);
                if (Standin.KindOf(ci.Action.ID, Raid.FindSlot(ci.TargetID), target == null) != null || Standin.Of(ci.Action.ID) is { Type: 2 or 5, Range: >= 30 })
                    continue; // the whole party's, or somebody's own: said below
                shape.Draw(Arena, target != null && target != a ? target.Position : ci.LocXZ, ci.Rotation, ArenaColor.AOE);
            }
            foreach (var d in s.Signs.Dues)
                if (d.Marked && (d.At - WorldState.CurrentTime).TotalSeconds < 6)
                    foreach (var (from, rot) in Signals.Watch.At(d))
                        d.Shape!.Draw(Arena, from, rot, ArenaColor.AOE);
        }

        public override void DrawArenaForeground(int pcSlot, Actor pc)
        {
            foreach (var r in s.Stand.Reads)
                if (r.Radius > 0 && r.Slot >= 0 && Raid[r.Slot] is { IsDead: false } who && r.At >= WorldState.CurrentTime)
                    Arena.AddCircle(who.Position, r.Radius, r.Kind == Standin.Kind.Stack ? ArenaColor.Safe : ArenaColor.Danger, 2);
        }

        public override void AddGlobalHints(GlobalHints hints)
        {
            var now = WorldState.CurrentTime;
            void Say(string what, DateTime at)
            {
                if ((at - now).TotalSeconds is var t && t is > 0 and < 12 && hints.Count < 4)
                    hints.Add($"{what} {t:f1}s");
            }
            foreach (var r in s.Stand.Reads)
                Say(r.Kind switch
                {
                    Standin.Kind.Party => "Party damage",
                    Standin.Kind.Tank => "Tankbuster",
                    Standin.Kind.Spread => r.Slot == PartyState.PlayerSlot ? "Spread (you)" : "Spread",
                    _ => "Stack"
                }, r.At);
            foreach (var d in s.Signs.Dues)
                if (d.What is { Warns: true } w)
                    Say($"{(w.HitsParty ? "Party damage" : "Tankbuster")} (learned)", d.At);
        }
    }
}

// The floor of a fight without a module, on 1y cells around the place the boss was first seen.
//   VBM's own map of the ground, where there is one (it has vnavmesh draw one for every new area by itself)
//   the game's collision, one ray down per 2y at most 4 a frame (LiveFloor): what was ground and is none any more has broken off;
//   where VBM has no map, what never was ground is the edge
// The automatic movement is told only about cells known to have no ground, never the one you stand on.
public sealed class Terrain
{
    private const int Half = 40, W = 2 * Half + 1; // cells each way
    private const int Most = 30;                   // radar radius at most
    private const float Every = 0.5f;              // seconds between two new outlines
    public readonly string Key;
    private readonly int _x0, _z0;                 // world position of cell 0, 0
    private readonly bool[] _wall = new bool[W * W], _gone = new bool[W * W], _had = new bool[W * W];
    private Bitmap? _map;                          // VBM's, as last read
    private bool _read, _dirty = true;
    private Task<Drawn>? _work;                     // the outline and the movement's map take up to 15 ms: off the game's thread
    private readonly float[] _height = new float[W * W]; // yours, when that cell last had ground
    private readonly int[] _asked = [-1, -1, -1, -1];
    private int _i, _j, _sweeps, _goneCount;
    private DateTime _next;
    private (Bitmap Map, WPos Origin, float Cell)? _block;
    public bool Settled { get; private set; }      // it is a real floor by now, not the circle we start with
    public WPos Center { get; private set; }
    public ArenaBounds Bounds { get; private set; } = new ArenaBoundsCircle(25);
    public int Gone => _goneCount;

    public Terrain(string key, WPos boss)
    {
        (Key, Center) = (key, boss);
        (_x0, _z0) = ((int)MathF.Round(boss.X) - Half, (int)MathF.Round(boss.Z) - Half);
    }

    private static int At(int i, int j) => j * W + i;
    private static bool In(int i, int j) => i is >= 0 and < W && j is >= 0 and < W && (i - Half) * (i - Half) + (j - Half) * (j - Half) <= Half * Half;

    public void Look(AIHints hints, WPos boss, WPos me, DateTime now)
    {
        var o = hints.PathfindMapObstacles;
        if (_block is { } ours && ReferenceEquals(o.Bitmap, ours.Map))
            return; // the same frame again: that is our own map, not VBM's
        if (!_read || !ReferenceEquals(o.Bitmap, _map))
            Read(hints);
        // a few cells a frame, round and round; the answers are there one frame later
        var clock = Environment.TickCount64;
        for (var n = 0; n < _asked.Length; ++n)
        {
            if (_asked[n] is var c && c < 0)
                continue;
            _asked[n] = -1;
            var there = LiveFloor.Look(_x0 + c % W, _z0 + c / W, clock, out var height);
            if (there == 0 || !LiveFloor.Feet)
                continue;
            if (there == 1)
                (_had[c], _height[c]) = (true, height);
            // ground seen from about this height before and none now has broken off. From another height it proves nothing
            else if (_had[c] ? MathF.Abs(_height[c] - height) > 1.5f : _map != null)
                continue;
            var gone = there == 2 && (new WPos(_x0 + c % W, _z0 + c / W) - me).LengthSq() > 4;
            if (gone == _gone[c])
                continue;
            _gone[c] = gone;
            _goneCount += gone ? 1 : -1;
            _dirty = true;
        }
        for (var n = 0; n < _asked.Length; ++n)
        {
            for (var tries = 0; tries < W * W / 4; ++tries) // the next one that counts: every second column of every second row
            {
                if ((_i += 2) >= W)
                    (_i, _j) = (0, _j + 2);
                if (_j >= W)
                {
                    _j = 0;
                    if (++_sweeps == 1)
                        _dirty = true;
                }
                if (In(_i, _j) && !_wall[At(_i, _j)])
                    break;
            }
            if (!In(_i, _j) || _wall[At(_i, _j)])
                break; // nothing here to look at
            _asked[n] = At(_i, _j);
            LiveFloor.Look(_x0 + _i, _z0 + _j, clock);
        }
        if (_dirty && _work == null && (now >= _next || (_next - now).TotalSeconds > Every))
        {
            (_dirty, _next) = (false, now.AddSeconds(Every));
            Start(hints, boss, me);
        }
        if (_work is { IsCompleted: true } done)
        {
            _work = null;
            if (done.IsCompletedSuccessfully)
            {
                if (done.Result.Floor is { } f)
                    (Center, Bounds, Settled) = (f.Center, f.Bounds, true);
                _block = done.Result.Block;
            }
        }
        if (_block is { } b && hints.PathfindMapBounds.MapResolution == b.Cell)
        {
            int hw = (int)MathF.Ceiling(hints.PathfindMapBounds.PfHalfWidth / b.Cell), hh = (int)MathF.Ceiling(hints.PathfindMapBounds.PfHalfHeight / b.Cell);
            var c = (hints.PathfindMapCenter - b.Origin) / b.Cell;
            int cx = (int)MathF.Round(c.X), cz = (int)MathF.Round(c.Z);
            if (cx - hw >= 0 && cz - hh >= 0 && cx + hw <= b.Map.Width && cz + hh <= b.Map.Height) // far away from this fight VBM's own map is the better one
                hints.PathfindMapObstacles = new(b.Map, new(cx - hw, cz - hh, cx + hw, cz + hh));
        }
    }

    // VBM's map: where its pixel 0, 0 lies follows from the window it has cut out for this frame
    private static WPos Origin(WPos center, Bitmap.Region o, float px) => center - px * new WDir((o.Rect.Left + o.Rect.Right) / 2, (o.Rect.Top + o.Rect.Bottom) / 2);

    private void Read(AIHints hints)
    {
        var o = hints.PathfindMapObstacles;
        (_map, _read, _dirty) = (o.Bitmap, true, true);
        if (_map is not { } map)
        {
            Array.Clear(_wall);
            return;
        }
        var px = map.PixelSize;
        var from = Origin(hints.PathfindMapCenter, o, px);
        for (var j = 0; j < W; ++j)
            for (var i = 0; i < W; ++i)
            {
                int x = (int)MathF.Floor((_x0 + i - from.X) / px), z = (int)MathF.Floor((_z0 + j - from.Z) / px);
                _wall[At(i, j)] = x < 0 || z < 0 || x >= map.Width || z >= map.Height || map[x, z];
            }
    }

    private readonly record struct Drawn((WPos Center, ArenaBounds Bounds)? Floor, (Bitmap Map, WPos Origin, float Cell)? Block);

    private void Start(AIHints hints, WPos boss, WPos me)
    {
        if (_map == null && _sweeps == 0)
            return; // nothing known yet
        // everything the work needs, as it is now
        var (wall, gone, any, map, o) = ((bool[])_wall.Clone(), (bool[])_gone.Clone(), _goneCount > 0, _map, hints.PathfindMapObstacles);
        var (center, px, turned) = (hints.PathfindMapCenter, hints.PathfindMapBounds.MapResolution, hints.PathfindMapBounds is ArenaBoundsRect { Rotation.Rad: not 0 });
        Drawn Work()
        {
            var cells = new Cells(_x0, _z0, wall, gone, any);
            return new(Outline(cells, boss, me), any && !turned ? Block(cells, map, o, center, px) : null);
        }
        _work = Service.IsMock ? Task.FromResult(Work()) : Task.Run(Work);
    }

    private sealed record Cells(int X0, int Z0, bool[] Wall, bool[] Gone, bool Any)
    {
        // rays look at every second cell: it speaks for its neighbours too
        public bool Lost(int i, int j) => Any && Gone[At(Math.Min(W - 1, (i + 1) / 2 * 2), Math.Min(W - 1, (j + 1) / 2 * 2))];
        public bool Free(int i, int j) => In(i, j) && !Wall[At(i, j)] && !Lost(i, j);
        public (int I, int J) Of(WPos p) => ((int)MathF.Round(p.X) - X0, (int)MathF.Round(p.Z) - Z0);
    }


    private static (WPos, ArenaBounds)? Outline(Cells c, WPos boss, WPos me)
    {
        // what can be walked to from the boss, or from you when it stands on nothing
        var seen = new bool[W * W];
        var open = new Queue<(int, int)>();
        foreach (var p in new[] { boss, me })
        {
            var (ci, cj) = c.Of(p);
            for (var d = 0; d < 9 && open.Count == 0; ++d)
                if (c.Free(ci + d % 3 - 1, cj + d / 3 - 1))
                    open.Enqueue((ci + d % 3 - 1, cj + d / 3 - 1));
            if (open.Count > 0)
                break;
        }
        if (open.Count == 0)
            return null;
        seen[At(open.Peek().Item1, open.Peek().Item2)] = true;
        List<(int I, int J)> floor = [];
        while (open.Count > 0)
        {
            var (i, j) = open.Dequeue();
            floor.Add((i, j));
            foreach (var (a, b) in new[] { (i + 1, j), (i - 1, j), (i, j + 1), (i, j - 1) })
                if (c.Free(a, b) && !seen[At(a, b)])
                {
                    seen[At(a, b)] = true;
                    open.Enqueue((a, b));
                }
        }
        if (floor.Count < 60)
            return null; // a ledge, not an arena
        float mi = 0, mj = 0;
        foreach (var (i, j) in floor)
            (mi, mj) = (mi + i, mj + j);
        (mi, mj) = (mi / floor.Count, mj / floor.Count);
        if (floor.Exists(f => (f.I - mi) * (f.I - mi) + (f.J - mj) * (f.J - mj) > Most * Most)) // the way in belongs to it as well: cut it off
        {
            floor.RemoveAll(f => (f.I - mi) * (f.I - mi) + (f.J - mj) * (f.J - mj) > Most * Most);
            if (floor.Count < 60)
                return null;
        }
        int i0 = floor.Min(f => f.I), i1 = floor.Max(f => f.I), j0 = floor.Min(f => f.J), j1 = floor.Max(f => f.J);
        var center = new WPos(c.X0 + (i0 + i1) / 2f, c.Z0 + (j0 + j1) / 2f);
        var radius = MathF.Max(i1 - i0 + 1, j1 - j0 + 1) / 2f;
        // rows of cells -> one outline
        var on = new bool[W * W];
        foreach (var (i, j) in floor)
            on[At(i, j)] = true;
        var rows = new PolygonClipper.Operand();
        for (var j = j0; j <= j1; ++j)
            for (var i = i0; i <= i1; ++i)
            {
                if (!on[At(i, j)])
                    continue;
                var end = i;
                while (end < i1 && on[At(end + 1, j)])
                    ++end;
                float l = c.X0 + i - 0.5f - center.X, r = c.X0 + end + 0.5f - center.X, t = c.Z0 + j - 0.5f - center.Z;
                rows.AddContour(new WDir[] { new(l, t), new(r, t), new(r, t + 1), new(l, t + 1) }.AsEnumerable());
                i = end;
            }
        var poly = new PolygonClipper().Simplify(rows, Clipper2Lib.FillRule.NonZero);
        var smooth = new RelSimplifiedComplexPolygon([.. poly.Parts.Select(Smooth).OfType<RelPolygonWithHoles>()]);
        if (smooth.Parts.Count == 0)
            return null;
        return (center, new ArenaBoundsCustom(radius, smooth));
    }

    private static RelPolygonWithHoles? Smooth(RelPolygonWithHoles p)
    {
        var outer = Smooth(p.Exterior);
        if (outer.Count < 3)
            return null;
        var res = new RelPolygonWithHoles(outer);
        foreach (var h in p.Holes)
            if (Smooth(p.Interior(h)) is { Count: >= 3 } hole)
                res.AddHole(hole);
        return res;
    }

    // stairs to slopes: the middle of every cell edge, then only the points the line needs
    private static List<WDir> Smooth(ReadOnlySpan<WDir> line)
    {
        List<WDir> mid = [];
        for (var i = 0; i < line.Length; ++i)
        {
            var (a, b) = (line[i], line[(i + 1) % line.Length]);
            var n = Math.Max(1, (int)MathF.Round((b - a).Length()));
            for (var k = 0; k < n; ++k)
                mid.Add(a + (k + 0.5f) / n * (b - a));
        }
        if (mid.Count < 8)
            return mid;
        var far = 0; // two ends for the thinning: the first point and the one farthest from it
        for (var i = 1; i < mid.Count; ++i)
            if ((mid[i] - mid[0]).LengthSq() > (mid[far] - mid[0]).LengthSq())
                far = i;
        List<WDir> res = [];
        Thin(mid, 0, far, res);
        mid.Add(mid[0]);
        Thin(mid, far, mid.Count - 1, res);
        return res;
    }

    private static void Thin(List<WDir> p, int a, int b, List<WDir> to)
    {
        var (worst, at) = (0.6f, -1);
        var d = p[b] - p[a];
        var len = MathF.Max(0.001f, d.Length());
        for (var i = a + 1; i < b; ++i)
            if (MathF.Abs(d.Cross(p[i] - p[a])) / len is var off && off > worst)
                (worst, at) = (off, i);
        if (at < 0)
        {
            to.Add(p[a]);
            return;
        }
        Thin(p, a, at, to);
        Thin(p, at, b, to);
    }

    // VBM's map plus the holes, for its path finding. None while there is nothing to add
    private static (Bitmap, WPos, float) Block(Cells c, Bitmap? map, Bitmap.Region o, WPos center, float px)
    {
        var half = (int)MathF.Ceiling((Half + 36) / px); // as far as a window around you can reach
        // on VBM's own pixel grid
        var mid = new WPos(c.X0 + Half, c.Z0 + Half);
        var steps = (mid - center) / px;
        var origin = center + px * new WDir(MathF.Round(steps.X) - half, MathF.Round(steps.Z) - half);
        var bmp = new Bitmap(2 * half, 2 * half, default, default, (int)MathF.Round(1024 / px));
        var from = map != null ? Origin(center, o, px) : default;
        int dx = (int)MathF.Round((origin.X - from.X) / px), dz = (int)MathF.Round((origin.Z - from.Z) / px);
        for (var z = 0; z < bmp.Height; ++z)
            for (var x = 0; x < bmp.Width; ++x)
            {
                var wall = map is { } m && (x + dx < 0 || z + dz < 0 || x + dx >= m.Width || z + dz >= m.Height || m[x + dx, z + dz]);
                if (!wall)
                {
                    var (i, j) = c.Of(origin + px * new WDir(x + 0.5f, z + 0.5f));
                    wall = In(i, j) && c.Lost(i, j);
                }
                if (wall)
                    bmp[x, z] = true;
            }
        return (bmp, origin, px);
    }
}
