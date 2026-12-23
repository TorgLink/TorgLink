using System.Collections.ObjectModel;
using ShortP2P.Auth;
using ShortP2P.Client.Data;
using ShortP2P.Client.Services;
using TorgLink.Localization;
using TorgLink.LoRa;

namespace TorgLink.Maui;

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
    private readonly ObservableCollection<LoRaPeerRow> _loraPeers = [];

    public NetworkPage(AuthService auth, UserP2pRuntime p2p, MeshtasticTransportHost lora)
    {
        InitializeComponent();
        _auth = auth;
        _p2p = p2p;
        _lora = lora;
        LoRaPeersCollection.ItemsSource = _loraPeers;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Title = LocalizationUtils.GetStringByKey("connection.open");
        ApplyLocalizedUi();
        _lora.DirectoryChanged -= OnLoRaDirectoryChanged;
        _lora.DirectoryChanged += OnLoRaDirectoryChanged;
        Refresh();
    }

    private void ApplyLocalizedUi()
    {
        AddChatButton.Text = LocalizationUtils.GetStringByKey("people.add_code");
        MyQrButton.Text = LocalizationUtils.GetStringByKey("addcode.show");
        CopyKeyButton.IsVisible = false;
        RoutingButton.Text = LocalizationUtils.GetStringByKey("settings.section.advanced");
        ServersButton.Text = LocalizationUtils.GetStringByKey("connection.open_servers");
        LoRaPeersTitle.Text = LocalizationUtils.GetStringByKey("settings.section.lora");
    }

    protected override void OnDisappearing()
    {
        _lora.DirectoryChanged -= OnLoRaDirectoryChanged;
        base.OnDisappearing();
    }

    private void OnLoRaDirectoryChanged(object? sender, EventArgs e) =>
        MainThread.BeginInvokeOnMainThread(RefreshLoRaPeers);

    private void Refresh()
    {
        Header.Bind(_auth.CurrentUser, _p2p);
        RefreshLoRaPeers();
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

        LoRaPeersTitle.IsVisible = false;
        LoRaPeersCollection.IsVisible = false;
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
