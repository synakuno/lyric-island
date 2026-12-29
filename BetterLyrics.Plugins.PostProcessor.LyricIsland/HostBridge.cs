using System.Collections;
using System.Diagnostics;
using System.Reflection;

namespace LyricIsland;

/// <summary>
/// Lee la canción, la posición y la letra que ya gestiona BetterLyrics. El SDK no expone la posición,
/// así que se accede por reflexión a IGsmtcService. Si una versión futura lo cambia, solo hay que tocar esta clase.
/// </summary>
public sealed class HostBridge(SynchronizationContext? ui, Action<string> info, Action<string, Exception?> error) : IDisposable
{
    private const BindingFlags Flags = BindingFlags.Public | BindingFlags.Instance;
    private volatile object? _service;
    private object? _offsets;
    private MethodInfo? _songOffset;
    private int _resolving;
    private long _nextTry = Stopwatch.GetTimestamp() + 2 * Stopwatch.Frequency, _nextOffsetRead;
    private bool _reported;

    private object? _lastInfo, _lastResult, _lastData;
    private string _lastTitle = "", _lastArtist = "";
    private double _position, _hostPosition = double.NaN, _offset, _playerOffset;
    private long _tick;
    private int _snaps;

    public Song? Song { get; private set; }
    public bool Playing { get; private set; }
    public byte[]? Cover { get; private set; }
    /// <summary>Posición en ms con los desfases de BetterLyrics aplicados.</summary>
    public double Position => _effective + _offset;
    public double RawPosition => _effective;

    /// <summary>Usar el reloj de precisión cuando suena Apple Music.</summary>
    public bool Precise { get; set; }
    /// <summary>Texto breve con el estado de la sincronía.</summary>
    public string SyncInfo { get; private set; } = "";

    private PreciseClock? _clock;
    private double _effective;
    private readonly Anchor _anchor = new();
    private bool _anchored;
    private bool _locked, _wasPlaying;

    public void Dispose() => _clock?.Dispose();

    // «reported» es la posición que lleva BetterLyrics y «playerOffset», el desfase que el usuario tiene puesto en BetterLyrics.
    // Sin sincronía precisa la isla va exactamente con esa suma, igual que las ventanas de BetterLyrics.
    private void Fuse(double reported, double playerOffset, bool apple, bool songChanged, double elapsed)
    {
        var precise = Precise && apple;
        if (precise) _clock ??= new PreciseClock(info);
        if (_clock != null)
        {
            _clock.Active = precise && Playing;
            _clock.Duration = Duration;
            if (songChanged || Playing != _wasPlaying) _clock.Reset();
        }
        if (songChanged) _anchored = false;
        if (songChanged || !precise) _locked = false;
        _wasPlaying = Playing;
        if (Playing) _effective += elapsed;

        var estimate = reported + playerOffset;
        if (precise && Playing && _clock != null && _clock.TryGet(out var offset, out var error, out var count))
        {
            // El contador de Apple Music es regular, pero va por detrás del sonido: cuánto, lo dice el reloj de BetterLyrics.
            var counter = PreciseClock.Now + offset;
            if (!_anchored && count >= 3 && _clean) _anchored = _anchor.Add(reported - counter);
            // Solo hace falta corregir tras un salto o al empezar a medias, que es cuando BetterLyrics se descoloca.
            var target = _clean ? estimate : counter + _anchor.Value + playerOffset;
            if (count >= 3 && _anchor.Count > 0 && Math.Abs(target - estimate) < 2500)
            {
                var difference = target - _effective;
                // Las correcciones pequeñas se reparten en el tiempo para que no se vean saltos.
                if (Math.Abs(difference) > 600) _effective = target;
                else _effective += difference * (1 - Math.Exp(-elapsed / 250));
                _locked = true;
                SyncInfo = $"{Lang.T("sync")}: Apple Music, ±{Math.Ceiling(error / 5) * 5:0} ms";
                return;
            }
            if (!_locked) _effective = estimate;
            SyncInfo = $"{Lang.T("sync")}: {Lang.T("sync.adjusting")}";
            return;
        }

        // Sin la ventana a la vista se sigue contando desde la última medida buena; solo se corrige si hubo un salto claro.
        if (!_locked || Math.Abs(estimate - _effective) > 1800)
        {
            _effective = estimate;
            _locked = false;
        }
        SyncInfo = $"{Lang.T("sync")}: " + (_locked ? Lang.T("sync.held") : precise ? Lang.T("sync.rough") : "BetterLyrics");
    }

    public double Duration { get; private set; }

    public void Command(string method) => Call(method, []);

    /// <summary>Abre la ventana «Canción y letras» de BetterLyrics.</summary>
    public void OpenLyricsSearch()
    {
        void Run(object? _)
        {
            try
            {
                var type = Core()?.GetType("BetterLyrics.Core.Interfaces.Services.INavigationService");
                var service = type == null ? null : Provider()?.GetService(type);
                if (type?.GetProperty("OpenLyricsSearchWindowCommand")?.GetValue(service) is not System.Windows.Input.ICommand command)
                    throw new InvalidOperationException("This BetterLyrics version does not expose that window.");
                command.Execute(null);
            }
            catch (Exception e) { error("Could not open the song and lyrics window.", e); }
        }
        if (ui != null) ui.Post(Run, null); else Run(null);
    }

    private static Assembly? Core() => AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "BetterLyrics.Core");

    private static IServiceProvider? Provider() => AppDomain.CurrentDomain.GetAssemblies()
        .Select(a => a.GetName().Name == "CommunityToolkit.Mvvm" ? a.GetType("CommunityToolkit.Mvvm.DependencyInjection.Ioc") : null)
        .FirstOrDefault(t => t != null)?.GetProperty("Default")?.GetValue(null) as IServiceProvider;

    private long _seekUntil;
    private int _seekId;
    private bool _apple;
    /// <summary>La canción se sigue desde su principio, sin saltos: entonces el reloj de BetterLyrics clava el sonido.</summary>
    private bool _clean;

    public void Seek(double ms)
    {
        // «ms» es el punto elegido en la barra: los desfases se suman después, como en BetterLyrics.
        _position = ms;
        _effective = ms + _playerOffset;
        _clean = false;
        _clock?.Reset();
        if (!_apple)
        {
            _snaps = 2;
            Call("ChangePositionAsync", [ms / 1000]);
            return;
        }

        // Apple Music tarda un par de segundos en contar a Windows que ha saltado: hasta entonces no se le hace caso.
        _snaps = 0;
        _seekFailed = false;
        _seekUntil = Stopwatch.GetTimestamp() + 5 * Stopwatch.Frequency;
        var id = ++_seekId;
        var duration = Duration;
        new Thread(() =>
        {
            var moved = false;
            try { moved = Mover(ms, duration); }
            catch (Exception e) { error("Could not move the Apple Music progress bar.", e); }
            if (moved || id != _seekId) return;
            info("Apple Music did not accept the seek; the island returns to the real position.");
            Call("ChangePositionAsync", [ms / 1000]); // por si hay algo instalado que sí lo admita
            _seekFailed = true;
            Volatile.Write(ref _seekUntil, Stopwatch.GetTimestamp() + Stopwatch.Frequency);
        }) { IsBackground = true, Name = "LyricIsland.Seek" }.Start();
    }

    /// <summary>Cambiable en las pruebas.</summary>
    internal static Func<double, double, bool> Mover = (ms, duration) =>
    {
        CoInitializeEx(0, 0);
        try
        {
            using var player = new AppleMusicTimer();
            return player.Seek(ms, duration);
        }
        finally { CoUninitialize(); }
    };

    private volatile bool _seekFailed;

    // Mientras un salto está en marcha, solo se atiende a la posición que ya coincide con él.
    private bool Seeking(double host, long now)
    {
        var until = Volatile.Read(ref _seekUntil);
        if (until == 0) return false;
        if (now < until && (_seekFailed || Math.Abs(host - _position) > 3000)) return true;
        Volatile.Write(ref _seekUntil, 0);
        if (now < until) return false; // ya coinciden
        // No ha llegado a moverse: se vuelve a donde va de verdad la canción.
        _seekFailed = _locked = false;
        _snaps = 1;
        _hostPosition = double.NaN;
        _clock?.Reset();
        return false;
    }

    [System.Runtime.InteropServices.DllImport("ole32")] private static extern int CoInitializeEx(nint reserved, uint model);
    [System.Runtime.InteropServices.DllImport("ole32")] private static extern void CoUninitialize();

    // Los mandos se envían desde el hilo de la interfaz, como hace la propia app.
    private void Call(string method, object[] args)
    {
        var service = _service;
        if (service == null) return;
        async void Run(object? _)
        {
            try { if (service.GetType().GetMethod(method, Flags)?.Invoke(service, args) is Task task) await task; }
            catch (Exception e) { error($"Could not run {method}.", e); }
        }
        if (ui != null) ui.Post(Run, null); else Run(null);
    }

    public bool Update()
    {
        var service = _service;
        if (service == null) { TryResolve(); return false; }
        try { Read(service); return true; }
        catch (Exception e)
        {
            if (!_reported) error("Could not read the BetterLyrics state.", e);
            _reported = true;
            return false;
        }
    }

    // El servicio se pide en el hilo de la interfaz y con BetterLyrics ya arrancado.
    private void TryResolve()
    {
        if (Stopwatch.GetTimestamp() < _nextTry || Interlocked.Exchange(ref _resolving, 1) == 1) return;
        _nextTry = Stopwatch.GetTimestamp() + 2 * Stopwatch.Frequency;
        void Resolve(object? _)
        {
            try
            {
                var core = Core();
                var type = core?.GetType("BetterLyrics.Core.Interfaces.Services.IGsmtcService");
                if (Provider() is not { } provider || type == null)
                    throw new InvalidOperationException("This BetterLyrics version does not expose IGsmtcService.");
                var offsetType = core!.GetType("BetterLyrics.Core.Interfaces.Services.ILyricsOffsetService");
                _offsets = offsetType == null ? null : provider.GetService(offsetType);
                _songOffset = offsetType?.GetMethod("GetOffset");
                _service = provider.GetService(type) ?? throw new InvalidOperationException("IGsmtcService is not registered.");
                info("Island connected to BetterLyrics.");
            }
            catch (Exception e)
            {
                if (!_reported) error("The island could not connect to BetterLyrics.", e);
                _reported = true;
            }
            finally { Interlocked.Exchange(ref _resolving, 0); }
        }
        if (ui != null) ui.Post(Resolve, null); else Resolve(null);
    }

    private void Read(object service)
    {
        var info = Get(service, "CurrentSongInfo");
        var title = Str(info, "Title");
        var artist = Str(info, "Artist");
        var result = Get(service, "CurrentLyricsSearchResult");
        var data = Get(service, "CurrentLyricsData");
        var changed = !ReferenceEquals(info, _lastInfo) || title != _lastTitle || artist != _lastArtist;
        var first = _tick == 0;
        var newSong = title != _lastTitle || artist != _lastArtist;
        if (changed) { _seekUntil = 0; _seekFailed = false; _seekId++; }
        if (changed || !ReferenceEquals(result, _lastResult) || !ReferenceEquals(data, _lastData))
        {
            (_lastInfo, _lastTitle, _lastArtist, _lastResult, _lastData) = (info, title, artist, result, data);
            Song = Str(info, "PlayerId") == "" && title is "" or "N/A" ? null : Build(title, artist, result, data);
            _nextOffsetRead = 0;
        }
        Cover = Get(service, "AlbumArtBytes") as byte[];
        Playing = Get(service, "CurrentIsPlaying") is true;
        Duration = Num(info, "DurationMs");

        var source = Get(service, "CurrentMediaSourceProviderInfo");
        var now = Stopwatch.GetTimestamp();
        if (now >= _nextOffsetRead)
        {
            _nextOffsetRead = now + Stopwatch.Frequency / 2;
            _playerOffset = Num(source, "PositionOffset");
            _offset = SongOffset(info, result);
        }

        var elapsed = _tick == 0 ? 0 : (now - _tick) * 1000.0 / Stopwatch.Frequency;
        if (Playing && _tick != 0) _position += (now - _tick) * 1000.0 / Stopwatch.Frequency;
        _tick = now;
        var host = ((TimeSpan)Get(service, "CurrentPosition")!).TotalMilliseconds;
        // Igual que las ventanas de BetterLyrics: cada canción empieza en cero y solo cuentan las posiciones que lleguen después.
        if (first) _snaps = 1;
        else if (changed)
        {
            _hostPosition = host;
            _snaps = newSong ? 0 : 1;
            if (newSong) { _position = 0; _clean = true; }
        }
        _apple = Str(info, "PlayerId").Contains("AppleMusic", StringComparison.OrdinalIgnoreCase);
        if (!Seeking(host + _playerOffset, now) && host != _hostPosition)
        {
            // Mismo criterio que BetterLyrics: solo se corrige si la diferencia supera el umbral del reproductor.
            if (_snaps > 0 || Math.Abs(host - _position) >= Num(source, "TimelineSyncThreshold")) { _position = host; _clean = false; }
            if (_snaps > 0) _snaps--;
            _hostPosition = host;
        }
        Fuse(_position, _playerOffset, _apple, changed, elapsed);
    }

    private double SongOffset(object? info, object? result)
    {
        if (_offsets == null || _songOffset == null || info == null) return 0;
        try { return Convert.ToDouble(_songOffset.Invoke(_offsets, [info, Get(result, "ProviderIfFound")])); }
        catch { return 0; }
    }

    private Song Build(string title, string artist, object? result, object? data)
    {
        var song = new Song { Title = title, Artist = artist };
        var raw = Str(result, "Raw");
        if (raw != "")
        {
            var host = FromHost(data);
            if (Ttml.Looks(raw))
                try { song.Lines = Ttml.Parse(raw, out song.Voices); }
                catch (Exception e) { error("Invalid TTML; using the lyrics from BetterLyrics.", e); }
            if (song.Lines.Count == 0) song.Lines = host;
            else
            {
                // Lo que falte en el .ttml se completa con lo que haya generado BetterLyrics.
                var byStart = host.GroupBy(l => (int)l.Start).ToDictionary(g => g.Key, g => g.First());
                foreach (var l in song.Lines)
                    if (byStart.TryGetValue((int)Math.Round(l.Start), out var h) || byStart.TryGetValue((int)l.Start, out h))
                    {
                        if (l.Romaji == "") l.Romaji = h.Romaji;
                        if (l.Translation == "") l.Translation = h.Translation;
                    }
            }
        }
        song.Finish();
        return song;
    }

    private static List<Line> FromHost(object? data)
    {
        var lines = new List<Line>();
        if (Get(data, "LyricsLines") is not IEnumerable source) return lines;
        foreach (var o in source.Cast<object>().ToList())
        {
            var l = new Line
            {
                Start = Num(o, "StartMs"), Text = Str(o, "PrimaryText").TrimEnd(),
                Translation = Str(o, "SecondaryText").Trim(), Romaji = Str(o, "TertiaryText").Trim(), Agent = Str(o, "AgentId")
            };
            l.End = Get(o, "EndMs") is int end ? end : l.Start;
            if (Get(o, "PrimarySyllables") is IEnumerable syllables)
                foreach (var s in syllables.Cast<object>().ToList())
                    l.Syllables.Add(new(Num(s, "StartMs"), Get(s, "EndMs") is int e ? e : Num(s, "StartMs"), Str(s, "Text")));
            if (string.Concat(l.Syllables.Select(s => s.Text)).TrimEnd() != l.Text) l.Syllables = [new(l.Start, l.End, l.Text)];
            if (l.Text != "") lines.Add(l);
        }
        return lines.OrderBy(l => l.Start).ToList();
    }

    private static readonly Dictionary<(Type, string), PropertyInfo?> Cache = [];

    private static object? Get(object? o, string name)
    {
        if (o == null) return null;
        var key = (o.GetType(), name);
        if (!Cache.TryGetValue(key, out var p))
            // "new" en las clases de BetterLyrics puede duplicar nombres: se busca del tipo más concreto al base.
            for (var t = o.GetType(); t != null && p == null; t = t.BaseType) p = t.GetProperty(name, Flags | BindingFlags.DeclaredOnly);
        Cache[key] = p;
        return p?.GetValue(o);
    }

    private static string Str(object? o, string name) => Get(o, name) as string ?? "";
    private static double Num(object? o, string name) => Get(o, name) is { } v ? Convert.ToDouble(v) : 0;
}

/// <summary>
/// Retraso del contador de Apple Music respecto al reloj de BetterLyrics. Se toma una medida en cada canción escuchada
/// desde el principio y vale la mediana. Sirve para recolocarse después de un salto.
/// </summary>
public sealed class Anchor
{
    private readonly Queue<double> _songs = new();

    public int Count => _songs.Count;
    public double Value { get; private set; }

    /// <summary>Devuelve si la medida es creíble.</summary>
    public bool Add(double lag)
    {
        if (!double.IsFinite(lag) || Math.Abs(lag) > 4000) return false;
        _songs.Enqueue(lag);
        if (_songs.Count > 9) _songs.Dequeue();
        var sorted = _songs.Order().ToArray();
        Value = (sorted[(sorted.Length - 1) / 2] + sorted[sorted.Length / 2]) / 2;
        return true;
    }
}
