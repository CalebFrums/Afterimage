using Dalamud.Bindings.ImGui;
using Dalamud.Interface.ManagedFontAtlas;

namespace Afterimage;

// Windows' own fonts, made when one of the windows opens for the first time; both use the same
public sealed class Letters : IDisposable
{
    private IFontHandle? _big, _label, _body;

    private static IFontHandle? Load(string[] files, float size, ushort[] range)
        => Fonts.Find(files) is { } path ? Plugin.PluginInterface.UiBuilder.FontAtlas.NewDelegateFontHandle(e => e.OnPreBuild(tk => tk.AddFontFromFile(path, new() { SizePx = size, GlyphRanges = range }))) : null;

    public void Wake()
    {
        _big ??= Load(Fonts.BigFiles, Fonts.BigSize, Fonts.BigRange);
        _label ??= Load(Fonts.BigFiles, Fonts.LabelSize, Fonts.BigRange);
        _body ??= Load(Fonts.BodyFiles, Fonts.BodySize, Fonts.BodyRange);
    }

    public void With(Action<Fonts> draw)
    {
        using var big = _big is { Available: true } ? _big.Lock() : null;
        using var label = _label is { Available: true } ? _label.Lock() : null;
        using var body = _body is { Available: true } ? _body.Lock() : null;
        var plain = ImGui.GetFont();
        draw(new(big?.ImFont ?? plain, label?.ImFont ?? plain, body?.ImFont ?? plain, plain));
    }

    public void Dispose()
    {
        _big?.Dispose();
        _label?.Dispose();
        _body?.Dispose();
    }
}
