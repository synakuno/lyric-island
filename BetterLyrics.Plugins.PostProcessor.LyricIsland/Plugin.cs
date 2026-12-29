using BetterLyrics.Sdk.Abstractions.Plugins;
using BetterLyrics.Sdk.Enums;
using BetterLyrics.Sdk.Interfaces.Plugins;
using BetterLyrics.Sdk.Models.Lyrics;
using BetterLyrics.Sdk.Models.SettingsSchema;

namespace LyricIsland;

public sealed class Plugin : PluginBase<Config>, ILyricsPostProcessor, IPlugin
{
    private IslandWindow? _window;

    public override string Title { get; set; } = "Lyric Island";
    public override string Description => Lang.T("About");

    Dictionary<string, SettingDef> IPlugin.GetSettingDefDict()
    {
        Lang.Use(Config.Language);
        var settings = GetSettingDefDict();
        settings.Remove(nameof(LyricIsland.Config.OffsetNoticeShown));
        settings.Remove(nameof(LyricIsland.Config.UpdateNoticeShown));
        Lang.Translate(settings);
        return settings;
    }

    private Options Snapshot()
    {
        Lang.Use(Config.Language);
        return Config.Snapshot();
    }

    // La isla lee la letra ya cargada por BetterLyrics; el texto que ve la app no se modifica.
    public Task<LyricsPostProcessResult?> PostProcessAsync(LyricsPostProcessRequest request, CancellationToken token) =>
        Task.FromResult<LyricsPostProcessResult?>(null);

    protected override Task OnInitializeAsync()
    {
        if (!OperatingSystem.IsWindows()) return Task.CompletedTask;
        var log = Context.Logger;
        _window = new IslandWindow(new HostBridge(SynchronizationContext.Current, m => log.Info(m), (m, e) => log.Error(m, e)),
            new UpdateCheck(m => log.Info(m)), Snapshot(), (key, value) => Context.Configurator.Set(key, value, ConfigChangedBy.Plugin), (m, e) => log.Error(m, e));
        _window.Start();
        return Task.CompletedTask;
    }

    protected override Task OnShutdownAsync()
    {
        _window?.Stop();
        _window = null;
        return Task.CompletedTask;
    }

    protected override void OnConfigChanged(string key, ConfigChangedBy changedBy)
    {
        if (_window != null) _window.Options = Snapshot();
    }
}
