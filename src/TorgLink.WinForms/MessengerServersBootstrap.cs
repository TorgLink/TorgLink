using Microsoft.Extensions.Logging;
using ShortP2P.MessengerServer.Contracts.Dtos;
using ShortP2P.Client.Services.MessengerServers;
using TorgLink.Groups;

namespace TorgLink.WinForms;

/// <summary>
/// Same role as Maui <c>MessengerServersBootstrap</c>: Start + GetClients probe.
/// Network-inactive recovery runs inside <c>MessengerServerSyncService</c> ping loop (TRL-63).
/// </summary>
internal static class MessengerServersBootstrap
{
    public static async Task<IReadOnlyList<ClientPresenceDto>> EnsureRunningAsync(
        MessengerServerSyncService sync,
        MessengerServerManager manager,
        ILogger? logger = null,
        GroupCrOutboxWorker? groupOutbox = null,
        GroupLocalMessageSendWorker? groupMessageSend = null,
        CancellationToken cancellationToken = default)
    {
        _ = manager;
        try
        {
            sync.Start();
            groupOutbox?.Start();
            groupMessageSend?.Start();
        }
        catch (Exception ex)
        {
            logger?.LogWarning(ex, "MessengerServers.Start failed");
            return Array.Empty<ClientPresenceDto>();
        }

        try
        {
            return await sync.ProbeAndListRemoteClientsAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger?.LogDebug(ex, "Messenger server GetClients probe failed");
            return Array.Empty<ClientPresenceDto>();
        }
    }
}
