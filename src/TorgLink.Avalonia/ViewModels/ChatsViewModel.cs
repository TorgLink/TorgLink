using System.Collections.ObjectModel;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShortP2P.Auth;
using ShortP2P.Client.Data;
using ShortP2P.Client.Services;
using TorgLink.Avalonia.Services;

namespace TorgLink.Avalonia.ViewModels;

public partial class ChatListItemViewModel : ViewModelBase
{
    public int Id { get; init; }
    public string Title { get; init; } = "";
    public string Subtitle { get; init; } = "";
    public string Initials { get; init; } = "?";
    public IBrush AvatarBrush { get; init; } = Brushes.Gray;
    public string LastPreview { get; init; } = "";
    public string TimeLabel { get; init; } = "";
    public bool SessionActive { get; init; }
    public bool IsOnline { get; init; }
}

public partial class ChatsViewModel : ViewModelBase
{
    private readonly AuthService _auth;
    private readonly ChatRepository _chats;
    private readonly UserP2pRuntime _p2p;
    private readonly ChatSessionCoordinator _sessions;
    private MainViewModel? _shell;

    public ChatsViewModel(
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

    public ObservableCollection<ChatListItemViewModel> Items { get; } = [];

    [ObservableProperty]
    public partial string Status { get; set; } = "";

    [ObservableProperty]
    public partial string SessionSummary { get; set; } = "";

    [ObservableProperty]
    public partial string MeLabel { get; set; } = "";

    [ObservableProperty]
    public partial bool ShowAddPanel { get; set; }

    [ObservableProperty]
    public partial bool HasChats { get; set; }

    [ObservableProperty]
    public partial string NewPeerNickname { get; set; } = "";

    [ObservableProperty]
    public partial string NewPeerNetworkId { get; set; } = "";

    [ObservableProperty]
    public partial string NewPeerPublicKeyJson { get; set; } = "";

    [ObservableProperty]
    public partial ChatListItemViewModel? SelectedChat { get; set; }

    public void Attach(MainViewModel shell)
    {
        _shell = shell;
        var user = _auth.CurrentUser;
        MeLabel = user == null ? "" : $"{user.Nickname} · {user.NetworkIdShort}";
        _chats.ChatListChanged -= OnChatListChanged;
        _chats.ChatListChanged += OnChatListChanged;
        _chats.ChatMessageAppended -= OnMessageAppended;
        _chats.ChatMessageAppended += OnMessageAppended;
    }

    private void OnChatListChanged(object? sender, EventArgs e) =>
        _ = global::Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(RefreshAsync);

    private void OnMessageAppended(object? sender, ChatMessageAppendedEventArgs e) =>
        _ = global::Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(RefreshAsync);

    public async Task RefreshAsync()
    {
        var user = _auth.CurrentUser;
        if (user == null)
        {
            Status = "Not logged in.";
            HasChats = false;
            return;
        }

        MeLabel = $"{user.Nickname} · {user.NetworkIdShort}";
        var list = await _chats.ListChatsAsync(user.Id).ConfigureAwait(true);
        var started = _sessions.CountStartedSessions(list);
        SessionSummary = $"Sessions {started}/{AppPaths.MaxConcurrentChatSessions}";

        var selectedId = SelectedChat?.Id;
        Items.Clear();
        foreach (var chat in list)
        {
            var preview = await BuildPreviewAsync(chat).ConfigureAwait(true);
            var online = _p2p.LocalScan.IsPeerSeenRecentlyOnLan(chat.PeerNetworkIdShort);
            Items.Add(new ChatListItemViewModel
            {
                Id = chat.Id,
                Title = DisplayName(chat),
                Subtitle = chat.PeerNetworkIdShort,
                Initials = InitialsOf(DisplayName(chat)),
                AvatarBrush = AvatarBrushFor(chat.PeerNetworkIdShort),
                LastPreview = preview.Text,
                TimeLabel = preview.Time,
                SessionActive = _p2p.IsChatSessionStarted(chat.Id),
                IsOnline = online
            });
        }

        HasChats = Items.Count > 0;
        if (selectedId is int id)
            SelectedChat = Items.FirstOrDefault(x => x.Id == id);
        Status = HasChats ? "" : "No chats yet. Add a peer by network id.";
    }

    private async Task<(string Text, string Time)> BuildPreviewAsync(ChatEntity chat)
    {
        var page = await _chats.ListMessagesPageDescAsync(chat.Id, 0, 1, includePayloadBlob: false)
            .ConfigureAwait(true);
        var last = page.FirstOrDefault();
        if (last == null)
            return ("No messages yet", "");

        var body = string.IsNullOrWhiteSpace(last.Text)
            ? (last.Outgoing ? "You: [attachment]" : "[attachment]")
            : (last.Outgoing ? $"You: {last.Text}" : last.Text);
        if (body.Length > 80)
            body = body[..77] + "...";
        var time = FormatTime(last.SentUtcTicks);
        return (body, time);
    }

    [RelayCommand]
    private void ToggleAddPanel() => ShowAddPanel = !ShowAddPanel;

    [RelayCommand]
    private void OpenSelected()
    {
        if (SelectedChat != null)
            OpenChat(SelectedChat);
    }

    [RelayCommand]
    private void OpenChat(ChatListItemViewModel? item)
    {
        if (item == null || _shell == null)
            return;
        _shell.ShowChat(item.Id);
    }

    [RelayCommand]
    private async Task StopSessionAsync(ChatListItemViewModel? item)
    {
        if (item == null)
            return;
        await _sessions.StopSessionAsync(item.Id).ConfigureAwait(true);
        Status = $"Stopped session for {item.Title}.";
        await RefreshAsync().ConfigureAwait(true);
    }

    [RelayCommand]
    private async Task AddChatAsync()
    {
        var user = _auth.CurrentUser;
        if (user == null)
        {
            Status = "Not logged in.";
            return;
        }

        var nick = NewPeerNickname.Trim();
        var id = NewPeerNetworkId.Trim();
        if (string.IsNullOrWhiteSpace(id))
        {
            Status = "Peer network id is required.";
            return;
        }

        try
        {
            var chat = await _chats.AddChatAsync(
                    user.Id,
                    string.IsNullOrWhiteSpace(nick) ? id : nick,
                    id,
                    NewPeerPublicKeyJson.Trim(),
                    "127.0.0.1",
                    17201,
                    keySource: PeerKeySource.Manual())
                .ConfigureAwait(true);
            NewPeerNickname = "";
            NewPeerNetworkId = "";
            NewPeerPublicKeyJson = "";
            ShowAddPanel = false;
            Status = $"Chat added: {DisplayName(chat)}";
            await RefreshAsync().ConfigureAwait(true);
            _shell?.ShowChat(chat.Id);
        }
        catch (Exception ex)
        {
            Status = ex.Message;
        }
    }

    [RelayCommand]
    private void OpenServers() => _shell?.ShowServers();

    [RelayCommand]
    private void OpenContactsSearch() => _shell?.ShowContactsSearch();

    [RelayCommand]
    private async Task LogoutAsync()
    {
        _chats.ChatListChanged -= OnChatListChanged;
        _chats.ChatMessageAppended -= OnMessageAppended;
        if (_shell != null)
            await _shell.LogoutAsync().ConfigureAwait(true);
    }

    private static string DisplayName(ChatEntity chat) =>
        string.IsNullOrWhiteSpace(chat.PeerNickname) ? chat.PeerNetworkIdShort : chat.PeerNickname;

    internal static string InitialsOf(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "?";
        var parts = name.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length >= 2)
            return $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[1][0])}";
        var s = parts[0];
        return s.Length >= 2
            ? $"{char.ToUpperInvariant(s[0])}{char.ToUpperInvariant(s[1])}"
            : char.ToUpperInvariant(s[0]).ToString();
    }

    internal static IBrush AvatarBrushFor(string key)
    {
        var palette = new[]
        {
            Color.Parse("#0B1E33"),
            Color.Parse("#1F6FEB"),
            Color.Parse("#0A7A2F"),
            Color.Parse("#B54708"),
            Color.Parse("#8250DF"),
            Color.Parse("#CF222E")
        };
        unchecked
        {
            var hash = 17;
            foreach (var c in key ?? "")
                hash = hash * 31 + c;
            var color = palette[Math.Abs(hash) % palette.Length];
            return new SolidColorBrush(color);
        }
    }

    internal static string FormatTime(long utcTicks)
    {
        if (utcTicks <= 0)
            return "";
        var local = new DateTime(utcTicks, DateTimeKind.Utc).ToLocalTime();
        var today = DateTime.Today;
        if (local.Date == today)
            return local.ToString("HH:mm");
        if (local.Date == today.AddDays(-1))
            return "Yesterday";
        return local.ToString("dd.MM");
    }
}
