using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using ShortP2P.Auth;
using ShortP2P.Client.Services;
using TorgLink.Avalonia.Services;

namespace TorgLink.Avalonia.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private readonly IServiceProvider _services;
    private readonly AuthService _auth;
    private readonly UserP2pRuntime _p2p;
    private readonly ChatSessionCoordinator _sessions;

    public MainViewModel(
        IServiceProvider services,
        AuthService auth,
        UserP2pRuntime p2p,
        ChatSessionCoordinator sessions)
    {
        _services = services;
        _auth = auth;
        _p2p = p2p;
        _sessions = sessions;
    }

    [ObservableProperty]
    public partial ViewModelBase? CurrentPage { get; set; }

    [ObservableProperty]
    public partial string Title { get; set; } = "TorgLink";

    public async Task StartAsync()
    {
        _sessions.AttachUiSynchronizationContext(SynchronizationContext.Current);
        if (await _auth.TryRestoreSessionAsync().ConfigureAwait(true))
        {
            // Paint chats immediately; messenger recheck/probe can take seconds on a slow server.
            ShowChats();
            _ = EnsureConnectivityInBackgroundAsync();
            return;
        }

        ShowLogin();
    }

    private async Task EnsureConnectivityInBackgroundAsync()
    {
        try
        {
            await _sessions.EnsureConnectivityAsync().ConfigureAwait(false);
        }
        catch
        {
            // Login succeeded; connectivity can be retried from chats / send.
        }
    }

    public void ShowLogin()
    {
        var vm = _services.GetRequiredService<LoginViewModel>();
        vm.Attach(this);
        CurrentPage = vm;
        Title = "TorgLink — Login";
    }

    public void ShowChats()
    {
        var vm = _services.GetRequiredService<ChatsViewModel>();
        vm.Attach(this);
        CurrentPage = vm;
        Title = "TorgLink — Chats";
        _ = vm.RefreshAsync();
    }

    public void ShowChat(int chatId)
    {
        var vm = _services.GetRequiredService<ChatViewModel>();
        vm.Attach(this, chatId);
        CurrentPage = vm;
        Title = "TorgLink — Chat";
        _ = vm.LoadAsync();
    }

    public void ShowServers()
    {
        var vm = _services.GetRequiredService<ServersViewModel>();
        vm.Attach(this);
        CurrentPage = vm;
        Title = "TorgLink — Messenger servers";
        _ = vm.RefreshAsync();
    }

    public void ShowContactsSearch()
    {
        var vm = _services.GetRequiredService<ContactsSearchViewModel>();
        vm.Attach(this);
        CurrentPage = vm;
        Title = "TorgLink — Server contacts";
        _ = vm.SearchCommand.ExecuteAsync(null);
    }

    public async Task LogoutAsync()
    {
        await _auth.LogoutAsync().ConfigureAwait(true);
        try
        {
            await _p2p.StopAsync().ConfigureAwait(true);
        }
        catch
        {
            // ignore teardown errors
        }

        ShowLogin();
    }
}
