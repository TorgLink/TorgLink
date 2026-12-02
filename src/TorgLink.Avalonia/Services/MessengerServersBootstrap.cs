using Microsoft.Extensions.Logging;
using ShortP2P.Client.Services;
using ShortP2P.Client.Services.MessengerServers;

namespace TorgLink.Avalonia.Services;

/// <summary>
/// Same servers-first bootstrap as MAUI/Web: EnsureStartedAsync may skip messenger Start() when LAN bind fails.
/// </summary>
internal static class MessengerServersBootstrap
{
    private static int _serversRechecked;

    public static async Task EnsureRunningAsync(
        UserP2pRuntime p2p,
        ILogger? logger = null,
        CancellationToken cancellationToken = default)
    {
        var sync = p2p.MessengerServers;
        if (sync == null)
            return;

        try
        {
            sync.Start();
        }
        catch (Exception ex)
        {
            logger?.LogWarning(ex, "MessengerServers.Start failed");
            return;
        }

        if (Interlocked.CompareExchange(ref _serversRechecked, 1, 0) == 0)
            await RecheckSavedServersAsync(sync.Manager, logger, cancellationToken).ConfigureAwait(false);

        try
        {
            _ = await sync.ProbeAndListRemoteClientsAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger?.LogDebug(ex, "Messenger server probe failed");
        }
    }

    public static async Task PublishChatRequestAsync(
        UserP2pRuntime p2p,
        string peerNetworkIdShort,
        ILogger? logger = null,
        CancellationToken cancellationToken = default)
    {
        var sync = p2p.MessengerServers;
        if (sync == null || string.IsNullOrWhiteSpace(peerNetworkIdShort))
            return;

        try
        {
            await EnsureRunningAsync(p2p, logger, cancellationToken).ConfigureAwait(false);
            await sync.PublishChatRequestAsync(peerNetworkIdShort.Trim(), cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger?.LogDebug(ex, "PublishChatRequest failed for {Peer}", peerNetworkIdShort);
        }
    }

    private static async Task RecheckSavedServersAsync(
        MessengerServerManager manager,
        ILogger? logger,
        CancellationToken cancellationToken)
    {
        try
        {
            var servers = await manager.ListAsync(cancellationToken).ConfigureAwait(false);
            foreach (var server in servers)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    await manager.RecheckServerAsync(server.Id, cancellationToken).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    logger?.LogDebug(ex, "Recheck server {ServerId} failed", server.Id);
                }
            }
        }
        catch (Exception ex)
        {
            logger?.LogDebug(ex, "Recheck saved servers failed");
        }
    }
}
