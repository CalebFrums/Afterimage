using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Afterimage;

// The radar while you play: a second window with nothing but the fight on it. It opens by itself when there is a boss and goes when
// the fight is over, lets every click through, and says the one thing to know now in big letters over the map.
public sealed partial class View
{
    private float _hudIn;
    private Advice _said = Advice.None;
    private double _saidAt;

    // sample = nothing to show yet: it is being put in its place
    public void DrawRadar(Fonts fonts, float scale, float dt)
    {
        Lap("before");
        Begin(fonts, scale, dt);
        Lap("begin");
        (_tearX, _tearY, _tearH) = (0, 0, 0);
        var there = sight.Radar != null;
        _hudIn = Math.Clamp(_hudIn + _dt * (there || !sight.Locked ? 4 : -3), 0, 1);
        In = Ease(_hudIn);
        var p = new Paint(ImGui.GetWindowDrawList(), ImGui.GetFontTexUvWhitePixel());
        Glass(ref p);
        if (sight.Radar is not { } r)
        {
            if (!sight.Locked)
                Handle(ref p);
            return;
        }
        var edge = 14 * _k;
        var (x, w, y) = (_pos.X + edge, _size.X - 2 * edge, _pos.Y + 8 * _k);
        // who, how long, how much is left of it
        var name = r.Boss is { Name.Length: > 0 } b0 ? b0.Name : sight.Live.Boss;
        var time = r.Seconds >= 0 ? Clock((int)r.Seconds) : r.Countdown > 0 ? "-" + MathF.Ceiling(r.Countdown).ToString("0", _inv) : "";
        var late = TagWidth(time, 18);
        Tag(ref p, new(x, y), Short(name, 18, w - late - 12 * _k), 18, _c.Ink, 0.92f * In);
        Tag(ref p, new(x + w - late, y), time, 18, _c.Soft, In);
        y += 22 * _k;
        if (r.Boss is { } b)
        {
            p.DL.AddRectFilled(new(x, y), new(x + w, y + 3 * _k), Col(_c.Line, 0.30f * In));
            p.DL.AddRectFilled(new(x, y), new(x + w * Math.Clamp(b.Health, 0, 1), y + 3 * _k), Col(Vector3.Lerp(_c.Boss.Mid, _c.Boss.Light, 0.25f), In));
        }
        y += 7 * _k;
        Lap("name");
        var under = Below(r);
        Arena(ref p, new(_pos.X, y + 26 * _k), new(_size.X, _pos.Y + _size.Y - under - y - 26 * _k), true);
        Lap("after arena");
        Alert(ref p, new(x, y), w, 34, Advice.Of(r));
        Lap("alert");
        Tips(ref p, new(x, y + 40 * _k), r);
        Casting(ref p, new(x, _pos.Y + _size.Y - under), w, r);
        Lap("tips, casting");
        if (!sight.Locked)
            Handle(ref p);
    }

    // see-through, so the game stays in view behind it
    private void Glass(ref Paint p)
    {
        var (a, b, cut) = (_pos, _pos + _size, 14 * _k);
        Span<Vector2> line = [a + new Vector2(0.5f, 0.5f), new(b.X - cut, a.Y + 0.5f), new(b.X - 0.5f, a.Y + cut), b - new Vector2(0.5f, 0.5f), new(a.X + cut, b.Y - 0.5f), new(a.X + 0.5f, b.Y - cut)];
        p.DL.AddConvexPolyFilled(ref line[0], line.Length, Col(_c.SkyTop, 0.66f * In));
        p.DL.AddPolyline(ref line[0], line.Length, Col(_c.Line, 0.55f * In), ImDrawFlags.Closed, 1);
        var (hot, l) = (Col(_c.Accent, In), 22 * _k);
        p.DL.AddLine(new(b.X - cut - l, a.Y + 1), new(b.X - cut, a.Y + 1), hot, 2 * _k);
        p.DL.AddLine(new(b.X - cut, a.Y + 1), new(b.X - 1, a.Y + cut), hot, 2 * _k);
        p.DL.AddLine(new(a.X + 1, b.Y - cut), new(a.X + cut, b.Y - 1), hot, 2 * _k);
        p.DL.AddLine(new(a.X + cut, b.Y - 1), new(a.X + cut + l, b.Y - 1), hot, 2 * _k);
    }

    // unlocked: drag it anywhere, pull its corner
    private void Handle(ref Paint p)
    {
        var (b, l) = (_pos + _size, 18 * _k);
        p.DL.AddTriangleFilled(b - new Vector2(l, 2), b - new Vector2(2, 2), b - new Vector2(2, l), Col(_c.Accent));
        if (sight.Radar == null)
        {
            var mid = _pos + _size / 2;
            foreach (var (i, s) in new[] { "The radar opens here", "Drag it, pull the red corner", "Then lock it in the settings" }.Index())
                Tag(ref p, new(mid.X - TagWidth(s, 20) / 2, mid.Y + (28 * i - 42) * _k), s, 20, i == 0 ? _c.Ink : _c.Soft);
        }
        ImGui.SetCursorScreenPos(_pos);
        ImGui.InvisibleButton("drag", _size - new Vector2(l, l));
        if (ImGui.IsItemActive())
            ImGui.SetWindowPos(_pos + ImGui.GetIO().MouseDelta);
    }

    private string Short(string s, float size, float width)
    {
        if (TagWidth(s, size) <= width)
            return s;
        var n = s.Length;
        while (n > 1 && TagWidth(s[..n], size) > width - size * _k)
            --n;
        return s[..n].TrimEnd() + "..";
    }

    // the one thing to know now
    // danger shows at once; anything else only when it lasts, and stays long enough to be read
    private Advice _heard = Advice.None;
    private double _heardAt;
    private Advice Steady(Advice a)
    {
        if (a.Text != _heard.Text)
            _heardAt = _clock;
        _heard = a;
        if (a.Text == _said.Text || a.Much == Advice.How.Act)
            return a;
        return _clock - _heardAt > 0.25 && _clock - _saidAt > (_said.Much == Advice.How.Act ? 0.5 : 0.35) ? a : _said with { Secs = _said.Secs < 0 ? -1 : MathF.Max(0, _said.Secs - _dt) };
    }

    private void Alert(ref Paint p, Vector2 at, float width, float size, Advice a)
    {
        a = Steady(a);
        if (a.Text != _said.Text)
            _saidAt = _clock;
        _said = a;
        if (a.Text.Length == 0)
            return;
        var act = a.Much == Advice.How.Act;
        var col = a.Much switch { Advice.How.Act => _c.Bad, Advice.How.Watch => _c.Warn, Advice.How.Good => _c.Good, Advice.How.Note => _c.Ink, _ => _c.Soft };
        var fresh = MathF.Max(0, 1 - (float)(_clock - _saidAt) / 0.25f);
        if (a.Much <= Advice.How.Note)
            size *= 0.72f;
        var (font, clock) = (_f.For(a.Text, true), a.Clock);
        var arrow = a.Arrow ? 0.95f * size * _k : 0;
        var gap = 0.28f * size * _k;
        float Whole(float px) => arrow + Fonts.Width(font, px, a.Text) + (clock.Length > 0 ? gap + Fonts.Width(_f.Big, px, clock) : 0) + (a.More.Length > 0 ? gap + TagWidth(a.More, 0.5f * px / _k) : 0);
        var big = size * _k;
        big *= MathF.Min(1, width / Whole(big));
        var x = at.X + (width - Whole(big)) / 2;
        // a band of light behind it that fades to both sides
        var strong = (act ? 0.50f + 0.25f * Fast : a.Much >= Advice.How.Good ? 0.24f : 0.10f) * In + 0.4f * fresh * In;
        var (mid, full, none) = (at.X + width / 2, Col(col, MathF.Min(0.9f, strong)), Col(col, 0));
        var (top, end) = (at.Y + 0.02f * big, at.Y + 1.06f * big);
        p.Quad(new(at.X, top), new(mid, top), new(mid, end), new(at.X, end), none, full, full, none);
        p.Quad(new(mid, top), new(at.X + width, top), new(at.X + width, end), new(mid, end), full, none, none, full);
        if (act)
            foreach (var y in new[] { top, end })
            {
                p.Quad(new(at.X, y - _k), new(mid, y - _k), new(mid, y + _k), new(at.X, y + _k), none, Col(col, In), Col(col, In), none);
                p.Quad(new(mid, y - _k), new(at.X + width, y - _k), new(at.X + width, y + _k), new(mid, y + _k), Col(col, In), none, none, Col(col, In));
            }
        if (a.Arrow)
        {
            Pointer(ref p, new(x + 0.42f * big, at.Y + 0.53f * big), 0.36f * big);
            x += arrow;
        }
        var ink = act ? _c.Ink : col;
        void Words(ref Paint p, ImFontPtr f, string s, Vector3 c)
        {
            p.DL.AddText(f, big, new(x + 1.5f * _k, at.Y + 1.5f * _k), Col(Vector3.Zero, 0.8f * In), s);
            if (act)
            {
                p.DL.AddText(f, big, new(x - 1.6f * _k, at.Y), Col(_c.Split1, 0.7f * In), s);
                p.DL.AddText(f, big, new(x + 1.6f * _k, at.Y), Col(_c.Split2, 0.6f * In), s);
            }
            p.DL.AddText(f, big, new(x, at.Y), Col(c, In), s);
            x += Fonts.Width(f, big, s);
        }
        Words(ref p, font, a.Text, ink);
        if (clock.Length > 0)
        {
            x += gap;
            Words(ref p, _f.Big, clock, act ? _c.Warn : _c.Ink);
        }
        if (a.More.Length > 0)
            Tag(ref p, new(x + gap, at.Y + 0.38f * big), a.More, 0.5f * big / _k, a.Arrow ? _c.Good : _c.Ink, In);
    }

    // points from you to where you should go, on the map as it is turned right now
    private void Pointer(ref Paint p, Vector2 mid, float r)
    {
        if (sight.Radar is not { Me: { } me, To: { } to })
            return;
        var d = Screen(to) - Screen(new(me.X, me.Z));
        d = d.Length() < 0.5f ? new(0, -1) : Vector2.Normalize(d);
        var side = new Vector2(-d.Y, d.X);
        mid += d * (0.12f * r * MathF.Sin((float)_clock * 10));
        var col = Col(_c.Good, In);
        p.DL.AddTriangleFilled(mid + d * r, mid - d * 0.75f * r + side * 0.85f * r, mid - d * 0.30f * r, col);
        p.DL.AddTriangleFilled(mid + d * r, mid - d * 0.30f * r, mid - d * 0.75f * r - side * 0.85f * r, col);
    }

    // the module's own words, small, in the corner of the map
    private void Tips(ref Paint p, Vector2 at, Radar r)
    {
        var n = 0;
        void One(ref Paint p, string s, Vector3 col)
        {
            if (n >= 5 || _said.Text.Contains(Advice.Loud(s)))
                return;
            ++n;
            var w = TagWidth(s, 16);
            p.DL.AddRectFilled(at, at + new Vector2(w + 13 * _k, 20 * _k), Col(_c.SkyTop, 0.62f * In));
            p.DL.AddRectFilled(at, at + new Vector2(2.5f * _k, 20 * _k), Col(col, In));
            Tag(ref p, at + new Vector2(8, 1.5f) * _k, s, 16, col, In);
            at.Y += 22 * _k;
        }
        foreach (var (risk, s) in r.Tips)
            if (risk)
                One(ref p, s, _c.Bad);
        foreach (var (risk, s) in r.Tips)
            if (!risk)
                One(ref p, s, _c.Good);
        if (Advice.Hit(r) is { } hit)
            One(ref p, Advice.Name(hit.What), _c.Warn);
        foreach (var s in r.All)
            One(ref p, s, _c.Soft);
    }

    // under the map: what the boss casts, and what comes after it
    private readonly List<(float In, string Name)> _then = [];
    private float Below(Radar r)
    {
        _then.Clear();
        foreach (var s in r.Next)
            _then.Add((s.In, s.Name));
        if (_then.Count == 0)
            foreach (var c in sight.Live.Coming)
                _then.Add((c.In, c.Name));
        if (_then.Count > 3)
            _then.RemoveRange(3, _then.Count - 3);
        return (8 + 26 + 20 * _then.Count) * _k;
    }

    private void Casting(ref Paint p, Vector2 at, float w, Radar r)
    {
        Radar.Body? who = null;
        foreach (var b in r.People)
            if (b.Has(Radar.Is.Foe) && b.CastLeft > 0 && b.Casts.Length > 0 && (who == null || b.Has(Radar.Is.Boss)))
                who = b;
        if (who is { } c)
        {
            var done = Math.Clamp(1 - c.CastLeft / MathF.Max(0.1f, c.CastLong), 0, 1);
            var n = (int)(w / (7 * _k));
            using (var o = new Spray(p, n))
                for (var i = 0; i < n; ++i)
                {
                    var col = i < done * n ? Col(Vector3.Lerp(_c.Boss.Mid, _c.Boss.Light, 0.7f * i / n), 0.80f * In) : Col(_c.Line, 0.25f * In);
                    o.Add(at.X + (i + 0.5f) * w / n, at.Y + 24 * _k, w / n - 1.6f * _k, 3.5f * _k, col, col);
                }
            var left = c.CastLeft.ToString("0.0", _inv);
            Tag(ref p, new(at.X, at.Y), Short(c.Casts, 17, w - 50 * _k), 17, _c.Ink, In);
            Tag(ref p, new(at.X + w - TagWidth(left, 17), at.Y), left, 17, _c.Warn, In);
        }
        at.Y += 28 * _k;
        foreach (var (secs, name) in _then)
        {
            var s = secs.ToString("0", _inv);
            Tag(ref p, new(at.X + 22 * _k - TagWidth(s, 16), at.Y), s, 16, secs < 5 ? _c.Warn : _c.Soft, In);
            Tag(ref p, new(at.X + 34 * _k, at.Y), Short(name, 16, w - 40 * _k), 16, secs < 5 ? _c.Ink : _c.Soft, In);
            at.Y += 20 * _k;
        }
    }
}
