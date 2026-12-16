using TorgLink.Groups;
using TorgLink.Localization;

namespace TorgLink.Maui;

/// <summary>TRL-95: owner attachment policy — one SetAttachmentPolicy (photo/video/voice/other + max sizes).</summary>
public sealed class GroupAttachmentPolicyPage : ContentPage
{
    private readonly IGroupService _groups;
    private readonly ShortP2P.Auth.AuthService _auth;
    private readonly Guid _groupId;
    private readonly Switch _photo = new();
    private readonly Switch _video = new();
    private readonly Switch _voice = new();
    private readonly Switch _other = new();
    private readonly Entry _maxPhoto = new() { Keyboard = Keyboard.Numeric };
    private readonly Entry _maxVideo = new() { Keyboard = Keyboard.Numeric };
    private readonly Entry _maxVoice = new() { Keyboard = Keyboard.Numeric };
    private readonly Entry _maxOther = new() { Keyboard = Keyboard.Numeric };
    private readonly Button _save = new();
    private readonly Label _hint = new() { FontSize = 13 };

    public GroupAttachmentPolicyPage(IGroupService groups, ShortP2P.Auth.AuthService auth, Guid groupId)
    {
        _groups = groups;
        _auth = auth;
        _groupId = groupId;
        _hint.SetDynamicResource(Label.TextColorProperty, "MutedText");
        _save.Clicked += OnSaveClicked;

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(16),
                Spacing = 10,
                Children =
                {
                    _hint,
                    Row(LocalizationUtils.GetStringByKey("groups.policy.photo"), _photo, _maxPhoto),
                    Row(LocalizationUtils.GetStringByKey("groups.policy.video"), _video, _maxVideo),
                    Row(LocalizationUtils.GetStringByKey("groups.policy.voice"), _voice, _maxVoice),
                    Row(LocalizationUtils.GetStringByKey("groups.policy.other"), _other, _maxOther),
                    _save
                }
            }
        };
    }

    private static View Row(string title, Switch toggle, Entry maxBytes)
    {
        var label = new Label { Text = title, FontAttributes = FontAttributes.Bold };
        label.SetDynamicResource(Label.TextColorProperty, "MidnightBlue");
        var maxLabel = new Label { Text = "KiB", FontSize = 12 };
        maxLabel.SetDynamicResource(Label.TextColorProperty, "MutedText");
        return new VerticalStackLayout
        {
            Spacing = 4,
            Children =
            {
                new Grid
                {
                    ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)],
                    Children = { label, toggle }
                }.Also(g => Grid.SetColumn(toggle, 1)),
                new Grid
                {
                    ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto)],
                    ColumnSpacing = 8,
                    Children = { maxBytes, maxLabel }
                }.Also(g => Grid.SetColumn(maxLabel, 1))
            }
        };
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        Title = LocalizationUtils.GetStringByKey("groups.policy.title");
        _hint.Text = LocalizationUtils.GetStringByKey("groups.policy.hint");
        _save.Text = LocalizationUtils.GetStringByKey("groups.policy.save");
        if (_groups is StubGroupService stub && _auth.CurrentUser is { } u)
            stub.SetLocalIdentity(u.NetworkIdShort, u.Nickname);

        var p = await _groups.GetAttachmentPolicyAsync(_groupId).ConfigureAwait(true);
        _photo.IsToggled = p.AllowPhoto;
        _video.IsToggled = p.AllowVideo;
        _voice.IsToggled = p.AllowVoice;
        _other.IsToggled = p.AllowOtherBinary;
        _maxPhoto.Text = (p.MaxPhotoBytes / 1024).ToString();
        _maxVideo.Text = (p.MaxVideoBytes / 1024).ToString();
        _maxVoice.Text = (p.MaxVoiceBytes / 1024).ToString();
        _maxOther.Text = (p.MaxOtherBinaryBytes / 1024).ToString();
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        try
        {
            var policy = new GroupAttachmentPolicy
            {
                AllowPhoto = _photo.IsToggled,
                AllowVideo = _video.IsToggled,
                AllowVoice = _voice.IsToggled,
                AllowOtherBinary = _other.IsToggled,
                MaxPhotoBytes = ParseKiB(_maxPhoto.Text, GroupAttachmentPolicy.DefaultMaxPhotoBytes),
                MaxVideoBytes = ParseKiB(_maxVideo.Text, GroupAttachmentPolicy.DefaultMaxVideoBytes),
                MaxVoiceBytes = ParseKiB(_maxVoice.Text, GroupAttachmentPolicy.DefaultMaxVoiceBytes),
                MaxOtherBinaryBytes = ParseKiB(_maxOther.Text, GroupAttachmentPolicy.DefaultMaxOtherBinaryBytes)
            };
            await _groups.SetAttachmentPolicyAsync(new SetAttachmentPolicyRequest
            {
                GroupId = _groupId,
                Policy = policy
            }).ConfigureAwait(true);
            await DisplayAlertAsync(
                LocalizationUtils.GetStringByKey("groups.policy.title"),
                LocalizationUtils.GetStringByKey("groups.policy.saved"),
                LocalizationUtils.GetStringByKey("ok")).ConfigureAwait(true);
            await Navigation.PopAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(LocalizationUtils.GetStringByKey("error"), ex.Message, LocalizationUtils.GetStringByKey("ok"))
                .ConfigureAwait(true);
        }
    }

    private static int ParseKiB(string? text, int fallbackBytes)
    {
        if (!int.TryParse((text ?? "").Trim(), out var kib) || kib <= 0)
            return fallbackBytes;
        return kib * 1024;
    }
}
