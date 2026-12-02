using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShortP2P.Auth;
using TorgLink.Avalonia.Services;

namespace TorgLink.Avalonia.ViewModels;

public partial class LoginViewModel : ViewModelBase
{
    private readonly AuthService _auth;
    private readonly ChatSessionCoordinator _sessions;
    private MainViewModel? _shell;

    public LoginViewModel(AuthService auth, ChatSessionCoordinator sessions)
    {
        _auth = auth;
        _sessions = sessions;
    }

    [ObservableProperty]
    public partial string Nickname { get; set; } = "";

    [ObservableProperty]
    public partial string Password { get; set; } = "";

    [ObservableProperty]
    public partial string Status { get; set; } = "";

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    public void Attach(MainViewModel shell) => _shell = shell;

    [RelayCommand]
    private async Task LoginAsync()
    {
        if (IsBusy || _shell == null)
            return;

        IsBusy = true;
        Status = "";
        try
        {
            var (ok, error) = await _auth.LoginAsync(Nickname, Password).ConfigureAwait(true);
            if (!ok)
            {
                Status = error ?? "Login failed.";
                return;
            }

            try
            {
                await _sessions.EnsureConnectivityAsync().ConfigureAwait(true);
            }
            catch (Exception ex)
            {
                Status = $"Logged in; connectivity warning: {ex.Message}";
            }

            _shell.ShowChats();
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task RegisterAsync()
    {
        if (IsBusy || _shell == null)
            return;

        if (!UserPasswordPolicy.TryValidate(Password, out var policyError))
        {
            Status = UserPasswordPolicy.Describe(policyError!.Value);
            return;
        }

        IsBusy = true;
        Status = "";
        try
        {
            var (ok, error) = await _auth.RegisterAsync(Nickname, Password).ConfigureAwait(true);
            if (!ok)
            {
                Status = error ?? "Register failed.";
                return;
            }

            try
            {
                await _sessions.EnsureConnectivityAsync().ConfigureAwait(true);
            }
            catch
            {
                // Registration still succeeds without live connectivity.
            }

            _shell.ShowChats();
        }
        finally
        {
            IsBusy = false;
        }
    }
}
