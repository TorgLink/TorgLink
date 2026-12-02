using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShortP2P.Client.Services;
using ShortP2P.Client.Services.MessengerServers;
using TorgLink.Avalonia.Services;

namespace TorgLink.Avalonia.ViewModels;

public partial class ServerListItemViewModel : ViewModelBase
{
    public int Id { get; init; }
    public string Title { get; init; } = "";
    public string Detail { get; init; } = "";
}

public partial class ServersViewModel : ViewModelBase
{
    private readonly MessengerServerManager _manager;
    private readonly UserP2pRuntime _p2p;
    private MainViewModel? _shell;

    public ServersViewModel(MessengerServerManager manager, UserP2pRuntime p2p)
    {
        _manager = manager;
        _p2p = p2p;
    }

    public ObservableCollection<ServerListItemViewModel> Items { get; } = [];

    [ObservableProperty]
    public partial string NewServerUrl { get; set; } = "";

    [ObservableProperty]
    public partial string Status { get; set; } = "";

    public void Attach(MainViewModel shell) => _shell = shell;

    public async Task RefreshAsync()
    {
        try
        {
            var list = await _manager.ListAsync().ConfigureAwait(true);
            Items.Clear();
            foreach (var s in list)
            {
                Items.Add(new ServerListItemViewModel
                {
                    Id = s.Id,
                    Title = s.BaseUrl,
                    Detail = $"active={s.Active} trusted={s.Trusted}"
                });
            }

            Status = $"{Items.Count} server(s).";
        }
        catch (Exception ex)
        {
            Status = ex.Message;
        }
    }

    [RelayCommand]
    private async Task AddServerAsync()
    {
        var url = NewServerUrl.Trim();
        if (string.IsNullOrWhiteSpace(url))
        {
            Status = "URL is required (https://host:port).";
            return;
        }

        try
        {
            var entity = await _manager.AddServerAsync(url).ConfigureAwait(true);
            NewServerUrl = "";
            Status = $"Added server {entity.Id}.";
            await MessengerServersBootstrap.EnsureRunningAsync(_p2p).ConfigureAwait(true);
            await RefreshAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            Status = ex.Message;
        }
    }

    [RelayCommand]
    private async Task ToggleActiveAsync(ServerListItemViewModel? item)
    {
        if (item == null)
            return;
        try
        {
            var list = await _manager.ListAsync().ConfigureAwait(true);
            var row = list.FirstOrDefault(x => x.Id == item.Id);
            if (row == null)
                return;
            await _manager.SetActiveAsync(item.Id, !row.Active).ConfigureAwait(true);
            await MessengerServersBootstrap.EnsureRunningAsync(_p2p).ConfigureAwait(true);
            await RefreshAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            Status = ex.Message;
        }
    }

    [RelayCommand]
    private async Task RecheckAsync(ServerListItemViewModel? item)
    {
        if (item == null)
            return;
        try
        {
            await _manager.RecheckServerAsync(item.Id).ConfigureAwait(true);
            Status = $"Rechecked {item.Id}.";
            await RefreshAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            Status = ex.Message;
        }
    }

    [RelayCommand]
    private async Task DeleteAsync(ServerListItemViewModel? item)
    {
        if (item == null)
            return;
        try
        {
            await _manager.DeleteServerAsync(item.Id).ConfigureAwait(true);
            await RefreshAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            Status = ex.Message;
        }
    }

    [RelayCommand]
    private void Back() => _shell?.ShowChats();
}
