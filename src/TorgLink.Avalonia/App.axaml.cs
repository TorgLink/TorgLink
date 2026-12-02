using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TorgLink.Avalonia.Services;
using TorgLink.Avalonia.ViewModels;
using TorgLink.Avalonia.Views;

namespace TorgLink.Avalonia;

public partial class App : Application
{
    private IHost? _host;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Paint a window immediately — before DI / messenger bootstrap.
            var bootstrapVm = new BootstrapViewModel();
            var mainWindow = new MainWindow
            {
                DataContext = bootstrapVm,
                WindowStartupLocation = WindowStartupLocation.CenterScreen
            };
            desktop.MainWindow = mainWindow;
            desktop.Exit += OnDesktopExit;

            base.OnFrameworkInitializationCompleted();
            _ = BootstrapAndStartUiAsync(mainWindow, bootstrapVm);
            return;
        }

        base.OnFrameworkInitializationCompleted();
    }

    private async Task BootstrapAndStartUiAsync(MainWindow mainWindow, BootstrapViewModel bootstrapVm)
    {
        try
        {
            await Dispatcher.UIThread.InvokeAsync(() => bootstrapVm.Status = "Starting services…");

            _host = await Task.Run(() =>
            {
                var host = ServiceBootstrap.BuildHost();
                ServiceBootstrap.InitializeAsync(host).GetAwaiter().GetResult();
                return host;
            }).ConfigureAwait(false);

            var main = _host.Services.GetRequiredService<MainViewModel>();
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                mainWindow.DataContext = main;
            });

            // Session restore + navigation must run on the UI thread.
            await Dispatcher.UIThread.InvokeAsync(main.StartAsync);
        }
        catch (Exception ex)
        {
            try
            {
                _host?.Services.GetService<ILoggerFactory>()
                    ?.CreateLogger("TorgLink.Avalonia")
                    ?.LogError(ex, "UI startup failed");
            }
            catch
            {
                // ignore
            }

            var message = "Startup failed: " + ex.Message;
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                if (mainWindow.DataContext is MainViewModel main)
                {
                    try
                    {
                        main.ShowLogin();
                    }
                    catch
                    {
                        mainWindow.Content = new TextBlock
                        {
                            Text = message,
                            Margin = new Thickness(24),
                            TextWrapping = TextWrapping.Wrap
                        };
                    }
                }
                else
                {
                    bootstrapVm.Status = message;
                }
            });
        }
    }

    private async void OnDesktopExit(object? sender, EventArgs e)
    {
        if (_host == null)
            return;
        try
        {
            await _host.StopAsync(TimeSpan.FromSeconds(3)).ConfigureAwait(false);
        }
        catch
        {
            // ignore shutdown races
        }

        _host.Dispose();
        _host = null;
    }
}
