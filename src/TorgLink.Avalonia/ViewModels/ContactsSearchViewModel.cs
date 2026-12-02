using System.Collections.ObjectModel;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using ShortP2P.Auth;
using ShortP2P.Client.Services;
using ShortP2P.Discovery;
using ShortP2P.MessengerServer.Contracts.Dtos;
using TorgLink.Avalonia.Services;

namespace TorgLink.Avalonia.ViewModels;

public partial class ContactSearchItemViewModel : ViewModelBase
{
    public required string NetworkId { get; init; }
    public required string Nickname { get; init; }
    public required string Detail { get; init; }
    public required string Initials { get; init; }
    public required IBrush AvatarBrush { get; init; }
    public bool IsOnline { get; init; }
    public bool HasExistingChat { get; init; }
    public DiscoveredLocalPeer? Peer { get; init; }
}

public partial class ContactsSearchViewModel : ViewModelBase
{
    private readonly AuthService _auth;
    private readonly ChatRepository _chats;
    private readonly UserP2pRuntime _p2p;
    private readonly ILogger<ContactsSearchViewModel> _logger;
    private readonly List<ContactSearchItemViewModel> _all = [];
    private MainViewModel? _shell;

    public ContactsSearchViewModel(
        AuthService auth,
        ChatRepository chats,
        UserP2pRuntime p2p,
        ILogger<ContactsSearchViewModel> logger)
    {
        _auth = auth;
        _chats = chats;
        _p2p = p2p;
        _logger = logger;
    }

    public ObservableCollection<ContactSearchItemViewModel> Items { get; } = [];

    [ObservableProperty]
    public partial string Query { get; set; } = "";

    [ObservableProperty]
    public partial string Status { get; set; } = "Press Search to load clients from messenger servers.";

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    public partial bool HasResults { get; set; }

    [ObservableProperty]
    public partial ContactSearchItemViewModel? Selected { get; set; }

    partial void OnQueryChanged(string value) => ApplyFilter();

    public void Attach(MainViewModel shell) => _shell = shell;

    [RelayCommand]
    private async Task SearchAsync()
    {
        if (IsBusy)
            return;

        var user = _auth.CurrentUser;
        if (user == null)
        {
            Status = "Not logged in.";
            return;
        }

        if (_p2p.MessengerServers == null)
        {
            Status = "Messenger servers are not configured.";
            return;
        }

        IsBusy = true;
        Status = "Querying messenger servers (GetClients)…";
        try
        {
            await MessengerServersBootstrap.EnsureRunningAsync(_p2p, _logger).ConfigureAwait(true);
            var remote = await _p2p.MessengerServers.ProbeAndListRemoteClientsAsync(CancellationToken.None)
                .ConfigureAwait(true);
            var entries = remote.Select(ToDirectoryEntry).ToArray();
            _p2p.LocalScan.ApplyMessengerServerDirectory(entries);

            var existing = await _chats.ListChatsAsync(user.Id).ConfigureAwait(true);
            var existingIds = existing
                .Select(c => ChatRepository.CanonicalPeerNetworkId(c.PeerNetworkIdShort))
                .Where(id => id.Length > 0)
                .ToHashSet(StringComparer.Ordinal);
            var selfId = ChatRepository.CanonicalPeerNetworkId(user.NetworkIdShort);

            _all.Clear();
            foreach (var client in remote
                         .OrderByDescending(c => c.IsOnline)
                         .ThenBy(c => c.Nick, StringComparer.OrdinalIgnoreCase))
            {
                var id = ChatRepository.CanonicalPeerNetworkId(client.NetworkId);
                if (id.Length == 0 || string.Equals(id, selfId, StringComparison.Ordinal))
                    continue;

                var nick = string.IsNullOrWhiteSpace(client.Nick) ? id : client.Nick.Trim();
                var peer = FindPeer(id);
                _all.Add(new ContactSearchItemViewModel
                {
                    NetworkId = id,
                    Nickname = nick,
                    Detail = client.IsOnline ? "Online · messenger server" : "Offline · messenger server",
                    Initials = ChatsViewModel.InitialsOf(nick),
                    AvatarBrush = ChatsViewModel.AvatarBrushFor(id),
                    IsOnline = client.IsOnline || (peer?.MessengerServerOnline ?? false),
                    HasExistingChat = existingIds.Contains(id),
                    Peer = peer
                });
            }

            ApplyFilter();
            Status = _all.Count == 0
                ? "No other clients on active/trusted servers. Check Servers."
                : $"Loaded {_all.Count} contact(s) from server.";
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Server contact search failed");
            Status = ex.Message;
            _all.Clear();
            ApplyFilter();
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task OpenContactAsync(ContactSearchItemViewModel? item)
    {
        if (item == null || _shell == null)
            return;

        var user = _auth.CurrentUser;
        if (user == null)
        {
            Status = "Not logged in.";
            return;
        }

        try
        {
            var existing = await _chats.FindChatByPeerNetworkIdAsync(user.Id, item.NetworkId).ConfigureAwait(true);
            if (existing != null)
            {
                _shell.ShowChat(existing.Id);
                return;
            }

            var peer = item.Peer ?? FindPeer(item.NetworkId);
            if (peer != null)
            {
                var result = await LanChatStartFromDiscovery
                    .TryStartAsync(peer, _auth, _chats, _p2p.CreateLanChatStartContext())
                    .ConfigureAwait(true);

                switch (result.Kind)
                {
                    case LanChatStartKind.AlreadyExists:
                    case LanChatStartKind.Created:
                        if (result.Chat != null)
                            _shell.ShowChat(result.Chat.Id);
                        else
                            Status = "Chat created, but row was not returned.";
                        break;
                    case LanChatStartKind.WaitingForPeer:
                        Status = result.Message ?? "Invite sent. Wait for the peer reply.";
                        break;
                    case LanChatStartKind.Failed:
                        Status = result.Message ?? "Could not start chat.";
                        break;
                }

                return;
            }

            // No discovery row yet: still open via messenger ChatRequest + local chat row.
            if (_p2p.MessengerServers == null)
            {
                Status = "Messenger servers are not connected.";
                return;
            }

            await MessengerServersBootstrap.EnsureRunningAsync(_p2p, _logger).ConfigureAwait(true);
            await _p2p.MessengerServers.PublishChatRequestAsync(item.NetworkId).ConfigureAwait(true);
            var chat = await _chats.AddChatAsync(
                    user.Id,
                    item.Nickname,
                    item.NetworkId,
                    "",
                    item.NetworkId,
                    user.DataUdpPort,
                    remote: false,
                    keySource: PeerKeySource.Server("invite"))
                .ConfigureAwait(true);
            Status = "Chat created. Waiting for peer identity key via ChatRequest…";
            _shell.ShowChat(chat.Id);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Open server contact failed");
            Status = ex.Message;
        }
    }

    [RelayCommand]
    private void OpenSelected()
    {
        if (Selected != null)
            _ = OpenContactAsync(Selected);
    }

    [RelayCommand]
    private void Back() => _shell?.ShowChats();

    private void ApplyFilter()
    {
        var q = Query.Trim();
        Items.Clear();
        IEnumerable<ContactSearchItemViewModel> src = _all;
        if (q.Length > 0)
        {
            src = _all.Where(x =>
                x.Nickname.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                x.NetworkId.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                x.Detail.Contains(q, StringComparison.OrdinalIgnoreCase));
        }

        foreach (var row in src)
            Items.Add(row);
        HasResults = Items.Count > 0;
    }

    private DiscoveredLocalPeer? FindPeer(string networkIdShort)
    {
        foreach (var peer in _p2p.LocalScan.Clients)
        {
            if (ChatRepository.PeerNetworkIdsEqual(peer.NetworkId.ToShortString(), networkIdShort))
                return peer;
        }

        return null;
    }

    private static MessengerServerDirectoryEntry ToDirectoryEntry(ClientPresenceDto client)
    {
        var lastSeen = DateTime.SpecifyKind(client.LastSeenAtUtc, DateTimeKind.Utc);
        return new MessengerServerDirectoryEntry(
            client.NetworkId.Trim(),
            client.Nick.Trim(),
            client.IsOnline,
            new DateTimeOffset(lastSeen));
    }
}
