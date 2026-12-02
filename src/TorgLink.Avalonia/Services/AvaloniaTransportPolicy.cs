using Microsoft.Extensions.Logging;
using ShortP2P.Client.Routing;
using ShortP2P.Client.Services;
using ShortP2P.Discovery;

namespace TorgLink.Avalonia.Services;

/// <summary>
/// Forces Avalonia prototype onto messenger-server delivery (no UDP/BT mesh).
/// </summary>
internal static class AvaloniaTransportPolicy
{
    public static async Task ApplyServerOnlyAsync(
        P2pRoutingSettingsStore store,
        UserP2pRuntime p2p,
        ILogger? logger = null,
        CancellationToken cancellationToken = default)
    {
        if (!AppPaths.ServerOnlyTransport)
            return;

        var settings = await store.LoadAsync().ConfigureAwait(false);
        var changed = settings.EnableUdpTransport || settings.EnableBluetoothTransport;
        settings.EnableUdpTransport = false;
        settings.EnableBluetoothTransport = false;
        settings.SuggestBluetoothPairing = false;
        if (changed)
            await store.SaveAsync(settings).ConfigureAwait(false);

        // Keep in-memory settings aligned even before the next EnsureStartedAsync reload.
        p2p.Settings.EnableUdpTransport = false;
        p2p.Settings.EnableBluetoothTransport = false;
        p2p.Settings.SuggestBluetoothPairing = false;

        logger?.LogInformation(
            "Avalonia transport policy: messenger-server only (UDP/Bluetooth/LAN discovery off)");
        cancellationToken.ThrowIfCancellationRequested();
    }
}
