using System.Collections.ObjectModel;
using ShortP2P.Auth;
using ShortP2P.Client.Services;
using TorgLink.Groups;
using TorgLink.Localization;

namespace TorgLink.Maui;

/// <summary>TRL-93 / TRL-94 / TRL-95: members, Owner/Admins, 1:1, ban/unban, attachment policy entry.</summary>
public sealed class GroupInfoPage : ContentPage
{
    private readonly IGroupService _groups;
    private readonly AuthService _auth;
    private readonly Guid _groupId;
    private readonly ObservableCollection<MemberRow> _rows = [];
    private readonly CollectionView _list = new();
    private readonly Label _header = new() { FontSize = 18, FontAttributes = FontAttributes.Bold };
    private readonly Image _groupAvatar = GroupAvatarUi.CreateDefaultImage(64);
    private readonly Label _attachmentPolicy = new() { FontSize = 13, LineBreakMode = LineBreakMode.WordWrap };
    private readonly Label _bannedHint = new() { FontSize = 13, IsVisible = false };
    private readonly Button _policyButton = new();
    private readonly Button _inviteButton = new();
    private readonly Button _refreshButton = new();
    private readonly Button _backButton = new() { HorizontalOptions = LayoutOptions.Fill };
    private GroupSummary? _summary;

    public GroupInfoPage(IGroupService groups, AuthService auth, Guid groupId)
    {
        _groups = groups;
        _auth = auth;
        _groupId = groupId;

        _header.SetDynamicResource(Label.TextColorProperty, "MidnightBlue");
        _attachmentPolicy.SetDynamicResource(Label.TextColorProperty, "MutedText");
        _bannedHint.SetDynamicResource(Label.TextColorProperty, "MutedText");
        _policyButton.Clicked += async (_, _) =>
        {
            await Navigation.PushAsync(new GroupAttachmentPolicyPage(_groups, _auth, _groupId)).ConfigureAwait(true);
            await ReloadAsync().ConfigureAwait(true);
        };
        _inviteButton.Clicked += async (_, _) =>
        {
            var chats = MauiProgram.Services.GetRequiredService<ChatRepository>();
            await Navigation.PushAsync(new InviteMembersPage(_groups, _auth, chats, _groupId)).ConfigureAwait(true);
            await ReloadAsync().ConfigureAwait(true);
        };
        _refreshButton.Clicked += async (_, _) => await ReloadAsync().ConfigureAwait(true);
        _backButton.Clicked += async (_, _) => await Navigation.PopAsync().ConfigureAwait(true);
        _header.VerticalOptions = LayoutOptions.Center;

        var headerRow = new Grid
        {
            ColumnDefinitions =
            [
                new ColumnDefinition(new GridLength(64)),
                new ColumnDefinition(GridLength.Star)
            ],
            ColumnSpacing = 12,
            Children = { _groupAvatar, _header }
        };
        Grid.SetColumn(_header, 1);

        _list.ItemsSource = _rows;
        _list.ItemTemplate = new DataTemplate(() =>
        {
            var name = new Label { FontAttributes = FontAttributes.Bold, FontSize = 15 };
            name.SetBinding(Label.TextProperty, nameof(MemberRow.Title));
            var sub = new Label { FontSize = 12 };
            sub.SetDynamicResource(Label.TextColorProperty, "MutedText");
            sub.SetBinding(Label.TextProperty, nameof(MemberRow.Subtitle));

            var dm = new Button { FontSize = 12, Padding = new Thickness(8, 4) };
            dm.SetBinding(Button.TextProperty, nameof(MemberRow.DmLabel));
            dm.SetBinding(Button.IsVisibleProperty, nameof(MemberRow.CanDm));
            dm.SetBinding(Button.CommandParameterProperty, ".");
            dm.Clicked += OnDmClicked;

            var ban = new Button { FontSize = 12, Padding = new Thickness(8, 4) };
            ban.SetBinding(Button.TextProperty, nameof(MemberRow.BanLabel));
            ban.SetBinding(Button.IsVisibleProperty, nameof(MemberRow.CanBanOrUnban));
            ban.SetBinding(Button.CommandParameterProperty, ".");
            ban.Clicked += OnBanClicked;

            var texts = new VerticalStackLayout { Spacing = 2, Children = { name, sub }, HorizontalOptions = LayoutOptions.Fill };
            var actions = new HorizontalStackLayout { Spacing = 6, Children = { dm, ban } };
            var row = new Grid
            {
                Padding = new Thickness(4, 8),
                ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)],
                ColumnSpacing = 8,
                Children = { texts, actions }
            };
            Grid.SetColumn(actions, 1);
            return row;
        });

        Content = new Grid
        {
            Padding = new Thickness(16, 8),
            RowDefinitions =
            [
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto)
            ],
            Children =
            {
                headerRow, _attachmentPolicy, _bannedHint, _policyButton, _inviteButton, _list, _refreshButton,
                _backButton
            }
        };
        Grid.SetRow(_attachmentPolicy, 1);
        Grid.SetRow(_bannedHint, 2);
        Grid.SetRow(_policyButton, 3);
        Grid.SetRow(_inviteButton, 4);
        Grid.SetRow(_list, 5);
        Grid.SetRow(_refreshButton, 6);
        Grid.SetRow(_backButton, 7);
        _backButton.Margin = new Thickness(0, 8, 0, 8);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        Title = LocalizationUtils.GetStringByKey("groups.info.title");
        _refreshButton.Text = LocalizationUtils.GetStringByKey("refresh");
        _backButton.Text = LocalizationUtils.GetStringByKey("common.back");
        _policyButton.Text = LocalizationUtils.GetStringByKey("groups.policy.open");
        _inviteButton.Text = LocalizationUtils.GetStringByKey("groups.invite.members");
        _bannedHint.Text = LocalizationUtils.GetStringByKey("groups.banned.can_dm_staff");
        if (_auth.CurrentUser is { } u)
            _groups.SetLocalIdentity(u.NetworkIdShort, u.Nickname);
        await ReloadAsync().ConfigureAwait(true);
    }

    private async Task ReloadAsync()
    {
        _summary = await _groups.GetGroupAsync(_groupId).ConfigureAwait(true);
        if (_summary == null)
        {
            _groupAvatar.IsVisible = false;
            _header.Text = LocalizationUtils.GetStringByKey("groups.info.missing");
            _rows.Clear();
            return;
        }

        _groupAvatar.IsVisible = true;
        if (_summary.IsPending)
        {
            await Navigation.PushAsync(new GroupPendingPage(_groups, _groupId)).ConfigureAwait(true);
            return;
        }

        _header.Text = _summary.Name;
        _bannedHint.IsVisible = _summary.MyStatus == GroupMemberStatus.Banned;
        _policyButton.IsVisible = _summary.MyRole == GroupMemberRole.Owner && _summary.MyStatus == GroupMemberStatus.Active;
        _inviteButton.IsVisible = _summary.MyStatus == GroupMemberStatus.Active &&
                                  _summary.MyRole is GroupMemberRole.Owner or GroupMemberRole.Admin;

        var policy = await _groups.GetAttachmentPolicyAsync(_groupId).ConfigureAwait(true);
        _attachmentPolicy.Text = GroupAttachmentPolicyInfoFormatter.FormatSummary(
            policy,
            LocalizationUtils.GetStringByKey,
            (key, args) => LocalizationUtils.GetStringByKeyWithFormat(key, args));

        var members = await _groups.GetVisibleMembersAsync(_groupId).ConfigureAwait(true);
        _rows.Clear();
        foreach (var m in members)
        {
            var canModerate = _summary.MyStatus == GroupMemberStatus.Active &&
                              _summary.MyRole is GroupMemberRole.Owner or GroupMemberRole.Admin &&
                              m.Role == GroupMemberRole.Member &&
                              !m.IsBot;
            _rows.Add(new MemberRow
            {
                Member = m,
                Title = FormatTitle(m),
                Subtitle = FormatSubtitle(m),
                CanDm = _groups.CanOpenDirectChat(m, _summary.MyStatus),
                DmLabel = LocalizationUtils.GetStringByKey("groups.members.open_dm"),
                CanBanOrUnban = canModerate,
                BanLabel = m.Status == GroupMemberStatus.Banned
                    ? LocalizationUtils.GetStringByKey("groups.ban.unban")
                    : LocalizationUtils.GetStringByKey("groups.ban.action")
            });
        }
    }

    private static string FormatTitle(GroupMemberView m)
    {
        var role = m.Role switch
        {
            GroupMemberRole.Owner => LocalizationUtils.GetStringByKey("groups.role.owner"),
            GroupMemberRole.Admin => LocalizationUtils.GetStringByKey("groups.role.admin"),
            _ => LocalizationUtils.GetStringByKey("groups.role.member")
        };
        var bot = m.IsBot ? " · " + LocalizationUtils.GetStringByKey("contact.bot_mark") : "";
        return $"{m.DisplayName} ({role}){bot}";
    }

    private static string FormatSubtitle(GroupMemberView m)
    {
        var status = m.Status switch
        {
            GroupMemberStatus.Banned => LocalizationUtils.GetStringByKey("groups.status.banned"),
            GroupMemberStatus.Active => LocalizationUtils.GetStringByKey("groups.status.active"),
            _ => m.Status.ToString()
        };
        if (m.Status == GroupMemberStatus.Banned && m.BanReason is { } reason)
        {
            var reasonText = LocalizationUtils.GetStringByKey(BanReasonCatalog.LocalizationKey(reason));
            if (!string.IsNullOrEmpty(m.BanComment))
                reasonText += $" — {m.BanComment}";
            return $"{m.NetworkId} · {status} · {reasonText}";
        }
        return $"{m.NetworkId} · {status}";
    }

    private async void OnDmClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: MemberRow row })
            return;
        // Open 1:1 via existing add-chat / contact flow: push AddChat with prefilled id when possible.
        var page = MauiProgram.Services.GetRequiredService<AddChatPage>();
        await Navigation.PushModalAsync(new NavigationPage(page)).ConfigureAwait(true);
        await DisplayAlertAsync(
            LocalizationUtils.GetStringByKey("groups.members.open_dm"),
            LocalizationUtils.GetStringByKeyWithFormat("groups.members.open_dm_hint", row.Member.DisplayName, row.Member.NetworkId),
            LocalizationUtils.GetStringByKey("ok")).ConfigureAwait(true);
    }

    private async void OnBanClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: MemberRow row } || _summary == null)
            return;

        if (row.Member.Status == GroupMemberStatus.Banned)
        {
            try
            {
                await _groups.UnbanMemberAsync(new UnbanMemberRequest
                {
                    GroupId = _groupId,
                    TargetNetworkId = row.Member.NetworkId
                }).ConfigureAwait(true);
                await ReloadAsync().ConfigureAwait(true);
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync(LocalizationUtils.GetStringByKey("error"), ex.Message, LocalizationUtils.GetStringByKey("ok"))
                    .ConfigureAwait(true);
            }
            return;
        }

        await Navigation.PushAsync(new GroupBanPage(_groups, _groupId, row.Member)).ConfigureAwait(true);
    }

    private sealed class MemberRow
    {
        public GroupMemberView Member { get; init; } = null!;
        public string Title { get; init; } = "";
        public string Subtitle { get; init; } = "";
        public bool CanDm { get; init; }
        public string DmLabel { get; init; } = "";
        public bool CanBanOrUnban { get; init; }
        public string BanLabel { get; init; } = "";
    }
}
