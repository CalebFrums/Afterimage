using System.Globalization;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Afterimage;

// What the window can be told to do, and what it reads. MainWindow fills this in the game.
public sealed class Sight(PullLog pulls)
{
    public PullLog Pulls { get; } = pulls;
    public Live Live = Live.Nothing;
    public Ground? Ground;
    public Radar? Radar;                    // everything VBM's radar shows, and more; null = no fight, or an old module
    public float[]? Scene;                  // you x z, boss x z, seconds to the attack the spots are for, then x z hurt for every spot
    public Dictionary<int, Shape> Shapes = []; // who is something else right now, by the number the radar knows them by (Radar.Body.Id)
    public bool Tags = true;                // the job under everybody of your party
    public List<Gap> Gaps = [];             // attacks that hit people where VBM showed nothing, the mended ones first
    public bool Voice = true, OpenAfterPull, Solid = true, Motion = true;
    public bool Auto = true, Locked = true, Follow = true; // the radar opens by itself in a fight; it cannot be moved; it turns with the camera
    public int Mood;                        // which of Theme.All
    public Action Save = () => { };         // a setting changed
    public Action Close = () => { };
    public Action<PullLog.Pull, bool> Rate = (_, _) => { };
    public Func<byte[], int, int, (ImTextureID Id, IDisposable Free)>? Upload; // a picture for the graphics card (RGBA)
    public bool AtOnce;                     // paint while the caller waits (the offline preview)
    public Func<uint> Luck = () => (uint)Environment.TickCount; // who looks like what is dealt with this, once a pull
    public double Ms, RadarMs;              // what a frame of each window costs
    public Func<(bool In, string Text)> Module = () => (true, "In place."); // is the VBM module where VBM looks for it
    public Action<bool> PutModule = _ => { };                               // put it there, or take it away
}

// The window itself, drawn with nothing but small rectangles, triangles and text. The look: a world of glowing points on black, a ground that glitters, red figures, headlines whose colours come
// apart, and now and then a tear through the whole picture. In a fight the ground is the floor of the arena itself, with you, the
// boss and the learned spots on it; parts of the floor that disappear in the fight fall apart here too.
public sealed partial class View(Sight sight)
{
    private static readonly string[] _pages = ["Now", "Pulls", "Needs work", "Jobs", "Settings"];
    public int Page { get; private set; }

    private Theme _c = Theme.All[0];
    private Fonts _f;
    private float _k = 1;                   // the Dalamud scale
    private double _time;
    private float _dt, _pageAge = 9, _scroll;
    private Vector2 _lean;                  // where the mouse is, -1..1, slowly
    private Vector2 _pos, _size;

    public void Go(int page) => (Page, _pageAge) = (page, 0);

    // both windows, once a frame however many of them are open
    private int _begun = -1;
    private void Begin(Fonts fonts, float scale, float dt)
    {
        (_f, _k) = (fonts, scale);
        _c = Theme.All[Math.Clamp(sight.Mood, 0, Theme.All.Length - 1)];
        (_pos, _size) = (ImGui.GetWindowPos(), ImGui.GetWindowSize());
        if (_begun == ImGui.GetFrameCount())
            return;
        _begun = ImGui.GetFrameCount();
        _dt = Math.Clamp(dt, 0, 0.1f);
        _clock += _dt;
        if (sight.Motion)
            _time += _dt;
        Tidy();
    }

    public void Draw(Fonts fonts, float scale, float dt)
    {
        Begin(fonts, scale, dt);
        _pageAge += _dt;
        In = Ease(MathF.Min(1, _pageAge / 0.35f)); // a page comes in softly
        var m = (ImGui.GetMousePos() - _pos) / _size * 2 - Vector2.One;
        var over = sight.Motion && MathF.Abs(m.X) <= 1 && MathF.Abs(m.Y) <= 1;
        _lean += ((over ? m : Vector2.Zero) - _lean) * MathF.Min(1, _dt * 3);

        ImGui.PushStyleColor(ImGuiCol.ChildBg, 0u);
        ImGui.PushStyleColor(ImGuiCol.PopupBg, Col(_c.Panel));
        ImGui.PushStyleColor(ImGuiCol.Border, Col(_c.Line, 0.8f));
        ImGui.PushStyleColor(ImGuiCol.Text, Col(_c.Ink));
        ImGui.PushStyleColor(ImGuiCol.ScrollbarBg, 0u);
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrab, Col(_c.Ink, 0.18f));
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrabHovered, Col(_c.Ink, 0.3f));
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrabActive, Col(_c.Ink, 0.4f));
        ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarSize, 8 * _k);
        ImGui.PushStyleVar(ImGuiStyleVar.PopupRounding, 0f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 0f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(12, 9) * _k);
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, Vector2.Zero);
        try
        {
            Tear();
            var p = Inner();
            Sky(ref p);
            switch (Page)
            {
                case 0: Now(ref p); break;
                case 1: PullsPage(ref p); break;
                case 2: TroublePage(ref p); break;
                case 3: JobsPage(ref p); break;
                default: SettingsPage(ref p); break;
            }
            Header(ref p);
        }
        finally
        {
            ImGui.PopStyleVar(5);
            ImGui.PopStyleColor(8);
        }
    }

    private static uint Col(Vector3 c, float a = 1) => Paint.Col(c, a);
    private float In;
    private static float Ease(float x) => 1 - (1 - x) * (1 - x) * (1 - x);

    // ---------------------------------------------------------------- what is behind everything, and the header
    // now and then a strip of the picture jumps aside for a few frames
    private float _tearY, _tearH, _tearX;
    private void Tear()
    {
        var beat = (int)(_time * 11);
        var on = sight.Motion && Dice.Of(beat / 3, 77) > 0.955f;
        (_tearY, _tearH, _tearX) = on ? (_pos.Y + _size.Y * (0.1f + 0.8f * Dice.Of(beat, 5)), (6 + 26 * Dice.Of(beat, 6)) * _k, (Dice.Of(beat, 7) - 0.5f) * 44 * _k) : (0, 0, 0);
    }

    private Paint Inner() => new(ImGui.GetWindowDrawList(), ImGui.GetFontTexUvWhitePixel()) { TearY = _tearY, TearH = _tearH, TearX = _tearX };

    private void Sky(ref Paint p)
    {
        var (a, b, cut) = (_pos, _pos + _size, 16 * _k);
        Back(ref p, cut);
        if (sight.Solid && !_outside)
            Rush(ref p);
        Span<Vector2> line = [a + new Vector2(0.5f, 0.5f), new(b.X - cut, a.Y + 0.5f), new(b.X - 0.5f, a.Y + cut), b - new Vector2(0.5f, 0.5f), new(a.X + cut, b.Y - 0.5f), new(a.X + 0.5f, b.Y - cut)];
        p.DL.AddPolyline(ref line[0], line.Length, Col(_c.Line, 0.85f), ImDrawFlags.Closed, 1);
        var (hot, l) = (Col(_c.Accent), 26 * _k);
        p.DL.AddLine(new(b.X - cut - l, a.Y + 1), new(b.X - cut, a.Y + 1), hot, 2 * _k);
        p.DL.AddLine(new(b.X - cut, a.Y + 1), new(b.X - 1, a.Y + cut), hot, 2 * _k);
        p.DL.AddLine(new(a.X + 1, b.Y - cut), new(a.X + cut, b.Y - 1), hot, 2 * _k);
        p.DL.AddLine(new(a.X + cut, b.Y - 1), new(a.X + cut + l, b.Y - 1), hot, 2 * _k);
    }

    // what moves in front of the painted background: light rushing past at the sides, falling data at the top
    private void Rush(ref Paint p)
    {
        var t = (float)_time;
        var list = Page != 0 ? 0.55f : 1;       // quieter behind a list
        p.DL.PushClipRect(_pos + Vector2.One, _pos + _size - Vector2.One, true);
        using (var o = new Spray(p, 34))
            for (var i = 0; i < 34; ++i)
            {
                var (h, w) = (Dice.Of(i, 21), Dice.Of(i, 22));
                var go = (h + t * (0.03f + 0.10f * w)) % 1.3f;
                var tall = _size.Y * (0.05f + 0.22f * h * h);
                var c = Col(_c.Rain, (0.12f + 0.40f * w * w) * MathF.Max(0, 1 - go) * list);
                o.Add(_pos.X + _size.X * Dice.Of(i, 23), _pos.Y + 0.55f * _size.Y * go, (1 + 0.8f * w) * _k, tall, c, c & 0xFFFFFF);
            }
        var far = _pos + _size * new Vector2(0.5f - 0.01f * _lean.X, 0.46f);
        var reach = 0.62f * _size;
        for (var i = 0; i < 26; ++i)
        {
            var (a, h, w) = (Dice.Of(i, 31), Dice.Of(i, 32), Dice.Of(i, 33));
            var (sin, cos) = MathF.SinCos(MathF.Tau * a);
            if (MathF.Abs(cos) < 0.45f)
                continue;
            var go = (h + t * (0.05f + 0.12f * w)) % 1;
            var dir = new Vector2(cos, sin) * reach;
            var from = 0.70f + 0.50f * go * go;
            var full = Col(w > 0.75f ? _c.Side2 : _c.Side1, (0.12f + 0.45f * h * h) * MathF.Sin(MathF.PI * go) * list);
            p.Streak(far + dir * from, far + dir * (from + 0.05f + 0.16f * h * go), (1 + 1.4f * w * h) * _k, full & 0xFFFFFF, full);
        }
        p.DL.PopClipRect();
    }

    private float Top => 46 * _k;

    private void Header(ref Paint p)
    {
        var x = _pos.X + 20 * _k;
        var y = _pos.Y + 13 * _k;
        var brand = _size.X > 700 * _k;
        if (brand)
        {
            Split(ref p, _f.ForLabel("AFTERIMAGE"), 24 * _k, new(x, y - 4 * _k), "AFTERIMAGE", 1);
            x += Fonts.Width(_f.ForLabel("AFTERIMAGE"), 24 * _k, "AFTERIMAGE") + 26 * _k;
        }
        // as big as there is room for, up to the two round buttons on the right
        var size = 14.5f;
        for (var room = _pos.X + _size.X - 94 * _k - x; size > 9; size -= 0.5f)
        {
            var all = 0f;
            foreach (var s in _pages)
                all += PillWidth(s, size);
            if (all <= room)
                break;
        }
        for (var i = 0; i < _pages.Length; ++i)
            if (Pill(ref p, ref x, y - 4 * _k + (14.5f - size) / 2 * _k, _pages[i], size, Page == i))
                Go(i);

        x = _pos.X + _size.X - 40 * _k;
        if (Round("close", new(x, y + 9 * _k), "Close"))
            sight.Close();
        var (a, r) = (new Vector2(x, y + 9 * _k), 4.2f * _k);
        p.DL.AddLine(a - new Vector2(r, r), a + new Vector2(r, r), Col(_c.Ink), 1.4f * _k);
        p.DL.AddLine(a - new Vector2(r, -r), a + new Vector2(r, -r), Col(_c.Ink), 1.4f * _k);
        a.X -= 34 * _k;
        if (Round("mood", a, $"Colours: {_c.Name}"))
        {
            sight.Mood = (Math.Clamp(sight.Mood, 0, Theme.All.Length - 1) + 1) % Theme.All.Length;
            sight.Save();
        }
        p.DL.AddRectFilled(a - new Vector2(5, 5) * _k, a + new Vector2(0, 5) * _k, Col(_c.Accent));
        p.DL.AddRectFilled(a + new Vector2(1, -5) * _k, a + new Vector2(5, 5) * _k, Col(_c.Floor.Light));

        // drag the window by its header; last, so the buttons on it come first
        ImGui.SetCursorScreenPos(_pos);
        ImGui.InvisibleButton("drag", new(_size.X, Top));
        if (ImGui.IsItemActive())
            ImGui.SetWindowPos(_pos + ImGui.GetIO().MouseDelta);
    }

    // ---------------------------------------------------------------- small parts
    private void Say(ref Paint p, Vector2 at, string s, float size, Vector3 col, float alpha = 1)
        => p.DL.AddText(_f.For(s, false), size * _k, new(MathF.Round(at.X), MathF.Round(at.Y)), Col(col, alpha), s);

    // a name for something: small capitals, set wide
    private static readonly string[] _one = [.. Enumerable.Range(0, 0x180).Select(i => ((char)i).ToString())];
    private const float Wide = 0.075f;
    private float Tag(ref Paint p, Vector2 at, string s, float size, Vector3 col, float alpha = 1)
    {
        s = Advice.Loud(s);
        var (font, px, ink) = (_f.ForLabel(s), size * _k, Col(col, alpha));
        var (scale, x) = (px / font.FontSize, at.X);
        foreach (var c in s)
        {
            if (c > ' ')
                p.DL.AddText(font, px, new(x, MathF.Round(at.Y)), ink, c < _one.Length ? _one[c] : c.ToString());
            x += font.GetCharAdvance(c) * scale + Wide * px;
        }
        return x - at.X;
    }
    private float TagWidth(string s, float size)
    {
        s = Advice.Loud(s);
        return Fonts.Width(_f.ForLabel(s), size * _k, s) + (s.Length - 1) * Wide * size * _k;
    }

    private bool Round(string id, Vector2 mid, string tip)
    {
        var r = new Vector2(13, 13) * _k;
        ImGui.SetCursorScreenPos(mid - r);
        var hit = ImGui.InvisibleButton(id, r * 2);
        var hot = ImGui.IsItemHovered();
        var dl = ImGui.GetWindowDrawList();
        var q = new Paint(dl, default);
        Notch(ref q, mid - r * 0.92f, r * 1.84f, Col(hot ? _c.Accent : _c.Line, hot ? 1 : 0.9f), 1.2f * _k);
        if (hot)
            Tip(tip);
        return hit;
    }

    private float PillWidth(string label, float size) => TagWidth(label, 1.16f * size) + 30 * _k;
    private bool Pill(ref Paint p, ref float x, float y, string label, float size, bool on, Vector3? tint = null)
    {
        size *= 1.16f;
        var w = TagWidth(label, size) + 24 * _k;
        var h = (size / 1.16f + 11) * _k;
        ImGui.SetCursorScreenPos(new(x, y));
        var hit = ImGui.InvisibleButton(label, new(w, h));
        var hot = ImGui.IsItemHovered();
        var (a, b) = (new Vector2(x, y), new Vector2(x + w, y + h));
        if (on)
            Notch(ref p, a, b - a, Col(tint ?? _c.Accent));
        else
            Notch(ref p, a, b - a, Col(tint ?? (hot ? _c.Accent : _c.Line), hot ? 1 : tint == null ? 0.9f : 0.5f), 1.2f * _k);
        Tag(ref p, new(x + 12 * _k, y + (h - size * _k) / 2), label, size, on ? _c.OnAccent : tint ?? _c.Ink, on || hot || tint == null ? 1 : 0.85f);
        x += w + 6 * _k;
        return hit;
    }

    // a box with one corner cut off; line = 0: filled
    private static void Notch(ref Paint p, Vector2 at, Vector2 size, uint col, float line = 0)
    {
        var cut = MathF.Min(size.Y * 0.36f, size.X / 2);
        Span<Vector2> q = [at, at + new Vector2(size.X, 0), at + new Vector2(size.X, size.Y - cut), at + size - new Vector2(cut, 0), at + new Vector2(0, size.Y)];
        if (line > 0)
            p.DL.AddPolyline(ref q[0], q.Length, col, ImDrawFlags.Closed, line);
        else
            p.DL.AddConvexPolyFilled(ref q[0], q.Length, col);
    }

    private void Tip(string text)
    {
        ImGui.BeginTooltip();
        try
        {
            var size = 15 * _k;
            var dl = ImGui.GetWindowDrawList();
            var at = ImGui.GetCursorScreenPos();
            float w = 0, y = 0;
            foreach (var raw in text.Split('\n'))
                foreach (var line in Wrap(raw, 15, 420 * _k))
                {
                    dl.AddText(_f.For(line, false), size, at + new Vector2(0, y), Col(_c.Ink), line);
                    w = MathF.Max(w, _f.Width(line, size));
                    y += size * 1.35f;
                }
            ImGui.Dummy(new(w + 2, y));
        }
        finally
        {
            ImGui.EndTooltip();     // a tooltip left open would break every window drawn after this one
        }
    }

    private readonly Dictionary<(string, int, int), List<string>> _wrapped = [];
    private List<string> Wrap(string text, float size, float width)
    {
        var key = (text, (int)(size * _k * 4), (int)width);
        if (_wrapped.TryGetValue(key, out var res))
            return res;
        if (_wrapped.Count > 200)
            _wrapped.Clear();
        res = [];
        var line = "";
        foreach (var word in text.Split(' '))
        {
            var next = line.Length == 0 ? word : line + " " + word;
            if (line.Length > 0 && _f.Width(next, size * _k) > width)
            {
                res.Add(line);
                next = word;
            }
            line = next;
        }
        res.Add(line);
        return _wrapped[key] = res;
    }

    // running text; returns the y below it
    private float Prose(ref Paint p, Vector2 at, string text, float size, Vector3 col, float width, float alpha = 1, bool centred = false)
    {
        foreach (var line in Wrap(text, size, width))
        {
            Say(ref p, centred ? new(at.X + (width - _f.Width(line, size * _k)) / 2, at.Y) : at, line, size, col, alpha);
            at.Y += size * 1.4f * _k;
        }
        return at.Y;
    }

    // capitals as big as the width allows; their red and their blue come apart
    private float Headline(ref Paint p, Vector2 at, string text, float width, float max, float alpha, bool centred)
    {
        var s = Advice.Loud(text);
        var font = _f.For(s, true);
        var size = MathF.Min(max * _k, width / MathF.Max(0.01f, Fonts.Width(font, 1, s)));
        var x = centred ? at.X + (width - Fonts.Width(font, size, s)) / 2 : at.X;
        if (_headline != s)
            (_headline, _headlineSince) = (s, _time);
        Split(ref p, font, size, new(x, at.Y), s, alpha, (float)(_time - _headlineSince));
        return size;
    }
    private string _headline = "";
    private double _headlineSince = -9;

    // A bad signal. Most of the time only a thin slice wanders down through the letters; every few seconds it breaks up for a moment:
    // slices jump, the colours fly apart, letters turn into others. New words are found letter by letter.
    private void Split(ref Paint p, ImFontPtr font, float size, Vector2 at, string s, float alpha, float age = 9)
    {
        var t = (float)_time;
        const float every = 2.4f;
        var n = (int)(t / every);
        var into = t - every * n - 1.1f * Dice.Of(n, 91);
        var hot = sight.Motion && into > 0 && into < 0.24f + 0.40f * Dice.Of(n, 92);
        var tick = (int)(t * 14);
        var fresh = sight.Motion && age < 0.55f;
        var shown = hot || fresh ? Scramble(font, s, tick, hot ? 0.20f : 0, fresh ? age / 0.55f : 1) : s;
        var apart = 0.020f * size * (1 + 0.35f * Wave(1.9f)) + 0.6f * _k;
        Span<(float To, float Off)> strips = stackalloc (float, float)[10];
        var m = 0;
        if (hot)
        {
            for (var to = 0.02f; m < 9 && to < 1.05f;)
            {
                to += 0.05f + 0.20f * Dice.Of(tick, 10 + m);
                strips[m] = (to, (Dice.Of(tick, 30 + m) - 0.5f) * (Dice.Of(tick, 50 + m) > 0.45f ? 0.46f : 0.05f));
                ++m;
            }
            apart *= 1.8f + 2.6f * Dice.Of(tick, 70);
        }
        else if (size > 34 * _k) // small ones stay whole: they are there to be read
        {
            var a = sight.Motion ? 1.3f * (0.19f * t % 1) - 0.12f : 0.36f;
            strips[m++] = (a, 0);
            strips[m++] = (a + 0.075f, 0.040f + 0.025f * Wave(7));
        }
        strips[m++] = (1.5f, 0);
        var y = _pos.Y;
        foreach (var (to, off) in strips[..m])
        {
            var end = at.Y + to * size;
            if (end <= y)
                continue;
            var shift = off * size + (_tearX != 0 && _tearY > y && _tearY < end + 0.2f * size ? _tearX : 0);
            p.DL.PushClipRect(new(_pos.X, y), new(_pos.X + _size.X, end), true);
            p.DL.AddText(font, size, at + new Vector2(shift - apart, 0), Col(_c.Split1, 0.85f * alpha), shown);
            p.DL.AddText(font, size, at + new Vector2(shift + apart, 0), Col(_c.Split2, 0.70f * alpha), shown);
            p.DL.AddText(font, size, at + new Vector2(shift, 0), Col(_c.Ink, alpha), shown);
            p.DL.PopClipRect();
            y = end;
        }
        if (!hot)
            return;
        // bits of light thrown out of the line
        var wide = Fonts.Width(font, size, s);
        using var o = new Spray(p, 7);
        for (var i = 0; i < 7; ++i)
        {
            var (a, b, c) = (Dice.Of(tick, 100 + i), Dice.Of(tick, 120 + i), Dice.Of(tick, 140 + i));
            var col = Col(i % 3 == 0 ? _c.Ink : i % 3 == 1 ? _c.Split1 : _c.Split2, (0.25f + 0.6f * c) * alpha);
            o.Add(at.X + (1.1f * a - 0.05f) * wide, at.Y + (0.12f + 0.85f * b) * size, (0.05f + 0.75f * c * c) * size, (0.02f + 0.05f * a) * size, col, col);
        }
    }

    // some letters replaced by others about as wide; done = how much of it has been found already
    private const string Noise = "0123456789#%&$<>/[]=+*?XZKNVAHMTEL";
    private readonly Dictionary<(nint, char), char[]> _twins = [];
    private (string Of, int Tick, float Done, string Is) _scrambled = ("", 0, 0, "");
    private string Scramble(ImFontPtr font, string s, int tick, float share, float done)
    {
        if (_scrambled.Of == s && _scrambled.Tick == tick && _scrambled.Done == done)
            return _scrambled.Is;
        Span<char> to = s.Length <= 128 ? stackalloc char[s.Length] : new char[s.Length];
        for (var i = 0; i < s.Length; ++i)
        {
            to[i] = s[i];
            if (s[i] == ' ' || i < done * s.Length * 1.15f && Dice.Of(tick * 7 + i, 201) >= share)
                continue;
            nint f;
            unsafe { f = (nint)font.Handle; }
            if (!_twins.TryGetValue((f, s[i]), out var like))
            {
                var w = font.GetCharAdvance(s[i]);
                _twins[(f, s[i])] = like = [.. Noise.OrderBy(c => MathF.Abs(font.GetCharAdvance(c) - w)).Take(7)];
            }
            to[i] = like[(int)(Dice.Of(tick * 3 + i, 202) * 6.99f)];
        }
        _scrambled = (s, tick, done, new string(to));
        return _scrambled.Is;
    }

    // ---------------------------------------------------------------- lists: hairlines, no boxes
    private float _rowY, _rowH, _rowX, _rowW;
    // Need: at least this wide (without scale). Rank: 0 = always there; when there is no room for all, the highest number goes first
    private readonly record struct Column(string Head, float Need, int Rank = 0);
    private readonly (float From, float To)[] _cols = new (float, float)[12];
    private int _left;                      // how many columns had to go

    // Every column gets what it needs, half of what is left goes to the one with the names, the rest to all alike
    private void Columns(ReadOnlySpan<Column> cols, int names = 0)
    {
        Span<float> need = stackalloc float[cols.Length];
        var sum = 0f;
        for (var i = 0; i < cols.Length; ++i)
            sum += need[i] = MathF.Max(cols[i].Need * _k, cols[i].Head.Length == 0 ? 0 : TagWidth(cols[i].Head, 14.5f) + 12 * _k);
        for (_left = 0; sum > _rowW; ++_left)
        {
            var last = 0;
            for (var i = 1; i < cols.Length; ++i)
                if (need[i] > 0 && cols[i].Rank > (last == 0 ? 0 : cols[last].Rank))
                    last = i;
            if (last == 0)
                break;
            sum -= need[last];
            need[last] = 0;
        }
        var left = _rowW - sum; // less than nothing: the name gets shorter
        var x = 0f;
        var shown = cols.Length - _left;
        for (var i = 0; i < cols.Length; ++i)
        {
            if (need[i] <= 0)
            {
                _cols[i] = (-1, -1);
                continue;
            }
            var w = need[i] + (left < 0 ? i == names ? left : 0 : i == names ? 0.5f * left : shown > 1 ? 0.5f * left / (shown - 1) : 0);
            _cols[i] = (x / _rowW, (x + w) / _rowW);
            x += w;
        }
    }
    private bool Shown(int col) => _cols[col].From >= 0;

    // a scrolling list; it closes itself, whatever happens inside
    private readonly ref struct Scope(bool open) { public readonly bool Open = open; public void Dispose() => ImGui.EndChild(); }

    private Scope Sheet(string id, float top, float bottom = 14)
    {
        ImGui.SetCursorScreenPos(new(_pos.X + 24 * _k, top));
        var open = ImGui.BeginChild(id, new Vector2(_size.X - 34 * _k, _pos.Y + _size.Y - bottom * _k - top), false, ImGuiWindowFlags.NoBackground);
        _scroll = ImGui.GetScrollY();
        var at = ImGui.GetCursorScreenPos();
        (_rowX, _rowW, _rowY) = (at.X, _size.X - 52 * _k, at.Y);
        return new(open);
    }

    // one line of a list; false = not on screen, draw nothing
    private bool Row(ref Paint p, float h, bool line = true)
    {
        _rowH = h * _k;
        ImGui.SetCursorScreenPos(new(_rowX, _rowY));
        ImGui.Dummy(new(_rowW, _rowH));
        var (lo, hi) = (ImGui.GetWindowPos().Y, ImGui.GetWindowPos().Y + ImGui.GetWindowSize().Y);
        var seen = _rowY + _rowH > lo && _rowY < hi;
        if (seen && line)
            p.DL.AddLine(new(_rowX, _rowY + _rowH - 0.5f), new(_rowX + _rowW, _rowY + _rowH - 0.5f), Col(_c.Line, 0.42f), 1);
        _rowY += _rowH;
        return seen;
    }

    private void Heads(ref Paint p, ReadOnlySpan<Column> cols)
    {
        Columns(cols);
        if (!Row(ref p, 26))
            return;
        for (var i = 0; i < cols.Length; ++i)
            if (Shown(i))
                Tag(ref p, new(_rowX + _cols[i].From * _rowW, _rowY - _rowH + 4 * _k), cols[i].Head, 14.5f, Vector3.Lerp(_c.Soft, _c.Accent, 0.35f));
    }

    private bool Cell(ref Paint p, int col, string text, Vector3? ink = null, float size = 16)
        => Shown(col) && Cell(ref p, _cols[col].From, _cols[col].To, text, ink, size);

    // text in a column of the row just opened; true = the mouse is on it
    private bool Cell(ref Paint p, float from, float to, string text, Vector3? col = null, float size = 16)
    {
        var (x, w) = (_rowX + from * _rowW, (to - from) * _rowW - 10 * _k);
        var top = _rowY - _rowH;
        Say(ref p, new(x, top + (_rowH - size * 1.36f * _k) / 2), _f.Fit(text, size * _k, w), size, col ?? _c.Ink);
        var m = ImGui.GetMousePos();
        return ImGui.IsWindowHovered() && m.X >= x && m.X < x + w && m.Y >= top && m.Y < _rowY;
    }

    private static string Clock(int s) => $"{s / 60}:{s % 60:00}";
    private static string Day(string d) => DateTime.TryParseExact(d, "yyyyMMddHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t) ? t.ToString("d MMM HH:mm", CultureInfo.InvariantCulture) : d;
}
