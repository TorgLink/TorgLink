using System.Collections.ObjectModel;
using ShortP2P.Auth;
using ShortP2P.Client.Data;
using ShortP2P.Client.Services;
using ShortP2P.Discovery;
using ShortP2P.Transport;
using ShortP2P.Transport.Abstractions;
using TorgLink.Localization;
using TorgLink.LoRa;

namespace TorgLink.Maui;

public sealed class NetworkNodeRow
{
    public required DiscoveredLocalPeer Peer { get; init; }
    public required string Name { get; init; }
    public required string IdShort { get; init; }
    public required string Initials { get; init; }
    public required Color AvatarColor { get; init; }
    public required string Status { get; init; }
    public required string Hops { get; init; }
}

public sealed class LoRaPeerRow
{
    public required string NetworkIdShort { get; init; }
    public required string Detail { get; init; }
    public required string Status { get; init; }
}

public partial class NetworkPage : ContentPage
{
    private const string StatusOnline = "online";
    private const string StatusSeen = "seen";
    private const string StatusActive = "active";
    private const string StatusInactive = "inactive";
    private const string DetailMeshtasticSuffix = " · Meshtastic";
    private const string DetailConfirmedSuffix = " · confirmed";
    private const string DetailUnconfirmedSuffix = " · unconfirmed";

    private readonly AuthService _auth;
    private readonly UserP2pRuntime _p2p;
    private readonly MeshtasticTransportHost _lora;
    private readonly ObservableCollection<NetworkNodeRow> _nodes = [];
    private readonly ObservableCollection<LoRaPeerRow> _loraPeers = [];

    public NetworkPage(AuthService auth, UserP2pRuntime p2p, MeshtasticTransportHost lora)
    {
        InitializeComponent();
        _auth = auth;
        _p2p = p2p;
        _lora = lora;
        NodesCollection.ItemsSource = _nodes;
        LoRaPeersCollection.ItemsSource = _loraPeers;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Title = LocalizationUtils.GetStringByKey("tab.network");
        ApplyLocalizedUi();
        _p2p.LocalScan.ClientsChanged -= OnClientsChanged;
        _p2p.LocalScan.ClientsChanged += OnClientsChanged;
        _lora.DirectoryChanged -= OnLoRaDirectoryChanged;
        _lora.DirectoryChanged += OnLoRaDirectoryChanged;
        Refresh();
    }

    private void ApplyLocalizedUi()
    {
        NodesTitle.Text = LocalizationUtils.GetStringByKey("network.nodes");
        AddChatButton.Text = LocalizationUtils.GetStringByKey("network.add_chat");
        MyQrButton.Text = LocalizationUtils.GetStringByKey("network.my_qr");
        CopyKeyButton.Text = LocalizationUtils.GetStringByKey("network.copy_key");
        RoutingButton.Text = LocalizationUtils.GetStringByKey("settings.routing");
        ServersButton.Text = LocalizationUtils.GetStringByKey("network.servers");
    }

    protected override void OnDisappearing()
    {
        _p2p.LocalScan.ClientsChanged -= OnClientsChanged;
        _lora.DirectoryChanged -= OnLoRaDirectoryChanged;
        base.OnDisappearing();
    }

    private void OnClientsChanged(object? sender, EventArgs e) =>
        MainThread.BeginInvokeOnMainThread(Refresh);

    private void OnLoRaDirectoryChanged(object? sender, EventArgs e) =>
        MainThread.BeginInvokeOnMainThread(RefreshLoRaPeers);

    private void Refresh()
    {
        var user = _auth.CurrentUser;
        Header.Bind(user, _p2p);
        RefreshLoRaPeers();
        _nodes.Clear();
        foreach (var p in _p2p.LocalScan.Clients.OrderBy(c => GetOnline(c, c.NetworkId.ToShortString())))
        {
            var id = p.NetworkId.ToShortString();
            var nick = string.IsNullOrWhiteSpace(p.Nickname) ? id : p.Nickname;
            var online = GetOnline(p, id);
            _nodes.Add(new NetworkNodeRow
            {
                Peer = p, 
                Name = nick,
                IdShort = id,
                Initials = TorgLinkTheme.Initials(nick),
                AvatarColor = TorgLinkTheme.AvatarColor(id),
                Status = online ? LocalizationUtils.GetStringByKey("online") : LocalizationUtils.GetStringByKey("offline"),
                Hops = p.TransportKind switch
                {
                    TransportKind.Udp => "1 hop",
                    TransportKind.Bluetooth => "1 hop",
                    TransportKind.MessengerServer => LocalizationUtils.GetStringByKey("network.servers"),
                    5 => "LoRa",
                    _ => p.TransportKind.ToString()
                }
            });
        }

        NodesTitle.Text = LocalizationUtils.GetStringByKeyWithFormat("network.nodes_count", _nodes.Count);
    }

    private void RefreshLoRaPeers()
    {
        _loraPeers.Clear();
        foreach (var found in _lora.ListDiscoveredPeers())
        {
            _loraPeers.Add(new LoRaPeerRow
            {
                NetworkIdShort = found.Nickname,
                Detail = found.NetworkIdShort + DetailMeshtasticSuffix,
                Status = _lora.HasRecentPeer(found.NetworkIdShort) ? StatusOnline : StatusSeen
            });
        }

        var shown = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var found in _lora.ListDiscoveredPeers())
            shown.Add(ChatRepository.CanonicalPeerNetworkId(found.NetworkIdShort));

        foreach (var peer in _lora.ListPeers().OrderByDescending(p => p.LastSeenUtc))
        {
            if (shown.Contains(ChatRepository.CanonicalPeerNetworkId(peer.NetworkIdShort)))
                continue;
            _loraPeers.Add(new LoRaPeerRow
            {
                NetworkIdShort = peer.NetworkIdShort,
                Detail = $"{peer.Subject} · Mesh {peer.MeshIdHex}" +
                         (peer.Confirmed ? DetailConfirmedSuffix : DetailUnconfirmedSuffix),
                Status = peer.IsActive ? StatusActive : StatusInactive
            });
        }

        LoRaPeersTitle.IsVisible = _lora.IsRunning || _loraPeers.Count > 0;
        LoRaPeersCollection.IsVisible = LoRaPeersTitle.IsVisible;
    }

    private bool GetOnline(DiscoveredLocalPeer p, string id)
    {
        return p.TransportKind == TransportKind.MessengerServer
            ? p.MessengerServerOnline
            : _p2p.LocalScan.IsPeerSeenRecentlyOnLan(id) || p.MessengerServerOnline;
    }

    private async void OnNodeTapped(object? sender, TappedEventArgs e)
    {
        NetworkNodeRow? row = null;
        for (var el = sender as Element; el != null; el = el.Parent)
            if (el.BindingContext is NetworkNodeRow n)
            {
                row = n;
                break;
            }

        if (row == null)
            return;
        try
        {
            await ChatNav.OpenDiscoveredPeerAsync(this, row.Peer).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            await DisplayAlert(LocalizationUtils.GetStringByKey("tab.network"), ex.Message, LocalizationUtils.GetStringByKey("ok")).ConfigureAwait(true);
        }
    }

    private async void OnAddChatClicked(object? sender, EventArgs e)
    {
        var page = MauiProgram.Services.GetRequiredService<AddChatPage>();
        await Navigation.PushModalAsync(new NavigationPage(page)).ConfigureAwait(true);
    }

    private async void OnMyQrClicked(object? sender, EventArgs e) =>
        await Navigation.PushAsync(MauiProgram.Services.GetRequiredService<MyQrPage>()).ConfigureAwait(true);

    private async void OnCopyKeysClicked(object? sender, EventArgs e) =>
        await ProfileShare.CopyKeysAsync(this, _auth).ConfigureAwait(true);

    private async void OnRoutingClicked(object? sender, EventArgs e) =>
        await Navigation.PushAsync(MauiProgram.Services.GetRequiredService<RoutingSettingsPage>()).ConfigureAwait(true);

    private async void OnServersClicked(object? sender, EventArgs e) =>
        await Navigation.PushAsync(MauiProgram.Services.GetRequiredService<MessengerServersPage>()).ConfigureAwait(true);
}

