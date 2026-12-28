using TorgLink.Groups;
using TorgLink.Maui.Services;
using Microsoft.Extensions.Logging;
using ShortP2P.Client.Services;
using ShortP2P.Client.Services.MessengerServers;

namespace TorgLink.Maui;

/// <summary>
/// MAUI bootstrap so traffic goes servers-first like WinForms.
/// ShortP2P already prefers messenger servers in <c>DeliverOutgoingWireAsync</c> / long-poll inbox,
/// but <see cref="UserP2pRuntime.EnsureStartedAsync"/> skips <c>MessengerServers.Start()</c>
/// when LAN discovery fails — without Start(), receive never runs and send falls back to P2P.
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
            try
            {
                MauiProgram.Services.GetRequiredService<GroupCrOutboxWorker>().Start();
                MauiProgram.Services.GetRequiredService<GroupLocalMessageSendWorker>().Start();
            }
            catch (Exception ox)
            {
                logger?.LogDebug(ox, "Group outbox/send worker start failed");
            }
        }
        catch (Exception ex)
        {
            logger?.LogWarning(ex, "MessengerServers.Start failed");
            return;
        }

        try
        {
            // JWT + GetClients — needed so TryDeliverWireAsync / PutBlob see the peer as registered.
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

    /// <summary>Publish ChatRequest for a peer on all ready servers (session start may have been skipped).</summary>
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
