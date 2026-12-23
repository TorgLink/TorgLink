namespace TorgLink.Maui;

internal static class TorgLinkTheme
{
    public static ThemePalette Current { get; private set; } = ThemeCatalog.Get(ThemeKind.DarkFlame);

    public static Color Accent => Current.Accent;
    public static Color Online => Current.Online;
    public static Color Offline => Current.Offline;
    public static Color Text => Current.TextPrimary;
    public static Color Muted => Current.Muted;
    public static Color SentText => Current.SentText;
    public static Color IncomingBubble => Current.IncomingBubble;
    public static Color OutgoingBubble => Current.OutgoingBubble;
    public static Color Check => Current.Check;
    public static Color Danger => Current.Danger;
    public static Color Warning => Current.Warning;

    // Status glyphs sit on the page background in the chat list and on the outgoing bubble
    // in chat details. The inverted white bubble of BlackWhite needs different contrast.
    public static Color ListCheck => Current.IsMonochrome ? Current.TextPrimary : Current.Check;
    public static Color Pending => Current.IsMonochrome ? Current.Muted : Color.FromArgb("#B8860B");
    public static Color ServerWaiting => Current.IsMonochrome ? Current.Muted : Color.FromArgb("#E6B422");
    // Pending/failed glyphs inside the outgoing bubble need dark contrast on BlackWhite's white bubble.
    public static Color BubblePending => Current.IsMonochrome ? Color.FromArgb("#595959") : Color.FromArgb("#B8860B");
    public static Color BubbleDanger => Current.IsMonochrome ? Current.SentText : Current.Danger;

    internal static void Set(ThemePalette palette)
    {
        Current = palette;
    }

    private static readonly Color[] AvatarColors =
    [
        Color.FromArgb("#5B8DEF"),
        Color.FromArgb("#E39B2B"),
        Color.FromArgb("#34C759"),
        Color.FromArgb("#AF52DE"),
        Color.FromArgb("#FF6B6B"),
        Color.FromArgb("#32ADE6"),
        Color.FromArgb("#FF9500"),
        Color.FromArgb("#5856D6")
    ];

    // Dark grays keep the white initials readable while removing avatar color in monochrome.
    private static readonly Color[] MonochromeAvatarColors =
    [
        Color.FromArgb("#3D3D3D"),
        Color.FromArgb("#4A4A4A"),
        Color.FromArgb("#555555"),
        Color.FromArgb("#606060"),
        Color.FromArgb("#6B6B6B"),
        Color.FromArgb("#404040"),
        Color.FromArgb("#5A5A5A"),
        Color.FromArgb("#505050")
    ];

    public static Color AvatarColor(string key)
    {
        var colors = Current.IsMonochrome ? MonochromeAvatarColors : AvatarColors;
        if (string.IsNullOrEmpty(key))
            return colors[0];
        var hash = 0;
        foreach (var c in key)
            hash = (hash * 31) + c;
        return colors[(hash & int.MaxValue) % colors.Length];
    }

    public static string Initials(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "?";
        var parts = name.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length >= 2)
            return $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[1][0])}";
        var s = parts[0];
        return s.Length >= 2
            ? $"{char.ToUpperInvariant(s[0])}{char.ToUpperInvariant(s[1])}"
            : char.ToUpperInvariant(s[0]).ToString();
    }
}
