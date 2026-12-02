using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ShortP2P.Auth;
using ShortP2P.Client;
using ShortP2P.Client.Bluetooth;
using ShortP2P.Client.ChatMedia;
using ShortP2P.Client.Data;
using ShortP2P.Client.Routing;
using ShortP2P.Client.Services;
using ShortP2P.Client.Services.MessengerServers;
using ShortP2P.Crypto;
using ShortP2P.Discovery;
using ShortP2P.Discovery.Ble;
using ShortP2P.Discovery.Pings;
using ShortP2P.Discovery.Profile;
using ShortP2P.Discovery.RouteTables;
using ShortP2P.Transport;
using TorgLink.Avalonia.ViewModels;

namespace TorgLink.Avalonia.Services;

internal static class ServiceBootstrap
{
    public static IHost BuildHost()
    {
        AppPaths.Initialize();
        SQLitePCL.Batteries_V2.Init();

        var builder = Host.CreateApplicationBuilder();
        builder.Logging.ClearProviders();
        builder.Logging.SetMinimumLevel(LogLevel.Information);
        builder.Logging.AddSimpleConsole(o =>
        {
            o.SingleLine = true;
            o.TimestampFormat = "HH:mm:ss ";
        });

        var services = builder.Services;
        services.AddSingleton(_ =>
        {
            var opts = ChatMediaOptions.LoadOrDefault(AppPaths.ChatMediaPath);
            return opts;
        });
        services.AddSingleton(_ => new AppDatabase(AppPaths.DatabasePath));
        services.AddSingleton<IUserAuthRepository, SqliteUserAuthRepository>();
        // Server-only prototype: skip gossip/discovery route updater (UDP noise + EF tracking failures).
        services.AddRouteDbContextWithPeerExpiryCleanup(AppPaths.RoutesDbPath, enableDiscovery: !AppPaths.ServerOnlyTransport);
        services.AddSingleton<ISessionStorage>(_ => new FileSessionStorage(AppPaths.SessionDirectory));
        services.AddSingleton<AuthService>();
        services.AddSingleton<ChatRepository>();
        services.AddSingleton<PeerBlacklist>();
        services.AddSingleton<IBluetoothPresencePingTargetsProvider, BluetoothPresencePingTargetsProvider>();
        services.AddSingleton<IBleDiscoveredPeerStore, SqliteBleDiscoveredPeerStore>();
        services.AddSingleton<IPeerProfileStore, SqlitePeerProfileStore>();
        services.AddSingleton<ILocalPeerProfileSource, AuthLocalPeerProfileSource>();
        services.AddSingleton<P2pRoutingSettingsStore>();
        services.AddSingleton<IUdpTransportFactory, UdpTransportFactory>();
        services.AddSingleton<ChatSessionCache>();
        services.AddSingleton<P2pCryptoSessionCache>();
        services.AddSingleton<IMessengerServerRepository, SqliteMessengerServerRepository>();
        services.AddSingleton<DeviceIdProvider>();
        services.AddSingleton<MessengerServerManager>();
        services.AddSingleton<MessengerServerSyncService>();
        services.AddSingleton<IBluetoothRadioCatalog, EmptyBluetoothRadioCatalog>();
        services.AddSingleton<IBluetoothTransportProvider, NoOpBluetoothTransportProvider>();
        services.AddSingleton(sp => new UserP2pRuntime(
            sp.GetRequiredService<P2pRoutingSettingsStore>(),
            sp.GetRequiredService<AuthService>(),
            sp.GetRequiredService<ChatRepository>(),
            sp.GetRequiredService<ChatMediaOptions>(),
            sp.GetRequiredService<IUdpTransportFactory>(),
            sp.GetRequiredService<ChatSessionCache>(),
            sp.GetRequiredService<P2pCryptoSessionCache>(),
            sp.GetRequiredService<IBluetoothTransportProvider>(),
            additionalDiscoveryTransports: null,
            sp.GetService<IRouteTableSnapshotSource>(),
            sp.GetService<IDiscoveryPingStore>(),
            blePeripheralScanner: null,
            sp.GetRequiredService<IBleDiscoveredPeerStore>(),
            sp.GetRequiredService<IBluetoothPresencePingTargetsProvider>(),
            sp.GetRequiredService<ILoggerFactory>(),
            sp.GetRequiredService<MessengerServerSyncService>(),
            sp.GetRequiredService<IPeerProfileStore>(),
            sp.GetRequiredService<ILocalPeerProfileSource>()));
        services.AddSingleton<ChatSessionCoordinator>();
        services.AddSingleton<MainViewModel>();
        services.AddTransient<LoginViewModel>();
        services.AddTransient<ChatsViewModel>();
        services.AddTransient<ChatViewModel>();
        services.AddTransient<ServersViewModel>();
        services.AddTransient<ContactsSearchViewModel>();

        return builder.Build();
    }

    public static async Task InitializeAsync(IHost host, CancellationToken cancellationToken = default)
    {
        await host.Services.ApplyRouteDatabaseMigrationsAsync(cancellationToken).ConfigureAwait(false);
        await host.StartAsync(cancellationToken).ConfigureAwait(false);

        var logFactory = host.Services.GetRequiredService<ILoggerFactory>();
        P2PSession.TrafficLogger = logFactory.CreateLogger<P2PSession>();
        var avaloniaLog = logFactory.CreateLogger("TorgLink.Avalonia");
        avaloniaLog.LogInformation("TorgLink Avalonia started. Data directory: {Root}", AppPaths.AppRoot);

        await AvaloniaTransportPolicy.ApplyServerOnlyAsync(
            host.Services.GetRequiredService<P2pRoutingSettingsStore>(),
            host.Services.GetRequiredService<UserP2pRuntime>(),
            avaloniaLog,
            cancellationToken).ConfigureAwait(false);
    }
}
