namespace Afterimage;

// Puts the half that watches the fight where VBM looks for modules: %APPDATA%\vbm\modules. That happens only when you press Install
// in Settings. Once it is there it is kept as new as this plugin; Remove takes it away again. VBM loads and unloads it by itself.
public static class ModuleSetup
{
    private const string Dll = "BossMod.Afterimage.dll";
    private static string Vbm => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "vbm");
    private static string There => Path.Combine(Vbm, "modules", Dll);
    private static string Ours => Path.Combine(Plugin.PluginInterface.AssemblyLocation.DirectoryName ?? "", "vbm", Dll);

    private static (bool, string) _state;
    private static long _next;
    private static string _trouble = "";

    // asked every frame while a page shows it, so the disk is only looked at every two seconds
    public static (bool In, string Text) State()
    {
        var now = Environment.TickCount64;
        if (now < _next)
            return _state;
        _next = now + 2000;
        return _state = _trouble.Length > 0 ? (File.Exists(There), _trouble)
            : File.Exists(There) ? (true, "In place. Add \"Afterimage Guard\" to your VBM preset, before Automatic movement.")
            : Directory.Exists(Vbm) ? (false, "Watches the fight for this window. Install puts it into VBM's folder.")
            : (false, "VBM (Boss Mod) was not found. Install it first and start it once.");
    }

    public static void Put(bool there)
    {
        (_trouble, _next) = ("", 0);
        try
        {
            if (!there)
                File.Delete(There);
            else if (Directory.Exists(Vbm))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(There)!);
                File.Copy(Ours, There, true);
            }
        }
        catch (Exception ex)
        {
            _trouble = $"That did not work: {ex.Message}";
            Plugin.Log.Warning(ex, "VBM module");
        }
    }

    // after an update of this plugin: only when it was installed before
    public static void Update()
    {
        try
        {
            if (File.Exists(There) && File.Exists(Ours) && !File.ReadAllBytes(There).AsSpan().SequenceEqual(File.ReadAllBytes(Ours)))
                Put(true);
        }
        catch (Exception ex)
        {
            Plugin.Log.Warning(ex, "VBM module");
        }
    }
}
