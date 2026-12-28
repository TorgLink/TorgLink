using ShortP2P.Auth.Data;
using ShortP2P.Client.Services;
using ShortP2P.Client.Services.MessengerServers;
using TorgLink.Localization;

namespace TorgLink.Maui;

public partial class AppHeaderView : ContentView
{
    private int _serverStatusEpoch;
    private UserP2pRuntime? _p2p;
    private MessengerServerManager? _manager;
    private bool _themeSubscribed;
    private bool _meshOn;
    private MessengerServerLinkStatus _lastStatus = MessengerServerLinkStatus.Disabled;

    public AppHeaderView()
    {
        InitializeComponent();
        ApplyServerStatus(MessengerServerLinkStatus.Disabled);
        ApplyProfileAccessibility();
        var openProfile = new TapGestureRecognizer
        {
            Command = new Command(async () => await OpenProfileAsync().ConfigureAwait(true))
        };
        SelfAvatarHost.GestureRecognizers.Add(openProfile);
        NickLabel.GestureRecognizers.Add(openProfile);
        Unloaded += (_, _) => UnsubscribeHeaderEvents();
    }

    public void Bind(UserEntity? user, UserP2pRuntime p2p)
    {
        ApplyProfileAccessibility();
        NickLabel.Text = user?.Nickname ?? "";
        PortLabel.IsVisible = false;
        PortLabel.Text = "";
        if (user == null)
        {
            SelfAvatarHost.IsVisible = false;
        }
        else
        {
            SelfAvatarHost.IsVisible = true;
            AvatarBadge.Apply(SelfAvatarFill, SelfAvatarInitials, SelfAvatarImage, user.Nickname,
                user.NetworkIdShort, user.Avatar);
        }

        var meshOn = p2p.LocalScan.IsUdpListening || p2p.Settings.EnableUdpTransport;
        MeshDot.IsVisible = true;
        MeshLabel.IsVisible = true;
        BtIcon.IsVisible = false;
        // The dot carries the state color; the label stays in the normal theme text color.
        _meshOn = meshOn;
        MeshDot.Fill = meshOn ? TorgLinkTheme.Online : TorgLinkTheme.Offline;
        MeshLabel.Text = meshOn ? LocalizationUtils.GetStringByKey("header.mesh_on") : LocalizationUtils.GetStringByKey("header.mesh_off");

        SubscribeLinkStatus(p2p);
        if (!_themeSubscribed)
        {
            ThemeService.Changed += OnThemeChanged;
            _themeSubscribed = true;
        }
        _ = RefreshServerStatusAsync(p2p);
    }

    private void SubscribeLinkStatus(UserP2pRuntime p2p)
    {
        UnsubscribeLinkStatus();
        _p2p = p2p;
        _manager = p2p.MessengerServers?.Manager;
        if (_manager != null)
            _manager.LinkStatusChanged += OnLinkStatusChanged;
    }

    private void UnsubscribeLinkStatus()
    {
        if (_manager != null)
            _manager.LinkStatusChanged -= OnLinkStatusChanged;
        _manager = null;
        _p2p = null;
    }

    private void UnsubscribeHeaderEvents()
    {
        UnsubscribeLinkStatus();
        if (_themeSubscribed)
        {
            ThemeService.Changed -= OnThemeChanged;
            _themeSubscribed = false;
        }
    }

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            ApplyServerStatus(_lastStatus);
            MeshDot.Fill = _meshOn ? TorgLinkTheme.Online : TorgLinkTheme.Offline;
        });
    }

    private void OnLinkStatusChanged(object? sender, EventArgs e)
    {
        var p2p = _p2p;
        if (p2p == null)
            return;
        _ = RefreshServerStatusAsync(p2p);
    }

    private void ApplyProfileAccessibility()
    {
        var profile = LocalizationUtils.GetStringByKey("tab.settings");
        ToolTipProperties.SetText(SelfAvatarHost, profile);
        SemanticProperties.SetDescription(SelfAvatarHost, profile);
        if (ServerLabel.GestureRecognizers.Count == 0)
        {
            var open = new TapGestureRecognizer
            {
                Command = new Command(async () => await OpenConnectionAsync().ConfigureAwait(true))
            };
            ServerLabel.GestureRecognizers.Add(open);
            ServerDot.GestureRecognizers.Add(open);
        }
    }

    private static Task OpenProfileAsync()
    {
        if (Shell.Current is AppShell shell)
            shell.GoToTab(AppShell.TabKind.Settings);
        return Task.CompletedTask;
    }

    private static async Task OpenConnectionAsync()
    {
        var current = Shell.Current?.CurrentPage;
        if (current == null)
            return;
        var page = MauiProgram.Services.GetRequiredService<NetworkPage>();
        await current.Navigation.PushAsync(page).ConfigureAwait(true);
    }

    private async Task RefreshServerStatusAsync(UserP2pRuntime p2p)
    {
        var epoch = Interlocked.Increment(ref _serverStatusEpoch);
        MessengerServerLinkStatus status;
        try
        {
            var manager = p2p.MessengerServers?.Manager;
            status = manager == null
                ? MessengerServerLinkStatus.Disabled
                : await manager.GetLinkStatusAsync().ConfigureAwait(false);
        }
        catch
        {
            status = MessengerServerLinkStatus.Disconnected;
        }

        if (epoch != Volatile.Read(ref _serverStatusEpoch))
            return;

        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            if (epoch != Volatile.Read(ref _serverStatusEpoch))
                return;
            ApplyServerStatus(status);
        }).ConfigureAwait(false);
    }

    private void ApplyServerStatus(MessengerServerLinkStatus status)
    {
        _lastStatus = status;
        // The dot carries the state color; the label stays in the normal theme text color.
        switch (status)
        {
            case MessengerServerLinkStatus.Connected:
                ServerDot.Fill = TorgLinkTheme.Online;
                ServerLabel.Text = LocalizationUtils.GetStringByKey("header.server_on");
                break;
            case MessengerServerLinkStatus.Waiting:
                ServerDot.Fill = TorgLinkTheme.ServerWaiting;
                ServerLabel.Text = LocalizationUtils.GetStringByKey("header.server_wait");
                break;
            case MessengerServerLinkStatus.Disconnected:
                ServerDot.Fill = TorgLinkTheme.Danger;
                ServerLabel.Text = LocalizationUtils.GetStringByKey("header.server_fail");
                break;
            default:
                ServerDot.Fill = TorgLinkTheme.Offline;
                ServerLabel.Text = LocalizationUtils.GetStringByKey("header.server_off");
                break;
        }
    }
}
