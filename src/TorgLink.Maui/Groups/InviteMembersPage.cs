using System.Collections.ObjectModel;
using ShortP2P.Auth;
using ShortP2P.Client.Services;
using TorgLink.Groups;
using TorgLink.Localization;

namespace TorgLink.Maui;

/// <summary>Pick known 1:1 contacts to invite into a group (TRL-100).</summary>
public sealed class InviteMembersPage : ContentPage
{
    private readonly IGroupService _groups;
    private readonly AuthService _auth;
    private readonly ChatRepository _chats;
    private readonly Guid _groupId;
    private readonly ObservableCollection<ContactPickRow> _rows = [];
    private readonly CollectionView _list = new();
    private readonly Label _hint = new() { FontSize = 13 };
    private readonly Button _sendButton = new();
    private readonly Button _backButton = new();

    public InviteMembersPage(IGroupService groups, AuthService auth, ChatRepository chats, Guid groupId)
    {
        _groups = groups;
        _auth = auth;
        _chats = chats;
        _groupId = groupId;

        _hint.SetDynamicResource(Label.TextColorProperty, "MutedText");
        _sendButton.Clicked += OnSendClicked;
        _backButton.Clicked += async (_, _) => await Navigation.PopAsync().ConfigureAwait(true);

        _list.ItemsSource = _rows;
        _list.SelectionMode = SelectionMode.None;
        _list.ItemTemplate = new DataTemplate(() =>
        {
            var check = new CheckBox();
            check.SetBinding(CheckBox.IsCheckedProperty, nameof(ContactPickRow.IsSelected));
            var name = new Label { FontAttributes = FontAttributes.Bold, FontSize = 15, VerticalOptions = LayoutOptions.Center };
            name.SetBinding(Label.TextProperty, nameof(ContactPickRow.Title));
            var row = new HorizontalStackLayout
            {
                Spacing = 10,
                Padding = new Thickness(4, 8),
                Children = { check, name }
            };
            return row;
        });

        Content = new VerticalStackLayout
        {
            Padding = new Thickness(16),
            Spacing = 12,
            Children = { _hint, _list, _sendButton, _backButton }
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        Title = LocalizationUtils.GetStringByKey("groups.invite.members_title");
        _hint.Text = LocalizationUtils.GetStringByKey("groups.invite.members_hint");
        _sendButton.Text = LocalizationUtils.GetStringByKey("groups.invite.members_send");
        _backButton.Text = LocalizationUtils.GetStringByKey("common.back");
        await ReloadAsync().ConfigureAwait(true);
    }

    private async Task ReloadAsync()
    {
        var u = _auth.CurrentUser;
        _rows.Clear();
        if (u == null)
            return;

        var chats = await _chats.ListChatsAsync(u.Id).ConfigureAwait(true);
        var members = await _groups.GetVisibleMembersAsync(_groupId).ConfigureAwait(true);
        var memberIds = new HashSet<string>(
            members.Where(m => m.Status == GroupMemberStatus.Active).Select(m => m.NetworkId),
            StringComparer.Ordinal);

        foreach (var c in chats.OrderBy(c => c.PeerNickname, StringComparer.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(c.PeerNetworkIdShort) ||
                string.IsNullOrWhiteSpace(c.PeerRsaPublicJson) ||
                memberIds.Contains(c.PeerNetworkIdShort) ||
                string.Equals(c.PeerNetworkIdShort, u.NetworkIdShort, StringComparison.Ordinal))
                continue;

            _rows.Add(new ContactPickRow
            {
                NetworkId = c.PeerNetworkIdShort,
                Title = string.IsNullOrWhiteSpace(c.PeerNickname) ? c.PeerNetworkIdShort : c.PeerNickname
            });
        }

        if (_rows.Count == 0)
            _hint.Text = LocalizationUtils.GetStringByKey("groups.invite.members_none");
    }

    private async void OnSendClicked(object? sender, EventArgs e)
    {
        try
        {
            var selected = _rows.Where(r => r.IsSelected).Select(r => r.NetworkId).ToList();
            if (selected.Count == 0)
                return;

            _sendButton.IsEnabled = false;
            try
            {
                await _groups.InviteMembersAsync(new InviteMembersRequest
                {
                    GroupId = _groupId,
                    TargetNetworkIds = selected
                }).ConfigureAwait(false);
            }
            finally
            {
                await MainThread.InvokeOnMainThreadAsync(() => _sendButton.IsEnabled = true)
                    .ConfigureAwait(false);
            }

            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                await DisplayAlertAsync(
                    LocalizationUtils.GetStringByKey("groups.invite.members_title"),
                    LocalizationUtils.GetStringByKey("groups.invite.sent"),
                    LocalizationUtils.GetStringByKey("ok")).ConfigureAwait(true);
                await Navigation.PopAsync().ConfigureAwait(true);
            }).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            // ContentDialog must be created on the UI thread (RPC_E_WRONG_THREAD → 0xC000027B).
            await MainThread.InvokeOnMainThreadAsync(() =>
                DisplayAlertAsync(
                    LocalizationUtils.GetStringByKey("groups.invite.members_title"),
                    ex.Message,
                    LocalizationUtils.GetStringByKey("ok"))).ConfigureAwait(false);
        }
    }

    private sealed class ContactPickRow : BindableObject
    {
        private bool _isSelected;
        public string NetworkId { get; set; } = "";
        public string Title { get; set; } = "";

        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected == value)
                    return;
                _isSelected = value;
                OnPropertyChanged();
            }
        }
    }
}
