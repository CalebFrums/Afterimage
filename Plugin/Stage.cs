using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Afterimage;

// The painted pictures (Film.cs): made on another thread, one at a time, when first needed; about 6 MB for the graphics card
public sealed partial class View : IDisposable
{
    private sealed class Pic
    {
        public ImTextureID Id;
        public IDisposable? Free;
        public object? Of;              // what it shows; null = nothing yet
    }

    private readonly Pic _void = new(), _plain = new(), _cast = new(), _ground = new();
    private Task<byte[]>? _painting;
    private Pic? _paintingOn;
    private object? _paintingOf;
    private (int W, int H) _paintingSize;
    private readonly List<(IDisposable Old, int At)> _old = [];
    private int _frame;

    // true = there is something to show, if need be still the one before
    private bool Have(Pic pic, object of, int w, int h, Func<byte[]> paint)
    {
        if (sight.Upload == null)
            return false;
        if (!of.Equals(pic.Of) && _painting == null)
        {
            (_paintingOn, _paintingOf, _paintingSize) = (pic, of, (w, h));
            _painting = sight.AtOnce ? Task.FromResult(paint()) : Task.Run(paint);
        }
        if (_paintingOn == pic && _painting is { IsCompleted: true } t)
        {
            if (t.IsCompletedSuccessfully)
            {
                if (pic.Free != null)
                    _old.Add((pic.Free, _frame + 3)); // this frame may still show it
                (pic.Id, pic.Free) = sight.Upload(t.Result, _paintingSize.W, _paintingSize.H);
            }
            (pic.Of, _painting, _paintingOn) = (_paintingOf, null, null); // failed: not again and again
        }
        return pic.Free != null;
    }

    private void Tidy()
    {
        ++_frame;
        for (var i = _old.Count - 1; i >= 0; --i)
            if (_old[i].At <= _frame)
            {
                _old[i].Old.Dispose();
                _old.RemoveAt(i);
            }
    }

    public void Dispose()
    {
        foreach (var (old, _) in _old)
            old.Dispose();
        _old.Clear();
        foreach (var pic in new[] { _void, _plain, _cast, _ground, _moonPic, _far, _close })
        {
            pic.Free?.Dispose();
            (pic.Free, pic.Of) = (null, null);
        }
    }

    // what is behind everything: black with two corners cut off, and the picture in the same shape
    private void Back(ref Paint p, float cut)
    {
        var (a, b) = (_pos, _pos + _size);
        ReadOnlySpan<(float Y0, float L0, float R0, float Y1, float L1, float R1)> parts =
            [(a.Y, a.X, b.X - cut, a.Y + cut, a.X, b.X), (a.Y + cut, a.X, b.X, b.Y - cut, a.X, b.X), (b.Y - cut, a.X, b.X, b.Y, a.X + cut, b.X)];
        var black = Col(_c.SkyTop);
        foreach (var q in parts)
            p.Quad(new(q.L0, q.Y0), new(q.R0, q.Y0), new(q.R1, q.Y1), new(q.L1, q.Y1), black, black, black, black);
        _outside = Page == 0 && sight.Live.Boss.Length == 0 && sight.Radar == null && sight.Solid && World(ref p, cut);
        var c = _c;
        if (_outside || !sight.Solid || !Have(_void, c, Scenes.BackW, Scenes.BackH, () => Scenes.Void(c)))
            return;
        Picture(ref p, _void, cut, Page != 0 ? 0.50f : 1);
    }
    private bool _outside;                      // the city is on the screen

    // over the whole window, with its two corners cut off
    private void Picture(ref Paint p, Pic pic, float cut, float bright)
    {
        var (a, b) = (_pos, _pos + _size);
        ReadOnlySpan<(float Y0, float L0, float R0, float Y1, float L1, float R1)> parts =
            [(a.Y, a.X, b.X - cut, a.Y + cut, a.X, b.X), (a.Y + cut, a.X, b.X, b.Y - cut, a.X, b.X), (b.Y - cut, a.X, b.X, b.Y, a.X + cut, b.X)];
        var dim = Col(Vector3.One * bright);
        Vector2 Uv(float x, float y) => (new Vector2(x, y) - _pos) / _size;
        foreach (var q in parts)
            p.DL.AddImageQuad(pic.Id, new(q.L0, q.Y0), new(q.R0, q.Y0), new(q.R1, q.Y1), new(q.L1, q.Y1), Uv(q.L0, q.Y0), Uv(q.R0, q.Y0), Uv(q.R1, q.Y1), Uv(q.L1, q.Y1), dim);
        if (_tearX != 0) // the torn strip
            p.DL.AddImage(pic.Id, new(a.X, _tearY - _tearH), new(b.X, _tearY + _tearH), Uv(a.X - _tearX, _tearY - _tearH), Uv(b.X - _tearX, _tearY + _tearH), dim);
    }

    // the painted floor, laid under the camera in 100 pieces so its lines stay straight
    private void Lay(ref Paint p, in Pose pose, Vector3 mid, float span)
    {
        const int n = 10;
        Span<Vector2> at = stackalloc Vector2[(n + 1) * (n + 1)];
        var half = span / Scenes.FloorPart / 2;
        for (var j = 0; j <= n; ++j)
            for (var i = 0; i <= n; ++i)
                at[j * (n + 1) + i] = pose.On(mid + new Vector3((2f * i / n - 1) * half, 0, (1 - 2f * j / n) * half));
        var col = Col(Vector3.One, In);
        p.DL.PushTextureID(_ground.Id);
        for (var j = 0; j < n; ++j)
            for (var i = 0; i < n; ++i)
            {
                var (a, u, v, d) = (j * (n + 1) + i, i / (float)n, j / (float)n, 1f / n);
                p.DL.AddImageQuad(_ground.Id, at[a], at[a + 1], at[a + n + 2], at[a + n + 1], new(u, v), new(u + d, v), new(u + d, v + d), new(u, v + d), col);
            }
        p.DL.PopTextureID();
    }
}
