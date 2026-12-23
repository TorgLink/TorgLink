namespace TorgLink.Maui;

/// <summary>Windows: Enter sends, Shift+Enter inserts a line break.</summary>
internal static class ChatComposerKeys
{
    public static void Attach(InputView field, Action send)
    {
        field.HandlerChanged += (_, _) => Wire(field, send);
        if (field.Handler != null)
            Wire(field, send);
    }

    private static void Wire(InputView field, Action send)
    {
#if WINDOWS
        if (field.Handler?.PlatformView is not Microsoft.UI.Xaml.Controls.TextBox box)
            return;

        box.AcceptsReturn = true;
        box.KeyDown -= OnKeyDown;
        box.KeyDown += OnKeyDown;

        void OnKeyDown(object sender, Microsoft.UI.Xaml.Input.KeyRoutedEventArgs e)
        {
            if (e.Key != Windows.System.VirtualKey.Enter)
                return;

            var shift = Microsoft.UI.Input.InputKeyboardSource
                .GetKeyStateForCurrentThread(Windows.System.VirtualKey.Shift)
                .HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);
            if (shift)
                return;

            e.Handled = true;
            send();
        }
#else
        _ = field;
        _ = send;
#endif
    }
}
