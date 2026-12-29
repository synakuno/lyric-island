using System.Globalization;
using System.Runtime.InteropServices;

namespace LyricIsland;

/// <summary>
/// Salta a otro punto de la canción moviendo la barra de la ventana de Apple Music, con la interfaz de accesibilidad de Windows
/// (la de los lectores de pantalla). No modifica Apple Music ni accede a su memoria.
/// </summary>
internal sealed unsafe class AppleMusicSeek : IDisposable
{
    private static readonly Guid ClsidAutomation = new("ff48dba4-60ef-4201-aa87-54103eef594e"), IidAutomation = new("30cbe57d-d9d0-452a-ab13-7ac5ac4825ee"),
        IidRange = new("59213f4f-7346-49e5-b120-80555987a148");
    private const int NameId = 30005, AutomationIdId = 30011;

    private readonly nint _automation;
    private nint _window, _time, _scrubber;

    public AppleMusicSeek()
    {
        nint automation;
        fixed (Guid* clsid = &ClsidAutomation, iid = &IidAutomation)
        {
            var hr = CoCreateInstance(clsid, 0, 1, iid, &automation);
            if (hr < 0) throw new COMException("UI Automation", hr);
        }
        _automation = automation;
    }

    /// <summary>
    /// Mueve la barra de progreso de Apple Music, que no admite saltos desde los controles multimedia de Windows.
    /// Devuelve true solo si la canción ha saltado de verdad.
    /// </summary>
    public bool Seek(double ms, double duration)
    {
        if (duration <= 0 || !Find(true) || _scrubber == 0) return false;
        ms = Math.Clamp(ms, 0, Math.Max(0, duration - 500));
        var before = Parse(Text(_time));
        if (!MoveTo(_scrubber, ms / duration)) return false;
        // Mover la barra no basta: hay que ver que el contador la sigue.
        var target = ms / 1000;
        for (var i = 0; i < 12; i++)
        {
            Thread.Sleep(100);
            var seconds = Parse(Text(_time));
            if (seconds < 0) { if (before < 0) return true; continue; } // minimizada: no hay contador que mirar
            if (Math.Abs(seconds - target) <= 3) { if (i >= 3 || Math.Abs(before - target) > 5) return true; }
        }
        return false;
    }

    /// <summary>Lleva un control deslizante a una fracción de su recorrido (así da igual en qué unidad cuente).</summary>
    internal static bool MoveTo(nint element, double fraction)
    {
        nint pattern;
        fixed (Guid* iid = &IidRange)
            if (((delegate* unmanaged[Stdcall]<nint, int, Guid*, nint*, int>)Slot(element, 14))(element, 10003, iid, &pattern) < 0 || pattern == 0) return false;
        try
        {
            double maximum, minimum;
            if (((delegate* unmanaged[Stdcall]<nint, double*, int>)Slot(pattern, 6))(pattern, &maximum) < 0) return false;
            if (((delegate* unmanaged[Stdcall]<nint, double*, int>)Slot(pattern, 7))(pattern, &minimum) < 0) return false;
            if (!double.IsFinite(maximum) || !double.IsFinite(minimum) || maximum <= minimum) return false;
            var value = minimum + (maximum - minimum) * Math.Clamp(fraction, 0, 1);
            return ((delegate* unmanaged[Stdcall]<nint, double, int>)Slot(pattern, 3))(pattern, value) >= 0;
        }
        finally { Marshal.Release(pattern); }
    }

    public static double Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return -1;
        double total = 0;
        // Apple Music puede añadir marcas invisibles de dirección del texto.
        var parts = string.Concat(text.Where(c => char.IsAsciiDigit(c) || c == ':')).Split(':');
        if (parts.Length is < 2 or > 3) return -1;
        foreach (var part in parts)
        {
            if (!int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out var n)) return -1;
            total = total * 60 + n;
        }
        return total;
    }

    private bool Find(bool minimizedToo = false)
    {
        Forget();
        var windows = new List<nint>();
        EnumProc callback = (hwnd, _) =>
        {
            if (!IsWindowVisible(hwnd) || IsIconic(hwnd) && !minimizedToo || !IsAppleMusic(hwnd)) return true;
            var title = stackalloc char[64];
            var length = GetWindowTextW(hwnd, title, 64);
            if (new string(title, 0, length).Replace(" ", "").Equals("miniplayer", StringComparison.OrdinalIgnoreCase)) windows.Insert(0, hwnd);
            else windows.Add(hwnd);
            return true;
        };
        EnumWindows(callback, 0);
        GC.KeepAlive(callback);
        foreach (var hwnd in windows)
        {
            nint root;
            if (((delegate* unmanaged[Stdcall]<nint, nint, nint*, int>)Slot(_automation, 6))(_automation, hwnd, &root) < 0 || root == 0) continue;
            // Buscar solo dentro de la barra de reproducción evita recorrer toda la biblioteca.
            var bar = Descendant(root, "TransportBar");
            var scope = bar != 0 ? bar : root;
            _time = Descendant(scope, "CurrentTime");
            if (_time != 0 || minimizedToo)
            {
                _scrubber = Descendant(scope, "LCDScrubber");
                if (_scrubber == 0) _scrubber = Descendant(scope, "Scrubber");
                _window = hwnd;
            }
            if (bar != 0) Marshal.Release(bar);
            Marshal.Release(root);
            if (_time != 0 || _scrubber != 0) return true;
        }
        return false;
    }

    private static bool IsAppleMusic(nint hwnd)
    {
        GetWindowThreadProcessId(hwnd, out var pid);
        var process = OpenProcess(0x1000, false, pid);
        if (process == 0) return false;
        var path = stackalloc char[1024];
        var size = 1024;
        var ok = QueryFullProcessImageNameW(process, 0, path, &size);
        CloseHandle(process);
        return ok && new string(path, 0, size).EndsWith("\\AppleMusic.exe", StringComparison.OrdinalIgnoreCase);
    }

    private nint Descendant(nint element, string id)
    {
        var value = new Variant { Type = 8, Pointer = Marshal.StringToBSTR(id) };
        nint condition, found = 0;
        var hr = ((delegate* unmanaged[Stdcall]<nint, int, Variant, nint*, int>)Slot(_automation, 23))(_automation, AutomationIdId, value, &condition);
        Marshal.FreeBSTR(value.Pointer);
        if (hr < 0 || condition == 0) return 0;
        if (((delegate* unmanaged[Stdcall]<nint, int, nint, nint*, int>)Slot(element, 5))(element, 4, condition, &found) < 0) found = 0;
        Marshal.Release(condition);
        return found;
    }

    private static string? Text(nint element)
    {
        if (element == 0) return null;
        nint text;
        if (((delegate* unmanaged[Stdcall]<nint, nint*, int>)Slot(element, 23))(element, &text) < 0 || text == 0) return null;
        var result = Marshal.PtrToStringBSTR(text);
        Marshal.FreeBSTR(text);
        return result;
    }

    private static void* Slot(nint instance, int index) => (*(void***)instance)[index];

    private void Forget()
    {
        if (_time != 0) Marshal.Release(_time);
        if (_scrubber != 0) Marshal.Release(_scrubber);
        (_time, _scrubber, _window) = (0, 0, 0);
    }

    public void Dispose()
    {
        Forget();
        Marshal.Release(_automation);
    }

    private delegate bool EnumProc(nint hwnd, nint data);
    [StructLayout(LayoutKind.Sequential)] private struct Variant { public ushort Type, A, B, C; public nint Pointer, Extra; }

    [DllImport("ole32")] private static extern int CoCreateInstance(Guid* clsid, nint outer, uint context, Guid* iid, nint* result);
    [DllImport("user32")] private static extern bool EnumWindows(EnumProc callback, nint data);
    [DllImport("user32")] private static extern bool IsWindow(nint hwnd);
    [DllImport("user32")] private static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32")] private static extern bool IsIconic(nint hwnd);
    [DllImport("user32")] private static extern int GetWindowTextW(nint hwnd, char* text, int max);
    [DllImport("user32")] private static extern uint GetWindowThreadProcessId(nint hwnd, out uint pid);
    [DllImport("kernel32")] private static extern nint OpenProcess(uint access, bool inherit, uint pid);
    [DllImport("kernel32")] private static extern bool QueryFullProcessImageNameW(nint process, uint flags, char* path, int* size);
    [DllImport("kernel32")] private static extern bool CloseHandle(nint handle);
}
