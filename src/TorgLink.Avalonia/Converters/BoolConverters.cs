using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Layout;
using Avalonia.Media;

namespace TorgLink.Avalonia.Converters;

internal static class BoolConverters
{
    public static readonly IValueConverter ToEndOrStart =
        new FuncValueConverter<bool, HorizontalAlignment>(outgoing =>
            outgoing ? HorizontalAlignment.Right : HorizontalAlignment.Left);

    public static readonly IValueConverter OutgoingBrush =
        new FuncValueConverter<bool, IBrush>(outgoing =>
            outgoing
                ? new SolidColorBrush(Color.Parse("#DCF8C6"))
                : new SolidColorBrush(Color.Parse("#FFFFFF")));

    public static readonly IValueConverter OpenOrDownloadLabel =
        new FuncValueConverter<bool, string>(hasLocalBlob => hasLocalBlob ? "Open" : "Download");
}
