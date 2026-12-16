using ShortP2P.Auth;
using TorgLink.Groups;
using TorgLink.Localization;

namespace TorgLink.Maui;

/// <summary>TRL-92: request join → Pending UX.</summary>
public sealed class JoinGroupPage : ContentPage
{
    private readonly IGroupService _groups;
    private readonly AuthService _auth;
    private readonly Entry _idEntry = new();
    private readonly Button _joinButton = new();
    private readonly Label _hint = new() { FontSize = 13 };
    private readonly Label _idLabel = new() { FontAttributes = FontAttributes.Bold };

    public JoinGroupPage(IGroupService groups, AuthService auth)
    {
        _groups = groups;
        _auth = auth;
        _joinButton.Clicked += OnJoinClicked;
        _hint.SetDynamicResource(Label.TextColorProperty, "MutedText");
        _idLabel.SetDynamicResource(Label.TextColorProperty, "MidnightBlue");

        Content = new VerticalStackLayout
        {
            Padding = new Thickness(16),
            Spacing = 12,
            Children = { _idLabel, _idEntry, _hint, _joinButton }
        };
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Title = LocalizationUtils.GetStringByKey("groups.join.title");
        _idLabel.Text = LocalizationUtils.GetStringByKey("groups.join.id");
        _idEntry.Placeholder = LocalizationUtils.GetStringByKey("groups.join.id_ph");
        _hint.Text = LocalizationUtils.GetStringByKey("groups.join.hint");
        _joinButton.Text = LocalizationUtils.GetStringByKey("groups.join.action");
        if (_groups is StubGroupService stub && _auth.CurrentUser is { } u)
            stub.SetLocalIdentity(u.NetworkIdShort, u.Nickname);
    }

    private async void OnJoinClicked(object? sender, EventArgs e)
    {
        try
        {
            if (!Guid.TryParse((_idEntry.Text ?? "").Trim(), out var groupId) || groupId == Guid.Empty)
                groupId = Guid.NewGuid();

            if (_groups is StubGroupService stub && _auth.CurrentUser is { } u)
                stub.SetLocalIdentity(u.NetworkIdShort, u.Nickname);

            var summary = await _groups.RequestJoinAsync(new JoinGroupRequest { GroupId = groupId }).ConfigureAwait(true);
            await Navigation.PushAsync(new GroupPendingPage(_groups, summary.GroupId)).ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(LocalizationUtils.GetStringByKey("error"), ex.Message, LocalizationUtils.GetStringByKey("ok"))
                .ConfigureAwait(true);
        }
    }
}
