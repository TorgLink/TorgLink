using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace TorgLink.WinForms;

/// <summary>TRL-104: local default group avatar resource and drawing helpers.</summary>
internal static class GroupAvatarAssets
{
    private const string ResourceName = "TorgLink.WinForms.Resources.default_group_avatar.png";

    private static readonly Lazy<Bitmap> Source = new(LoadSource);

    public static Bitmap CreateDefaultBitmap(int size)
    {
        var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.Transparent);
        DrawDefault(graphics, new Rectangle(0, 0, size, size));
        return bitmap;
    }

    public static PictureBox CreateDefaultPicture(int size) => new()
    {
        Image = CreateDefaultBitmap(size),
        SizeMode = PictureBoxSizeMode.Zoom,
        Width = size,
        Height = size,
        Margin = new Padding(0),
        BackColor = Color.Transparent,
        TabStop = false
    };

    public static void DrawDefault(Graphics graphics, Rectangle bounds)
    {
        if (UiMetrics.IsLowColor)
        {
            DrawMonochrome(graphics, bounds);
            return;
        }
        var state = graphics.Save();
        try
        {
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            graphics.SmoothingMode = SmoothingMode.HighQuality;
            graphics.CompositingQuality = CompositingQuality.HighQuality;
            graphics.DrawImage(Source.Value, bounds);
        }
        finally
        {
            graphics.Restore(state);
        }
    }

    /// <summary>256-color / High Contrast fallback: a simple two-head group glyph, no bitmap.</summary>
    private static void DrawMonochrome(Graphics graphics, Rectangle bounds)
    {
        var state = graphics.Save();
        try
        {
            graphics.SmoothingMode = SmoothingMode.None;
            var w = Math.Max(8, bounds.Width);
            var h = Math.Max(8, bounds.Height);
            var cx = bounds.X + w / 2;
            var cy = bounds.Y + h / 2;
            var r = Math.Max(1, w / 8);
            using var pen = new Pen(SystemColors.ControlText, Math.Max(1, w / 24f));
            graphics.DrawEllipse(pen, cx - r * 2, cy - r * 2, r * 2, r * 2);
            graphics.DrawEllipse(pen, cx, cy - r * 2, r * 2, r * 2);
            graphics.DrawLine(pen, cx - r * 3, cy + r * 2, cx - r, cy + r * 2);
            graphics.DrawLine(pen, cx + r, cy + r * 2, cx + r * 3, cy + r * 2);
        }
        finally
        {
            graphics.Restore(state);
        }
    }

    private static Bitmap LoadSource()
    {
        var assembly = typeof(GroupAvatarAssets).Assembly;
        using var stream = assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded group avatar resource not found: {ResourceName}");
        using var decoded = new Bitmap(stream);
        return decoded.Clone(new Rectangle(0, 0, decoded.Width, decoded.Height), PixelFormat.Format32bppArgb);
    }
}
