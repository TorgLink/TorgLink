using Microsoft.Extensions.Logging;
using ShortP2P.Auth;
using ShortP2P.Client.Data;
using ShortP2P.Client.Routing;
using ShortP2P.Client.Services;
using ShortP2P.Crypto;

namespace TorgLink.Avalonia.Services;

/// <summary>
/// Starts chat P2P sessions with a hard cap of <see cref="AppPaths.MaxConcurrentChatSessions"/>.
/// </summary>
public sealed class ChatSessionCoordinator(
    UserP2pRuntime p2p,
    AuthService auth,
    ChatRepository chats,
    P2pRoutingSettingsStore routingStore,
    ILogger<ChatSessionCoordinator> logger)
{
    private static readonly TimeSpan PeerKeyWait = TimeSpan.FromSeconds(8);
    private readonly SemaphoreSlim _startGate = new(1, 1);
    private SynchronizationContext? _uiSync;

    public void AttachUiSynchronizationContext(SynchronizationContext? uiSync) => _uiSync = uiSync;

    public int CountStartedSessions(IEnumerable<ChatEntity> knownChats)
    {
        var count = 0;
        foreach (var chat in knownChats)
        {
            if (p2p.IsChatSessionStarted(chat.Id))
                count++;
        }

        return count;
    }

    /// <summary>
    /// Clears legacy RSA / corrupt peer keys and waits briefly for an identity v2 ChatRequest reply.
    /// </summary>
    public async Task<(ChatEntity Chat, bool HasIdentityKey, string? Hint)> EnsurePeerIdentityKeyAsync(
        ChatEntity chat,
        CancellationToken cancellationToken = default)
    {
        var latest = await chats.GetChatAsync(chat.Id).ConfigureAwait(false) ?? chat;
        if (IdentityKeySerializer.TryDeserializePublic(latest.PeerRsaPublicJson, out _))
            return (latest, true, null);

        if (await chats.ClearInvalidPeerPublicKeyAsync(latest.Id).ConfigureAwait(false))
        {
            logger.LogWarning(
                "Chat {ChatId}: cleared legacy/invalid peer public key; requesting identity v2 via ChatRequest",
                latest.Id);
            latest = await chats.GetChatAsync(latest.Id).ConfigureAwait(false) ?? latest;
        }

        await AvaloniaTransportPolicy.ApplyServerOnlyAsync(routingStore, p2p, logger, cancellationToken)
            .ConfigureAwait(false);
        await MessengerServersBootstrap.EnsureRunningAsync(p2p, logger, cancellationToken).ConfigureAwait(false);
        await MessengerServersBootstrap.PublishChatRequestAsync(p2p, latest.PeerNetworkIdShort, logger, cancellationToken)
            .ConfigureAwait(false);

        var deadline = DateTime.UtcNow + PeerKeyWait;
        while (DateTime.UtcNow < deadline)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (p2p.MessengerServers != null)
                await p2p.MessengerServers.DrainInboxOnceAsync(cancellationToken).ConfigureAwait(false);

            latest = await chats.GetChatAsync(latest.Id).ConfigureAwait(false) ?? latest;
            if (IdentityKeySerializer.TryDeserializePublic(latest.PeerRsaPublicJson, out _))
                return (latest, true, null);

            await Task.Delay(250, cancellationToken).ConfigureAwait(false);
        }

        latest = await chats.GetChatAsync(latest.Id).ConfigureAwait(false) ?? latest;
        if (IdentityKeySerializer.TryDeserializePublic(latest.PeerRsaPublicJson, out _))
            return (latest, true, null);

        return (latest, false,
            "Waiting for the peer identity v2 key. Peer must run a build with Ed25519/X25519 identity (not legacy RSA), stay online on the messenger server, then retry send.");
    }

    public async Task<(ChatP2PSession? Session, string? Error)> EnsureSessionAsync(
        ChatEntity chat,
        CancellationToken cancellationToken = default)
    {
        var user = auth.CurrentUser;
        if (user == null)
            return (null, "Not logged in.");

        await AvaloniaTransportPolicy.ApplyServerOnlyAsync(routingStore, p2p, logger, cancellationToken)
            .ConfigureAwait(false);
        await p2p.EnsureStartedAsync(user, cancellationToken).ConfigureAwait(false);
        await MessengerServersBootstrap.EnsureRunningAsync(p2p, logger, cancellationToken).ConfigureAwait(false);

        var (fresh, hasKey, hint) = await EnsurePeerIdentityKeyAsync(chat, cancellationToken).ConfigureAwait(false);
        chat = fresh;

        if (AppPaths.ServerOnlyTransport && chat.DeliveryPath != (int)ChatDeliveryPath.Server)
        {
            await chats.UpdateChatDeliveryPathAsync(chat.Id, (int)ChatDeliveryPath.Server).ConfigureAwait(false);
            chat = await chats.GetChatAsync(chat.Id).ConfigureAwait(false) ?? chat;
        }

        var session = p2p.GetSession(chat, user, auth, chats, _uiSync);
        if (p2p.IsChatSessionStarted(chat.Id))
            return (session, hasKey ? null : hint);

        await _startGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (p2p.IsChatSessionStarted(chat.Id))
                return (session, hasKey ? null : hint);

            var list = await chats.ListChatsAsync(user.Id).ConfigureAwait(false);
            var started = CountStartedSessions(list);
            if (started >= AppPaths.MaxConcurrentChatSessions)
            {
                return (null,
                    $"At most {AppPaths.MaxConcurrentChatSessions} chat sessions can run at once. Stop another session first.");
            }

            try
            {
                await session.StartAsync(cancellationToken).ConfigureAwait(false);
                p2p.MarkChatSessionStarted(chat.Id);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Could not start session for chat {ChatId}", chat.Id);
                return (null, ex.Message);
            }

            return (session, hasKey ? null : hint);
        }
        finally
        {
            _startGate.Release();
        }
    }

    public ChatP2PSession? GetSessionOrNull(ChatEntity chat)
    {
        var user = auth.CurrentUser;
        return user == null ? null : p2p.GetSession(chat, user, auth, chats, _uiSync);
    }

    public async Task StopSessionAsync(int chatId, CancellationToken cancellationToken = default)
    {
        await p2p.RemoveChatSessionAsync(chatId, cancellationToken).ConfigureAwait(false);
    }

    public async Task EnsureConnectivityAsync(CancellationToken cancellationToken = default)
    {
        var user = auth.CurrentUser;
        if (user == null)
            return;

        await AvaloniaTransportPolicy.ApplyServerOnlyAsync(routingStore, p2p, logger, cancellationToken)
            .ConfigureAwait(false);
        await p2p.EnsureStartedAsync(user, cancellationToken).ConfigureAwait(false);
        await MessengerServersBootstrap.EnsureRunningAsync(p2p, logger, cancellationToken).ConfigureAwait(false);

        // After SHO-33 identity migration, wipe leftover RSA peer keys so ChatRequest can refill v2.
        var list = await chats.ListChatsAsync(user.Id).ConfigureAwait(false);
        foreach (var chat in list)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await chats.ClearInvalidPeerPublicKeyAsync(chat.Id).ConfigureAwait(false))
            {
                logger.LogWarning("Cleared legacy/invalid peer key for chat {ChatId} ({Peer})",
                    chat.Id, chat.PeerNetworkIdShort);
                await MessengerServersBootstrap
                    .PublishChatRequestAsync(p2p, chat.PeerNetworkIdShort, logger, cancellationToken)
                    .ConfigureAwait(false);
            }
        }
    }
}
