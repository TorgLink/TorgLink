using Microsoft.Extensions.Logging;
using ShortP2P.Client.Services;
using ShortP2P.Client.Services.MessengerServers;

namespace TorgLink.Web.Api.Services;

/// <summary>
/// Same servers-first bootstrap as TorgLink.Maui <c>MessengerServersBootstrap</c>:
/// <see cref="UserP2pRuntime.EnsureStartedAsync"/> may skip messenger Start() when LAN bind fails.
/// Network-inactive recovery runs inside <c>MessengerServerSyncService</c> ping loop (TRL-63).
/// </summary>
internal static class MessengerServersBootstrap
{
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
            AppLog.Network.LogInformation("Messenger servers sync started");
        }
        catch (Exception ex)
        {
            logger?.LogWarning(ex, "MessengerServers.Start failed");
            return;
        }

        try
        {
            var clients = await sync.ProbeAndListRemoteClientsAsync(cancellationToken).ConfigureAwait(false);
            AppLog.ServerResponse("GetClients/probe", null, $"remoteClients={clients.Count}");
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
            AppLog.ServerResponse("ChatRequest", null, $"peer={peerNetworkIdShort.Trim()}");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger?.LogDebug(ex, "PublishChatRequest failed for {PeerId}", peerNetworkIdShort);
        }
    }
}
