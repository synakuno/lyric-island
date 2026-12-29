using System.Runtime.InteropServices;

namespace LyricIsland;

/// <summary>Con qué aplicaciones se muestra la isla.</summary>
public static unsafe class AppList
{
    /// <summary>Nombres sin repetir, en minúsculas y sin «.exe».</summary>
    public static List<string> Split(string apps) =>
        apps.Split([',', ';', '\n'], StringSplitOptions.RemoveEmptyEntries).Select(Clean).Where(a => a != "").Distinct().ToList();

    private static string Clean(string name)
    {
        name = name.Trim().Trim('"').ToLowerInvariant();
        name = name[(name.LastIndexOfAny(['\\', '/']) + 1)..];
        return name.EndsWith(".exe") ? name[..^4] : name;
    }

    /// <summary>Si la isla puede verse con esa aplicación delante. Con BetterLyrics siempre, para poder ver cómo queda.</summary>
    public static bool Allows(int mode, string list, string app) =>
        mode == 0 || app == "" || IsHost(app) || Split(list).Contains(app) == (mode == 1);

    private static bool IsHost(string app) => app.StartsWith("betterlyrics");

    /// <summary>Nombre de la aplicación que está delante, o vacío si no se sabe.</summary>
    public static string Current()
    {
        var hwnd = GetForegroundWindow();
        if (hwnd == 0) return "";
        GetWindowThreadProcessId(hwnd, out var pid);
        var name = NameOf(pid);
        if (name == "applicationframehost")
        {
            // Las aplicaciones de la Store van dentro de una ventana prestada: la suya es otra.
            EnumProc callback = (child, _) =>
            {
                GetWindowThreadProcessId(child, out var inner);
                if (inner == pid) return true;
                name = NameOf(inner);
                return false;
            };
            EnumChildWindows(hwnd, callback, 0);
            GC.KeepAlive(callback);
        }
        return name;
    }

    private static string NameOf(uint pid)
    {
        var process = OpenProcess(0x1000, false, pid);
        if (process == 0) return "";
        var path = stackalloc char[1024];
        var size = 1024;
        var ok = QueryFullProcessImageNameW(process, 0, path, &size);
        CloseHandle(process);
        return ok ? Clean(new string(path, 0, size)) : "";
    }

    private delegate bool EnumProc(nint hwnd, nint data);

    [DllImport("user32")] private static extern nint GetForegroundWindow();
    [DllImport("user32")] private static extern uint GetWindowThreadProcessId(nint hwnd, out uint pid);
    [DllImport("user32")] private static extern bool EnumChildWindows(nint parent, EnumProc callback, nint data);
    [DllImport("kernel32")] private static extern nint OpenProcess(uint access, bool inherit, uint pid);
    [DllImport("kernel32")] private static extern bool CloseHandle(nint handle);
    [DllImport("kernel32", CharSet = CharSet.Unicode)] private static extern bool QueryFullProcessImageNameW(nint process, uint flags, char* name, int* size);
}
