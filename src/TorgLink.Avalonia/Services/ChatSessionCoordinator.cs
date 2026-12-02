using Microsoft.Extensions.Logging;
using ShortP2P.Auth;
using ShortP2P.Client.Data;
using ShortP2P.Client.Services;

namespace TorgLink.Avalonia.Services;

/// <summary>
/// Starts chat P2P sessions with a hard cap of <see cref="AppPaths.MaxConcurrentChatSessions"/>.
/// </summary>
public sealed class ChatSessionCoordinator(
    UserP2pRuntime p2p,
    AuthService auth,
    ChatRepository chats,
    ILogger<ChatSessionCoordinator> logger)
{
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

    public async Task<(ChatP2PSession? Session, string? Error)> EnsureSessionAsync(
        ChatEntity chat,
        CancellationToken cancellationToken = default)
    {
        var user = auth.CurrentUser;
        if (user == null)
            return (null, "Not logged in.");

        await p2p.EnsureStartedAsync(user, cancellationToken).ConfigureAwait(false);
        await MessengerServersBootstrap.EnsureRunningAsync(p2p, logger, cancellationToken).ConfigureAwait(false);
        await MessengerServersBootstrap.PublishChatRequestAsync(p2p, chat.PeerNetworkIdShort, logger, cancellationToken)
            .ConfigureAwait(false);

        var session = p2p.GetSession(chat, user, auth, chats, _uiSync);
        if (p2p.IsChatSessionStarted(chat.Id))
            return (session, null);

        await _startGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (p2p.IsChatSessionStarted(chat.Id))
                return (session, null);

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

            return (session, null);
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

        await p2p.EnsureStartedAsync(user, cancellationToken).ConfigureAwait(false);
        await MessengerServersBootstrap.EnsureRunningAsync(p2p, logger, cancellationToken).ConfigureAwait(false);
    }
}
