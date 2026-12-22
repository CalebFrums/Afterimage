using System.Numerics;
using System.Reflection;
using FFXIVClientStructs.FFXIV.Common.Component.BGCollision;
using AfterimageBrain;

namespace BossMod.Autorotation.Custom;

[ConfigDisplay(Name = "Afterimage: learned spots on the radar", Order = 0x7F02)]
public sealed class RadarMarksConfig : ConfigNode
{
    [PropertyDisplay("Show where the next attack hurt people in your earlier pulls", tooltip: "Small red dots = people were hurt there, small green dots = people were fine there. Only what you see: it never moves your character.")]
    public bool Enabled = true;
}

// The dots themselves: a component added to VBM's own module of the fight. It only draws; the places come from
// FightMemory / DangerMap (earlier pulls of this boss, all 8 players). Dots, not zones: they are memories, not VBM's facts.
public sealed class LearnedSpots(BossModule module) : BossComponent(module)
{
    private const float Horizon = 8;
    private static readonly FieldInfo? _components = typeof(BossModule).GetField("_components", BindingFlags.Instance | BindingFlags.NonPublic);
    private static WeakReference<LearnedSpots>? _last;
    private bool _broken;

    // called every frame by Guard: one of these for the fight module
    public static void Attach(BossModule? module)
    {
        if (module == null || _components?.GetValue(module) is not List<BossComponent> list)
            return;
        if (_last == null || !_last.TryGetTarget(out var mine) || mine.Module != module)
        {
            LiveFloor.Reset();
            list.RemoveAll(c => c.GetType().Name == nameof(LearnedSpots)); // an older copy of this DLL
            _last = new(mine = new LearnedSpots(module) { KeepOnPhaseChange = true });
        }
        // while a module has no components at all, VBM guesses the zones from the cast bars. Ours must not count as one
        var there = list.Contains(mine);
        if (!there && list.Count > 0)
            list.Add(mine);
        else if (there && list.Count == 1)
            list.Remove(mine);
    }

    // attacks VBM does not show and Guard marked itself: this is where it walks out of
    public void Repaired()
    {
        if (FightMemory.Instance?.Of(WorldState) is { } s)
            foreach (var (shape, from, rot) in s.Repair.Marks)
                shape.Draw(Arena, from, rot, ArenaColor.AOE);
        if (FightMemory.Instance?.Of(WorldState) is { } r)
            foreach (var (shape, from, rot, safe) in r.Room.Marks)
                shape.Draw(Arena, from, rot, safe ? ArenaColor.SafeFromAOE : ArenaColor.AOE);
    }

    public override void DrawArenaBackground(int pcSlot, Actor pc)
    {
        if (_broken)
            return;
        try
        {
            if (FightMemory.Instance?.Of(WorldState) is not { } s)
                return;
            Repaired();
            if (s.Map == null || !Service.Config.Get<RadarMarksConfig>().Enabled)
                return;
            var next = s.NextShown(Horizon);
            if (next == 0)
                return;
            foreach (var m in s.Spots(next)) // only what was learned on the floor of this moment, and where there still is floor
            {
                var p = new WPos(m.X, m.Z);
                if (Module.InBounds(p))
                    Arena.AddCircleFilled(p, 0.4f, m.Bad ? ArenaColor.Danger : ArenaColor.Safe);
            }
        }
        catch (Exception ex)
        {
            _broken = true; // a drawing must never take the radar down
            Service.Log($"[Afterimage] learned spots off for this fight: {ex.GetType().Name}: {ex.Message}");
        }
    }
}

// Is there still ground under a learned spot? VBM redraws its floor in some fights and not in others, so the game itself is
// asked: a ray down at the spot, from a little above your own height. Only ever takes a spot away, never adds one, and says
// nothing at all while it cannot find the ground under your own feet either. At most 4 rays a frame, one a second per spot.
public static class LiveFloor
{
    private const int PerFrame = 4;
    private const long Fresh = 1000; // ms
    private static readonly Dictionary<(int, int), (bool Gone, long At, float From)> _seen = [];
    private static readonly List<(int, int)> _ask = [];
    private static long _feetAt;
    private static bool _feet, _broken;
    private static int _took;
    public static Func<Vector3, float, float?>? TestRay; // testers: (from, length) -> height of the ground

    public static void Reset()
    {
        lock (_seen)
        {
            _seen.Clear();
            _ask.Clear();
            (_feetAt, _feet, _took) = (0, false, 0);
        }
    }

    // framework thread, every frame
    public static void Tick(Vector3 me, long now)
    {
        if (_broken || Service.IsMock && TestRay == null)
            return;
        try
        {
            lock (_seen)
            {
                if (_ask.Count == 0)
                    return;
                if (now - _feetAt > 500)
                    (_feetAt, _feet) = (now, Ground(me.X, me.Y + 2, me.Z, 5) != null);
                for (var i = 0; i < PerFrame && _ask.Count > 0; ++i)
                {
                    var c = _ask[^1];
                    _ask.RemoveAt(_ask.Count - 1);
                    var gone = _feet && Ground(c.Item1, me.Y + 4, c.Item2, 10) == null;
                    if (gone && _took++ == 0)
                        Service.Log($"[Afterimage] radar: no ground at {c.Item1},{c.Item2} any more, though it is on VBM's floor: learned spots there are left out");
                    _seen[c] = (gone, now, me.Y);
                }
            }
        }
        catch (Exception ex)
        {
            _broken = true;
            Service.Log($"[Afterimage] ground check off: {ex.GetType().Name}: {ex.Message}");
        }
    }

    public static bool Feet => _feet; // the ground under you is found: only then the answers mean something
    public static bool Gone(float x, float z) => Gone(x, z, Environment.TickCount64);
    public static bool Gone(float x, float z, long now) => Look(x, z, now) == 2;

    // 0 = not looked at yet, 1 = ground, 2 = none; from = your height then. Asks for it to be looked at (again)
    public static int Look(float x, float z, long now) => Look(x, z, now, out _);
    public static int Look(float x, float z, long now, out float from)
    {
        var c = ((int)MathF.Round(x), (int)MathF.Round(z));
        lock (_seen)
        {
            var known = _seen.TryGetValue(c, out var s);
            if ((!known || now - s.At > Fresh) && _ask.Count < 200 && !_ask.Contains(c))
                _ask.Add(c);
            from = s.From;
            return !known ? 0 : s.Gone ? 2 : 1;
        }
    }

    private static float? Ground(float x, float y, float z, float length)
    {
        var from = new Vector3(x, y, z);
        if (TestRay is { } t)
            return t(from, length);
        return BGCollisionModule.RaycastMaterialFilter(from, new Vector3(0, -1, 0), out var hit, length) ? hit.Point.Y : null;
    }
}
