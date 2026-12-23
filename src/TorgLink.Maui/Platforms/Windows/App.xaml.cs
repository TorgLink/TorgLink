using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;

namespace TorgLink.Maui.WinUI;

/// <summary>
/// Provides application-specific behavior to supplement the default Application class.
/// </summary>
public partial class App : MauiWinUIApplication
{
    public App()
    {
        // Required for classic tray toasts before any window is created.
        try
        {
            SetCurrentProcessExplicitAppUserModelID("com.torglink.maui");
        }
        catch
        {
            // ignore — toast layer will retry
        }

        this.InitializeComponent();
        UnhandledException += (_, e) =>
        {
            // Always mark handled first — logging must not leave the process as fatal 0xC000027B.
            e.Handled = true;
            try
            {
                var sb = new System.Text.StringBuilder();
                for (var ex = e.Exception; ex != null; ex = ex.InnerException)
                    sb.Append(" -> ").Append(ex.GetType().FullName).Append(" hr=0x")
                      .Append(unchecked((uint)ex.HResult).ToString("X8")).Append(": ").Append(ex.Message);
                NLog.LogManager.GetLogger("GlobalExceptions")
                    .Error(e.Exception, "WinUI UnhandledException: {0}", sb.ToString());
                NLog.LogManager.Flush();
            }
            catch
            {
                // ignore — keep process alive
            }
        };
    }

    protected override global::Microsoft.Maui.Hosting.MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int SetCurrentProcessExplicitAppUserModelID(string appID);
}