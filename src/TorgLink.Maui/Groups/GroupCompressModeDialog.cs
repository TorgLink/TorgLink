using TorgLink.Groups;
using TorgLink.Localization;

namespace TorgLink.Maui;

/// <summary>
/// Combined compression dialog: size header + YouTube-style quality radios + Confirm/Send/Cancel.
/// </summary>
internal sealed class GroupCompressModeDialog : ContentPage
{
    private readonly TaskCompletionSource<GroupMediaCompressMode?> _completion =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly List<(RadioButton Radio, GroupMediaCompressMode Mode)> _rows = [];
    private GroupMediaCompressMode? _selected;

    private GroupCompressModeDialog(GroupMediaCompressPickerRequest request)
    {
        Title = LocalizationUtils.GetStringByKey("chat.compress");
        this.SetDynamicResource(BackgroundColorProperty, "PageBackground");

        var header = new Label
        {
            LineBreakMode = LineBreakMode.WordWrap,
            Text = LocalizationUtils.GetStringByKeyWithFormat(
                "groups.attach.compress_offer",
                request.SizeSummary)
        };
        header.SetDynamicResource(Label.TextColorProperty, "MutedText");

        var list = new VerticalStackLayout { Spacing = 8 };
        foreach (var mode in request.Modes)
        {
            var radio = new RadioButton
            {
                GroupName = "group-compress-mode",
                IsChecked = false,
                Content = BuildRowContent(mode)
            };
            radio.CheckedChanged += (_, e) =>
            {
                if (e.Value)
                    _selected = mode;
            };
            _rows.Add((radio, mode));
            list.Children.Add(radio);
        }

        if (_rows.Count > 0)
        {
            _rows[0].Radio.IsChecked = true;
            _selected = _rows[0].Mode;
        }

        var confirm = CreateAccentButton(LocalizationUtils.GetStringByKey("groups.attach.compress_confirm"));
        confirm.Clicked += async (_, _) => await CompleteAsync(_selected).ConfigureAwait(true);

        var send = CreateAccentButton(LocalizationUtils.GetStringByKey("chat.send"));
        send.Clicked += async (_, _) => await CompleteAsync(_selected).ConfigureAwait(true);

        var cancel = CreateAccentButton(LocalizationUtils.GetStringByKey("cancel"));
        cancel.Clicked += async (_, _) => await CompleteAsync(null).ConfigureAwait(true);

        var buttons = new VerticalStackLayout
        {
            Spacing = 8,
            Padding = new Thickness(24, 8, 24, 16),
            Children = { confirm, send, cancel }
        };

        var body = new VerticalStackLayout
        {
            Padding = new Thickness(24, 24),
            Spacing = 14,
            Children = { header, list }
        };

        var scroll = new ScrollView { Content = body };
        var root = new Grid
        {
            RowDefinitions =
            [
                new RowDefinition(GridLength.Star),
                new RowDefinition(GridLength.Auto)
            ]
        };
        root.Add(scroll, 0, 0);
        root.Add(buttons, 0, 1);
        Content = root;
    }

    public static Task<GroupMediaCompressMode?> ShowAsync(Page host, GroupMediaCompressPickerRequest request) =>
        MainThread.InvokeOnMainThreadAsync(async () =>
        {
            var page = new GroupCompressModeDialog(request);
            await host.Navigation.PushModalAsync(new NavigationPage(page)).ConfigureAwait(true);
            return await page._completion.Task.ConfigureAwait(true);
        });

    private static View BuildRowContent(GroupMediaCompressMode mode)
    {
        var quality = mode.IsBelow144
            ? LocalizationUtils.GetStringByKey("groups.attach.compress_below144")
            : mode.QualityLabel;

        string left;
        if (mode.Kind == GroupAttachmentKind.Voice && mode.AudioBitrateBps > 0)
        {
            left = LocalizationUtils.GetStringByKeyWithFormat(
                "groups.attach.compress_mode_voice",
                GroupMediaCompressModeCatalog.FormatBitrateMbps(mode.AudioBitrateBps));
        }
        else if (mode.Kind == GroupAttachmentKind.Video && mode.VideoBitrateBps > 0)
        {
            left = LocalizationUtils.GetStringByKeyWithFormat(
                "groups.attach.compress_mode_video",
                quality,
                GroupMediaCompressModeCatalog.FormatBitrateMbps(mode.VideoBitrateBps));
        }
        else
        {
            left = LocalizationUtils.GetStringByKeyWithFormat(
                "groups.attach.compress_mode_photo",
                quality);
        }

        var right = GroupAttachmentPolicyInfoFormatter.FormatSize(mode.EstimatedBytes);

        var leftLabel = new Label
        {
            Text = left,
            VerticalOptions = LayoutOptions.Center
        };
        leftLabel.SetDynamicResource(Label.TextColorProperty, "MidnightBlue");

        var rightLabel = new Label
        {
            Text = right,
            VerticalOptions = LayoutOptions.Center
        };
        rightLabel.SetDynamicResource(Label.TextColorProperty, "MutedText");

        var grid = new Grid
        {
            ColumnDefinitions =
            [
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            ]
        };
        grid.Add(leftLabel, 0, 0);
        grid.Add(rightLabel, 1, 0);
        return grid;
    }

    private static Button CreateAccentButton(string text)
    {
        var button = new Button { Text = text };
        button.SetDynamicResource(Button.BackgroundColorProperty, "Accent");
        button.SetDynamicResource(Button.TextColorProperty, "ButtonText");
        return button;
    }

    private async Task CompleteAsync(GroupMediaCompressMode? mode)
    {
        if (_completion.Task.IsCompleted)
            return;
        _completion.TrySetResult(mode);
        await Navigation.PopModalAsync().ConfigureAwait(true);
    }
}
