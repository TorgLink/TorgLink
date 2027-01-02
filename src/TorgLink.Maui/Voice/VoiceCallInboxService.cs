using Microsoft.Extensions.Logging;
using ShortP2P.Auth;
using ShortP2P.Client.Services;

namespace TorgLink.Maui.Voice;

/// <summary>
///     App-level watcher for experimental incoming voice calls. It polls pending invites across the
///     active servers and opens the call screen with the Accept/Reject controls. This is in-app polling,
///     not a push notification; the app must be running.
/// </summary>
public sealed class VoiceCallInboxService(
    VoiceCallCoordinator calls,
    ChatRepository chats,
    AuthService auth,
    ILogger<VoiceCallInboxService> logger)
{
    private readonly object _gate = new();
    private readonly HashSet<string> _notifiedCalls = new(StringComparer.Ordinal);
    private CancellationTokenSource? _cts;
    private Task? _loop;

    public void Start()
    {
        lock (_gate)
        {
            if (_cts is not null)
                return;
            _cts = new CancellationTokenSource();
            _loop = Task.Run(() => PollLoopAsync(_cts.Token));
        }
    }

    public async Task StopAsync()
    {
        CancellationTokenSource? cts;
        Task? loop;
        lock (_gate)
        {
            cts = _cts;
            loop = _loop;
            _cts = null;
            _loop = null;
        }

        if (cts is null)
            return;
        await cts.CancelAsync().ConfigureAwait(false);
        if (loop is not null)
        {
            try
            {
                await loop.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // normal shutdown
            }
        }

        cts.Dispose();
    }

    private async Task PollLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                if (auth.CurrentUser is { } user)
                {
                    var incoming = await calls.PollAnyIncomingAsync(cancellationToken).ConfigureAwait(false);
                    if (incoming is not null && _notifiedCalls.Add(incoming.Invite.CallId))
                    {
                        var chat = await chats
                            .FindChatByPeerNetworkIdAsync(user.Id, incoming.Invite.CallerNetworkId)
                            .ConfigureAwait(false);
                        if (chat is null)
                        {
                            logger.LogInformation(
                                "Declining voice call from unknown contact {Caller}",
                                incoming.Invite.CallerNetworkId);
                            await calls.RejectAsync(incoming, "Unknown contact", cancellationToken)
                                .ConfigureAwait(false);
                        }
                        else
                        {
                            await ShowIncomingCallAsync(chat.Id, incoming).ConfigureAwait(false);
                        }
                    }
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogDebug(ex, "Incoming voice-call poll failed");
            }

            try
            {
                await Task.Delay(TimeSpan.FromMilliseconds(1200), cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task ShowIncomingCallAsync(int chatId, IncomingVoiceCall incoming)
    {
        await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            try
            {
                var shell = Shell.Current;
                if (shell?.CurrentPage is CallPage)
                    return;

                var page = MauiProgram.Services.GetRequiredService<CallPage>();
                page.ChatId = chatId;
                page.InitialIncoming = incoming;
                var navigation = shell?.Navigation
                                 ?? Application.Current?.Windows.FirstOrDefault()?.Page?.Navigation;
                if (navigation is null)
                {
                    logger.LogWarning("No navigation service for incoming voice call");
                    return;
                }

                await navigation.PushAsync(page).ConfigureAwait(true);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Could not open incoming voice-call screen");
            }
        }).ConfigureAwait(false);
    }
}
