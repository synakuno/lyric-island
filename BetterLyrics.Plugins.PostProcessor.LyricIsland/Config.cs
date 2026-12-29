using System.ComponentModel.DataAnnotations;
using BetterLyrics.Sdk.Abstractions.Plugins;
using BetterLyrics.Sdk.Attributes;

namespace LyricIsland;

/// <summary>Los nombres y descripciones que ve el usuario están en <see cref="Lang"/>.</summary>
public sealed class Config : PluginConfigBase
{
    [SettingChoice(Lang.Auto, "Español", "English", "日本語", "简体中文", "繁體中文", "Français", "Italiano", "Русский", "Deutsch", "한국어")]
    public string Language { get => Get(Lang.Auto); set => Set(value); }

    [SettingChoice("Notch", "Píldora")]
    public string Shape { get => Lang.Canonical(Get("Notch")); set => Set(value); }

    [SettingChoice("Abrir al pasar el ratón", "Abrir al hacer clic", "Desactivada")]
    public string Interaction { get => Lang.Canonical(Get("Abrir al pasar el ratón")); set => Set(value); }

    public bool WheelVolume { get => Get(true); set => Set(value); }

    public bool ShowRomaji { get => Get(true); set => Set(value); }

    public bool ShowTranslation { get => Get(true); set => Set(value); }

    [SettingChoice("Encima del japonés", "Debajo del japonés")]
    public string RomajiPosition { get => Lang.Canonical(Get("Encima del japonés")); set => Set(value); }

    public bool RomajiBySyllable { get => Get(true); set => Set(value); }

    public bool HideChinese { get => Get(true); set => Set(value); }

    [SettingChoice("Negro", "Carátula")]
    public string Backdrop { get => Lang.Canonical(Get("Negro")); set => Set(value); }

    [SettingChoice("Derecha", "Izquierda", "Oculta")]
    public string Cover { get => Lang.Canonical(Get("Derecha")); set => Set(value); }

    public bool Voices { get => Get(true); set => Set(value); }

    public bool VoiceNames { get => Get(true); set => Set(value); }

    public bool SecondVoice { get => Get(true); set => Set(value); }

    public bool VoiceTint { get => Get(false); set => Set(value); }

    public bool HideUnsung { get => Get(true); set => Set(value); }

    [SettingChoice("Negrita", "Seminegrita")]
    public string Weight { get => Lang.Canonical(Get("Negrita")); set => Set(value); }

    public bool Lift { get => Get(true); set => Set(value); }

    public bool Glow { get => Get(true); set => Set(value); }

    [Range(300, 5000)]
    public int GlowMs { get => Get(1000); set => Set(value); }

    public bool Mini { get => Get(false); set => Set(value); }

    [Range(50, 250)]
    public int Scale { get => Get(100); set => Set(value); }

    [Range(300, 2400)]
    public int MaxWidth { get => Get(900); set => Set(value); }

    [Range(0, 2000)]
    public int MarginTop { get => Get(12); set => Set(value); }

    [Range(-3000, 3000)]
    public int OffsetX { get => Get(0); set => Set(value); }

    [Range(0, 8)]
    public int Monitor { get => Get(0); set => Set(value); }

    [Range(20, 100)]
    public int BackgroundOpacity { get => Get(100); set => Set(value); }

    public bool AutoOffset { get => Get(true); set => Set(value); }

    [Range(-5000, 5000)]
    public int OffsetMs { get => Get(0); set => Set(value); }

    public bool HideWhenPaused { get => Get(true); set => Set(value); }

    public bool HideInSilence { get => Get(false); set => Set(value); }

    public bool HideInFullscreen { get => Get(true); set => Set(value); }

    public bool ShowTitleWithoutLyrics { get => Get(true); set => Set(value); }

    [SettingChoice("Con todas", "Solo con estas", "Con todas menos estas")]
    public string AppMode { get => Lang.Canonical(Get("Con todas")); set => Set(value); }

    public string Apps { get => Get(""); set => Set(value); }

    public bool CheckUpdates { get => Get(true); set => Set(value); }

    public string JapaneseFont { get => Get(""); set => Set(value); }

    public string LatinFont { get => Get(""); set => Set(value); }

    /// <summary>El aviso del desfase de Apple Music ya se ha enseñado. No es un ajuste: <see cref="Plugin"/> lo quita de la lista.</summary>
    public bool OffsetNoticeShown { get => Get(false); set => Set(value); }

    /// <summary>Última versión de la que ya se ha avisado. Tampoco es un ajuste.</summary>
    public string UpdateNoticeShown { get => Get(""); set => Set(value); }

    internal Options Snapshot() => new()
    {
        Language = Lang.Code,
        Notch = Shape != "Píldora", ClickToOpen = Interaction == "Abrir al hacer clic", Inert = Interaction == "Desactivada", Wheel = WheelVolume, Romaji = ShowRomaji, Translation = ShowTranslation,
        RomajiAbove = RomajiPosition != "Debajo del japonés",
        Bold = Weight != "Seminegrita", Lift = Lift, Glow = Glow, HideUnsung = HideUnsung, Voices = Voices, VoiceNames = VoiceNames, VoiceTint = VoiceTint, SecondVoice = SecondVoice, GlowMs = Math.Clamp(GlowMs, 300, 5000),
        CoverLeft = Cover == "Izquierda", CoverHidden = Cover == "Oculta",
        Scale = Math.Clamp(Scale, 50, 250) / 100f, MaxWidth = Math.Clamp(MaxWidth, 300, 2400),
        MarginTop = MarginTop, OffsetX = OffsetX, Monitor = Monitor,
        BackgroundAlpha = Math.Clamp(BackgroundOpacity, 20, 100) * 255 / 100, OffsetMs = OffsetMs, AutoOffset = AutoOffset, OffsetNoticeShown = OffsetNoticeShown, CheckUpdates = CheckUpdates, UpdateNoticeShown = UpdateNoticeShown,
        RomajiBySyllable = RomajiBySyllable, HideChinese = HideChinese, CoverBackdrop = Backdrop == "Carátula", Mini = Mini, HideInSilence = HideInSilence,
        AppMode = AppMode == "Solo con estas" ? 1 : AppMode == "Con todas menos estas" ? 2 : 0, Apps = string.Join(",", AppList.Split(Apps)),
        HidePaused = HideWhenPaused, HideFullscreen = HideInFullscreen, TitleFallback = ShowTitleWithoutLyrics,
        JapaneseFont = JapaneseFont.Trim(), LatinFont = LatinFont.Trim()
    };
}

public sealed record Options
{
    public string Language = "";
    public bool Notch = true, ClickToOpen, Inert, Wheel = true, Romaji = true, Translation = true, RomajiAbove = true, CoverLeft, CoverHidden, Bold = true, Lift = true, Glow = true, Voices = true, VoiceNames = true, HideUnsung = true, SecondVoice = true, VoiceTint;
    public int GlowMs = 1000;
    public float Scale = 1, MaxWidth = 900;
    public int MarginTop = 12, OffsetX, Monitor, BackgroundAlpha = 255, OffsetMs;
    public bool AutoOffset = true, OffsetNoticeShown, RomajiBySyllable = true, HideChinese = true, CoverBackdrop, Mini, HideInSilence;
    /// <summary>0: con todas las aplicaciones; 1: solo con las de la lista; 2: con todas menos esas.</summary>
    public int AppMode;
    public string Apps = "";
    public bool HidePaused = true, HideFullscreen = true, TitleFallback = true;
    public bool CheckUpdates = true;
    public string UpdateNoticeShown = "", JapaneseFont = "", LatinFont = "";
}
