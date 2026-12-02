using System.Collections.ObjectModel;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShortP2P.Auth;
using ShortP2P.Client.Data;
using ShortP2P.Client.Services;
using TorgLink.Avalonia.Services;

namespace TorgLink.Avalonia.ViewModels;

public partial class MessageItemViewModel : ViewModelBase
{
    public int Id { get; init; }
    public bool IsOutgoing { get; init; }
    public string Text { get; init; } = "";
    public string TimeLabel { get; init; } = "";
    public string SenderLabel { get; init; } = "";
}

public partial class ChatViewModel : ViewModelBase
{
    private readonly AuthService _auth;
    private readonly ChatRepository _chats;
    private readonly UserP2pRuntime _p2p;
    private readonly ChatSessionCoordinator _sessions;
    private MainViewModel? _shell;
    private ChatEntity? _chat;
    private ChatP2PSession? _session;
    private int _chatId;

    public ChatViewModel(
        AuthService auth,
        ChatRepository chats,
        UserP2pRuntime p2p,
        ChatSessionCoordinator sessions)
    {
        _auth = auth;
        _chats = chats;
        _p2p = p2p;
        _sessions = sessions;
    }

    public ObservableCollection<MessageItemViewModel> Messages { get; } = [];

    public event EventHandler? MessagesReloaded;

    [ObservableProperty]
    public partial string Header { get; set; } = "";

    [ObservableProperty]
    public partial string PeerIdLabel { get; set; } = "";

    [ObservableProperty]
    public partial string Initials { get; set; } = "?";

    [ObservableProperty]
    public partial IBrush AvatarBrush { get; set; } = Brushes.Gray;

    [ObservableProperty]
    public partial string PresenceLabel { get; set; } = "Offline";

    [ObservableProperty]
    public partial IBrush PresenceBrush { get; set; } = Brushes.Gray;

    [ObservableProperty]
    public partial string Draft { get; set; } = "";

    [ObservableProperty]
    public partial string Status { get; set; } = "";

    [ObservableProperty]
    public partial bool CanSend { get; set; }

    [ObservableProperty]
    public partial bool SessionActive { get; set; }

    public void Attach(MainViewModel shell, int chatId)
    {
        DetachSessionEvents();
        _shell = shell;
        _chatId = chatId;
        _chats.ChatMessageAppended -= OnMessageAppended;
        _chats.ChatMessageAppended += OnMessageAppended;
    }

    public async Task LoadAsync()
    {
        var chat = await _chats.GetChatAsync(_chatId).ConfigureAwait(true);
        if (chat == null)
        {
            Status = "Chat not found.";
            CanSend = false;
            return;
        }

        _chat = chat;
        Header = string.IsNullOrWhiteSpace(chat.PeerNickname) ? chat.PeerNetworkIdShort : chat.PeerNickname;
        PeerIdLabel = chat.PeerNetworkIdShort;
        Initials = ChatsViewModel.InitialsOf(Header);
        AvatarBrush = ChatsViewModel.AvatarBrushFor(chat.PeerNetworkIdShort);
        RefreshPresence();

        Status = "Resolving peer identity key…";
        var (session, error) = await _sessions.EnsureSessionAsync(chat).ConfigureAwait(true);
        _chat = await _chats.GetChatAsync(_chatId).ConfigureAwait(true) ?? chat;
        if (session == null)
        {
            Status = error ?? "Could not start session.";
            CanSend = false;
            SessionActive = false;
            await ReloadMessagesAsync().ConfigureAwait(true);
            return;
        }

        _session = session;
        _session.MessagesChanged -= OnSessionMessagesChanged;
        _session.MessagesChanged += OnSessionMessagesChanged;

        SessionActive = true;
        // Allow composing even while waiting for key; send will re-check.
        CanSend = true;
        Status = string.IsNullOrWhiteSpace(error) ? "Connected" : error;
        await ReloadMessagesAsync().ConfigureAwait(true);
    }

    private void RefreshPresence()
    {
        if (_chat == null)
            return;
        var online = _p2p.LocalScan.IsPeerSeenRecentlyOnLan(_chat.PeerNetworkIdShort);
        PresenceLabel = online ? "Online" : "Offline";
        PresenceBrush = online
            ? new SolidColorBrush(Color.Parse("#34C759"))
            : new SolidColorBrush(Color.Parse("#CD5C5C"));
    }

    private void OnSessionMessagesChanged(object? sender, EventArgs e) =>
        _ = global::Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(ReloadMessagesAsync);

    private void OnMessageAppended(object? sender, ChatMessageAppendedEventArgs e)
    {
        if (e.ChatId != _chatId)
            return;
        _ = global::Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(ReloadMessagesAsync);
    }

    private async Task ReloadMessagesAsync()
    {
        RefreshPresence();
        var rows = await _chats.ListMessagesAsync(_chatId).ConfigureAwait(true);
        Messages.Clear();
        foreach (var m in rows.OrderBy(x => x.SentUtcTicks).ThenBy(x => x.Id))
        {
            var text = string.IsNullOrWhiteSpace(m.Text) ? "[attachment]" : m.Text;
            Messages.Add(new MessageItemViewModel
            {
                Id = m.Id,
                IsOutgoing = m.Outgoing,
                Text = text,
                TimeLabel = ChatsViewModel.FormatTime(m.SentUtcTicks),
                SenderLabel = m.Outgoing ? "You" : Header
            });
        }

        MessagesReloaded?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private async Task SendAsync()
    {
        if (_chat == null || string.IsNullOrWhiteSpace(Draft))
            return;

        Status = "Resolving peer identity key…";
        var (readyChat, hasKey, keyHint) = await _sessions.EnsurePeerIdentityKeyAsync(_chat).ConfigureAwait(true);
        _chat = readyChat;
        if (!hasKey)
        {
            Status = keyHint ?? "Peer identity key is not available yet.";
            return;
        }

        if (_session == null || !_p2p.IsChatSessionStarted(_chat.Id))
        {
            var (session, error) = await _sessions.EnsureSessionAsync(_chat).ConfigureAwait(true);
            if (session == null)
            {
                Status = error ?? "No session.";
                SessionActive = false;
                return;
            }

            _session = session;
            _session.MessagesChanged -= OnSessionMessagesChanged;
            _session.MessagesChanged += OnSessionMessagesChanged;
            CanSend = true;
            SessionActive = true;
        }
        else
        {
            // Refresh session row so the cleared/replaced key is picked up.
            _session.ApplyChatRow(_chat);
        }

        var text = Draft.Trim();
        Draft = "";
        try
        {
            await _session.SendTextAsync(text).ConfigureAwait(true);
            Status = "Sent";
            await ReloadMessagesAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            Status = ex.Message;
        }
    }

    [RelayCommand]
    private async Task StopSessionAsync()
    {
        DetachSessionEvents();
        await _sessions.StopSessionAsync(_chatId).ConfigureAwait(true);
        _session = null;
        CanSend = false;
        SessionActive = false;
        Status = "Session stopped";
    }

    [RelayCommand]
    private void Back()
    {
        DetachSessionEvents();
        _chats.ChatMessageAppended -= OnMessageAppended;
        _shell?.ShowChats();
    }

    private void DetachSessionEvents()
    {
        if (_session != null)
            _session.MessagesChanged -= OnSessionMessagesChanged;
    }
}
