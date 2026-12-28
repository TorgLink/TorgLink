using TorgLink.Groups;
using TorgLink.Localization;

namespace TorgLink.Maui;

/// <summary>TRL-92: Pending join — waiting for approval; no full roster (§2 №29).</summary>
public sealed class GroupPendingPage : ContentPage
{
    private readonly IGroupService _groups;
    private readonly Guid _groupId;
    private readonly Image _groupAvatar = GroupAvatarUi.CreateDefaultImage(64);
    private readonly Label _nameLabel = new() { FontSize = 22, FontAttributes = FontAttributes.Bold, HorizontalTextAlignment = TextAlignment.Center };
    private readonly Label _statusLabel = new() { FontSize = 16, HorizontalTextAlignment = TextAlignment.Center };
    private readonly Label _bodyLabel = new() { FontSize = 14, HorizontalTextAlignment = TextAlignment.Center };
    private readonly Button _backButton = new();

    public GroupPendingPage(IGroupService groups, Guid groupId)
    {
        _groups = groups;
        _groupId = groupId;
        _nameLabel.SetDynamicResource(Label.TextColorProperty, "MidnightBlue");
        _statusLabel.SetDynamicResource(Label.TextColorProperty, "Accent");
        _bodyLabel.SetDynamicResource(Label.TextColorProperty, "MutedText");
        _backButton.Clicked += async (_, _) => await Navigation.PopAsync().ConfigureAwait(true);

        Content = new VerticalStackLayout
        {
            Padding = new Thickness(24),
            Spacing = 16,
            VerticalOptions = LayoutOptions.Center,
            Children = { _groupAvatar, _nameLabel, _statusLabel, _bodyLabel, _backButton }
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        Title = LocalizationUtils.GetStringByKey("groups.pending.title");
        _statusLabel.Text = LocalizationUtils.GetStringByKey("groups.pending.waiting");
        _bodyLabel.Text = LocalizationUtils.GetStringByKey("groups.pending.body");
        _backButton.Text = LocalizationUtils.GetStringByKey("common.back");

        var g = await _groups.GetGroupAsync(_groupId).ConfigureAwait(true);
        _nameLabel.Text = g?.Name ?? LocalizationUtils.GetStringByKey("groups.pending.unknown_name");

        // Explicitly do not load roster while pending.
        var members = await _groups.GetVisibleMembersAsync(_groupId).ConfigureAwait(true);
        if (members.Count > 0)
        {
            // Approved while page open → go to group info.
            await Navigation.PushAsync(
                new GroupInfoPage(_groups, MauiProgram.Services.GetRequiredService<ShortP2P.Auth.AuthService>(), _groupId))
                .ConfigureAwait(true);
        }
    }
}
