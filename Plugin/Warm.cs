using System.Reflection;
using System.Runtime.CompilerServices;

namespace Afterimage;

// .NET translates a method when it is called for the first time, and quickly rather than well: the first radar of a fight stood still
// for a moment (195 ms) and was slow for some seconds. So everything is translated once when the plugin starts, on a thread that gives way
// to everything else, and the methods that run on every frame are marked to be translated well right away.
public static class Warm
{
    public const MethodImplOptions Hot = MethodImplOptions.AggressiveOptimization;
    public static int Done { get; private set; }
    public static double Ms { get; private set; }
    private static readonly Action[] _use = [() => Wardrobe.Mate(1, 1, 34, 40), .. Enumerable.Range(0, 8).Select(i => (Action)(() => Wardrobe.Foe(1, 80, 15 * i))), () => Wardrobe.Add(3, 80), () => Motions.Of(Arm.Bow, 1, 1, false, false), () => _ = Theme.All.Length, () => Radar.Read([])];

    public static void Up(Assembly of, Func<Type, bool>? which = null)
        => new Thread(() => Now(of, which)) { IsBackground = true, Priority = ThreadPriority.Lowest, Name = "Afterimage warm-up" }.Start();

    public static void Now(Assembly of, Func<Type, bool>? which = null)
    {
        var t = System.Diagnostics.Stopwatch.GetTimestamp();
        Type?[] types;
        try { types = of.GetTypes(); }
        catch (ReflectionTypeLoadException e) { types = e.Types; }
        catch { return; }
        foreach (var type in types)
        {
            if (type == null || type.ContainsGenericParameters || type.IsInterface || which?.Invoke(type) == false)
                continue;
            foreach (var m in type.GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                if (m is MethodBase { IsAbstract: false, ContainsGenericParameters: false } b)
                    try
                    {
                        RuntimeHelpers.PrepareMethod(b.MethodHandle);
                        ++Done;
                    }
                    catch { } // then it is translated when it is needed, as always
        }
        // the first time they are made costs the most
        foreach (var use in _use)
            try { use(); } catch { }
        Ms = System.Diagnostics.Stopwatch.GetElapsedTime(t).TotalMilliseconds;
    }
}
