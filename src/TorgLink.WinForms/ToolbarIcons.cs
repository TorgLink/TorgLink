using System.Drawing.Drawing2D;

namespace TorgLink.WinForms;

internal enum ToolbarGlyph
{
    AddChat,
    Groups,
    Contacts,
    Servers,
    MyQr,
    Settings,
    Logout
}

/// <summary>
/// Small monochrome pictograms for the main toolbar. Drawn with GDI+ at paint time
/// (no bitmaps, no alpha), so they render correctly on 256-color Windows 7 displays.
/// </summary>
internal static class ToolbarIcons
{
    public const int GlyphSize = 18;

    public static void Attach(Button button, ToolbarGlyph glyph)
    {
        button.Paint += (_, e) => Paint(e.Graphics, button, glyph);
    }

    private static void Paint(Graphics g, Button button, ToolbarGlyph glyph)
    {
        // Text captions are the High Contrast fallback — keep the default text paint.
        if (!string.IsNullOrEmpty(button.Text))
            return;

        var square = new Rectangle(
            (button.ClientSize.Width - GlyphSize) / 2,
            (button.ClientSize.Height - GlyphSize) / 2,
            GlyphSize,
            GlyphSize);
        var color = button.Enabled ? SystemColors.ControlText : SystemColors.GrayText;
        var mode = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.None;
        try
        {
            using var pen = new Pen(color, 1.5f);
            Draw(g, pen, square, glyph);
        }
        finally
        {
            g.SmoothingMode = mode;
        }
    }

    private static void Draw(Graphics g, Pen pen, Rectangle r, ToolbarGlyph glyph)
    {
        int x = r.X, y = r.Y;
        switch (glyph)
        {
            case ToolbarGlyph.AddChat:
                g.DrawRectangle(pen, x + 1, y + 2, 15, 10);
                g.DrawLine(pen, x + 4, y + 12, x + 4, y + 15);
                g.DrawLine(pen, x + 4, y + 15, x + 8, y + 12);
                g.DrawLine(pen, x + 6, y + 7, x + 12, y + 7);
                g.DrawLine(pen, x + 9, y + 4, x + 9, y + 10);
                break;
            case ToolbarGlyph.Groups:
                g.DrawEllipse(pen, x + 2, y + 2, 6, 6);
                g.DrawEllipse(pen, x + 10, y + 2, 6, 6);
                g.DrawLine(pen, x + 1, y + 15, x + 1, y + 14);
                g.DrawLine(pen, x + 1, y + 14, x + 3, y + 11);
                g.DrawLine(pen, x + 3, y + 11, x + 8, y + 11);
                g.DrawLine(pen, x + 8, y + 11, x + 10, y + 13);
                g.DrawLine(pen, x + 10, y + 13, x + 10, y + 15);
                g.DrawLine(pen, x + 10, y + 11, x + 13, y + 10);
                g.DrawLine(pen, x + 13, y + 10, x + 17, y + 11);
                g.DrawLine(pen, x + 17, y + 11, x + 17, y + 15);
                break;
            case ToolbarGlyph.Contacts:
                g.DrawEllipse(pen, x + 6, y + 2, 6, 6);
                g.DrawLine(pen, x + 3, y + 15, x + 3, y + 13);
                g.DrawLine(pen, x + 3, y + 13, x + 6, y + 10);
                g.DrawLine(pen, x + 6, y + 10, x + 12, y + 10);
                g.DrawLine(pen, x + 12, y + 10, x + 15, y + 13);
                g.DrawLine(pen, x + 15, y + 13, x + 15, y + 15);
                break;
            case ToolbarGlyph.Servers:
                for (var row = 0; row < 3; row++)
                {
                    var top = y + 2 + row * 5;
                    g.DrawRectangle(pen, x + 1, top, 16, 3);
                    g.DrawLine(pen, x + 13, top + 1, x + 14, top + 1);
                }
                break;
            case ToolbarGlyph.MyQr:
                g.DrawRectangle(pen, x + 1, y + 1, 5, 5);
                g.DrawRectangle(pen, x + 12, y + 1, 5, 5);
                g.DrawRectangle(pen, x + 1, y + 12, 5, 5);
                g.DrawLine(pen, x + 8, y + 8, x + 9, y + 8);
                g.DrawLine(pen, x + 11, y + 8, x + 12, y + 8);
                g.DrawLine(pen, x + 14, y + 8, x + 15, y + 8);
                g.DrawLine(pen, x + 8, y + 11, x + 9, y + 11);
                g.DrawLine(pen, x + 12, y + 11, x + 13, y + 11);
                g.DrawLine(pen, x + 8, y + 14, x + 9, y + 14);
                g.DrawLine(pen, x + 14, y + 14, x + 15, y + 14);
                break;
            case ToolbarGlyph.Settings:
                g.DrawEllipse(pen, x + 5, y + 5, 8, 8);
                g.DrawLine(pen, x + 9, y + 0, x + 9, y + 3);
                g.DrawLine(pen, x + 9, y + 15, x + 9, y + 18);
                g.DrawLine(pen, x + 0, y + 9, x + 3, y + 9);
                g.DrawLine(pen, x + 15, y + 9, x + 18, y + 9);
                g.DrawLine(pen, x + 3, y + 3, x + 5, y + 5);
                g.DrawLine(pen, x + 13, y + 13, x + 15, y + 15);
                g.DrawLine(pen, x + 15, y + 3, x + 13, y + 5);
                g.DrawLine(pen, x + 5, y + 13, x + 3, y + 15);
                break;
            case ToolbarGlyph.Logout:
                g.DrawLine(pen, x + 3, y + 2, x + 10, y + 2);
                g.DrawLine(pen, x + 3, y + 3, x + 3, y + 15);
                g.DrawLine(pen, x + 3, y + 15, x + 10, y + 15);
                g.DrawLine(pen, x + 8, y + 9, x + 17, y + 9);
                g.DrawLine(pen, x + 14, y + 6, x + 17, y + 9);
                g.DrawLine(pen, x + 14, y + 12, x + 17, y + 9);
                break;
        }
    }
}
