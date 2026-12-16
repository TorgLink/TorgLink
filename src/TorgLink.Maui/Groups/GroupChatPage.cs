using System.Collections.ObjectModel;
using ShortP2P.Auth;
using TorgLink.Groups;
using TorgLink.Localization;

namespace TorgLink.Maui;

/// <summary>
/// Active-member group chat stub: owner/approved members can read and write locally.
/// Pending/Rejected must never navigate here (gated in the chat list).
/// </summary>
public sealed class GroupChatPage : ContentPage
{
    private readonly IGroupService _groups;
    private readonly AuthService _auth;
    private readonly Guid _groupId;
    private readonly ObservableCollection<string> _messages = [];
    private readonly CollectionView _list = new();
    private readonly Entry _composer = new();
    private readonly Button _send = new();
    private readonly Button _info = new();
    private readonly Label _stubNote = new() { FontSize = 12 };

    public GroupChatPage(IGroupService groups, AuthService auth, Guid groupId)
    {
        _groups = groups;
        _auth = auth;
        _groupId = groupId;

        _list.ItemsSource = _messages;
        _list.ItemTemplate = new DataTemplate(() =>
        {
            var label = new Label { FontSize = 15, LineBreakMode = LineBreakMode.WordWrap };
            label.SetDynamicResource(Label.TextColorProperty, "MidnightBlue");
            label.SetBinding(Label.TextProperty, ".");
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
        _info.Clicked += async (_, _) =>
            await Navigation.PushAsync(new GroupInfoPage(_groups, _auth, _groupId)).ConfigureAwait(true);
        _stubNote.SetDynamicResource(Label.TextColorProperty, "MutedText");

        var composerRow = new Grid
        {
            ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)],
            ColumnSpacing = 8,
            Children = { _composer, _send }
        };
        Grid.SetColumn(_send, 1);

        Content = new Grid
        {
            Padding = new Thickness(12),
            RowDefinitions =
            [
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star),
                new RowDefinition(GridLength.Auto)
            ],
            Children = { _info, _stubNote, _list, composerRow }
        };
        Grid.SetRow(_stubNote, 1);
        Grid.SetRow(_list, 2);
        Grid.SetRow(composerRow, 3);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        Title = LocalizationUtils.GetStringByKey("groups.chat.title");
        _send.Text = LocalizationUtils.GetStringByKey("chat.send");
        _info.Text = LocalizationUtils.GetStringByKey("groups.info.title");
        _composer.Placeholder = LocalizationUtils.GetStringByKey("groups.chat.composer_ph");
        _stubNote.Text = LocalizationUtils.GetStringByKey("groups.chat.stub_note");
        if (_list.EmptyView is Label empty)
            empty.Text = LocalizationUtils.GetStringByKey("groups.chat.empty");

        if (_groups is StubGroupService stub && _auth.CurrentUser is { } u)
            stub.SetLocalIdentity(u.NetworkIdShort, u.Nickname);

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
    }

    private void OnSendClicked(object? sender, EventArgs e)
    {
        var text = (_composer.Text ?? "").Trim();
        if (text.Length == 0)
            return;
        var nick = _auth.CurrentUser?.Nickname ?? "Me";
        _messages.Add($"{nick}: {text}");
        _composer.Text = "";
    }
}
