using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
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

    public override async void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            _host = ServiceBootstrap.BuildHost();
            await ServiceBootstrap.InitializeAsync(_host).ConfigureAwait(true);

            var main = _host.Services.GetRequiredService<MainViewModel>();
            desktop.MainWindow = new MainWindow
            {
                DataContext = main
            };
            desktop.Exit += async (_, _) =>
            {
                if (_host == null)
                    return;
                try
                {
                    await _host.StopAsync(TimeSpan.FromSeconds(3)).ConfigureAwait(true);
                }
                catch
                {
                    // ignore shutdown races
                }

                _host.Dispose();
                _host = null;
            };

            await main.StartAsync().ConfigureAwait(true);
        }

        base.OnFrameworkInitializationCompleted();
    }
}
