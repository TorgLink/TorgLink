using System.Collections.ObjectModel;
using Microsoft.Maui.Controls.Shapes;
using ShortP2P.Auth;
using ShortP2P.Client.Services;
using TorgLink.Groups;
using TorgLink.Localization;

namespace TorgLink.Maui;

/// <summary>
/// Active-member group chat stub: owner/approved members can read and write locally
/// (text + voice/image/video gated by attachment policy). Network fan-out comes later.
/// Pending/Rejected must never navigate here (gated in the chat list).
/// Layout mirrors <see cref="ChatDetailPage"/>: landscape left sidebar + top header.
/// </summary>
public sealed partial class GroupChatPage : ContentPage
{
    private readonly IGroupService _groups;
    private readonly IGroupAttachmentCompressOffer _compressOffer;
    private readonly AuthService _auth;
    private readonly ChatRepository _chats;
    private readonly Guid _groupId;
    private readonly ObservableCollection<GroupLocalMessageListItem> _rows = [];
    private readonly ObservableCollection<ChatListRowVm> _sidebarRows = [];
    private readonly CollectionView _list = new();
    private readonly CollectionView _sidebarChats = new();
    private static readonly BindableProperty MessageLongPressCtsProperty =
        BindableProperty.CreateAttached("MessageLongPressCts", typeof(CancellationTokenSource),
            typeof(GroupChatPage), null);
    private Guid? _editingMessageId;
    private DateTime _suppressMessageSelectionUntilUtc;
    private readonly Editor _composer = new()
    {
        AutoSize = EditorAutoSizeOption.TextChanges,
        MinimumHeightRequest = 40,
        MaximumHeightRequest = 120
    };
    private readonly Button _send = new();
    private readonly Button _back = new()
    {
        Text = "‹",
        FontSize = 28,
        WidthRequest = 36,
        HeightRequest = 40,
        Padding = 0,
        BackgroundColor = Colors.Transparent,
        BorderWidth = 0
    };
    private readonly Button _sidebarMenu = new()
    {
        Text = "\u2630",
        FontSize = 20,
        WidthRequest = 36,
        HeightRequest = 36,
        Padding = 0,
        BackgroundColor = Colors.Transparent,
        BorderWidth = 0
    };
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
    private readonly Label _groupNameLabel = new() { FontSize = 16, FontAttributes = FontAttributes.Bold };
    private readonly Image _groupAvatar = GroupAvatarUi.CreateDefaultImage(40);
    private readonly Label _syncStatus = new() { FontSize = 11 };
    private readonly Label _groupIdLabel = new() { FontSize = 10 };
    private readonly Label _voiceRecordingLabel = new() { FontSize = 13, FontAttributes = FontAttributes.Bold };
    private readonly HorizontalStackLayout _voiceRecordingBar = new() { Spacing = 8, IsVisible = false };
    private readonly Border _sidebarPane = new() { StrokeThickness = 0, Padding = new Thickness(8, 12, 8, 0) };
    private readonly Grid _chatRootGrid = new()
    {
        ColumnDefinitions =
        [
            new ColumnDefinition(new GridLength(320)),
            new ColumnDefinition(GridLength.Star)
        ],
        ColumnSpacing = 0
    };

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
        _chats = MauiProgram.Services.GetRequiredService<ChatRepository>();

        Shell.SetNavBarIsVisible(this, false);
        Shell.SetTabBarIsVisible(this, false);
        SetDynamicResource(BackgroundColorProperty, "PageBackground");
        SizeChanged += (_, _) => UpdateSidebarVisibility();

        _list.ItemsSource = _rows;
        _list.SelectionMode = SelectionMode.Single;
        _list.SelectionChanged += OnMessageSelectionChanged;
        _list.ItemTemplate = new DataTemplate(() =>
        {
            var label = new Label { FontSize = 15, LineBreakMode = LineBreakMode.WordWrap };
            label.SetDynamicResource(Label.TextColorProperty, "MidnightBlue");
            label.SetBinding(Label.TextProperty, nameof(GroupLocalMessageListItem.DisplayText));
            var row = new Border
            {
                Padding = new Thickness(12, 8),
                Margin = new Thickness(0, 0, 0, 6),
                StrokeThickness = 0,
                Content = label
            };
            WireMessageRowGestures(row);
            return row;
        });
        _list.EmptyView = new Label
        {
            Margin = new Thickness(24),
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center
        };

        BuildSidebar();
        WireChromeButtons();
        Content = BuildRootLayout();
        UpdateSidebarVisibility();
    }

    private void WireChromeButtons()
    {
        _send.Clicked += OnSendClicked;
        ChatComposerKeys.Attach(_composer, () => OnSendClicked(_send, EventArgs.Empty));
        _voice.Clicked += OnVoiceClicked;
        _camera.Clicked += OnAttachCameraClicked;
        _photo.Clicked += OnAttachImageClicked;
        _clip.Clicked += OnAttachVideoOrDocClicked;
        _back.Clicked += async (_, _) => await Navigation.PopAsync().ConfigureAwait(true);
        _sidebarMenu.Clicked += OnSidebarMenuClicked;
        _info.Clicked += async (_, _) =>
            await Navigation.PushAsync(new GroupInfoPage(_groups, _auth, _groupId)).ConfigureAwait(true);
        _invite.Clicked += async (_, _) =>
            await Navigation.PushAsync(new InviteMembersPage(_groups, _auth, _chats, _groupId))
                .ConfigureAwait(true);

        _groupNameLabel.SetDynamicResource(Label.TextColorProperty, "MidnightBlue");
        _syncStatus.SetDynamicResource(Label.TextColorProperty, "MutedText");
        _groupIdLabel.SetDynamicResource(Label.TextColorProperty, "MutedText");
        _back.SetDynamicResource(Button.TextColorProperty, "MidnightBlue");
        _sidebarMenu.SetDynamicResource(Button.TextColorProperty, "MidnightBlue");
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
        var recordingDot = new BoxView
        {
            WidthRequest = 10,
            HeightRequest = 10,
            CornerRadius = 5,
            VerticalOptions = LayoutOptions.Center
        };
        recordingDot.SetDynamicResource(BoxView.ColorProperty, "Danger");
        _voiceRecordingBar.Children.Add(recordingDot);
        _voiceRecordingBar.Children.Add(_voiceRecordingLabel);
    }

    private void BuildSidebar()
    {
        _sidebarPane.SetDynamicResource(BackgroundColorProperty, "ChatSidebarBackground");
        _sidebarChats.ItemsSource = _sidebarRows;
        _sidebarChats.SelectionMode = SelectionMode.None;
        _sidebarChats.Margin = new Thickness(0, 4, 0, 0);
        _sidebarChats.ItemTemplate = new DataTemplate(() =>
        {
            var grid = new Grid
            {
                Padding = new Thickness(10, 8),
                ColumnDefinitions =
                [
                    new ColumnDefinition(new GridLength(52)),
                    new ColumnDefinition(GridLength.Star)
                ],
                ColumnSpacing = 8
            };
            var tap = new TapGestureRecognizer();
            tap.Tapped += OnSidebarChatTapped;
            grid.GestureRecognizers.Add(tap);

            var avatarFill = new Border
            {
                WidthRequest = 48,
                HeightRequest = 48,
                StrokeThickness = 0,
                StrokeShape = new RoundRectangle { CornerRadius = 24 },
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            };
            avatarFill.SetBinding(BackgroundColorProperty, nameof(ChatListRowVm.AvatarColor));
            var initials = new Label
            {
                TextColor = Colors.White,
                FontAttributes = FontAttributes.Bold,
                FontSize = 15,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            };
            initials.SetBinding(Label.TextProperty, nameof(ChatListRowVm.Initials));
            initials.SetBinding(IsVisibleProperty, nameof(ChatListRowVm.ShowInitials));
            var avatarImage = new Image
            {
                WidthRequest = 48,
                HeightRequest = 48,
                Aspect = Aspect.AspectFit,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                InputTransparent = true
            };
            avatarImage.SetBinding(Image.SourceProperty, nameof(ChatListRowVm.AvatarImage));
            avatarImage.SetBinding(IsVisibleProperty, nameof(ChatListRowVm.HasAvatar));
            var avatarHost = new Grid
            {
                WidthRequest = 48,
                HeightRequest = 48,
                Children = { avatarFill, initials, avatarImage }
            };

            var name = new Label
            {
                FontSize = 16,
                FontAttributes = FontAttributes.Bold,
                LineBreakMode = LineBreakMode.TailTruncation
            };
            name.SetDynamicResource(Label.TextColorProperty, "MidnightBlue");
            name.SetBinding(Label.TextProperty, nameof(ChatListRowVm.DisplayName));
            var preview = new Label { FontSize = 12, LineBreakMode = LineBreakMode.TailTruncation };
            preview.SetDynamicResource(Label.TextColorProperty, "MutedText");
            preview.SetBinding(Label.TextProperty, nameof(ChatListRowVm.LastPreview));
            var textCol = new VerticalStackLayout
            {
                Spacing = 2,
                VerticalOptions = LayoutOptions.Center,
                Children = { name, preview }
            };
            Grid.SetColumn(textCol, 1);

            grid.Children.Add(avatarHost);
            grid.Children.Add(textCol);
            return grid;
        });

        var menuRow = new Grid
        {
            Padding = new Thickness(8, 0, 8, 10),
            ColumnDefinitions = [new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star)],
            Children = { _sidebarMenu }
        };
        var sidebarInner = new Grid
        {
            RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star)],
            Children = { menuRow, _sidebarChats }
        };
        Grid.SetRow(_sidebarChats, 1);
        _sidebarPane.Content = sidebarInner;
    }

    private View BuildRootLayout()
    {
        var mediaRow = new Grid
        {
            ColumnDefinitions =
            [
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            ],
            ColumnSpacing = 4,
            Children = { _voice, _camera, _photo, _clip, _send }
        };
        Grid.SetColumn(_camera, 1);
        Grid.SetColumn(_photo, 2);
        Grid.SetColumn(_clip, 3);
        Grid.SetColumn(_send, 5);

        var composerBlock = new VerticalStackLayout
        {
            Spacing = 6,
            Padding = new Thickness(12, 8),
            Children = { _voiceRecordingBar, _composer, mediaRow }
        };

        var header = new Grid
        {
            Padding = new Thickness(8, 8, 12, 4),
            ColumnDefinitions =
            [
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(new GridLength(48)),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto),
                new ColumnDefinition(GridLength.Auto)
            ],
            ColumnSpacing = 8
        };
        header.SetDynamicResource(BackgroundColorProperty, "Surface");

        var avatarHost = new Grid
        {
            WidthRequest = 40,
            HeightRequest = 40,
            Children = { _groupAvatar }
        };

        var titleStack = new VerticalStackLayout
        {
            Spacing = 0,
            VerticalOptions = LayoutOptions.Center,
            Children =
            {
                _groupNameLabel,
                _syncStatus,
                _groupIdLabel
            }
        };
        Grid.SetColumn(avatarHost, 1);
        Grid.SetColumn(titleStack, 2);
        Grid.SetColumn(_invite, 3);
        Grid.SetColumn(_info, 4);
        header.Children.Add(_back);
        header.Children.Add(avatarHost);
        header.Children.Add(titleStack);
        header.Children.Add(_invite);
        header.Children.Add(_info);

        var messagesPane = new Grid
        {
            Padding = new Thickness(12, 0),
            Children = { _list }
        };

        var right = new Grid
        {
            RowDefinitions =
            [
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star),
                new RowDefinition(GridLength.Auto)
            ],
            Children = { header, messagesPane, composerBlock }
        };
        Grid.SetRow(messagesPane, 1);
        Grid.SetRow(composerBlock, 2);

        _chatRootGrid.Children.Add(_sidebarPane);
        _chatRootGrid.Children.Add(right);
        Grid.SetColumn(right, 1);
        return _chatRootGrid;
    }

    private void UpdateSidebarVisibility()
    {
        var isLandscape = Width > Height && Width > 0;
        _sidebarPane.IsVisible = isLandscape;
        _chatRootGrid.ColumnDefinitions[0].Width = isLandscape ? new GridLength(320) : new GridLength(0);
        _chatRootGrid.ColumnDefinitions[1].Width = GridLength.Star;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        UpdateSidebarVisibility();
        Title = LocalizationUtils.GetStringByKey("groups.chat.title");
        _send.Text = LocalizationUtils.GetStringByKey("chat.send");
        _editingMessageId = null;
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
        _groupNameLabel.Text = summary.Name;
        _groupIdLabel.IsVisible = false;
        _groupIdLabel.Text = "";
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
        await RefreshSidebarAsync().ConfigureAwait(true);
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
        if (_editingMessageId is { } editingId &&
            !rows.Any(m => m.MessageId == editingId && !m.IsDeletePending))
        {
            _editingMessageId = null;
            _composer.Text = "";
            _composer.Placeholder = LocalizationUtils.GetStringByKey("groups.chat.composer_ph");
        }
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

    private async Task RefreshSidebarAsync()
    {
        var user = _auth.CurrentUser;
        if (user == null)
        {
            _sidebarRows.Clear();
            return;
        }

        try
        {
            var built = new List<ChatListRowVm>();
            foreach (var g in await _groups.ListMyGroupsAsync().ConfigureAwait(false))
            {
                if (g.CanOpenGroupChat || g.MyStatus is GroupMemberStatus.IncomingInvite
                        or GroupMemberStatus.PendingJoin or GroupMemberStatus.Rejected)
                    built.Add(ChatListRowVm.FromGroup(g));
            }

            var chats = await _chats.ListChatsAsync(user.Id).ConfigureAwait(false);
            UserP2pRuntime? p2p = null;
            try
            {
                p2p = MauiProgram.Services.GetService<UserP2pRuntime>();
            }
            catch
            {
                // optional
            }

            foreach (var c in chats)
            {
                var lastPage = await _chats.ListMessagesPageDescAsync(c.Id, 0, 1, includePayloadBlob: false)
                    .ConfigureAwait(false);
                var last = lastPage.Count > 0 ? lastPage[0] : null;
                var online = p2p?.LocalScan.IsPeerSeenRecentlyOnLan(c.PeerNetworkIdShort) ?? false;
                built.Add(new ChatListRowVm(c, last, online));
            }

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                _sidebarRows.Clear();
                foreach (var row in built)
                    _sidebarRows.Add(row);
            }).ConfigureAwait(false);
        }
        catch
        {
            // best-effort sidebar
        }
    }

    private async void OnSidebarMenuClicked(object? sender, EventArgs e)
    {
        var chats = LocalizationUtils.GetStringByKey("tab.chats");
        var contacts = LocalizationUtils.GetStringByKey("tab.contacts");
        var settings = LocalizationUtils.GetStringByKey("tab.settings");
        var cancel = LocalizationUtils.GetStringByKey("cancel");
        var choice = await DisplayActionSheet(string.Empty, cancel, destruction: null,
                chats, contacts, settings)
            .ConfigureAwait(true);
        if (string.IsNullOrEmpty(choice) || choice == cancel)
            return;
        if (Shell.Current is not AppShell shell)
            return;
        await Navigation.PopAsync().ConfigureAwait(true);
        if (choice == chats)
            shell.GoToTab(AppShell.TabKind.Chats);
        else if (choice == contacts)
            shell.GoToTab(AppShell.TabKind.Contacts);
        else if (choice == settings)
            shell.GoToTab(AppShell.TabKind.Settings);
    }

    private async void OnSidebarChatTapped(object? sender, TappedEventArgs e)
    {
        var walk = sender switch
        {
            TapGestureRecognizer tg => tg.Parent as Element,
            Element el => el,
            _ => null
        };
        ChatListRowVm? row = null;
        for (var n = walk; n != null; n = n.Parent)
        {
            if (n.BindingContext is ChatListRowVm vm)
            {
                row = vm;
                break;
            }
        }

        if (row == null)
            return;

        if (row.IsGroup && row.Group != null)
        {
            if (row.Group.GroupId == _groupId)
                return;
            if (!row.Group.CanOpenGroupChat)
                return;
            await Navigation.PushAsync(
                    new GroupChatPage(_groups, _compressOffer, _auth, row.Group.GroupId))
                .ConfigureAwait(true);
            return;
        }

        await ChatNav.OpenChatAsync(this, row.Chat.Id).ConfigureAwait(true);
    }

    private async Task AppendAndReloadAsync(GroupLocalMessage msg)
    {
        await _groups.AppendLocalMessageAsync(_groupId, msg).ConfigureAwait(true);
        await ReloadMessagesAsync().ConfigureAwait(true);
    }

    private async void OnSendClicked(object? sender, EventArgs e)
    {
        var text = (_composer.Text ?? "").Trim();
        if (_editingMessageId is { } editingId)
        {
            if (text.Length == 0)
            {
                _editingMessageId = null;
                _composer.Text = "";
                _composer.Placeholder = LocalizationUtils.GetStringByKey("groups.chat.composer_ph");
                return;
            }

            try
            {
                await _groups.EditLocalMessageAsync(_groupId, editingId, text).ConfigureAwait(true);
                _editingMessageId = null;
                _composer.Text = "";
                _composer.Placeholder = LocalizationUtils.GetStringByKey("groups.chat.composer_ph");
                await ReloadMessagesAsync().ConfigureAwait(true);
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync(
                    LocalizationUtils.GetStringByKey("error"),
                    LocalizationUtils.GetStringByKey("groups.message.action_failed") + Environment.NewLine + ex.Message,
                    LocalizationUtils.GetStringByKey("ok")).ConfigureAwait(true);
            }

            return;
        }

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
        if (DateTime.UtcNow < _suppressMessageSelectionUntilUtc)
            return;

        if (item.Message.CanRetrySend)
        {
            await _groups.RetryFailedLocalMessageAsync(_groupId, item.Message.MessageId)
                .ConfigureAwait(true);
            await ReloadMessagesAsync().ConfigureAwait(true);
            return;
        }

        await OpenLocalAttachmentAsync(item.Message).ConfigureAwait(true);
    }

    private void WireMessageRowGestures(View row)
    {
        var secondary = new TapGestureRecognizer { Buttons = ButtonsMask.Secondary };
        secondary.Tapped += async (_, _) =>
        {
            if (row.BindingContext is GroupLocalMessageListItem item)
                await ShowMessageActionsAsync(item, suppressSelection: false).ConfigureAwait(true);
        };
        row.GestureRecognizers.Add(secondary);

        var pointer = new PointerGestureRecognizer();
        pointer.PointerPressed += (_, _) => StartMessageLongPress(row);
        pointer.PointerReleased += (_, _) => CancelMessageLongPress(row);
        pointer.PointerExited += (_, _) => CancelMessageLongPress(row);
        row.GestureRecognizers.Add(pointer);
    }

    private void StartMessageLongPress(View row)
    {
        if (DeviceInfo.Current.Platform == DevicePlatform.WinUI ||
            DeviceInfo.Current.Platform == DevicePlatform.MacCatalyst)
            return;
        CancelMessageLongPress(row);
        var cts = new CancellationTokenSource();
        row.SetValue(MessageLongPressCtsProperty, cts);
        _ = RunMessageLongPressAsync(row, cts.Token);
    }

    private async Task RunMessageLongPressAsync(View row, CancellationToken ct)
    {
        try
        {
            await Task.Delay(500, ct).ConfigureAwait(true);
            if (row.BindingContext is GroupLocalMessageListItem item)
                await ShowMessageActionsAsync(item, suppressSelection: true).ConfigureAwait(true);
        }
        catch (OperationCanceledException)
        {
            // released before the long-press threshold
        }
        finally
        {
            row.SetValue(MessageLongPressCtsProperty, null);
        }
    }

    private static void CancelMessageLongPress(View row)
    {
        if (row.GetValue(MessageLongPressCtsProperty) is not CancellationTokenSource cts)
            return;
        row.SetValue(MessageLongPressCtsProperty, null);
        try
        {
            cts.Cancel();
        }
        catch
        {
            // ignore
        }
        cts.Dispose();
    }

    private async Task ShowMessageActionsAsync(GroupLocalMessageListItem item, bool suppressSelection)
    {
        var actions = await _groups.GetMessageActionsAsync(_groupId, item.Message.MessageId).ConfigureAwait(true);
        if (!actions.CanEdit && !actions.CanDelete)
            return;

        var editLabel = LocalizationUtils.GetStringByKey("groups.message.edit");
        var deleteLabel = LocalizationUtils.GetStringByKey("groups.message.delete");
        var buttons = new List<string>();
        if (actions.CanEdit)
            buttons.Add(editLabel);

        if (suppressSelection)
            _suppressMessageSelectionUntilUtc = DateTime.UtcNow.AddSeconds(5);
        var choice = buttons.Count == 0
            ? await DisplayActionSheetAsync(
                LocalizationUtils.GetStringByKey("groups.message.actions"),
                LocalizationUtils.GetStringByKey("cancel"),
                actions.CanDelete ? deleteLabel : null).ConfigureAwait(true)
            : await DisplayActionSheetAsync(
                LocalizationUtils.GetStringByKey("groups.message.actions"),
                LocalizationUtils.GetStringByKey("cancel"),
                actions.CanDelete ? deleteLabel : null,
                buttons.ToArray()).ConfigureAwait(true);

        if (choice == editLabel && actions.CanEdit)
        {
            _editingMessageId = item.Message.MessageId;
            _composer.Text = item.Message.Text ?? "";
            _composer.Placeholder = LocalizationUtils.GetStringByKey("groups.message.editing");
            _composer.Focus();
        }
        else if (choice == deleteLabel && actions.CanDelete)
        {
            await ConfirmDeleteMessageAsync(item.Message, actions).ConfigureAwait(true);
        }

        if (suppressSelection)
            _suppressMessageSelectionUntilUtc = DateTime.UtcNow.AddMilliseconds(500);
    }

    private async Task ConfirmDeleteMessageAsync(
        GroupLocalMessage message,
        GroupMessageActionPermissions actions)
    {
        var body = LocalizationUtils.GetStringByKey(
            actions.DeleteRequiresQuorum
                ? "groups.message.delete_confirm_moderation"
                : "groups.message.delete_confirm");
        var confirmed = await DisplayAlertAsync(
            LocalizationUtils.GetStringByKey("groups.message.delete_title"),
            body,
            LocalizationUtils.GetStringByKey("groups.message.delete"),
            LocalizationUtils.GetStringByKey("cancel")).ConfigureAwait(true);
        if (!confirmed)
            return;

        try
        {
            await _groups.RequestDeleteMessageAsync(_groupId, message.MessageId).ConfigureAwait(true);
            await ReloadMessagesAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                LocalizationUtils.GetStringByKey("error"),
                LocalizationUtils.GetStringByKey("groups.message.delete_failed") + Environment.NewLine + ex.Message,
                LocalizationUtils.GetStringByKey("ok")).ConfigureAwait(true);
        }
    }

    private sealed class GroupLocalMessageListItem
    {
        public GroupLocalMessageListItem(GroupLocalMessage message) => Message = message;
        public GroupLocalMessage Message { get; }
        public string DisplayText => Message.FormatListLine(
            LocalizationUtils.GetStringByKey("groups.message.edited"),
            LocalizationUtils.GetStringByKey("groups.message.delete_pending"));
    }
}
