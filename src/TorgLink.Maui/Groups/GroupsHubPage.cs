using System.Collections.ObjectModel;
using ShortP2P.Auth;
using TorgLink.Groups;
using TorgLink.Localization;

namespace TorgLink.Maui;

/// <summary>Entry hub: list stub groups, create / join (TRL-92…96 navigation root).</summary>
public sealed class GroupsHubPage : ContentPage
{
    private readonly IGroupService _groups;
    private readonly AuthService _auth;
    private readonly ObservableCollection<GroupSummary> _rows = [];
    private readonly CollectionView _list = new();
    private readonly Button _create = new();
    private readonly Button _join = new();
    private readonly Label _deliveryNote = new() { FontSize = 12 };

    public GroupsHubPage(IGroupService groups, AuthService auth)
    {
        _groups = groups;
        _auth = auth;
        _deliveryNote.SetDynamicResource(Label.TextColorProperty, "MutedText");
        _create.Clicked += async (_, _) =>
            await Navigation.PushAsync(MauiProgram.Services.GetRequiredService<CreateGroupPage>()).ConfigureAwait(true);
        _join.Clicked += async (_, _) =>
            await Navigation.PushAsync(MauiProgram.Services.GetRequiredService<JoinGroupPage>()).ConfigureAwait(true);

        _list.ItemsSource = _rows;
        _list.SelectionMode = SelectionMode.Single;
        _list.SelectionChanged += OnSelectionChanged;
        _list.ItemTemplate = new DataTemplate(() =>
        {
            var avatar = GroupAvatarUi.CreateDefaultImage(48);
            var name = new Label { FontAttributes = FontAttributes.Bold, FontSize = 16 };
            name.SetBinding(Label.TextProperty, nameof(GroupSummary.ListDisplayName));
            var sub = new Label { FontSize = 12 };
            sub.SetDynamicResource(Label.TextColorProperty, "MutedText");
            sub.SetBinding(Label.TextProperty, nameof(GroupSummary.GroupId));
            var texts = new VerticalStackLayout
            {
                Spacing = 2,
                VerticalOptions = LayoutOptions.Center,
                Children = { name, sub }
            };
            var row = new Grid
            {
                Padding = new Thickness(8, 10),
                ColumnDefinitions =
                [
                    new ColumnDefinition(new GridLength(48)),
                    new ColumnDefinition(GridLength.Star)
                ],
                ColumnSpacing = 8,
                Children = { avatar, texts }
            };
            Grid.SetColumn(texts, 1);
            return row;
        });
        _list.EmptyView = new Label
        {
            Margin = new Thickness(24),
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center
        };

        var actions = new Grid
        {
            ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star)],
            ColumnSpacing = 8,
            Children = { _create, _join }
        };
        Grid.SetColumn(_join, 1);

        Content = new Grid
        {
            Padding = new Thickness(16),
            RowDefinitions =
            [
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star)
            ],
            Children = { actions, _deliveryNote, _list }
        };
        Grid.SetRow(_deliveryNote, 1);
        Grid.SetRow(_list, 2);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        Title = LocalizationUtils.GetStringByKey("groups.hub.title");
        _create.Text = LocalizationUtils.GetStringByKey("groups.create.action");
        _join.Text = LocalizationUtils.GetStringByKey("groups.join.action");
        _deliveryNote.Text = LocalizationUtils.GetStringByKey("groups.delivery.aggregate_only") +
                             "  " + GroupDeliveryStatusUi.Glyph(GroupAggregateDeliveryStatus.Delivered);
        if (_list.EmptyView is Label empty)
            empty.Text = LocalizationUtils.GetStringByKey("groups.hub.empty");
        if (_auth.CurrentUser is { } u)
            _groups.SetLocalIdentity(u.NetworkIdShort, u.Nickname);
        await ReloadAsync().ConfigureAwait(true);
    }

    private async Task ReloadAsync()
    {
        _rows.Clear();
        foreach (var g in await _groups.ListMyGroupsAsync().ConfigureAwait(true))
            _rows.Add(g);
    }

    private async void OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not GroupSummary g)
            return;
        _list.SelectedItem = null;
        if (!g.CanOpenGroupChat)
        {
            if (g.IsPending)
            {
                await Navigation.PushAsync(new GroupPendingPage(_groups, g.GroupId)).ConfigureAwait(true);
                return;
            }

            await DisplayAlertAsync(
                LocalizationUtils.GetStringByKey("groups.chat.title"),
                LocalizationUtils.GetStringByKey(
                    g.IsRejected ? "groups.chat.blocked_rejected" : "groups.chat.blocked_pending"),
                LocalizationUtils.GetStringByKey("ok")).ConfigureAwait(true);
            return;
        }

        var compress = MauiProgram.Services.GetRequiredService<IGroupAttachmentCompressOffer>();
        await Navigation.PushAsync(new GroupChatPage(_groups, compress, _auth, g.GroupId))
            .ConfigureAwait(true);
    }
}
