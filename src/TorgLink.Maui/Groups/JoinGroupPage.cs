using ShortP2P.Auth;
using TorgLink.Groups;
using TorgLink.Localization;

namespace TorgLink.Maui;

/// <summary>Request join → Pending (or Rejected demo). Listed in chats with badge; chat window stays closed.</summary>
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
        if (_auth.CurrentUser is { } u)
            _groups.SetLocalIdentity(u.NetworkIdShort, u.Nickname);
    }

    private async void OnJoinClicked(object? sender, EventArgs e)
    {
        try
        {
            if (_auth.CurrentUser is { } u)
                _groups.SetLocalIdentity(u.NetworkIdShort, u.Nickname);

            var raw = (_idEntry.Text ?? "").Trim();
            GroupSummary summary;
            if (_groups is SqliteGroupService demoSqlite &&
                string.Equals(raw, "reject", StringComparison.OrdinalIgnoreCase))
            {
                summary = await demoSqlite.RequestRejectedJoinDemoAsync().ConfigureAwait(true);
            }
            else if (_groups is SqliteGroupService memberSqlite &&
                     (string.Equals(raw, "member", StringComparison.OrdinalIgnoreCase) ||
                      string.Equals(raw, "active", StringComparison.OrdinalIgnoreCase)))
            {
                // Approved member: same chat open/read/write as owner (no badge).
                summary = await memberSqlite.RequestApprovedMemberDemoAsync().ConfigureAwait(true);
            }
            else
            {
                if (!Guid.TryParse(raw, out var groupId) || groupId == Guid.Empty)
                    groupId = Guid.NewGuid();
                summary = await _groups.RequestJoinAsync(new JoinGroupRequest { GroupId = groupId })
                    .ConfigureAwait(true);
            }

            await Navigation.PopAsync().ConfigureAwait(true);
            if (summary.CanOpenGroupChat)
            {
                var compress = MauiProgram.Services.GetRequiredService<IGroupAttachmentCompressOffer>();
                await Navigation.PushAsync(new GroupChatPage(_groups, compress, _auth, summary.GroupId))
                    .ConfigureAwait(true);
                return;
            }

            // Pending/Rejected: row appears with badge; do not open chat window.
            if (summary.IsRejected)
            {
                await DisplayAlertAsync(
                    LocalizationUtils.GetStringByKey("groups.join.title"),
                    LocalizationUtils.GetStringByKey("groups.chat.blocked_rejected"),
                    LocalizationUtils.GetStringByKey("ok")).ConfigureAwait(true);
            }
            else if (summary.IsPending)
            {
                await DisplayAlertAsync(
                    LocalizationUtils.GetStringByKey("groups.pending.title"),
                    LocalizationUtils.GetStringByKey("groups.pending.body"),
                    LocalizationUtils.GetStringByKey("ok")).ConfigureAwait(true);
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(LocalizationUtils.GetStringByKey("error"), ex.Message, LocalizationUtils.GetStringByKey("ok"))
                .ConfigureAwait(true);
        }
    }
}
