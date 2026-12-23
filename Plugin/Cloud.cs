using System.Numerics;
using System.Runtime.CompilerServices;
using Dalamud.Bindings.ImGui;

namespace Afterimage;

// Everything 3D here is a cloud of glowing points: small upright
// rectangles in one colour, some smeared upwards. No textures, no shaders, no sorting: on black, points need none of it.
// Object space: X right, Y up, Z away from you.
public readonly struct Pose(Vector3 at, Quaternion turn, float size, Vector2 mid, float focal)
{
    public const float Far = 13; // distance from the eye to z = 0, in the same unit as 'at'
    private readonly Matrix4x4 _m = Matrix4x4.CreateFromQuaternion(turn), _s = Matrix4x4.CreateScale(size) * Matrix4x4.CreateFromQuaternion(turn);
    public readonly Vector3 At = at;
    public readonly Vector2 Mid = mid;
    public readonly float Size = size, Focal = focal;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Vector3 Turned(Vector3 n) => Vector3.TransformNormal(n, _m);
    // scale = pixels per unit there
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Vector2 On(Vector3 p, out float scale)
    {
        var v = Vector3.TransformNormal(p, _s) + At;
        var s = Focal / MathF.Max(1, Far + v.Z);
        scale = s * Size;
        return new(Mid.X + v.X * s, Mid.Y - v.Y * s);
    }
    public Vector2 On(Vector3 p) => On(p, out _);
    public float Deep(Vector3 p) => Vector3.TransformNormal(p, _s).Z + At.Z;
    // everything at once for what hangs on a bone: first turned and moved by it, then seen by this
    public Matrix4x4 Seen(in Bone b)
    {
        var m = Matrix4x4.CreateFromQuaternion(b.Q) * _s;
        m.Translation = Vector3.TransformNormal(b.P, _s) + At;
        return m;
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Vector2 Flat(Vector3 v)
    {
        var s = Focal / MathF.Max(1, Far + v.Z);
        return new(Mid.X + v.X * s, Mid.Y - v.Y * s);
    }
    // a place before it is seen: straight lines stay straight here, so a grid needs only its corner and two steps (then Flat)
    public Vector3 Raw(Vector3 p) => Vector3.TransformNormal(p, _s) + At;
    public float Scale(Vector3 p) { On(p, out var s); return s; }
    public Pose Part(Vector3 where, Quaternion turned, float size = 1) => new(Vector3.TransformNormal(where, _s) + At, Quaternion.Concatenate(turned, turn), Size * size, Mid, Focal);
}

// a colour for every brightness: dark, middle, light, and white where it burns out
public sealed class Ramp
{
    private readonly uint[] _c = new uint[64];
    public readonly Vector3 Dark, Mid, Light;

    public Ramp(Vector3 dark, Vector3 mid, Vector3 light)
    {
        (Dark, Mid, Light) = (dark, mid, light);
        for (var i = 0; i < _c.Length; ++i)
        {
            var b = i / 63f;
            var c = b < 0.35f ? Vector3.Lerp(dark, mid, b / 0.35f) : b < 0.75f ? Vector3.Lerp(mid, light, (b - 0.35f) / 0.4f) : Vector3.Lerp(light, Vector3.One, (b - 0.75f) * 2.4f);
            _c[i] = Paint.Col(c, 0.06f + 2.2f * b);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint At(float b) => _c[(int)(Math.Clamp(b, 0, 1) * 63)];
}

public unsafe struct Paint(ImDrawListPtr dl, Vector2 white)
{
    public readonly ImDrawListPtr DL = dl;
    public readonly Vector2 White = white;
    public float TearY, TearH, TearX;       // a strip of the picture that jumps aside for a moment

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static uint Col(Vector3 c, float a = 1)
    {
        var v = Vector4.Clamp(new(c, a), Vector4.Zero, Vector4.One) * 255 + new Vector4(0.5f);
        return (uint)(int)v.X | (uint)(int)v.Y << 8 | (uint)(int)v.Z << 16 | (uint)(int)v.W << 24;
    }

    public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, uint ca, uint cb, uint cc, uint cd)
    {
        DL.PrimReserve(6, 4);
        var h = DL.Handle;
        var v = h->VtxWritePtr;
        var i = h->IdxWritePtr;
        var n = (ushort)h->VtxCurrentIdx;
        (v[0].Pos, v[0].Uv, v[0].Col) = (a, White, ca);
        (v[1].Pos, v[1].Uv, v[1].Col) = (b, White, cb);
        (v[2].Pos, v[2].Uv, v[2].Col) = (c, White, cc);
        (v[3].Pos, v[3].Uv, v[3].Col) = (d, White, cd);
        (i[0], i[1], i[2], i[3], i[4], i[5]) = (n, (ushort)(n + 1), (ushort)(n + 2), n, (ushort)(n + 2), (ushort)(n + 3));
        h->VtxWritePtr += 4;
        h->IdxWritePtr += 6;
        h->VtxCurrentIdx += 4;
    }

    // a line that starts at nothing and ends bright
    public void Streak(Vector2 from, Vector2 to, float wide, uint none, uint full)
    {
        var d = to - from;
        var n = new Vector2(-d.Y, d.X) * (0.5f * wide / MathF.Max(0.01f, d.Length()));
        Quad(from - n, to - n, to + n, from + n, none, full, full, none);
    }

    // a soft round light (or shadow): full in the middle, nothing at the rim; the two rings make the falloff soft
    public void Glow(Vector2 mid, Vector2 r, Vector3 col, float alpha, int n = 28)
    {
        DL.PrimReserve(n * 9, 1 + 2 * n);
        var h = DL.Handle;
        var v = h->VtxWritePtr;
        var i = h->IdxWritePtr;
        var o = (ushort)h->VtxCurrentIdx;
        (v[0].Pos, v[0].Uv, v[0].Col) = (mid, White, Col(col, alpha));
        var (half, none) = (Col(col, alpha * 0.36f), Col(col, 0));
        for (var k = 0; k < n; ++k)
        {
            var (s, c) = MathF.SinCos(MathF.Tau * k / n);
            var dir = new Vector2(c * r.X, s * r.Y);
            (v[1 + k].Pos, v[1 + k].Uv, v[1 + k].Col) = (mid + dir * 0.5f, White, half);
            (v[1 + n + k].Pos, v[1 + n + k].Uv, v[1 + n + k].Col) = (mid + dir, White, none);
            var l = (k + 1) % n;
            (i[0], i[1], i[2]) = (o, (ushort)(o + 1 + k), (ushort)(o + 1 + l));
            (i[3], i[4], i[5]) = ((ushort)(o + 1 + k), (ushort)(o + 1 + n + k), (ushort)(o + 1 + n + l));
            (i[6], i[7], i[8]) = ((ushort)(o + 1 + k), (ushort)(o + 1 + n + l), (ushort)(o + 1 + l));
            i += 9;
        }
        h->VtxWritePtr += 1 + 2 * n;
        h->IdxWritePtr += n * 9;
        h->VtxCurrentIdx += (uint)(1 + 2 * n);
    }
}

// many points in one go; Dispose gives back the room that was not used
public unsafe ref struct Spray
{
    private readonly ImDrawListPtr _dl;
    private readonly Vector2 _white;
    private readonly float _tearLo, _tearHi, _tearX;
    private readonly int _room;
    private readonly uint _first;
    private ImDrawVert* _v;
    private ushort* _i;
    private int _n;

    public Spray(in Paint p, int room)
    {
        (_dl, _white, _room) = (p.DL, p.White, room);
        (_tearLo, _tearHi, _tearX) = (p.TearY - p.TearH, p.TearY + p.TearH, p.TearX);
        _dl.PrimReserve(6 * room, 4 * room);
        var h = _dl.Handle;
        _v = h->VtxWritePtr;
        _i = h->IdxWritePtr;
        _first = h->VtxCurrentIdx;
    }

    // x, y = the middle of its foot; top = the colour up there, for the smeared ones
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Add(float x, float y, float w, float tall, uint low, uint top)
    {
        if (_n == _room)
            return;
        if (y > _tearLo && y < _tearHi)
            x += _tearX;
        var (l, r) = (x - 0.5f * w, x + 0.5f * w);
        (_v[0].Pos, _v[0].Uv, _v[0].Col) = (new(l, y - tall), _white, top);
        (_v[1].Pos, _v[1].Uv, _v[1].Col) = (new(r, y - tall), _white, top);
        (_v[2].Pos, _v[2].Uv, _v[2].Col) = (new(r, y), _white, low);
        (_v[3].Pos, _v[3].Uv, _v[3].Col) = (new(l, y), _white, low);
        var o = _first + 4 * (uint)_n++;
        (_i[0], _i[1], _i[2], _i[3], _i[4], _i[5]) = ((ushort)o, (ushort)(o + 1), (ushort)(o + 2), (ushort)o, (ushort)(o + 2), (ushort)(o + 3));
        _v += 4;
        _i += 6;
    }

    public void Dispose()
    {
        var h = _dl.Handle;
        h->VtxWritePtr = _v;
        h->IdxWritePtr = _i;
        h->VtxCurrentIdx += 4 * (uint)_n;
        _dl.PrimUnreserve(6 * (_room - _n), 4 * (_room - _n));
    }
}

// lines and flat faces in one go, room for all of them asked for once: asking for every single one costs more than drawing it
public unsafe ref struct Pen
{
    private readonly ImDrawListPtr _dl;
    private readonly Vector2 _white;
    private readonly int _roomV, _roomI;
    private readonly uint _first;
    private readonly ImDrawVert* _v0;
    private readonly ushort* _i0;
    private ImDrawVert* _v;
    private ushort* _i;

    public Pen(in Paint p, int corners, int indices)
    {
        (_dl, _white, _roomV, _roomI) = (p.DL, p.White, corners, indices);
        _dl.PrimReserve(indices, corners);
        var h = _dl.Handle;
        _v0 = _v = h->VtxWritePtr;
        _i0 = _i = h->IdxWritePtr;
        _first = h->VtxCurrentIdx;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, uint ca, uint cb, uint cc, uint cd)
    {
        var n = (uint)(_v - _v0);
        if (n + 4 > _roomV || _i - _i0 + 6 > _roomI)
            return;
        (_v[0].Pos, _v[0].Uv, _v[0].Col) = (a, _white, ca);
        (_v[1].Pos, _v[1].Uv, _v[1].Col) = (b, _white, cb);
        (_v[2].Pos, _v[2].Uv, _v[2].Col) = (c, _white, cc);
        (_v[3].Pos, _v[3].Uv, _v[3].Col) = (d, _white, cd);
        n += _first;
        (_i[0], _i[1], _i[2], _i[3], _i[4], _i[5]) = ((ushort)n, (ushort)(n + 1), (ushort)(n + 2), (ushort)n, (ushort)(n + 2), (ushort)(n + 3));
        _v += 4;
        _i += 6;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Line(Vector2 a, Vector2 b, float wide, uint ca, uint cb, float least = 0.04f)
    {
        var d = b - a;
        var len = d.LengthSquared();
        if (len < least)
            return;
        var n = new Vector2(-d.Y, d.X) * (0.5f * wide / MathF.Sqrt(len));
        Quad(a - n, b - n, b + n, a + n, ca, cb, cb, ca);
    }

    // a soft light: full in the middle, nothing at the rim
    public void Glow(Vector2 at, Vector2 r, uint col)
    {
        if (col >> 24 == 0)
            return;
        var none = col & 0x00FFFFFF;
        var was = at + new Vector2(0, r.Y);
        for (var i = 1; i <= 8; ++i)
        {
            var ((s0, c0), (s1, c1)) = (MathF.SinCos(MathF.Tau * (i - 0.5f) / 8), MathF.SinCos(MathF.Tau * i / 8));
            var to = at + new Vector2(r.X * s1, r.Y * c1);
            Quad(at, was, at + new Vector2(r.X * s0, r.Y * c0), to, col, none, none, none);
            was = to;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Tri(Vector2 a, Vector2 b, Vector2 c, uint col)
    {
        var n = (uint)(_v - _v0);
        if (n + 3 > _roomV || _i - _i0 + 3 > _roomI)
            return;
        (_v[0].Pos, _v[0].Uv, _v[0].Col) = (a, _white, col);
        (_v[1].Pos, _v[1].Uv, _v[1].Col) = (b, _white, col);
        (_v[2].Pos, _v[2].Uv, _v[2].Col) = (c, _white, col);
        n += _first;
        (_i[0], _i[1], _i[2]) = ((ushort)n, (ushort)(n + 1), (ushort)(n + 2));
        _v += 3;
        _i += 3;
    }

    // a flat face, lighter at its upper end
    [MethodImpl(Warm.Hot)]
    public void Face(ReadOnlySpan<Vector2> at, ReadOnlySpan<int> index, uint low, uint high)
    {
        var (k, n) = (index.Length, (uint)(_v - _v0));
        if (n + k > _roomV || _i - _i0 + 3 * (k - 2) > _roomI)
            return;
        var (top, end) = (float.MaxValue, float.MinValue);
        foreach (var x in index)
            (top, end) = (MathF.Min(top, at[x].Y), MathF.Max(end, at[x].Y));
        var mid = (top + end) / 2;
        n += _first;
        for (var j = 0; j < k; ++j)
        {
            var q = at[index[j]];
            (_v[j].Pos, _v[j].Uv, _v[j].Col) = (q, _white, q.Y < mid ? high : low);
            if (j < 2)
                continue;
            (_i[0], _i[1], _i[2]) = ((ushort)n, (ushort)(n + j - 1), (ushort)(n + j));
            _i += 3;
        }
        _v += k;
    }

    public void Dispose()
    {
        var h = _dl.Handle;
        h->VtxWritePtr = _v;
        h->IdxWritePtr = _i;
        h->VtxCurrentIdx += (uint)(_v - _v0);
        _dl.PrimUnreserve(_roomI - (int)(_i - _i0), _roomV - (int)(_v - _v0));
    }
}

// What was drawn once, to be shown again a little further along: a figure is only worked out anew 12 to 30 times a second
public sealed unsafe class Still
{
    private ImDrawVert[] _v = [];
    private ushort[] _i = [];
    private int _nv, _ni;
    public Vector2 At;
    public bool Empty => _nv == 0;

    // everything that came into the list since these sizes, by one Pen
    [MethodImpl(Warm.Hot)]
    public void Keep(ImDrawListPtr dl, int v0, int i0, Vector2 at)
    {
        (At, _nv, _ni) = (at, dl.VtxBuffer.Size - v0, dl.IdxBuffer.Size - i0);
        // past 65535 points ImGui starts counting them from 0 again. When that happened in the middle of this figure, its numbers are
        // counted from two places: it cannot be kept, and is drawn anew the next time (a big raid with everybody on the floor gets there)
        if (_nv <= 0 || _nv > 60000 || dl.Handle->VtxCurrentIdx < (uint)_nv)
        {
            _nv = 0;
            return;
        }
        if (_v.Length < _nv)
            _v = new ImDrawVert[_nv + _nv / 4];
        if (_i.Length < _ni)
            _i = new ushort[_ni + _ni / 4];
        new ReadOnlySpan<ImDrawVert>(dl.Handle->VtxBuffer.Data + v0, _nv).CopyTo(_v);
        var first = (ushort)(dl.Handle->VtxCurrentIdx - (uint)_nv);
        var from = dl.Handle->IdxBuffer.Data + i0;
        for (var k = 0; k < _ni; ++k)
            _i[k] = (ushort)(from[k] - first);
    }

    [MethodImpl(Warm.Hot)]
    public void Show(ImDrawListPtr dl, Vector2 at)
    {
        dl.PrimReserve(_ni, _nv);
        var h = dl.Handle;
        var v = h->VtxWritePtr;
        var i = h->IdxWritePtr;
        var (first, by) = ((ushort)h->VtxCurrentIdx, at - At);
        _v.AsSpan(0, _nv).CopyTo(new(v, _nv));
        if (by != default)
            for (var k = 0; k < _nv; ++k)
                v[k].Pos += by;
        fixed (ushort* from = _i)
        {
            var (k, add) = (0, new Vector<ushort>(first));
            for (; k <= _ni - Vector<ushort>.Count; k += Vector<ushort>.Count)
                Vector.Store(Vector.Load(from + k) + add, i + k);
            for (; k < _ni; ++k)
                i[k] = (ushort)(from[k] + first);
        }
        h->VtxWritePtr += _nv;
        h->IdxWritePtr += _ni;
        h->VtxCurrentIdx += (uint)_nv;
    }
}

// the same numbers every time, so nothing jumps between two frames or two starts
public struct Dice(uint seed)
{
    private uint _s = seed * 2654435761u | 1;
    public float Next() { _s ^= _s << 13; _s ^= _s >> 17; _s ^= _s << 5; return (_s >> 8) / 16777216f; }

    public static float Of(int x, int y)
    {
        var h = unchecked((uint)(x * 374761393 + y * 668265263));
        h = (h ^ h >> 13) * 1274126177;
        return ((h ^ h >> 16) & 0xFFFFFF) / 16777216f;
    }

    // smooth random hills, 0..1
    public static float Hills(float x, float y)
    {
        var (i, j) = ((int)MathF.Floor(x), (int)MathF.Floor(y));
        var (u, v) = (x - i, y - j);
        (u, v) = (u * u * (3 - 2 * u), v * v * (3 - 2 * v));
        var (a, b) = (Of(i, j) + (Of(i + 1, j) - Of(i, j)) * u, Of(i, j + 1) + (Of(i + 1, j + 1) - Of(i, j + 1)) * u);
        return a + (b - a) * v;
    }
}

// a surface to sprinkle points on: at every s from 0 to 1 a ring around Mid, reaching A and B far.
// Tone = which of the colours, Light = how bright, Shade = brighter or darker by place
public sealed record Skin(Func<float, (Vector3 Mid, Vector3 A, Vector3 B)> At, int Tone = 0, float Light = 1, Func<Vector3, float>? Shade = null, float From = 0, float To = 1)
{
    public static Skin Ball(float x, float y, float z, float rx, float ry, float rz, int tone = 0, float light = 1, Func<Vector3, float>? shade = null) => new(s =>
    {
        var (sin, cos) = MathF.SinCos(MathF.PI * s);
        return (new(x, y - ry * cos, z), new(rx * sin, 0, 0), new(0, 0, rz * sin));
    }, tone, light, shade);

    // an arm, a leg, a handle: round, from a to b
    public static Skin Limb(Vector3 a, Vector3 b, float ra, float rb, int tone = 0, float light = 1)
    {
        var d = Vector3.Normalize(b - a);
        var side = Vector3.Normalize(Vector3.Cross(d, MathF.Abs(d.Z) < 0.9f ? Vector3.UnitZ : Vector3.UnitX));
        var up = Vector3.Cross(side, d);
        return new(s =>
        {
            var r = (ra + (rb - ra) * s) * MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow(MathF.Abs(2 * s - 1), 10)));
            return (Vector3.Lerp(a, b, s), side * r, up * r);
        }, tone, light);
    }

    // turned on a lathe: radius and height
    public static Skin Lathe(Func<float, (float R, float Y)> line, int tone = 0, float light = 1) => new(s => { var (r, y) = line(s); return (new(0, y, 0), new(r, 0, 0), new(0, 0, r)); }, tone, light);

    public Vector3 On(float s, float around)
    {
        var (mid, a, b) = At(s);
        var (sin, cos) = MathF.SinCos(MathF.Tau * (From + (To - From) * around));
        return mid + a * cos + b * sin;
    }
}

public sealed class Cloud
{
    // Smear = how far it is drawn out upwards
    private readonly record struct Dot(Vector3 At, Vector3 Look, float Light, float Size, float Smear, float Beat, int Tone);
    private static readonly Vector3 _lamp = Vector3.Normalize(new(-0.5f, 0.8f, -0.35f));
    private readonly Dot[] _dots;
    public int Points => _dots.Length;

    // 'count' points, spread evenly over all the skins
    public Cloud(int count, float smear, params Skin[] skins)
    {
        const int along = 40, around = 20;
        var dice = new Dice(7);
        var dots = new List<Dot>(count + 8);
        float Patch(Skin k, int i, int j, out Vector3 look)
        {
            var (s0, s1, a0, a1) = (i / (float)along, (i + 1f) / along, j / (float)around, (j + 1f) / around);
            var (p, q, r, t) = (k.On(s0, a0), k.On(s1, a0), k.On(s1, a1), k.On(s0, a1));
            look = Vector3.Cross(r - p, t - q);
            var area = 0.5f * look.Length();
            if (area > 1e-9f)
                look = Vector3.Normalize(look);
            if (Vector3.Dot(look, (p + q + r + t) / 4 - k.At((s0 + s1) / 2).Mid) < 0)
                look = -look;
            return area;
        }
        float all = 0, carry = 0;
        foreach (var k in skins)
            for (var i = 0; i < along * around; ++i)
                all += Patch(k, i / around, i % around, out _);
        var size = MathF.Sqrt(all / count);
        foreach (var k in skins)
            for (var i = 0; i < along * around; ++i)
                for (carry += Patch(k, i / around, i % around, out var look) * count / all; carry >= 1; --carry)
                {
                    var p = k.On((i / around + dice.Next()) / along, (i % around + dice.Next()) / around);
                    var (r, light) = (dice.Next(), k.Light * (k.Shade?.Invoke(p) ?? 1) * (0.55f + 0.6f * dice.Next()));
                    dots.Add(new(p, look, light, size * (0.32f + 0.5f * r * r), dice.Next() > 0.9f ? smear * dice.Next() : 0, dice.Next(), k.Tone));
                }
        _dots = [.. dots];
    }

    public void Draw(ref Paint p, in Pose pose, ReadOnlySpan<Ramp> tones, float power, float time)
    {
        using var o = new Spray(p, _dots.Length);
        foreach (ref readonly var d in _dots.AsSpan())
        {
            var n = pose.Turned(d.Look);
            if (n.Z > 0.12f)
                continue; // the far side
            var edge = 1 + n.Z;
            var beat = MathF.Abs(2 * ((time * (0.15f + 0.4f * d.Beat) + 9 * d.Beat) % 1) - 1);
            var light = d.Light * power * (0.26f + 0.75f * edge * edge + 0.38f * MathF.Max(0, Vector3.Dot(n, _lamp))) * (0.72f + 0.42f * beat);
            var at = pose.On(d.At, out var scale);
            var w = MathF.Max(1, d.Size * scale);
            var ramp = tones[d.Tone];
            var c = ramp.At(light);
            if (d.Smear > 0)
                o.Add(at.X, at.Y, MathF.Min(w, 2.2f), w + d.Smear * scale * (0.6f + 0.8f * beat), c, c & 0xFFFFFF);
            else
                o.Add(at.X, at.Y + 0.5f * w, w, w, c, c);
        }
    }
}
