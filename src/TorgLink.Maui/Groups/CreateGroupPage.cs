using ShortP2P.Auth;
using TorgLink.Groups;
using TorgLink.Localization;

namespace TorgLink.Maui;

public sealed class CreateGroupPage : ContentPage
{
    private readonly IGroupService _groups;
    private readonly AuthService _auth;
    private readonly Entry _nameEntry = new();
    private readonly Editor _descEditor = new() { AutoSize = EditorAutoSizeOption.TextChanges, HeightRequest = 96 };
    private readonly Button _createButton = new();
    private readonly Label _hint = new() { FontSize = 13 };

    public CreateGroupPage(IGroupService groups, AuthService auth)
    {
        _groups = groups;
        _auth = auth;
        _createButton.Clicked += OnCreateClicked;
        _hint.SetDynamicResource(Label.TextColorProperty, "MutedText");

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(16),
                Spacing = 12,
                Children =
                {
                    new Label().Also(l =>
                    {
                        l.SetDynamicResource(Label.TextColorProperty, "MidnightBlue");
                        NameLabel = l;
                    }),
                    _nameEntry,
                    new Label().Also(l =>
                    {
                        l.SetDynamicResource(Label.TextColorProperty, "MidnightBlue");
                        DescLabel = l;
                    }),
                    _descEditor,
                    _hint,
                    _createButton
                }
            }
        };
    }

    private Label NameLabel { get; set; } = null!;
    private Label DescLabel { get; set; } = null!;

    protected override void OnAppearing()
    {
        base.OnAppearing();
        Title = LocalizationUtils.GetStringByKey("groups.create.title");
        NameLabel.Text = LocalizationUtils.GetStringByKey("groups.create.name");
        DescLabel.Text = LocalizationUtils.GetStringByKey("groups.create.description");
        _nameEntry.Placeholder = LocalizationUtils.GetStringByKey("groups.create.name_ph");
        _descEditor.Placeholder = LocalizationUtils.GetStringByKey("groups.create.description_ph");
        _hint.Text = LocalizationUtils.GetStringByKey("groups.create.hint");
        _createButton.Text = LocalizationUtils.GetStringByKey("groups.create.action");
        SyncLocalIdentity();
    }

    private void SyncLocalIdentity()
    {
        if (_auth.CurrentUser is { } u)
            _groups.SetLocalIdentity(u.NetworkIdShort, u.Nickname);
    }

    private async void OnCreateClicked(object? sender, EventArgs e)
    {
        if (!_createButton.IsEnabled)
            return;
        _createButton.IsEnabled = false;
        try
        {
            SyncLocalIdentity();
            var summary = await _groups.CreateGroupAsync(new CreateGroupRequest
            {
                Name = _nameEntry.Text ?? "",
                Description = _descEditor.Text
            }).ConfigureAwait(true);

            // Owner is Active → show in chat list and open group chat immediately.
            await Navigation.PopAsync().ConfigureAwait(true);
            var compress = MauiProgram.Services.GetRequiredService<IGroupAttachmentCompressOffer>();
            await Navigation.PushAsync(new GroupChatPage(_groups, compress, _auth, summary.GroupId))
                .ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(LocalizationUtils.GetStringByKey("error"), ex.Message, LocalizationUtils.GetStringByKey("ok"))
                .ConfigureAwait(true);
            _createButton.IsEnabled = true;
        }
    }
}

internal static class MauiViewExtensions
{
    public static T Also<T>(this T value, Action<T> action)
    {
        action(value);
        return value;
    }
}
