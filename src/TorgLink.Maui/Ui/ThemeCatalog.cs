using TorgLink.Localization;
namespace TorgLink.Maui;

public enum ThemeKind
{
    Light,
    Dark,
    ContrastLight,
    ContrastDark
}

public sealed record ThemePalette(
    string TitleKey,
    bool IsDark,
    Color Accent,
    Color AccentDark,
    Color PageBackground,
    Color Surface,
    Color FieldBackground,
    Color TextPrimary,
    Color Muted,
    Color Hairline,
    Color IncomingBubble,
    Color OutgoingBubble,
    Color SentText,
    Color Check,
    Color ButtonText,
    Color Online,
    Color Offline,
    Color Danger)
{
    /// <summary>True for the high-contrast (accessibility) themes.</summary>
    public bool IsHighContrast { get; init; }

    /// <summary>Warning color; tuned per theme so the text stays readable on the page background.</summary>
    public Color Warning { get; init; } = Color.FromArgb("#FF9500");

    public string Title => LocalizationUtils.GetStringByKey(TitleKey);
}

public static class ThemeCatalog
{
    public static readonly ThemeKind[] All =
    [
        ThemeKind.Light,
        ThemeKind.Dark,
        ThemeKind.ContrastLight,
        ThemeKind.ContrastDark
    ];

    public static ThemePalette Get(ThemeKind kind) => kind switch
    {
        ThemeKind.Light => Light,
        ThemeKind.ContrastLight => ContrastLight,
        ThemeKind.ContrastDark => ContrastDark,
        _ => Dark
    };

    // Light: dark text on white, burnt-orange accent so both the accent text on white
    // and the white text on the accent button clear WCAG AA.
    private static readonly ThemePalette Light = new(
        "theme.light",
        false,
        Color.FromArgb("#C2410C"),
        Color.FromArgb("#9A3409"),
        Color.FromArgb("#FFFFFF"),
        Color.FromArgb("#F4F4F6"),
        Color.FromArgb("#FFFFFF"),
        Color.FromArgb("#111111"),
        Color.FromArgb("#4B4B52"),
        Color.FromArgb("#D6D6DC"),
        Color.FromArgb("#ECECF0"),
        Color.FromArgb("#C2410C"),
        Color.FromArgb("#FFFFFF"),
        Color.FromArgb("#1F6FEB"),
        Color.FromArgb("#FFFFFF"),
        Color.FromArgb("#1E7D32"),
        Color.FromArgb("#6E6E78"),
        Color.FromArgb("#C62828"))
    {
        Warning = Color.FromArgb("#A85A00")
    };

    // Dark: white text on near-black, bright-orange accent. Text on the accent
    // (buttons, outgoing bubbles) is near-black for ~6.6:1 instead of white's ~2.9:1.
    private static readonly ThemePalette Dark = new(
        "theme.dark",
        true,
        Color.FromArgb("#FF6A00"),
        Color.FromArgb("#E55E00"),
        Color.FromArgb("#121212"),
        Color.FromArgb("#1E1E20"),
        Color.FromArgb("#2A2A2C"),
        Color.FromArgb("#FFFFFF"),
        Color.FromArgb("#A8A8B0"),
        Color.FromArgb("#34343A"),
        Color.FromArgb("#2A2A2C"),
        Color.FromArgb("#FF6A00"),
        Color.FromArgb("#111111"),
        Color.FromArgb("#5AC8FA"),
        Color.FromArgb("#111111"),
        Color.FromArgb("#34C759"),
        Color.FromArgb("#9A9AA2"),
        Color.FromArgb("#FF5A4E"))
    {
        Warning = Color.FromArgb("#FFB340")
    };

    // High-contrast light: pure white surfaces, pure black text/borders, deep orange accent.
    private static readonly ThemePalette ContrastLight = new(
        "theme.contrast_light",
        false,
        Color.FromArgb("#8A2E00"),
        Color.FromArgb("#6B2300"),
        Color.FromArgb("#FFFFFF"),
        Color.FromArgb("#FFFFFF"),
        Color.FromArgb("#FFFFFF"),
        Color.FromArgb("#000000"),
        Color.FromArgb("#2B2B2B"),
        Color.FromArgb("#000000"),
        Color.FromArgb("#E8E8E8"),
        Color.FromArgb("#8A2E00"),
        Color.FromArgb("#FFFFFF"),
        Color.FromArgb("#0000CC"),
        Color.FromArgb("#FFFFFF"),
        Color.FromArgb("#006400"),
        Color.FromArgb("#333333"),
        Color.FromArgb("#B00000"))
    {
        IsHighContrast = true,
        Warning = Color.FromArgb("#7A3F00")
    };

    // High-contrast dark: pure black surfaces, pure white text/borders, brighter orange accent
    // with black text on it (~9:1).
    private static readonly ThemePalette ContrastDark = new(
        "theme.contrast_dark",
        true,
        Color.FromArgb("#FF8A3D"),
        Color.FromArgb("#E06A1F"),
        Color.FromArgb("#000000"),
        Color.FromArgb("#000000"),
        Color.FromArgb("#0A0A0A"),
        Color.FromArgb("#FFFFFF"),
        Color.FromArgb("#E0E0E0"),
        Color.FromArgb("#FFFFFF"),
        Color.FromArgb("#1A1A1A"),
        Color.FromArgb("#FF8A3D"),
        Color.FromArgb("#000000"),
        Color.FromArgb("#66D9FF"),
        Color.FromArgb("#000000"),
        Color.FromArgb("#4ADE80"),
        Color.FromArgb("#C8C8D0"),
        Color.FromArgb("#FF6B6B"))
    {
        IsHighContrast = true,
        Warning = Color.FromArgb("#FFC04D")
    };
}
