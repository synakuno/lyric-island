using System.Diagnostics;
using System.Net.Http;
using System.Text.Json;

namespace LyricIsland;

/// <summary>
/// Pregunta a GitHub cuál es la última versión publicada: poco después de arrancar y una vez al día. Solo avisa; no descarga nada.
/// </summary>
public sealed class UpdateCheck(Action<string> info) : IDisposable
{
    public const string Page = "https://github.com/synakuno/lyric-island/releases/latest";
    private const string Api = "https://api.github.com/repos/synakuno/lyric-island/releases/latest";
    private static readonly TimeSpan Delay = TimeSpan.FromSeconds(20), Every = TimeSpan.FromHours(24);

    private readonly CancellationTokenSource _stop = new();
    private volatile bool _enabled;
    private volatile string _available = "";

    /// <summary>Versión nueva, o vacío si no hay o no se quiere saber.</summary>
    public string Available => _enabled ? _available : "";

    /// <summary>Con el aviso desactivado no se hace ninguna conexión.</summary>
    public bool Enabled { set => _enabled = value; }

    public static Version Current { get; } = typeof(UpdateCheck).Assembly.GetName().Version ?? new(0, 0);

    public void Start() => _ = Task.Run(async () =>
    {
        try
        {
            await Task.Delay(Delay, _stop.Token);
            var last = 0L;
            while (true)
            {
                if (_enabled && (last == 0 || Stopwatch.GetElapsedTime(last) >= Every))
                {
                    last = Stopwatch.GetTimestamp();
                    // Sin conexión o con GitHub caído no pasa nada: se vuelve a mirar mañana.
                    try { _available = Newer(await Latest(_stop.Token), Current); }
                    catch (Exception e) when (!_stop.IsCancellationRequested) { info($"Could not check for a new version: {e.Message}"); }
                }
                await Task.Delay(TimeSpan.FromMinutes(1), _stop.Token);
            }
        }
        catch (OperationCanceledException) { }
    });

    private static async Task<string> Latest(CancellationToken token)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("LyricIsland");
        http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return Tag(await http.GetStringAsync(Api, token));
    }

    /// <summary>Etiqueta de la versión en la respuesta de GitHub.</summary>
    public static string Tag(string json)
    {
        using var release = JsonDocument.Parse(json);
        return release.RootElement.TryGetProperty("tag_name", out var tag) ? tag.GetString() ?? "" : "";
    }

    /// <summary>«0.11.0» si la etiqueta es de una versión posterior a la instalada; si no, vacío.</summary>
    public static string Newer(string tag, Version current)
    {
        var text = tag.TrimStart('v', 'V').Split('-', '+')[0];
        if (!Version.TryParse(text, out var latest)) return "";
        return Full(latest) > Full(current) ? text : "";
    }

    private static Version Full(Version v) => new(v.Major, v.Minor, Math.Max(0, v.Build), Math.Max(0, v.Revision));

    public void OpenPage()
    {
        try { Process.Start(new ProcessStartInfo(Page) { UseShellExecute = true }); }
        catch (Exception e) { info($"Could not open the download page: {e.Message}"); }
    }

    public void Dispose() => _stop.Cancel();
}
