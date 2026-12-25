namespace TorgLink.WinForms;

/// <summary>
/// Shared metrics for the compact legacy Windows UI (800×600, Win7, 256-color).
/// </summary>
internal static class UiMetrics
{
    public const float BaseFontSize = 9f;
    public const int ToolbarButtonSize = 38;
    public const int ToolbarButtonHeight = 32;

    public static Font CreateBaseFont() =>
        new("Segoe UI", BaseFontSize, FontStyle.Regular, GraphicsUnit.Point);

    /// <summary>
    /// True on 8-bit palette displays and in Windows High Contrast modes: coloured
    /// bitmaps and colour-only state are not reliable there.
    /// </summary>
    public static bool IsLowColor =>
        SystemInformation.HighContrast ||
        (Screen.PrimaryScreen?.BitsPerPixel ?? 32) <= 8;

    /// <summary>
    /// Clamp a form to the working area of the primary screen. When the preferred
    /// size does not fit (e.g. 800×600) the form is maximized.
    /// </summary>
    public static void FitToScreen(Form form, int preferredClientWidth, int preferredClientHeight,
        int minWidth = 480, int minHeight = 320)
    {
        var area = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1024, 768);
        var maxClientW = Math.Max(320, area.Width - 16);
        var maxClientH = Math.Max(240, area.Height - 16);
        var w = Math.Min(preferredClientWidth, maxClientW);
        var h = Math.Min(preferredClientHeight, maxClientH);
        form.StartPosition = FormStartPosition.CenterScreen;
        form.ClientSize = new Size(w, h);
        form.MinimumSize = new Size(Math.Min(minWidth, area.Width), Math.Min(minHeight, area.Height));
        if (preferredClientWidth > maxClientW || preferredClientHeight > maxClientH)
            form.WindowState = FormWindowState.Maximized;
    }
}
