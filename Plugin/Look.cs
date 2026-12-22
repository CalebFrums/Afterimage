using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Afterimage;

// The moods of the window, and how text gets on it. No Dalamud services here.
// Teal ground with red figures; red, black, charcoal and orange; and neon.
public sealed class Theme
{
    public required string Name;
    public required Vector3 SkyTop, SkyLow, Haze, Rain, Side1, Side2, Band, Ink, Soft, Good, Bad, Warn, Panel, Accent, OnAccent, Line, Split1, Split2;
    // Floor and Edge = the arena, You, Boss, Safe and Danger = what stands on it, Lost = floor that breaks off
    public required Ramp Floor, Edge, You, Boss, Safe, Danger, Lost;

    private static Vector3 C(uint rgb) => new((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);
    private static Ramp R(uint dark, uint mid, uint light) => new(C(dark), C(mid), C(light));

    private static readonly Ramp _green = R(0x053018, 0x18C060, 0x8CFFB4), _red = R(0x4A0006, 0xF01020, 0xFF8A6A);

    public static readonly Theme[] All =
    [
        new()
        {
            Name = "Cyberspace",
            SkyTop = C(0x010304), SkyLow = C(0x030B10), Haze = C(0x0A5A6A), Rain = C(0x2AA7B8), Side1 = C(0x4CC9E8), Side2 = C(0xFF6A3A), Band = C(0xFF1020),
            Ink = C(0xF2F5F6), Soft = C(0x8FA9B0), Good = C(0x4CF08C), Bad = C(0xFF4A45), Warn = C(0xFF8A1E), Panel = C(0x0A0D10),
            Accent = C(0xFF1A1A), OnAccent = C(0x000000), Line = C(0xAE0A12), Split1 = C(0xFF0A1E), Split2 = C(0x00D8F0),
            Floor = R(0x01161C, 0x15798C, 0x8CEBF5), Edge = R(0x02303A, 0x2CC4DA, 0xD8FCFF), You = R(0x4A3A00, 0xFFD400, 0xFFF7B0), Boss = R(0x2A0004, 0xE00A1C, 0xFF7058), Safe = _green, Danger = _red, Lost = R(0x3A0C00, 0xFF5A00, 0xFFC080),
        },
        new()
        {
            Name = "Ember",
            SkyTop = C(0x020101), SkyLow = C(0x0E0506), Haze = C(0x7A0008), Rain = C(0xC00A12), Side1 = C(0xFF2010), Side2 = C(0xFF6A00), Band = C(0xFF6A00),
            Ink = C(0xF6F1EE), Soft = C(0xA99C98), Good = C(0x4CF08C), Bad = C(0xFF4338), Warn = C(0xFF8A1E), Panel = C(0x140A0A),
            Accent = C(0xFF6A00), OnAccent = C(0x000000), Line = C(0xAE0000), Split1 = C(0xFF0000), Split2 = C(0xFF7A00),
            Floor = R(0x120606, 0x5C4A48, 0xC8B4AC), Edge = R(0x3A0000, 0xD00808, 0xFF9070), You = R(0x4A3A00, 0xFFD400, 0xFFF7B0), Boss = R(0x2A0002, 0xE00808, 0xFF6A50), Safe = _green, Danger = R(0x500000, 0xFF0808, 0xFF9A50), Lost = R(0x3A0C00, 0xFF6A00, 0xFFC880),
        },
        new()
        {
            Name = "Neon",
            SkyTop = C(0x05030A), SkyLow = C(0x1A0A12), Haze = C(0x9A3216), Rain = C(0xD03AC8), Side1 = C(0xF050E0), Side2 = C(0x30C8E8), Band = C(0xFF6A30),
            Ink = C(0xFAF2F6), Soft = C(0xB49AAA), Good = C(0x4CF0A0), Bad = C(0xFF4C5A), Warn = C(0xFFA02A), Panel = C(0x160B14),
            Accent = C(0xFF3AC8), OnAccent = C(0x000000), Line = C(0x9A2A7A), Split1 = C(0xFF2AB8), Split2 = C(0x20D0F0),
            Floor = R(0x160A22, 0x6A3A9A, 0xE0A8FF), Edge = R(0x3A0A38, 0xF04AD0, 0xFFD0F8), You = R(0x4A3A00, 0xFFD400, 0xFFF7B0), Boss = R(0x3A0808, 0xFF3A28, 0xFFB080), Safe = _green, Danger = R(0x500008, 0xFF1030, 0xFFA070), Lost = R(0x3A1400, 0xFF7A1A, 0xFFD090),
        },
    ];
}

// Big = capitals for headlines, Label = the same letters small, for everything that names something, Body = running text. Plain =
// the game's own font, for names the others cannot write, and for everything until they are ready.
// The first file of each list that Windows has is taken: Agency FB comes with Office, Bahnschrift with Windows.
public readonly record struct Fonts(ImFontPtr Big, ImFontPtr Label, ImFontPtr Body, ImFontPtr Plain)
{
    public static readonly string[] BigFiles = ["AGENCYB.TTF", "bahnschrift.ttf", "segoeuib.ttf"], BodyFiles = ["bahnschrift.ttf", "segoeui.ttf"];
    public const float BigSize = 84, LabelSize = 26, BodySize = 17;
    public static readonly ushort[] BodyRange = [0x20, 0x17F, 0x2013, 0x2026, 0];
    public static readonly ushort[] BigRange = [0x20, 0x5F, 0xC0, 0xDE, 0x2013, 0x2026, 0];

    public static string? Find(string[] files) => files.Select(f => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), f)).FirstOrDefault(System.IO.File.Exists);

    private static bool Knows(string s, bool capitals)
    {
        foreach (var c in s)
            if (c is not (>= ' ' and <= '_' or >= '\u00C0' and <= '\u00DE' or >= '\u2013' and <= '\u2026') && (capitals || c is not (>= ' ' and <= '\u017F')))
                return false;
        return true;
    }

    public ImFontPtr For(string s, bool big) => Knows(s, big) ? big ? Big : Body : Plain;

    public ImFontPtr ForLabel(string s) => Knows(s, true) ? Label : Plain;

    public static float Width(ImFontPtr f, float size, string s)
    {
        float w = 0;
        foreach (var c in s)
            w += f.GetCharAdvance(c);
        return w * size / f.FontSize;
    }

    public float Width(string s, float size, bool big = false) => Width(For(s, big), size, s);

    // shortens to what fits, with dots
    public string Fit(string s, float size, float width)
    {
        if (Width(s, size) <= width)
            return s;
        var f = For(s, false);
        float w = 3 * f.GetCharAdvance('.'), max = width * f.FontSize / size;
        var n = 0;
        while (n < s.Length && (w += f.GetCharAdvance(s[n])) <= max)
            ++n;
        return s[..n].TrimEnd() + "...";
    }
}
