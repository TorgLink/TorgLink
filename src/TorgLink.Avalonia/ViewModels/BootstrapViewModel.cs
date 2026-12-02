using CommunityToolkit.Mvvm.ComponentModel;

namespace TorgLink.Avalonia.ViewModels;

/// <summary>Minimal shell shown before DI host is ready.</summary>
public partial class BootstrapViewModel : ViewModelBase
{
    [ObservableProperty]
    public partial string Title { get; set; } = "TorgLink";

    [ObservableProperty]
    public partial string Status { get; set; } = "Starting…";

    /// <summary>Used as <see cref="MainViewModel.CurrentPage"/> stand-in via ViewLocator → BootstrapView.</summary>
    public ViewModelBase? CurrentPage => this;
}
