using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;

namespace LyricIsland;

/// <summary>
/// Deduce la posición exacta a partir de un reloj que solo cuenta segundos enteros.
/// En el instante en que el contador pasa a N, la canción va por N.000. Como un aviso puede llegar tarde
/// pero nunca antes de tiempo, los avisos más adelantados son los más fiables.
/// </summary>
public sealed class TickEstimator(int capacity = 16)
{
    private readonly Queue<double> _samples = new();

    public int Count => _samples.Count;
    /// <summary>posición = reloj local + Offset (ms).</summary>
    public double Offset { get; private set; } = double.NaN;
    /// <summary>Margen de error estimado (ms).</summary>
    public double Error { get; private set; } = double.NaN;

    public void Reset()
    {
        _samples.Clear();
        Offset = Error = double.NaN;
    }

    public void Add(double clock, double position)
    {
        _samples.Enqueue(position - clock);
        if (_samples.Count > capacity) _samples.Dequeue();
        var top = _samples.OrderDescending().ToArray();
        // Con muestras de sobra se descarta la más extrema, por si fue un error de lectura.
        var skip = top.Length >= 6 && top[0] - top[1] > 60 ? 1 : 0;
        Offset = top[skip];
        Error = top.Length < 3 ? 120 : Math.Max(5, top[skip] - top[Math.Min(top.Length - 1, skip + 2)]);
    }
}

/// <summary>
/// Reloj de precisión para Apple Music. Lee el contador de tiempo de su ventana mediante la interfaz de accesibilidad
/// de Windows (la de los lectores de pantalla): no modifica Apple Music ni accede a su memoria.
/// </summary>
public sealed unsafe class PreciseClock : IDisposable
{
    private readonly Action<string> _info;
    private readonly Thread _thread;
    private readonly object _gate = new();
    private readonly TickEstimator _ticks = new();
    private volatile bool _stop, _active;
    private int _generation;

    public PreciseClock(Action<string> info)
    {
        _info = info;
        _thread = new Thread(Run) { IsBackground = true, Name = "LyricIsland.Clock" };
        _thread.Start();
    }

    public static double Now => Stopwatch.GetTimestamp() * 1000.0 / Stopwatch.Frequency;

    /// <summary>Duración de la canción en ms; sirve para interpretar la barra de progreso.</summary>
    public double Duration { get; set; }

    /// <summary>Solo se consulta Apple Music mientras suena.</summary>
    public bool Active { set => _active = value; }

    /// <summary>Olvida lo medido: canción nueva, pausa o salto.</summary>
    public void Reset()
    {
        lock (_gate) { _ticks.Reset(); _generation++; }
    }

    public bool TryGet(out double offset, out double error, out int count)
    {
        lock (_gate)
        {
            (offset, error, count) = (_ticks.Offset, _ticks.Error, _ticks.Count);
            return count > 0;
        }
    }

    private void Run()
    {
        CoInitializeEx(0, 0);
        try
        {
            using var reader = new AppleMusicTimer();
            var last = -1.0;
            double lastRead = 0, nextCheck = 0;
            var generation = -1;
            var logged = false;
            var fine = 0;
            while (!_stop)
            {
                if (!_active) { last = -1; Thread.Sleep(60); continue; }
                double offset;
                int count;
                lock (_gate)
                {
                    if (generation != _generation) { generation = _generation; last = -1; }
                    (offset, count) = (_ticks.Offset, _ticks.Count);
                }

                // Una vez afinado, basta con vigilar un cambio de segundo de cada cuatro.
                var now = Now;
                if (count > 0 && last >= 0)
                {
                    var edge = (last + 1) * 1000 - offset;
                    var wait = edge - now - 50;
                    if (count >= 10 && ((int)last + 1) % 4 != 0 && now < nextCheck) wait = Math.Max(wait, Math.Min(200, nextCheck - now));
                    if (wait > 8) { Thread.Sleep((int)Math.Min(wait, 120)); if (Now < nextCheck && Now < edge - 45) continue; }
                }

                var before = Now;
                var value = reader.Read();
                var after = Now;
                var exact = value >= 0 && value != last ? reader.ReadBar(Duration) : -1;
                nextCheck = after + 400;
                if (value < 0) { last = -1; Thread.Sleep(400); continue; }
                if (!logged) { logged = true; _info("Precise clock connected to Apple Music. " + reader.Describe()); }

                lock (_gate)
                {
                    if (generation != _generation) continue;
                    if (last >= 0 && value != last)
                    {
                        var instant = (lastRead + (before + after) / 2) / 2;
                        var gap = (before + after) / 2 - lastRead;
                        var jump = value != last + 1 || _ticks.Count > 0 && Math.Abs(value * 1000 - (instant + _ticks.Offset)) > 1300;
                        if (jump) _ticks.Reset();
                        // Si entre dos lecturas pasó demasiado tiempo, no se sabe cuándo cambió el segundo.
                        if (!jump && gap < 45)
                        {
                            // Si la barra lleva decimales y concuerda con el contador, da la posición directamente.
                            if (exact >= value * 1000 - 5 && exact < value * 1000 + 1000 && Math.Abs(exact % 1000) is > 12 and < 988) fine++;
                            else fine = 0;
                            if (fine == 3) _ticks.Reset();
                            _ticks.Add(instant, fine >= 3 ? exact : value * 1000);
                        }
                    }
                    last = value;
                    lastRead = (before + after) / 2;
                }
                Thread.Sleep(6);
            }
        }
        catch (Exception e) { _info("Precise clock not available: " + e.Message); }
        finally { CoUninitialize(); }
    }

    public void Dispose()
    {
        _stop = true;
        _thread.Join(1500);
    }

    [DllImport("ole32")] private static extern int CoInitializeEx(nint reserved, uint model);
    [DllImport("ole32")] private static extern void CoUninitialize();
}

/// <summary>Localiza y lee el contador «1:23» de la ventana de Apple Music.</summary>
internal sealed unsafe class AppleMusicTimer : IDisposable
{
    private static readonly Guid ClsidAutomation = new("ff48dba4-60ef-4201-aa87-54103eef594e"), IidAutomation = new("30cbe57d-d9d0-452a-ab13-7ac5ac4825ee"),
        IidRange = new("59213f4f-7346-49e5-b120-80555987a148");
    private const int NameId = 30005, AutomationIdId = 30011, ValueId = 30047, MaximumId = 30050;

    private readonly nint _automation;
    private nint _window, _time, _scrubber;
    private double _nextSearch;

    public AppleMusicTimer()
    {
        nint automation;
        fixed (Guid* clsid = &ClsidAutomation, iid = &IidAutomation)
        {
            var hr = CoCreateInstance(clsid, 0, 1, iid, &automation);
            if (hr < 0) throw new COMException("UI Automation", hr);
        }
        _automation = automation;
    }

    /// <summary>Segundos enteros, o -1 si no se puede leer (ventana minimizada o cerrada).</summary>
    public double Read()
    {
        if (_time == 0 || !IsWindow(_window) || IsIconic(_window))
        {
            if (PreciseClock.Now < _nextSearch) return -1;
            _nextSearch = PreciseClock.Now + 1500;
            if (!Find()) return -1;
        }
        var seconds = Parse(Text(_time));
        if (seconds < 0) Forget();
        return seconds;
    }

    /// <summary>Posición en ms según la barra de progreso, o -1.</summary>
    public double ReadBar(double duration)
    {
        if (_scrubber == 0 || duration <= 0) return -1;
        double value = Number(_scrubber, ValueId), maximum = Number(_scrubber, MaximumId);
        if (!double.IsFinite(value) || !double.IsFinite(maximum) || maximum <= 0) return -1;
        // La unidad no está documentada: se deduce comparando el máximo con la duración.
        if (Math.Abs(maximum - duration) < 1500) return value;
        if (Math.Abs(maximum - duration / 1000) < 1.5) return value * 1000;
        return maximum is 1 or 100 ? value / maximum * duration : -1;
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

    /// <summary>Datos de diagnóstico para el registro.</summary>
    public string Describe() => _scrubber == 0 ? $"Counter: {Text(_time)}."
        : string.Create(CultureInfo.InvariantCulture, $"Counter: {Text(_time)}; bar: {Number(_scrubber, ValueId)} of {Number(_scrubber, MaximumId)}.");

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

    private static double Number(nint element, int property)
    {
        Variant value = default;
        var hr = ((delegate* unmanaged[Stdcall]<nint, int, Variant*, int>)Slot(element, 10))(element, property, &value);
        return hr >= 0 && value.Type == 5 ? BitConverter.Int64BitsToDouble(value.Pointer) : double.NaN;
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
