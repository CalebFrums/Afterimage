using System.Numerics;
using System.Reflection;
using Dalamud.Bindings.ImGui;
using AfterimageBrain;

namespace BossMod.Autorotation.Custom;

// Everything VBM's radar shows, handed to the Afterimage window as plain numbers in the game's own coordinates.
//
// The fight module (VBM's own, one from another module pack, or our stand-in) draws itself exactly as it
// does on VBM's radar, only into a draw list nobody shows; the triangles are then turned back into places in the arena. So every
// danger zone, safe spot, tether, tower and marker of every module is there, today's and future ones, without knowing any of them.
// On top of that what VBM's radar does not show: a map of how many seconds are left before each place turns deadly (the zones
// VBM's own movement works with), the nearest way out of them, hits that are coming, where to stand on the boss, and the places to be
// in: every closed green outline (VBM draws towers, stacks and safe spots that way) as an area, with who it needs, and the part of the
// floor that stays good when the next blow lands.
//
// Called by the window while it draws (ImGui must be drawing a window), about 15 times a second and only while it is open.
public static class RadarFeed
{
    public const string Key = "Afterimage.Radar";   // Func<object[]?>, see Read
    public const string PulseKey = "Afterimage.Pulse"; // Func<int>: 0 = no boss, 1 = there is one, 2 = the fight is on
    public const float Never = 999;

    // Guard's, every frame it runs. All three live as long as VBM does, so the radar stays when a preset is switched off
    public static BossModuleManager? Manager;
    public static AIHints? Hints;
    public static BossModule? Stand;       // our own module while VBM has none

    // which layer a triangle was drawn in, and what its colour means on VBM's radar
    public enum Layer { Ground, Front }
    public enum Kind { Other, Aoe, SafeInside, Danger, Safe, Me, Enemy, Object, Marked, Mate, Vulnerable, Border, Floor, Trap, Go }
    public const int People = 13, Calls = 3, Arrows = 5, Marks = 4, Goals = 10; // numbers a row
    [Flags] public enum Is { Me = 1, Dead = 2, Foe = 4, Boss = 8, Targetable = 16, MyTarget = 32, Focus = 64, Fighting = 128, Casting = 256, Alliance = 512 }

    public static void Publish()
    {
        var read = new Func<object[]?>(Read);
        AppDomain.CurrentDomain.SetData(Key, read);
        Deeds.Ours = () => ReferenceEquals(AppDomain.CurrentDomain.GetData(Key), read);
        AppDomain.CurrentDomain.SetData(PulseKey, new Func<int>(Pulse));
        new Thread(Warm) { IsBackground = true, Priority = ThreadPriority.Lowest, Name = "Afterimage warm-up" }.Start();
    }

    // .NET translates a method when it is called for the first time: the first reading of a fight took 40 ms, right at the pull. So all that
    // the feed uses is translated when the module is loaded, on a thread that gives way to everything else
    public static void Warm()
    {
        foreach (var type in typeof(RadarFeed).Assembly.GetTypes())
        {
            var top = type;
            while (top.DeclaringType is { } outer)
                top = outer;
            if (type.ContainsGenericParameters || top.Name is not (nameof(RadarFeed) or nameof(Deeds) or nameof(LearnedSpots) or nameof(LiveFloor) or nameof(Terrain) or nameof(Afterimage)))
                continue;
            foreach (var m in type.GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                if (m is MethodInfo { IsAbstract: false, ContainsGenericParameters: false } f)
                    try
                    {
                        System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(f.MethodHandle);
                    }
                    catch { } // then when it is needed, as always
        }
    }

    // ---------------------------------------------------------------- is there a boss?
    private static (DateTime At, long Seen) _alive;
    private static bool Alive(WorldState ws)
    {
        if (Service.IsMock)
            return true;
        var now = Environment.TickCount64;
        if (ws.CurrentTime != _alive.At)
            _alive = (ws.CurrentTime, now);
        return now - _alive.Seen < 2000; // VBM was switched off: its clock stands still
    }

    private static BossModule? Module()
    {
        if (Manager is not { } bmm || !Alive(bmm.WorldState) || bmm.WorldState.IsPvPArea)
            return null;
        if (bmm.ActiveModule is { } a)
            return a;
        if (Stand is { PrimaryActor.IsDestroyed: false } s && ReferenceEquals(s.WorldState, bmm.WorldState))
            return s;
        return bmm.DrawnModule is { } d && d.GetType().Name != "DemoModule" ? d : null;
    }

    private static int Pulse()
    {
        try
        {
            return Module() is not { } m ? 0 : m.StateMachine.ActiveState != null || m == Stand ? 2 : 1;
        }
        catch
        {
            return 0;
        }
    }

    // ---------------------------------------------------------------- the answer
    private static readonly HashSet<string> _broken = [];
    private static void Once(string what, Exception ex)
    {
        if (_broken.Count < 50 && _broken.Add(what))
            Service.Log($"[Afterimage] radar feed, {what}: {ex.GetType().Name}: {ex.Message}");
    }
    public static int Failures => _broken.Count;            // testers
    public static IEnumerable<string> Broken => _broken;
    public static readonly long[] Spent = new long[6];      // testers: ticks of the last answer: drawing, danger map, way out, people, words, the rest
    public static readonly long[] Wasted = new long[6];     // testers: and the bytes each of them left for the collector
    private static long _mark, _bytes;
    private static void Lap(int what)
    {
        var (t, b) = (System.Diagnostics.Stopwatch.GetTimestamp(), GC.GetAllocatedBytesForCurrentThread());
        (Spent[what], Wasted[what], _mark, _bytes) = (Spent[what] + t - _mark, Wasted[what] + b - _bytes, t, b);
    }

    // [0] int 1            the version of this layout
    // [1] float[]          centre x, z, radius, camera (radians), seconds into the fight (-1 = not yet), countdown (-1 = none), pulse
    // [2] float[]          triangles: x, z three times
    // [3] int[]            one a triangle: Kind | Layer << 8 | which place to be in << 16 (Kind.Go only)
    // [4] uint[]           one a triangle: the colour VBM gave it (ABGR)
    // [5] float[]          the danger map: x0, z0, cell, columns, rows, then seconds until a place turns deadly (Never = it does not), rows of x
    // [6] float[]          people, People numbers each: x, z, turned to, class, health, Is, hitbox, cast left, cast length, party slot, what VBM thinks of them (Kind), id, target slot
    // [7] string[]         one a person: enemies "name \t what they cast", party members ""
    // [8] string[]         what VBM tells you, "1..." = do something about it now
    // [9] string[]         what VBM tells everybody
    // [10] float[]         arrows VBM shows in the world: from x, z, to x, z, 1 = danger
    // [11] float[]         hits and orders that come, Calls numbers each: what (see Coming), seconds, 1 = it is for you
    // [12] float[]         the way out: seconds until your own place turns deadly (Never), safe x, z (NaN = none), yalms to it, how much of the floor lasts longer than your place (0 = it hits everywhere)
    // [13] string[]        what the module says comes next: "seconds \t name \t hints"
    // [14] float[]         waymarks: which (0-7 = A B C D 1 2 3 4), x, z, 0
    // [15] float[]         where to stand on the boss: x, z, turned to, hitbox, what (0 any, 1 flank, 2 rear, 3 front), soon, right now, yours
    // [16] float[]         places to be in, Goals numbers each: what (1 stack, 2 tower, 3 spot, 4 somebody), x, z, radius, seconds (Never = not known), people inside, needed, most, 1 = it wants you, 1 = you are inside
    // [17] float[]         the floor that stays good when the next blow lands: x0, z0, cell, columns, rows, seconds until then, share of the floor, then yalms from the danger (minus = in it), rows of x; empty = most of the floor is
    // [18] float[]         one a person, Deeds.Row numbers each: what they did last and what hit them last (Deeds.cs)
    private static readonly List<float> _people = [], _deeds = [], _arrows = [], _marks = [];
    private static readonly List<string> _said = [], _tips = [], _all = [], _next = [];
    private static object[]? Read()
    {
        try
        {
            if (Module() is not { } m || m.WorldState.Party.Player() is not { } me)
                return null;
            Array.Clear(Spent);
            Array.Clear(Wasted);
            (_mark, _bytes) = (System.Diagnostics.Stopwatch.GetTimestamp(), GC.GetAllocatedBytesForCurrentThread());
            var ws = m.WorldState;
            var now = ws.CurrentTime;
            var pulse = Pulse();
            var (tris, info, cols) = Drawing(m, me);
            Lap(0);
            var heat = Heat(m, now, me, out var way, out var stays);
            Lap(1);
            var goals = Places(m, me, now, heat, ref tris, ref info, ref cols);
            Lap(5);
            // lists that stay: they are copied into the answer, at the size they have then
            var (people, said, deeds, tips, all, next, arrows, marks) = (_people, _said, _deeds, _tips, _all, _next, _arrows, _marks);
            people.Clear(); said.Clear(); deeds.Clear(); tips.Clear(); all.Clear(); next.Clear(); arrows.Clear(); marks.Clear();
            Deeds.Ask(ws);
            Everybody(m, me, people, said, deeds);
            Lap(3);
            try
            {
                foreach (var (text, risk) in m.CalculateHintsForRaidMember(PartyState.PlayerSlot, me))
                    if (tips.Count < 8 && !string.IsNullOrWhiteSpace(text))
                        tips.Add((risk ? "1" : "0") + text);
                foreach (var text in m.CalculateGlobalHints())
                    if (all.Count < 6 && !string.IsNullOrWhiteSpace(text))
                        all.Add(text);
                foreach (var (from, to, col) in m.CalculateMovementHintsForRaidMember(PartyState.PlayerSlot, me))
                    if (arrows.Count < 12 * Arrows)
                        arrows.AddRange((ReadOnlySpan<float>)[from.X, from.Z, to.X, to.Z, KindOf(col) is Kind.Danger or Kind.Enemy or Kind.Aoe ? 1 : 0]);
            }
            catch (Exception ex)
            {
                Once("hints of " + m.GetType().Name, ex);
            }
            Lap(4);
            Ahead(m, next);
            for (var i = 0; i < 8; ++i)
                if (ws.Waymarks.GetFieldMark(i) is { } w)
                    marks.AddRange((ReadOnlySpan<float>)[i, w.X, w.Z, 0]);
            var coming = Coming(me, now);
            var place = Place(me);
            Lap(4);
            var stood = m.StateMachine.ActiveState != null ? m.StateMachine.TimeSinceActivation : -1;
            return [1, new float[] { m.Center.X, m.Center.Z, m.Bounds.Radius, ws.Client.CameraAzimuth.Rad, stood, ws.Client.CountdownRemaining ?? -1, pulse },
                tris, info, cols, heat, people.ToArray(), said.ToArray(), tips.ToArray(), all.ToArray(), arrows.ToArray(), coming, way, next.ToArray(), marks.ToArray(), place, goals, stays, deeds.ToArray()];
        }
        catch (Exception ex)
        {
            Once("everything", ex);
            return null;
        }
    }

    // ---------------------------------------------------------------- the drawing itself
    private delegate void Draws(BossModule m, int slot, Actor pc);
    private static readonly Draws? _back = Hook("DrawArenaBackground"), _front = Hook("DrawArenaForeground");
    private static Draws? Hook(string name)
        => typeof(BossModule).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, [typeof(int), typeof(Actor)])?.CreateDelegate<Draws>();

    private static unsafe (float[], int[], uint[]) Drawing(BossModule m, Actor me)
    {
        var win = ImGuiP.GetCurrentWindow();
        if (win.Handle == null || win.Handle->DrawList == null)
            return ([], [], []);
        var shown = win.Handle->DrawList;
        var dc = &win.Handle->DC;
        var (cur, prev, max, ideal, line, before) = (dc->CursorPos, dc->CursorPosPrevLine, dc->CursorMaxPos, dc->IdealMaxPos, dc->CurrLineSize, dc->PrevLineSize);
        var own = ImGui.ImDrawList(ImGui.GetDrawListSharedData());
        try
        {
            own._ResetForNewFrame();
            own.PushClipRectFullScreen();
            own.PushTextureID(shown->CmdHeader.TextureId);
            own.Flags = ImDrawListFlags.None;       // no soft edges: they would come back as extra triangles
            win.Handle->DrawList = own.Handle;
            var slot = PartyState.PlayerSlot;
            var front = 0;
            m.Arena.Begin(default);
            try
            {
                // no lambdas, and a name only for what broke: a module of 30 parts left 10 KB an answer behind for those alone
                try { _back?.Invoke(m, slot, me); }
                catch (Exception ex) { Once(m.GetType().Name + " ground", ex); }
                foreach (var c in m.Components)
                    try
                    {
                        if (c is LearnedSpots own1)
                            own1.Repaired(); // its dots reach the window another way
                        else
                            c.DrawArenaBackground(slot, me);
                    }
                    catch (Exception ex) { Once(c is LearnedSpots ? "repairs" : c.GetType().Name + " ground", ex); }
                front = own.IdxBuffer.Size;
                try { _front?.Invoke(m, slot, me); }
                catch (Exception ex) { Once(m.GetType().Name + " front", ex); }
                foreach (var c in m.Components)
                    if (c is not LearnedSpots)
                        try { c.DrawArenaForeground(slot, me); }
                        catch (Exception ex) { Once(c.GetType().Name + " front", ex); }
            }
            finally
            {
                m.Arena.End();
            }
            return Undo(own.Handle, front, m.Arena.ScreenCenter, m.Bounds.Radius / m.Arena.ScreenHalfSize, m.Center);
        }
        finally
        {
            win.Handle->DrawList = shown;
            (dc->CursorPos, dc->CursorPosPrevLine, dc->CursorMaxPos, dc->IdealMaxPos, dc->CurrLineSize, dc->PrevLineSize) = (cur, prev, max, ideal, line, before);
            own.Destroy();
        }
    }

    private const int MostTriangles = 6000;
    private static (float[] Tris, int[] Info, uint[] Cols) _work = (new float[6 * 512], new int[512], new uint[512]);
    private static readonly List<WPos[]> _loops = [];
    private static readonly List<Vector2> _line = [];
    private static unsafe (float[], int[], uint[]) Undo(ImDrawList* dl, int front, Vector2 mid, float by, WPos centre)
    {
        var most = Math.Min(MostTriangles, dl->IdxBuffer.Size / 3);
        // worked out in arrays that stay: the list holds thousands of triangles (letters, lines), the answer a few dozen of them
        if (_work.Info.Length < most)
        {
            var room = Math.Min(MostTriangles, Math.Max(most, 2 * _work.Info.Length));
            _work = (new float[6 * room], new int[room], new uint[room]);
        }
        var (tris, info, cols, n) = (_work.Tris, _work.Info, _work.Cols, 0);
        var (lastCol, lastKind) = (0u, Kind.Other);
        _loops.Clear();
        _line.Clear();
        var (began, end) = (0, default(Vector2));
        for (var c = 0; c < dl->CmdBuffer.Size; ++c)
        {
            ref var cmd = ref dl->CmdBuffer.Data[c];
            if (cmd.UserCallback != null)
                continue;
            for (var i = 0u; i + 2 < cmd.ElemCount && n < most; i += 3)
            {
                var at = cmd.IdxOffset + i;
                ref var a = ref dl->VtxBuffer.Data[cmd.VtxOffset + dl->IdxBuffer.Data[at]];
                ref var b = ref dl->VtxBuffer.Data[cmd.VtxOffset + dl->IdxBuffer.Data[at + 1]];
                ref var d = ref dl->VtxBuffer.Data[cmd.VtxOffset + dl->IdxBuffer.Data[at + 2]];
                if ((a.Col | b.Col | d.Col) >> 24 == 0 || a.Uv != b.Uv || a.Uv != d.Uv)
                    continue; // nothing to see, or a letter
                if ((a.Col & 0xFFFFFF) == 0)
                    continue; // black: the shadow behind a line
                var area = (b.Pos.X - a.Pos.X) * (d.Pos.Y - a.Pos.Y) - (b.Pos.Y - a.Pos.Y) * (d.Pos.X - a.Pos.X);
                if (!float.IsFinite(area) || area is > -0.02f and < 0.02f)
                    continue;
                if (a.Col != lastCol)
                    (lastCol, lastKind) = (a.Col, KindOf(a.Col));
                // a line in green: a chain of thin quads. When it comes back to where it began, it goes around a place to be in
                if (lastKind == Kind.Safe && i + 5 < cmd.ElemCount && dl->IdxBuffer.Data[at + 3] == dl->IdxBuffer.Data[at] && dl->IdxBuffer.Data[at + 4] == dl->IdxBuffer.Data[at + 2] && n + 1 < most)
                {
                    var last = dl->VtxBuffer.Data[cmd.VtxOffset + dl->IdxBuffer.Data[at + 5]].Pos;
                    if (Vector2.DistanceSquared(a.Pos, last) < 100 && Vector2.DistanceSquared(b.Pos, d.Pos) < 100)
                    {
                        var (from, to) = ((a.Pos + last) / 2, (b.Pos + d.Pos) / 2);
                        if (_line.Count == 0 || Vector2.DistanceSquared(end, from) > 0.01f)
                        {
                            _line.Clear();
                            _line.Add(from);
                            began = n;
                        }
                        end = to;
                        if (_line.Count > 2 && Vector2.DistanceSquared(_line[0], to) < 0.01f)
                        {
                            if (_loops.Count < 24)
                            {
                                _loops.Add([.. _line.Select(q => new WPos(centre.X + (q.X - mid.X) * by, centre.Z + (q.Y - mid.Y) * by))]);
                                n = began;      // the window draws its own rim around the place
                                _line.Clear();
                                i += 3;
                                continue;
                            }
                            _line.Clear();
                        }
                        else if (_line.Count < 400)
                            _line.Add(to);
                    }
                }
                var o = 6 * n;
                (tris[o], tris[o + 1]) = (centre.X + (a.Pos.X - mid.X) * by, centre.Z + (a.Pos.Y - mid.Y) * by);
                (tris[o + 2], tris[o + 3]) = (centre.X + (b.Pos.X - mid.X) * by, centre.Z + (b.Pos.Y - mid.Y) * by);
                (tris[o + 4], tris[o + 5]) = (centre.X + (d.Pos.X - mid.X) * by, centre.Z + (d.Pos.Y - mid.Y) * by);
                info[n] = (int)lastKind | (int)(at < front ? Layer.Ground : Layer.Front) << 8;
                cols[n++] = a.Col;
            }
        }
        return (tris[..(6 * n)], info[..n], cols[..n]);
    }

    // the colours can be chosen in VBM's settings, so ask for them instead of knowing them
    private static Kind KindOf(uint col)
    {
        if (col == 0)
            return Kind.Danger; // VBM's own default
        ReadOnlySpan<(uint Col, Kind Kind)> known = [(ArenaColor.AOE, Kind.Aoe), (ArenaColor.SafeFromAOE, Kind.SafeInside), (ArenaColor.Danger, Kind.Danger), (ArenaColor.Safe, Kind.Safe), (ArenaColor.Enemy, Kind.Enemy),
            (ArenaColor.PC, Kind.Me), (ArenaColor.Object, Kind.Object), (ArenaColor.PlayerInteresting, Kind.Marked), (ArenaColor.PlayerGeneric, Kind.Mate), (ArenaColor.Vulnerable, Kind.Vulnerable), (ArenaColor.Border, Kind.Border),
            (ArenaColor.Background, Kind.Floor), (ArenaColor.Trap, Kind.Trap)];
        foreach (var (c, k) in known)
            if (c == col)
                return k;
        foreach (var (c, k) in known) // the same colour, more or less see-through
            if ((c & 0xFFFFFF) == (col & 0xFFFFFF))
                return k;
        return Kind.Other;
    }

    // ---------------------------------------------------------------- how long is each place safe?
    private const int Cells = 40;
    private static float[] _secs = [], _xs = [], _zs = [], _near = [];
    private static WPos? _safe;
    // two of each in turn: the window looks at the last answer until it has the next one
    private static readonly float[][] _maps = [new float[5 + Cells * Cells], new float[5 + Cells * Cells]], _fields = [new float[7 + Cells * Cells], new float[7 + Cells * Cells]];
    private static int _turn;

    // which of the cells are floor, and how far from its rim (yalms, minus = outside). Asking an arena of an odd shape takes long, and the
    // answer stays the same until the arena changes
    private static ArenaBounds? _floorOf;
    private static readonly bool[] _floor = new bool[Cells * Cells];
    private static readonly float[] _rim = new float[Cells * Cells];
    private static int _floorCells;
    private static void Floor(ArenaBounds b, float r, float cell)
    {
        if (ReferenceEquals(b, _floorOf))
            return;
        _floorCells = 0;
        for (var n = 0; n < Cells * Cells; ++n)
        {
            var off = new WDir(-r + cell / 2 + n % Cells * cell, -r + cell / 2 + n / Cells * cell);
            _floor[n] = b.Contains(off);
            _rim[n] = b switch
            {
                ArenaBoundsCircle c => c.Radius - off.Length(),
                ArenaBoundsRect q when q.Rotation == default => MathF.Min(q.HalfWidth - MathF.Abs(off.X), q.HalfHeight - MathF.Abs(off.Z)),
                ArenaBoundsSquare q => q.Radius - MathF.Max(MathF.Abs(off.X), MathF.Abs(off.Z)),
                _ => _floor[n] ? 0.5f * cell : -0.5f * cell,
            };
            if (_floor[n])
                ++_floorCells;
        }
        _floorOf = b;
    }

    // Most of VBM's zones (an AOE of a GenericAOEs part) build their shape anew for every question they are asked: 220 bytes each, 200
    // questions a zone, 15 times a second, which was most of what an answer left behind for the collector. Here the shape is built once a
    // zone. That leans on how VBM is made inside, so two of its answers are compared with VBM's own first, and where they differ, or VBM
    // is made differently one day, VBM's own way is used
    [System.Runtime.CompilerServices.UnsafeAccessor(System.Runtime.CompilerServices.UnsafeAccessorKind.Field, Name = "SdfCont")]
    private static extern ref DistFn Cont(ref Sdf s);
    private static bool _once = true;
    public static bool Slow;                // testers: VBM's own way always
    public static int Built, Plain;         // testers: zones asked the one way and the other
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static Func<WVec, Vector<float>>? BuiltOnce(Sdf sdf, WVec here, WVec there)
    {
        if (sdf.Type != Sdf.SdfType.Continuous || Cont(ref sdf).Call is not { Target: Components.GenericAOEs.AOEInstance aoe })
            return null;
        try
        {
            var fn = aoe.Shape.Distance(aoe.Origin, aoe.Rotation).Inverted(aoe.Inverted).Call;   // what its Distance does at every question
            return fn != null && fn(here) == sdf.Distance(here) && fn(there) == sdf.Distance(there) ? fn : null;
        }
        catch
        {
            return null;    // this zone's own trouble: asked VBM's way, it is reported there
        }
    }

    // seconds until zones there go off; places outside the arena count as deadly now
    private static float[] Heat(BossModule m, DateTime now, Actor me, out float[] way, out float[] stays)
    {
        way = [Never, float.NaN, float.NaN, 0, 1];
        stays = [];
        if (Hints is not { } h || h.ForbiddenZones.Count == 0)
        {
            _safe = null;
            return [];
        }
        var r = MathF.Min(m.Bounds.Radius, 60);
        var cell = 2 * r / Cells;
        var (x0, z0) = (m.Center.X - r + cell / 2, m.Center.Z - r + cell / 2);
        var lanes = Vector<float>.Count;
        var room = (Cells * Cells + lanes - 1) / lanes * lanes;
        if (_secs.Length != room)
            (_secs, _xs, _zs, _near) = (new float[room], new float[room], new float[room], new float[room]);
        for (var i = 0; i < room; ++i)
            (_xs[i], _zs[i], _secs[i], _near[i]) = (x0 + i % Cells * cell, z0 + i / Cells * cell, Never, Never);
        // no time given = now; the far future = "better not", nothing that goes off
        float Until(DateTime at) => at == default ? 0 : MathF.Max(0, (float)(at - now).TotalSeconds);
        // the next blow: everything that lands together with the first one, and what burns already
        var blow = Never;
        foreach (var (_, act, _) in h.ForbiddenZones)
            if (Until(act) is > 0.01f and var s && s < blow)
                blow = s;
        var mine = Never;
        var any = false;
        foreach (var (sdf, act, _) in h.ForbiddenZones)
        {
            var secs = Until(act);
            if (secs > 60)
                continue;
            try
            {
                any = true;
                var when = new Vector<float>(secs);
                var first = blow <= 12 ? secs <= blow + 0.7f : secs <= 0.01f;
                Func<WVec, Vector<float>>? once = null;
                if (_once && !Slow)
                    try
                    {
                        var mid = (Cells / 2 * Cells + Cells / 2) / lanes * lanes;
                        once = BuiltOnce(sdf, new WVec(new Vector<float>(_xs, mid), new Vector<float>(_zs, mid)), new WVec(new Vector<float>(_xs, 0), new Vector<float>(_zs, 0)));
                    }
                    catch (Exception ex)
                    {
                        _once = false;      // VBM is made differently inside now: its own way from here on
                        Once("building a zone's shape once", ex);
                    }
                if (once != null) ++Built; else ++Plain;
                for (var i = 0; i < room; i += lanes)
                {
                    var p = new WVec(new Vector<float>(_xs, i), new Vector<float>(_zs, i));
                    var d = once != null ? once(p) : sdf.Distance(p);
                    var was = new Vector<float>(_secs, i);
                    Vector.ConditionalSelect(Vector.LessThan(d, Vector<float>.Zero), Vector.Min(was, when), was).CopyTo(_secs, i);
                    if (first)
                        Vector.Min(new Vector<float>(_near, i), d).CopyTo(_near, i);
                }
                if (secs < mine && sdf.Distance(me.Position) < 0)
                    mine = secs;
            }
            catch (Exception ex)
            {
                Once("a zone in " + m.GetType().Name, ex);
            }
        }
        if (!any)
        {
            _safe = null;
            return [];
        }
        Floor(m.Bounds, r, cell);
        _turn ^= 1;
        var res = _maps[_turn];
        (res[0], res[1], res[2], res[3], res[4]) = (x0, z0, cell, Cells, Cells);
        Array.Copy(_secs, 0, res, 5, Cells * Cells);
        // what is left of the floor then. Only worth a picture while that is little, or while you stand in the wrong part
        var good = 0;
        for (var i = 0; i < Cells * Cells; ++i)
            if (_floor[i] && _near[i] > 0)
                ++good;
        var share = _floorCells == 0 ? 0 : good / (float)_floorCells;
        if ((blow <= 12 || mine <= 0.01f) && good > 0 && share < (mine < Never ? 0.75f : 0.55f))
        {
            stays = _fields[_turn];
            (stays[0], stays[1], stays[2], stays[3], stays[4], stays[5], stays[6]) = (x0, z0, cell, Cells, Cells, blow <= 12 ? blow : 0, share);
            for (var i = 0; i < Cells * Cells; ++i)
                stays[7 + i] = Math.Clamp(MathF.Min(_near[i], _rim[i]), -9, 9);
        }
        way[0] = mine;
        Lap(1);
        if (mine < Never && !me.IsDead)
            WayOut(me.Position, res, mine, way);
        else
            _safe = null;
        Lap(2);
        return res;
    }

    // seconds until a place turns deadly by the map just made
    private static float At(float[] heat, float x, float z)
    {
        var (i, j) = ((int)MathF.Round((x - heat[0]) / heat[2]), (int)MathF.Round((z - heat[1]) / heat[2]));
        return i is < 0 or >= Cells || j is < 0 or >= Cells ? 0 : heat[5 + j * Cells + i];
    }

    // ---------------------------------------------------------------- places to be in
    // what the modules know about their towers and stacks. Other module packs bring their own types with the same names, so look at the names
    private readonly record struct Wanted(int What, WPos At, int Least, int Most, DateTime When, bool NotYou);
    private static readonly Dictionary<Type, (FieldInfo Field, int What)[]> _lists = [];
    private static readonly Dictionary<Type, FieldInfo?[]> _rows = [];
    private static readonly List<Wanted> _wanted = [];
    private static void Ask(BossModule m)
    {
        _wanted.Clear();
        foreach (var c in m.Components)
        {
            var type = c.GetType();
            if (!_lists.TryGetValue(type, out var lists))
                _lists[type] = lists = [.. new[] { ("Stacks", 1), ("Towers", 2) }.Select(q => (type.GetField(q.Item1, BindingFlags.Instance | BindingFlags.Public)!, q.Item2)).Where(q => q.Item1 != null)];
            foreach (var (field, what) in lists)
            {
                if (field.GetValue(c) is not System.Collections.IList { Count: > 0 } rows)
                    continue;
                foreach (var row in rows)
                {
                    if (row == null || _wanted.Count >= 40)
                        break;
                    var t = row.GetType();
                    if (!_rows.TryGetValue(t, out var f))
                        _rows[t] = f = [t.GetField("Position"), t.GetField("Target"), t.GetField("MinSoakers") ?? t.GetField("MinSize"), t.GetField("MaxSoakers") ?? t.GetField("MaxSize"), t.GetField("Activation"), t.GetField("ForbiddenSoakers") ?? t.GetField("ForbiddenPlayers")];
                    if ((f[0]?.GetValue(row) as WPos? ?? (f[1]?.GetValue(row) as Actor)?.Position) is { } at)
                        _wanted.Add(new(what, at, f[2]?.GetValue(row) as int? ?? 0, f[3]?.GetValue(row) as int? ?? 0, f[4]?.GetValue(row) as DateTime? ?? default, f[5]?.GetValue(row) is BitMask no && no[PartyState.PlayerSlot]));
                }
            }
        }
    }

    private static bool Around(WPos[] loop, WPos p)
    {
        var inside = false;
        for (int i = 0, j = loop.Length - 1; i < loop.Length; j = i++)
            if (loop[i].Z > p.Z != loop[j].Z > p.Z && p.X < (loop[j].X - loop[i].X) * (p.Z - loop[i].Z) / (loop[j].Z - loop[i].Z) + loop[i].X)
                inside = !inside;
        return inside;
    }

    // the same circle again is the same triangles again
    private static Dictionary<(int, int, int, int), List<RelTriangle>> _cut = [], _cutNext = [];
    private static float[] Places(BossModule m, Actor me, DateTime now, float[] heat, ref float[] tris, ref int[] info, ref uint[] cols)
    {
        if (_loops.Count == 0)
        {
            if (_cut.Count > 0)
                _cut.Clear();
            return [];
        }
        try
        {
            Ask(m);
            List<float> res = [], more = [];
            List<int> of = [];
            _cutNext.Clear();
            for (var k = 0; k < _loops.Count; ++k)
            {
                var loop = _loops[k];
                WDir sum = default;
                foreach (var p in loop)
                    sum += p - m.Center;
                var mid = m.Center + sum / loop.Length;
                float far = 0, near = Never;
                foreach (var p in loop)
                {
                    var l = (p - mid).Length();
                    (far, near) = (MathF.Max(far, l), MathF.Min(near, l));
                }
                var round = loop.Length >= 8 && far - near < 0.1f * far;
                if (far < 0.35f || !float.IsFinite(far))
                    continue;
                // the same place twice
                var twice = false;
                for (var q = 0; q < res.Count; q += Goals)
                    twice |= MathF.Abs(res[q + 1] - mid.X) + MathF.Abs(res[q + 2] - mid.Z) < 0.3f && MathF.Abs(res[q + 3] - far) < 0.3f;
                if (twice)
                    continue;
                // a ring is drawn as two circles, the small one first
                var hole = 0f;
                if (round && k + 1 < _loops.Count && _loops[k + 1] is { Length: >= 8 } next)
                {
                    WDir s2 = default;
                    foreach (var p in next)
                        s2 += p - m.Center;
                    var mid2 = m.Center + s2 / next.Length;
                    var far2 = (next[0] - mid2).Length();
                    if ((mid2 - mid).Length() < 0.1f && far2 > far + 1 && far > 1.5f)
                    {
                        (hole, far) = (far, far2);
                        ++k;
                    }
                }
                int inside = 0, need = 0, most = 0;
                var (at, up) = (mid, far);
                bool In(WPos p) => round ? (p - at).Length() is var l && l <= up && l >= hole : Around(loop, p);
                var you = In(me.Position);
                Actor? on = null;
                foreach (var (_, p) in m.WorldState.Party.WithSlot(false, false, true))
                {
                    if (In(p.Position))
                        ++inside;
                    if ((p.Position - mid).Length() < 0.35f)
                        on = p;
                }
                var (what, when, wants) = (on != null ? far >= 2.5f ? 1 : 4 : 3, Never, true);
                foreach (var w in _wanted)
                    if ((w.At - mid).Length() < 0.6f)
                    {
                        (what, need, most) = (w.What, w.Least, w.Most is > 0 and < 48 ? w.Most : 0);
                        if (w.When != default)
                            when = MathF.Max(0, (float)(w.When - now).TotalSeconds);
                        wants = !w.NotYou && (you || most == 0 || inside < most) && (you || what != 2 || need == 0 || inside < need);
                        break;
                    }
                // no time of its own: when does it burn around it?
                if (when >= Never && heat.Length > 0)
                {
                    var (within, around) = (At(heat, mid.X, mid.Z), Never);
                    if (hole == 0)
                        for (var a = 0; a < 8; ++a)
                            around = MathF.Min(around, m.InBounds(mid + (far + heat[2]) * (45 * a).Degrees().ToDirection()) ? At(heat, mid.X + (far + heat[2]) * MathF.Sin(a * MathF.PI / 4), mid.Z + (far + heat[2]) * MathF.Cos(a * MathF.PI / 4)) : Never);
                    if (around < within - 0.3f && around > 0.01f)
                        when = around;
                }
                var row = res.Count / Goals;
                res.AddRange((ReadOnlySpan<float>)[what, mid.X, mid.Z, far, when, inside, need, most, wants ? 1 : 0, you ? 1 : 0]);
                var key = ((int)MathF.Round((mid.X - m.Center.X) * 20), (int)MathF.Round((mid.Z - m.Center.Z) * 20), (int)MathF.Round(far * 20) * 1000 + loop.Length, (int)MathF.Round((loop[0] - mid).ToAngle().Rad * 50) + (int)(hole * 20) * 1000);
                if (!_cut.TryGetValue(key, out var parts) && !_cutNext.TryGetValue(key, out parts))
                    parts = hole > 0 ? m.Bounds.ClipAndTriangulateDonut(mid - m.Center, hole, far) : m.Bounds.ClipAndTriangulate(loop.Select(p => p - m.Center));
                _cutNext[key] = parts;
                foreach (var t in parts)
                {
                    more.AddRange((ReadOnlySpan<float>)[m.Center.X + t.A.X, m.Center.Z + t.A.Z, m.Center.X + t.B.X, m.Center.Z + t.B.Z, m.Center.X + t.C.X, m.Center.Z + t.C.Z]);
                    of.Add((int)Kind.Go | row << 16);
                }
            }
            (_cut, _cutNext) = (_cutNext, _cut);
            (tris, info, cols) = ([.. tris, .. more], [.. info, .. of], [.. cols, .. Enumerable.Repeat(ArenaColor.SafeFromAOE, of.Count)]);
            return [.. res];
        }
        catch (Exception ex)
        {
            Once("places in " + m.GetType().Name, ex);
            return [];
        }
    }

    // the nearest place that stays good long enough, through nothing that goes off on the way
    private static void WayOut(WPos from, float[] heat, float mine, float[] way)
    {
        const float speed = 6;
        var (x0, z0, cell) = (heat[0], heat[1], heat[2]);
        float Secs(float x, float z) => At(heat, x, z);
        bool OnFloor(float x, float z)
        {
            var (i, j) = ((int)MathF.Round((x - x0) / cell), (int)MathF.Round((z - z0) / cell));
            return i is >= 0 and < Cells && j is >= 0 and < Cells && _floor[j * Cells + i];
        }
        var pass = 0;
        float Cost(float x, float z)
        {
            var p = new WPos(x, z);
            var far = (p - from).Length();
            var there = far / speed + 0.2f;
            // it must hold, and so must the four places around it; where nothing is that good, a small one will do, or one that at least lasts longer
            var hold = Secs(x, z);
            if (pass == 0)
                hold = MathF.Min(hold, MathF.Min(MathF.Min(Secs(x + cell, z), Secs(x - cell, z)), MathF.Min(Secs(x, z + cell), Secs(x, z - cell))));
            if (hold < (pass == 2 ? mine : MathF.Max(mine, there)) + (pass == 0 ? 1.5f : 0.4f) || !OnFloor(x, z))
                return float.MaxValue;
            var cost = far;
            var steps = Math.Clamp((int)(far / cell), 1, 24);
            for (var k = 1; k < steps; ++k)
            {
                var f = k / (float)steps;
                var (x1, z1) = (from.X + (x - from.X) * f, from.Z + (z - from.Z) * f);
                if (Secs(x1, z1) < there * f + 0.1f)
                    cost += 1.5f * cell;           // burning ground on the way, or a gap in the floor
                else if (!OnFloor(x1, z1))
                    cost += 4 * cell;
            }
            return cost;
        }
        var (best, bx, bz) = (float.MaxValue, 0f, 0f);
        void Search()
        {
            for (var n = 0; n < Cells * Cells; ++n)
            {
                if (!_floor[n] || heat[5 + n] <= mine)
                    continue;
                var (x, z) = (x0 + n % Cells * cell, z0 + n / Cells * cell);
                if ((new WPos(x, z) - from).LengthSq() >= best * best)
                    continue;
                var c = Cost(x, z);
                if (c < best)
                    (best, bx, bz) = (c, x, z);
            }
        }
        int floor = 0, better = 0;
        for (var n = 0; n < Cells * Cells; n += 3)
            if (_floor[n])
            {
                ++floor;
                if (heat[5 + n] > mine)
                    ++better;
            }
        way[4] = floor == 0 ? 0 : better / (float)floor;
        if (better > 0)
            for (; pass < 3 && best == float.MaxValue; ++pass)
                Search();
        pass = Math.Min(2, Math.Max(0, pass - 1)); // judge the old one by the measure the new one was found with
        if (best == float.MaxValue)
        {
            _safe = null;
            return;
        }
        // stay with the one said before while it is nearly as good: an arrow that jumps about helps nobody
        if (_safe is { } old && Cost(old.X, old.Z) is var again && again < best + 2.5f)
            (bx, bz) = (old.X, old.Z);
        _safe = new(bx, bz);
        (way[1], way[2], way[3]) = (bx, bz, (_safe.Value - from).Length());
    }

    // ---------------------------------------------------------------- who is where
    private static void Everybody(BossModule m, Actor me, List<float> to, List<string> said, List<float> deeds)
    {
        var ws = m.WorldState;
        var focus = ws.Client.FocusTargetId;
        void Add(Actor a, int slot, Is who, Kind mark, string text)
        {
            var ci = a.CastInfo;
            if (a.IsDead) who |= Is.Dead;
            if (a.IsTargetable) who |= Is.Targetable;
            if (a.InstanceID == me.TargetID) who |= Is.MyTarget;
            if (a.InstanceID == focus) who |= Is.Focus;
            if (a.InCombat) who |= Is.Fighting;
            if (ci != null) who |= Is.Casting;
            to.AddRange((ReadOnlySpan<float>)[a.Position.X, a.Position.Z, a.Rotation.Rad, (int)a.Class, a.HPMP.MaxHP > 0 ? Math.Clamp(a.HPMP.CurHP / (float)a.HPMP.MaxHP, 0, 1) : 1, (int)who, a.HitboxRadius,
                ci?.NPCRemainingTime ?? 0, ci?.NPCTotalTime ?? 0, slot, (int)mark, a.InstanceID % 1000003, ws.Party.FindSlot(a.TargetID)]);
            said.Add(text);
            Deeds.Add(a, ws.CurrentTime, deeds);
        }
        foreach (var (slot, p) in ws.Party.WithSlot(true, false, true))
        {
            if (slot >= PartyState.MaxPartySize)
            {
                // the other two alliances of a big raid: place, job and health, nothing VBM would have to work out
                if (slot < PartyState.MaxAllianceSize && (p.Position - m.Center).LengthSq() < (m.Bounds.Radius + 10) * (m.Bounds.Radius + 10))
                    Add(p, slot, Is.Alliance, Kind.Mate, "");
                continue;
            }
            var mark = Kind.Mate;
            if (p != me)
            {
                // the same question VBM's radar asks: does anybody matter to you right now, and how much?
                var most = BossComponent.PlayerPriority.Irrelevant;
                foreach (var c in m.Components)
                {
                    try
                    {
                        uint col = 0;
                        var v = c.CalcPriority(PartyState.PlayerSlot, me, slot, p, ref col);
                        if (v > most)
                            (most, mark) = (v, col != 0 ? KindOf(col) : v switch { BossComponent.PlayerPriority.Danger => Kind.Danger, BossComponent.PlayerPriority.Critical => Kind.Vulnerable, BossComponent.PlayerPriority.Interesting => Kind.Marked, _ => Kind.Mate });
                    }
                    catch (Exception ex)
                    {
                        Once(c.GetType().Name + " priority", ex);
                    }
                }
            }
            Add(p, slot, p == me ? Is.Me : 0, p == me ? Kind.Me : mark, "");
        }
        static string Says(Actor a) => $"{a.Name}\t{(a.CastInfo is { } ci ? ci.Action.Name() : "")}";
        if (m.PrimaryActor is { IsDestroyed: false, IsDead: false } boss)
            Add(boss, -1, Is.Foe | Is.Boss, Kind.Enemy, Says(boss));
        var more = 0;
        foreach (var a in ws.Actors)
            if (a.Type == ActorType.Enemy && !a.IsAlly && !a.IsDead && a.IsTargetable && a != m.PrimaryActor && a.HPMP.MaxHP > 0 && (a.Position - m.Center).LengthSq() < (m.Bounds.Radius + 10) * (m.Bounds.Radius + 10) && ++more <= 12)
                Add(a, -1, Is.Foe, Kind.Enemy, Says(a));
    }

    // ---------------------------------------------------------------- what comes
    // 1 tankbuster, 2 hit on everybody, 3 stack; 11 stand still, 12 no actions, 13 pyretic, 14 keep moving, 15 freezing, 16 your steps are turned; 20 look away
    private static float[] Coming(Actor me, DateTime now)
    {
        if (Hints is not { } h || me.IsDead)
            return [];
        List<float> res = [];
        void Add(int what, DateTime at, bool mine)
        {
            var secs = at == default ? 0 : MathF.Max(0, (float)(at - now).TotalSeconds);
            if (secs > 20)
                return;
            for (var i = 0; i < res.Count; i += Calls)
                if (res[i] == what && res[i + 2] == (mine ? 1 : 0))
                {
                    res[i + 1] = MathF.Min(res[i + 1], secs);
                    return;
                }
            if (res.Count < 12 * Calls)
                res.AddRange((ReadOnlySpan<float>)[what, secs, mine ? 1 : 0]);
        }
        foreach (var p in h.PredictedDamage)
            if (p.Type != AIHints.PredictedDamageType.None && p.Players.Any())
                Add((int)p.Type, p.Activation, p.Players[PartyState.PlayerSlot]);
        if (h.ImminentSpecialMode.Item1 != AIHints.SpecialMode.Normal)
            Add(10 + (int)h.ImminentSpecialMode.Item1, h.ImminentSpecialMode.Item2, true);
        foreach (var (mid, half, at) in h.ForbiddenDirections)
            if (MathF.Abs((me.Rotation - mid).Normalized().Rad) < half.Rad)
                Add(20, at, true);
        return [.. res];
    }

    private static float[] Place(Actor me)
    {
        if (Hints?.RecommendedPositional is not { Item1: { IsDead: false, IsDestroyed: false } t } r)
            return [];
        return [t.Position.X, t.Position.Z, t.Rotation.Rad, t.HitboxRadius, t.Omnidirectional ? 0 : (int)r.Item2, r.Item3 ? 1 : 0, r.Item4 ? 1 : 0, me.HitboxRadius];
    }

    // the next few steps the module has written down
    private static void Ahead(BossModule m, List<string> to)
    {
        var s = m.StateMachine.ActiveState;
        if (s == null)
            return;
        var at = MathF.Max(0, s.Duration - m.StateMachine.TimeSinceTransition);
        for (var n = 0; n < 40 && to.Count < 5 && at < 90; ++n)
        {
            if (!string.IsNullOrWhiteSpace(s.Name))
                to.Add(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{at:0.0}\t{s.Name.Replace('\t', ' ')}\t{(int)s.EndHint}"));
            if (s.NextStates is not { Length: 1 } next)
                return; // it depends
            s = next[0];
            at += s.Duration;
        }
    }
}
