using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using TorgLink.Avalonia.ViewModels;

namespace TorgLink.Avalonia.Views;

public partial class ChatView : UserControl
{
    private ChatViewModel? _bound;

    public ChatView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        DetachedFromVisualTree += (_, _) => DetachVm();
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        DetachVm();
        if (DataContext is ChatViewModel vm)
        {
            _bound = vm;
            vm.MessagesReloaded += OnMessagesReloaded;
            vm.PickFilesAsync = PickFilesAsync;
            vm.PickSavePathAsync = PickSavePathAsync;
            ScrollToEnd();
        }
    }

    private void DetachVm()
    {
        if (_bound != null)
        {
            _bound.MessagesReloaded -= OnMessagesReloaded;
            _bound.PickFilesAsync = null;
            _bound.PickSavePathAsync = null;
        }

        _bound = null;
    }

    private void OnMessagesReloaded(object? sender, EventArgs e) => ScrollToEnd();

    private void ScrollToEnd()
    {
        Dispatcher.UIThread.Post(() =>
        {
            MessagesScroll.ScrollToEnd();
        }, DispatcherPriority.Background);
    }

    private void OnDraftKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || e.KeyModifiers.HasFlag(KeyModifiers.Shift))
            return;
        if (DataContext is not ChatViewModel vm)
            return;
        e.Handled = true;
        if (vm.SendCommand.CanExecute(null))
            vm.SendCommand.Execute(null);
    }

    private async Task<IReadOnlyList<PickedChatFile>?> PickFilesAsync(FilePickKind kind)
    {
        var top = TopLevel.GetTopLevel(this);
        if (top == null)
            return null;

        var options = kind == FilePickKind.Images
            ? new FilePickerOpenOptions
            {
                Title = "Attach image",
                AllowMultiple = true,
                FileTypeFilter =
                [
                    new FilePickerFileType("Images")
                    {
                        Patterns = ["*.jpg", "*.jpeg", "*.png", "*.gif"]
                    }
                ]
            }
            : new FilePickerOpenOptions
            {
                Title = "Attach document or video",
                AllowMultiple = true,
                FileTypeFilter =
                [
                    new FilePickerFileType("Documents and video")
                    {
                        Patterns =
                        [
                            "*.doc", "*.docx", "*.rtf", "*.pdf", "*.odt", "*.ods", "*.odp", "*.odg",
                            "*.xlsx", "*.xls", "*.pptx", "*.ppt",
                            "*.mp4", "*.mov", "*.avi", "*.wmv", "*.webm", "*.ogv"
                        ]
                    }
                ]
            };

        var files = await top.StorageProvider.OpenFilePickerAsync(options).ConfigureAwait(true);
        if (files.Count == 0)
            return null;

        var result = new List<PickedChatFile>(files.Count);
        foreach (var file in files)
        {
            await using var stream = await file.OpenReadAsync().ConfigureAwait(true);
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms).ConfigureAwait(true);
            var name = string.IsNullOrWhiteSpace(file.Name) ? "file.bin" : file.Name;
            result.Add(new PickedChatFile(name, ms.ToArray()));
        }

        return result;
    }

    private async Task<string?> PickSavePathAsync(string suggestedName)
    {
        var top = TopLevel.GetTopLevel(this);
        if (top == null)
            return null;

        var file = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save file",
            SuggestedFileName = suggestedName,
            ShowOverwritePrompt = true
        }).ConfigureAwait(true);

        return file?.TryGetLocalPath();
    }
}
