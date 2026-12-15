using TorgLink.Groups;
using TorgLink.Localization;

namespace TorgLink.Maui;

/// <summary>TRL-94: ban with mandatory BanReasonCode 1–15 + optional comment ≤30.</summary>
public sealed class GroupBanPage : ContentPage
{
    private readonly IGroupService _groups;
    private readonly Guid _groupId;
    private readonly GroupMemberView _target;
    private readonly Picker _reasonPicker = new();
    private readonly Entry _commentEntry = new() { MaxLength = BanReasonCatalog.CommentMaxChars };
    private readonly Label _counter = new() { FontSize = 12 };
    private readonly Button _confirm = new();
    private readonly Label _targetLabel = new() { FontAttributes = FontAttributes.Bold, FontSize = 16 };
    private readonly Label _reasonLabel = new();
    private readonly Label _commentLabel = new();
    private readonly List<BanReasonCode> _codes = [.. BanReasonCatalog.SelectableCodes];

    public GroupBanPage(IGroupService groups, Guid groupId, GroupMemberView target)
    {
        _groups = groups;
        _groupId = groupId;
        _target = target;

        _reasonPicker.ItemsSource = _codes.Select(c => LocalizationUtils.GetStringByKey(BanReasonCatalog.LocalizationKey(c))).ToList();
        _reasonPicker.SelectedIndex = 0;
        _commentEntry.TextChanged += (_, _) => UpdateCounter();
        _confirm.Clicked += OnConfirmClicked;
        _counter.SetDynamicResource(Label.TextColorProperty, "MutedText");
        _targetLabel.SetDynamicResource(Label.TextColorProperty, "MidnightBlue");

        Content = new VerticalStackLayout
        {
            Padding = new Thickness(16),
            Spacing = 12,
            Children =
            {
                _targetLabel,
                _reasonLabel,
                _reasonPicker,
                _commentLabel,
                _commentEntry,
                _counter,
                _confirm
            }
        };
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Title = LocalizationUtils.GetStringByKey("groups.ban.title");
        _targetLabel.Text = LocalizationUtils.GetStringByKeyWithFormat("groups.ban.target", _target.DisplayName);
        _reasonLabel.Text = LocalizationUtils.GetStringByKey("groups.ban.reason_required");
        _commentLabel.Text = LocalizationUtils.GetStringByKey("groups.ban.comment");
        _commentEntry.Placeholder = LocalizationUtils.GetStringByKey("groups.ban.comment_ph");
        _confirm.Text = LocalizationUtils.GetStringByKey("groups.ban.confirm");
        _reasonPicker.ItemsSource = _codes.Select(c => LocalizationUtils.GetStringByKey(BanReasonCatalog.LocalizationKey(c))).ToList();
        if (_reasonPicker.SelectedIndex < 0)
            _reasonPicker.SelectedIndex = 0;
        UpdateCounter();
    }

    private void UpdateCounter()
    {
        var n = (_commentEntry.Text ?? "").Length;
        _counter.Text = LocalizationUtils.GetStringByKeyWithFormat("groups.ban.comment_max", n, BanReasonCatalog.CommentMaxChars);
    }

    private async void OnConfirmClicked(object? sender, EventArgs e)
    {
        if (_reasonPicker.SelectedIndex < 0 || _reasonPicker.SelectedIndex >= _codes.Count)
        {
            await DisplayAlertAsync(
                LocalizationUtils.GetStringByKey("groups.ban.title"),
                LocalizationUtils.GetStringByKey("groups.ban.reason_required"),
                LocalizationUtils.GetStringByKey("ok")).ConfigureAwait(true);
            return;
        }

        var reason = _codes[_reasonPicker.SelectedIndex];
        if (!BanReasonCatalog.IsValidForNewBan(reason))
        {
            await DisplayAlertAsync(
                LocalizationUtils.GetStringByKey("groups.ban.title"),
                LocalizationUtils.GetStringByKey("groups.ban.reason_required"),
                LocalizationUtils.GetStringByKey("ok")).ConfigureAwait(true);
            return;
        }

        try
        {
            await _groups.BanMemberAsync(new BanMemberRequest
            {
                GroupId = _groupId,
                TargetNetworkId = _target.NetworkId,
                Reason = reason,
                Comment = BanReasonCatalog.ClampComment(_commentEntry.Text)
            }).ConfigureAwait(true);
            await Navigation.PopAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(LocalizationUtils.GetStringByKey("error"), ex.Message, LocalizationUtils.GetStringByKey("ok"))
                .ConfigureAwait(true);
        }
    }
}
