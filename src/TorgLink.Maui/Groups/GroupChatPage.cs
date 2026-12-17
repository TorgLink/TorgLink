using System.Collections.ObjectModel;
using ShortP2P.Auth;
using ShortP2P.Client.Services;
using TorgLink.Groups;
using TorgLink.Localization;

namespace TorgLink.Maui;

/// <summary>
/// Active-member group chat stub: owner/approved members can read and write locally
/// (text + voice/image/video gated by attachment policy). Network fan-out comes later.
/// Pending/Rejected must never navigate here (gated in the chat list).
/// </summary>
public sealed partial class GroupChatPage : ContentPage
{
    private readonly IGroupService _groups;
    private readonly IGroupAttachmentCompressOffer _compressOffer;
    private readonly AuthService _auth;
    private readonly Guid _groupId;
    private readonly ObservableCollection<GroupLocalMessageListItem> _rows = [];
    private readonly CollectionView _list = new();
    private readonly Entry _composer = new();
    private readonly Button _send = new();
    private readonly Button _info = new() { WidthRequest = 40, HeightRequest = 40, Padding = 8, BorderWidth = 0 };
    private readonly Button _invite = new()
    {
        WidthRequest = 40,
        HeightRequest = 40,
        Padding = 8,
        BorderWidth = 0,
        Text = "+",
        FontSize = 22,
        IsVisible = false
    };
    private readonly Button _voice = new() { WidthRequest = 40, HeightRequest = 40, Padding = 8, BorderWidth = 0 };
    private readonly Button _camera = new() { WidthRequest = 40, HeightRequest = 40, Padding = 8, BorderWidth = 0 };
    private readonly Button _photo = new() { WidthRequest = 40, HeightRequest = 40, Padding = 8, BorderWidth = 0 };
    private readonly Button _clip = new() { WidthRequest = 40, HeightRequest = 40, Padding = 8, BorderWidth = 0 };
    private readonly Label _syncStatus = new() { FontSize = 12 };
    private readonly Label _voiceRecordingLabel = new() { FontSize = 13, FontAttributes = FontAttributes.Bold };
    private readonly HorizontalStackLayout _voiceRecordingBar = new() { Spacing = 8, IsVisible = false };

    public GroupChatPage(
        IGroupService groups,
        IGroupAttachmentCompressOffer compressOffer,
        AuthService auth,
        Guid groupId)
    {
        _groups = groups;
        _compressOffer = compressOffer;
        _auth = auth;
        _groupId = groupId;

        _list.ItemsSource = _rows;
        _list.SelectionMode = SelectionMode.Single;
        _list.SelectionChanged += OnMessageSelectionChanged;
        _list.ItemTemplate = new DataTemplate(() =>
        {
            var label = new Label { FontSize = 15, LineBreakMode = LineBreakMode.WordWrap };
            label.SetDynamicResource(Label.TextColorProperty, "MidnightBlue");
            label.SetBinding(Label.TextProperty, nameof(GroupLocalMessageListItem.DisplayText));
            return new Border
            {
                Padding = new Thickness(12, 8),
                Margin = new Thickness(0, 0, 0, 6),
                StrokeThickness = 0,
                Content = label
            };
        });
        _list.EmptyView = new Label
        {
            Margin = new Thickness(24),
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center
        };

        _send.Clicked += OnSendClicked;
        _voice.Clicked += OnVoiceClicked;
        _camera.Clicked += OnAttachCameraClicked;
        _photo.Clicked += OnAttachImageClicked;
        _clip.Clicked += OnAttachVideoOrDocClicked;
        _info.Clicked += async (_, _) =>
            await Navigation.PushAsync(new GroupInfoPage(_groups, _auth, _groupId)).ConfigureAwait(true);
        _invite.Clicked += async (_, _) =>
        {
            var chats = MauiProgram.Services.GetRequiredService<ChatRepository>();
            await Navigation.PushAsync(new InviteMembersPage(_groups, _auth, chats, _groupId)).ConfigureAwait(true);
        };
        _syncStatus.SetDynamicResource(Label.TextColorProperty, "MutedText");
        _voice.ImageSource = "icon_mic.png";
        _camera.ImageSource = "icon_camera.png";
        _photo.ImageSource = "icon_photo.png";
        _clip.ImageSource = "icon_clip.png";
        _info.ImageSource = "icon_info.png";
        _info.BackgroundColor = Colors.Transparent;
        _invite.BackgroundColor = Colors.Transparent;
        _invite.SetDynamicResource(Button.TextColorProperty, "MidnightBlue");
        _voice.BackgroundColor = Colors.Transparent;
        _camera.BackgroundColor = Colors.Transparent;
        _photo.BackgroundColor = Colors.Transparent;
        _clip.BackgroundColor = Colors.Transparent;
        _voiceRecordingLabel.SetDynamicResource(Label.TextColorProperty, "Danger");
        _voiceRecordingBar.Children.Add(new BoxView
        {
            WidthRequest = 10,
            HeightRequest = 10,
            CornerRadius = 5,
            Color = Colors.Red,
            VerticalOptions = LayoutOptions.Center
        });
        _voiceRecordingBar.Children.Add(_voiceRecordingLabel);

        var mediaRow = new Grid
        {
            ColumnDefinitions =
            [
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            ],
            ColumnSpacing = 4,
            Children = { _voice, _camera, _photo, _clip, _info, _invite, _send }
        };
        Grid.SetColumn(_camera, 1);
        Grid.SetColumn(_photo, 2);
        Grid.SetColumn(_clip, 3);
        Grid.SetColumn(_info, 4);
        Grid.SetColumn(_invite, 5);
        Grid.SetColumn(_send, 7);

        var composerBlock = new VerticalStackLayout
        {
            Spacing = 6,
            Children = { _voiceRecordingBar, _composer, mediaRow }
        };

        Content = new Grid
        {
            Padding = new Thickness(12),
            RowDefinitions =
            [
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star),
                new RowDefinition(GridLength.Auto)
            ],
            Children = { _syncStatus, _list, composerBlock }
        };
        Grid.SetRow(_list, 1);
        Grid.SetRow(composerBlock, 2);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        Title = LocalizationUtils.GetStringByKey("groups.chat.title");
        _send.Text = LocalizationUtils.GetStringByKey("chat.send");
        _composer.Placeholder = LocalizationUtils.GetStringByKey("groups.chat.composer_ph");
        var inviteLabel = LocalizationUtils.GetStringByKey("groups.invite.members");
        ToolTipProperties.SetText(_invite, inviteLabel);
        SemanticProperties.SetDescription(_invite, inviteLabel);
        AutomationProperties.SetName(_invite, inviteLabel);
        if (_list.EmptyView is Label empty)
            empty.Text = LocalizationUtils.GetStringByKey("groups.chat.empty");

        if (_auth.CurrentUser is { } u)
            _groups.SetLocalIdentity(u.NetworkIdShort, u.Nickname);

        var summary = await _groups.GetGroupAsync(_groupId).ConfigureAwait(true);
        if (summary == null || !summary.CanOpenGroupChat)
        {
            await DisplayAlertAsync(
                LocalizationUtils.GetStringByKey("groups.chat.title"),
                summary?.IsRejected == true
                    ? LocalizationUtils.GetStringByKey("groups.chat.blocked_rejected")
                    : LocalizationUtils.GetStringByKey("groups.chat.blocked_pending"),
                LocalizationUtils.GetStringByKey("ok")).ConfigureAwait(true);
            await Navigation.PopAsync().ConfigureAwait(true);
            return;
        }

        Title = summary.Name;
        _info.Text = "";
        _info.ImageSource = summary.MyRole is GroupMemberRole.Owner or GroupMemberRole.Admin
            ? "icon_settings.png"
            : "icon_info.png";
        _invite.IsVisible = summary.MyStatus == GroupMemberStatus.Active &&
                            summary.MyRole is GroupMemberRole.Owner or GroupMemberRole.Admin;
        _groups.LocalMessagesChanged -= OnLocalMessagesChanged;
        _groups.LocalMessagesChanged += OnLocalMessagesChanged;
        _groups.SyncStatusChanged -= OnSyncStatusChanged;
        _groups.SyncStatusChanged += OnSyncStatusChanged;
        await ReloadMessagesAsync().ConfigureAwait(true);
        await RefreshSyncStatusAsync().ConfigureAwait(true);
    }

    protected override void OnDisappearing()
    {
        _groups.LocalMessagesChanged -= OnLocalMessagesChanged;
        _groups.SyncStatusChanged -= OnSyncStatusChanged;
        base.OnDisappearing();
    }

    private void OnLocalMessagesChanged(Guid groupId)
    {
        if (groupId != _groupId)
            return;
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            try
            {
                await ReloadMessagesAsync().ConfigureAwait(true);
                await RefreshSyncStatusAsync().ConfigureAwait(true);
            }
            catch
            {
                // ignore UI refresh races
            }
        });
    }

    private void OnSyncStatusChanged(Guid groupId)
    {
        if (groupId != _groupId)
            return;
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            try
            {
                await RefreshSyncStatusAsync().ConfigureAwait(true);
            }
            catch
            {
                // ignore UI refresh races
            }
        });
    }

    private async Task ReloadMessagesAsync()
    {
        var rows = await _groups.ListLocalMessagesAsync(_groupId).ConfigureAwait(true);
        _rows.Clear();
        foreach (var m in rows)
            _rows.Add(new GroupLocalMessageListItem(m));
    }

    private async Task RefreshSyncStatusAsync()
    {
        var status = await _groups.GetSyncStatusAsync(_groupId).ConfigureAwait(true);
        if (status == GroupSyncUiStatus.Working)
        {
            _syncStatus.Text = LocalizationUtils.GetStringByKey("groups.chat.working");
            _syncStatus.SetDynamicResource(Label.TextColorProperty, "OnlineGreen");
        }
        else
        {
            _syncStatus.Text = LocalizationUtils.GetStringByKey("groups.chat.sync_in_progress");
            _syncStatus.SetDynamicResource(Label.TextColorProperty, "MutedText");
        }
    }

    private async Task AppendAndReloadAsync(GroupLocalMessage msg)
    {
        await _groups.AppendLocalMessageAsync(_groupId, msg).ConfigureAwait(true);
        await ReloadMessagesAsync().ConfigureAwait(true);
    }

    private async void OnSendClicked(object? sender, EventArgs e)
    {
        var text = (_composer.Text ?? "").Trim();
        if (text.Length == 0)
            return;
        var nick = _auth.CurrentUser?.Nickname ?? "Me";
        await AppendAndReloadAsync(new GroupLocalMessage
        {
            Kind = GroupLocalMessageKind.Text,
            SenderDisplayName = nick,
            SenderNetworkId = _auth.CurrentUser?.NetworkIdShort,
            Text = text,
            IsOutgoing = true
        }).ConfigureAwait(true);
        _composer.Text = "";
    }

    private async void OnMessageSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_list.SelectedItem is not GroupLocalMessageListItem item)
            return;
        _list.SelectedItem = null;

        if (item.Message.CanRetrySend)
        {
            await _groups.RetryFailedLocalMessageAsync(_groupId, item.Message.MessageId)
                .ConfigureAwait(true);
            await ReloadMessagesAsync().ConfigureAwait(true);
            return;
        }

        await OpenLocalAttachmentAsync(item.Message).ConfigureAwait(true);
    }

    private sealed class GroupLocalMessageListItem
    {
        public GroupLocalMessageListItem(GroupLocalMessage message) => Message = message;
        public GroupLocalMessage Message { get; }
        public string DisplayText => Message.FormatListLine();
    }
}
