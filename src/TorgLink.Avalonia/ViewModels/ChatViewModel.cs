using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.Diagnostics;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ShortP2P.Auth;
using ShortP2P.Client.ChatMedia;
using ShortP2P.Client.Data;
using ShortP2P.Client.Services;
using ShortP2P.Discovery;
using TorgLink.Avalonia.Services;

namespace TorgLink.Avalonia.ViewModels;

public partial class MessageItemViewModel : ViewModelBase
{
    public int Id { get; init; }
    public bool IsOutgoing { get; init; }
    public string Text { get; init; } = "";
    public string TimeLabel { get; init; } = "";
    public string SenderLabel { get; init; } = "";
    public bool IsAttachment { get; init; }
    public bool HasLocalBlob { get; init; }
    public string AttachmentHint { get; init; } = "";
}

public partial class ChatViewModel : ViewModelBase
{
    private const int MessagePageSize = 200;
    private readonly AuthService _auth;
    private readonly ChatRepository _chats;
    private readonly UserP2pRuntime _p2p;
    private readonly ChatSessionCoordinator _sessions;
    private readonly ChatMediaOptions _media;
    private readonly ConcurrentDictionary<int, byte> _downloadsInFlight = new();
    private MainViewModel? _shell;
    private ChatEntity? _chat;
    private ChatP2PSession? _session;
    private int _chatId;

    public ChatViewModel(
        AuthService auth,
        ChatRepository chats,
        UserP2pRuntime p2p,
        ChatSessionCoordinator sessions,
        ChatMediaOptions media)
    {
        _auth = auth;
        _chats = chats;
        _p2p = p2p;
        _sessions = sessions;
        _media = media;
    }

    public ObservableCollection<MessageItemViewModel> Messages { get; } = [];

    public event EventHandler? MessagesReloaded;

    /// <summary>Set by the view: open OS file dialog / save dialog via StorageProvider.</summary>
    public Func<FilePickKind, Task<IReadOnlyList<PickedChatFile>?>>? PickFilesAsync { get; set; }

    /// <summary>Optional save-as for non-media documents. Returns destination path or null if cancelled.</summary>
    public Func<string, Task<string?>>? PickSavePathAsync { get; set; }

    [ObservableProperty]
    public partial string Header { get; set; } = "";

    [ObservableProperty]
    public partial string PeerIdLabel { get; set; } = "";

    [ObservableProperty]
    public partial string Initials { get; set; } = "?";

    [ObservableProperty]
    public partial IBrush AvatarBrush { get; set; } = Brushes.Gray;

    [ObservableProperty]
    public partial string PresenceLabel { get; set; } = "Offline";

    [ObservableProperty]
    public partial IBrush PresenceBrush { get; set; } = Brushes.Gray;

    [ObservableProperty]
    public partial string Draft { get; set; } = "";

    [ObservableProperty]
    public partial string Status { get; set; } = "";

    [ObservableProperty]
    public partial bool CanSend { get; set; }

    [ObservableProperty]
    public partial bool SessionActive { get; set; }

    public void Attach(MainViewModel shell, int chatId)
    {
        DetachSessionEvents();
        _shell = shell;
        _chatId = chatId;
        _chats.ChatMessageAppended -= OnMessageAppended;
        _chats.ChatMessageAppended += OnMessageAppended;
    }

    public async Task LoadAsync()
    {
        var chat = await _chats.GetChatAsync(_chatId).ConfigureAwait(true);
        if (chat == null)
        {
            Status = "Chat not found.";
            CanSend = false;
            return;
        }

        _chat = chat;
        Header = string.IsNullOrWhiteSpace(chat.PeerNickname) ? chat.PeerNetworkIdShort : chat.PeerNickname;
        PeerIdLabel = chat.PeerNetworkIdShort;
        Initials = ChatsViewModel.InitialsOf(Header);
        AvatarBrush = ChatsViewModel.AvatarBrushFor(chat.PeerNetworkIdShort);
        RefreshPresence();

        Status = "Resolving peer identity key…";
        var (session, error) = await _sessions.EnsureSessionAsync(chat).ConfigureAwait(true);
        _chat = await _chats.GetChatAsync(_chatId).ConfigureAwait(true) ?? chat;
        if (session == null)
        {
            Status = error ?? "Could not start session.";
            CanSend = false;
            SessionActive = false;
            await ReloadMessagesAsync().ConfigureAwait(true);
            return;
        }

        _session = session;
        _session.MessagesChanged -= OnSessionMessagesChanged;
        _session.MessagesChanged += OnSessionMessagesChanged;

        SessionActive = true;
        CanSend = true;
        Status = string.IsNullOrWhiteSpace(error) ? "Connected" : error;
        await ReloadMessagesAsync().ConfigureAwait(true);
    }

    private void RefreshPresence()
    {
        if (_chat == null)
            return;
        var online = _p2p.LocalScan.IsPeerSeenRecentlyOnLan(_chat.PeerNetworkIdShort);
        PresenceLabel = online ? "Online" : "Offline";
        PresenceBrush = online
            ? new SolidColorBrush(Color.Parse("#34C759"))
            : new SolidColorBrush(Color.Parse("#CD5C5C"));
    }

    private void OnSessionMessagesChanged(object? sender, EventArgs e) =>
        _ = global::Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(ReloadMessagesAsync);

    private void OnMessageAppended(object? sender, ChatMessageAppendedEventArgs e)
    {
        if (e.ChatId != _chatId)
            return;
        _ = global::Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(ReloadMessagesAsync);
    }

    private async Task ReloadMessagesAsync()
    {
        RefreshPresence();
        var rows = await _chats
            .ListMessagesPageDescAsync(_chatId, 0, MessagePageSize, includePayloadBlob: false)
            .ConfigureAwait(true);
        Messages.Clear();
        foreach (var m in rows.OrderBy(x => x.SentUtcTicks).ThenBy(x => x.Id))
        {
            var isAttachment = IsAttachmentMessage(m);
            Messages.Add(new MessageItemViewModel
            {
                Id = m.Id,
                IsOutgoing = m.Outgoing,
                Text = FormatMessageText(m, isAttachment),
                TimeLabel = ChatsViewModel.FormatTime(m.SentUtcTicks),
                SenderLabel = m.Outgoing ? "You" : Header,
                IsAttachment = isAttachment,
                HasLocalBlob = m.HasPayloadBlob,
                AttachmentHint = isAttachment
                    ? (m.HasPayloadBlob ? "Tap to open" : "Tap to download")
                    : ""
            });
        }

        MessagesReloaded?.Invoke(this, EventArgs.Empty);
    }

    private static string FormatMessageText(ChatMessageEntity m, bool isAttachment)
    {
        if (!isAttachment)
            return string.IsNullOrWhiteSpace(m.Text) ? "" : m.Text;

        if (m.PayloadKind == (int)ChatPayloadKind.Image ||
            string.Equals(m.TransferPayloadKind, "image", StringComparison.OrdinalIgnoreCase))
            return string.IsNullOrWhiteSpace(m.TransferFileName) ? "[image]" : m.TransferFileName;

        if (!string.IsNullOrWhiteSpace(m.TransferFileName))
            return m.TransferFileName;
        if (!string.IsNullOrWhiteSpace(m.Text))
            return m.Text;
        return "[file]";
    }

    private static bool IsAttachmentMessage(ChatMessageEntity m) =>
        m.PayloadKind is (int)ChatPayloadKind.File
            or (int)ChatPayloadKind.Image
            or (int)ChatPayloadKind.TransferOffer;

    [RelayCommand]
    private async Task SendAsync()
    {
        if (_chat == null || string.IsNullOrWhiteSpace(Draft))
            return;

        if (!await EnsureReadySessionAsync().ConfigureAwait(true))
            return;

        var text = Draft.Trim();
        Draft = "";
        try
        {
            await _session!.SendTextAsync(text).ConfigureAwait(true);
            Status = "Sent";
            await ReloadMessagesAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            Status = ex.Message;
        }
    }

    [RelayCommand]
    private async Task AttachImageAsync()
    {
        if (PickFilesAsync == null)
        {
            Status = "File picker is not available.";
            return;
        }

        if (!await EnsureReadySessionAsync().ConfigureAwait(true))
            return;
        if (_session!.IsMeshtasticPathActive)
        {
            Status = "Binary attachments are not available on this path.";
            return;
        }

        var picked = await PickFilesAsync(FilePickKind.Images).ConfigureAwait(true);
        if (picked == null || picked.Count == 0)
            return;

        foreach (var file in picked)
            await SendPickedImageAsync(file).ConfigureAwait(true);
    }

    [RelayCommand]
    private async Task AttachFileAsync()
    {
        if (PickFilesAsync == null)
        {
            Status = "File picker is not available.";
            return;
        }

        if (!await EnsureReadySessionAsync().ConfigureAwait(true))
            return;
        if (_session!.IsMeshtasticPathActive)
        {
            Status = "Binary attachments are not available on this path.";
            return;
        }

        var picked = await PickFilesAsync(FilePickKind.Documents).ConfigureAwait(true);
        if (picked == null || picked.Count == 0)
            return;

        foreach (var file in picked)
            await SendPickedDocumentAsync(file).ConfigureAwait(true);
    }

    [RelayCommand]
    private async Task OpenAttachmentAsync(MessageItemViewModel? item)
    {
        if (item is not { IsAttachment: true, Id: > 0 })
            return;

        try
        {
            var row = await _chats.GetMessageAsync(item.Id, includePayloadBlob: true).ConfigureAwait(true);
            if (row == null || row.ChatId != _chatId)
            {
                Status = "Message not found.";
                return;
            }

            if (row.ImageBlob is { Length: > 0 })
            {
                await DisplayAttachmentAsync(row).ConfigureAwait(true);
                return;
            }

            if (_session == null || row.Outgoing || string.IsNullOrWhiteSpace(row.TransferId))
            {
                Status = "File is not available for download yet.";
                return;
            }

            if (!_downloadsInFlight.TryAdd(item.Id, 0))
            {
                Status = "Download already in progress…";
                return;
            }

            Status = "Downloading…";
            try
            {
                await _session.RequestBinaryDownloadAsync(item.Id).ConfigureAwait(true);
                var ready = await _chats.GetMessageAsync(item.Id, includePayloadBlob: true).ConfigureAwait(true);
                if (ready?.ImageBlob is not { Length: > 0 })
                {
                    Status = "Download finished, but file is still empty.";
                    await ReloadMessagesAsync().ConfigureAwait(true);
                    return;
                }

                await DisplayAttachmentAsync(ready).ConfigureAwait(true);
                await ReloadMessagesAsync().ConfigureAwait(true);
            }
            finally
            {
                _downloadsInFlight.TryRemove(item.Id, out _);
            }
        }
        catch (Exception ex)
        {
            Status = ex.Message;
        }
    }

    private async Task SendPickedImageAsync(PickedChatFile file)
    {
        try
        {
            if (!ImageAttachHelper.TryGetMimeFromExtension(file.FileName, out var mime))
            {
                Status = "Only .jpg, .jpeg, .png, .gif are allowed.";
                return;
            }

            if (file.Bytes.Length < 12)
            {
                Status = "File is too small.";
                return;
            }

            if (!ImageAttachHelper.SniffMatchesMime(file.Bytes.AsSpan(0, Math.Min(12, file.Bytes.Length)), mime))
            {
                Status = "File content does not match the extension.";
                return;
            }

            // No compression (TRL-53 prototype): reject if over limit instead of recompressing.
            var mode = _p2p.Settings.TrafficQuality;
            _media.ValidateMime(mime);
            _media.ValidateSize(file.Bytes.Length, mode);
            await _session!.SendImageAsync(file.Bytes, mime).ConfigureAwait(true);
            Status = "Image sent";
            await ReloadMessagesAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            Status = ex.Message;
        }
    }

    private async Task SendPickedDocumentAsync(PickedChatFile file)
    {
        try
        {
            var isVideo = TryGetVideoMime(file.FileName, out var mime);
            if (!isVideo && !DocumentAttachHelper.TryGetMimeFromExtension(file.FileName, out mime))
            {
                Status = "Unsupported document/video type.";
                return;
            }

            if (file.Bytes.Length == 0)
            {
                Status = "File is empty.";
                return;
            }

            if (!isVideo)
            {
                var headLen = Math.Min(4096, file.Bytes.Length);
                if (!DocumentAttachHelper.SniffMatchesMime(file.Bytes.AsSpan(0, headLen), mime))
                {
                    Status = "File content does not match the declared type.";
                    return;
                }
            }

            var mode = _p2p.Settings.TrafficQuality;
            _media.ValidateDocumentMime(mime);
            _media.ValidateFileSize(mime, file.Bytes.Length, mode);
            await _session!.SendFileAsync(file.FileName, file.Bytes, mime).ConfigureAwait(true);
            Status = "File sent";
            await ReloadMessagesAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            Status = ex.Message;
        }
    }

    private async Task DisplayAttachmentAsync(ChatMessageEntity row)
    {
        if (row.ImageBlob is not { Length: > 0 } blob)
        {
            Status = "File is not available yet.";
            return;
        }

        var name = SanitizeFileName(EnsureMediaFileName(AttachmentDisplayName(row), row));
        if (IsImageAttachment(row) || IsVideoAttachment(row) || IsVoiceAttachment(row))
        {
            OpenWithAssociatedApp(blob, $"{row.Id}_{name}");
            Status = "Opened";
            return;
        }

        if (PickSavePathAsync != null)
        {
            var path = await PickSavePathAsync(name).ConfigureAwait(true);
            if (string.IsNullOrWhiteSpace(path))
                return;
            await File.WriteAllBytesAsync(path, blob).ConfigureAwait(true);
            Status = "Saved";
            return;
        }

        OpenWithAssociatedApp(blob, $"{row.Id}_{name}");
        Status = "Opened";
    }

    private static void OpenWithAssociatedApp(byte[] bytes, string fileName)
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "TorgLinkChat");
        Directory.CreateDirectory(tempDir);
        var path = Path.Combine(tempDir, fileName);
        File.WriteAllBytes(path, bytes);
        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }

    private static string AttachmentDisplayName(ChatMessageEntity row)
    {
        if (!string.IsNullOrWhiteSpace(row.TransferFileName))
            return row.TransferFileName.Trim();
        if (!string.IsNullOrWhiteSpace(row.Text))
            return row.Text.Trim();
        if (IsImageAttachment(row))
            return "image";
        if (IsVideoAttachment(row))
            return "video";
        if (IsVoiceAttachment(row))
            return "voice";
        return "file";
    }

    /// <summary>
    /// Ensures the temp/save name has an extension so the OS can associate an app.
    /// Image offers often arrive as TransferFileName/Text = "image" without an extension.
    /// </summary>
    private static string EnsureMediaFileName(string name, ChatMessageEntity row)
    {
        if (Path.HasExtension(name))
            return name;

        var ext = ExtensionFromMime(row.MimeType);
        if (ext.Length == 0)
        {
            if (IsImageAttachment(row))
                ext = ".jpg";
            else if (IsVideoAttachment(row))
                ext = ".mp4";
            else if (IsVoiceAttachment(row))
                ext = ".ogg";
            else
                ext = ".bin";
        }

        return name + ext;
    }

    private static string ExtensionFromMime(string? mime) =>
        mime?.Trim().ToLowerInvariant() switch
        {
            "image/jpeg" or "image/jpg" => ".jpg",
            "image/png" => ".png",
            "image/gif" => ".gif",
            "image/webp" => ".webp",
            "video/mp4" => ".mp4",
            "video/quicktime" => ".mov",
            "video/x-msvideo" => ".avi",
            "video/webm" => ".webm",
            "video/ogg" => ".ogv",
            "video/x-ms-wmv" => ".wmv",
            "audio/ogg" => ".ogg",
            "application/pdf" => ".pdf",
            "application/rtf" => ".rtf",
            "application/msword" => ".doc",
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document" => ".docx",
            "application/vnd.ms-excel" => ".xls",
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" => ".xlsx",
            "application/vnd.ms-powerpoint" => ".ppt",
            "application/vnd.openxmlformats-officedocument.presentationml.presentation" => ".pptx",
            "application/vnd.oasis.opendocument.text" => ".odt",
            "application/vnd.oasis.opendocument.spreadsheet" => ".ods",
            "application/vnd.oasis.opendocument.presentation" => ".odp",
            "application/vnd.oasis.opendocument.graphics" => ".odg",
            _ => ""
        };

    private static string SanitizeFileName(string name)
    {
        var trimmed = string.IsNullOrWhiteSpace(name) ? "file" : name.Trim();
        foreach (var c in Path.GetInvalidFileNameChars())
            trimmed = trimmed.Replace(c, '_');
        return trimmed.Length == 0 ? "file" : trimmed;
    }

    private static bool IsImageAttachment(ChatMessageEntity m) =>
        m.PayloadKind == (int)ChatPayloadKind.Image ||
        string.Equals(m.TransferPayloadKind, "image", StringComparison.OrdinalIgnoreCase) ||
        (m.MimeType?.StartsWith("image/", StringComparison.OrdinalIgnoreCase) ?? false);

    private static bool IsVideoAttachment(ChatMessageEntity m) =>
        string.Equals(m.TransferPayloadKind, "video", StringComparison.OrdinalIgnoreCase) ||
        (m.MimeType?.StartsWith("video/", StringComparison.OrdinalIgnoreCase) ?? false);

    private static bool IsVoiceAttachment(ChatMessageEntity m) =>
        string.Equals(m.TransferPayloadKind, "voice", StringComparison.OrdinalIgnoreCase) ||
        (m.MimeType?.StartsWith("audio/", StringComparison.OrdinalIgnoreCase) ?? false);

    private static bool TryGetVideoMime(string path, out string mime)
    {
        mime = Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".mp4" => "video/mp4",
            ".mov" => "video/quicktime",
            ".avi" => "video/x-msvideo",
            ".wmv" => "video/x-ms-wmv",
            ".webm" => "video/webm",
            ".ogv" => "video/ogg",
            _ => ""
        };
        return mime.Length > 0;
    }

    private async Task<bool> EnsureReadySessionAsync()
    {
        if (_chat == null)
            return false;

        Status = "Resolving peer identity key…";
        var (readyChat, hasKey, keyHint) = await _sessions.EnsurePeerIdentityKeyAsync(_chat).ConfigureAwait(true);
        _chat = readyChat;
        if (!hasKey)
        {
            Status = keyHint ?? "Peer identity key is not available yet.";
            return false;
        }

        if (_session == null || !_p2p.IsChatSessionStarted(_chat.Id))
        {
            var (session, error) = await _sessions.EnsureSessionAsync(_chat).ConfigureAwait(true);
            if (session == null)
            {
                Status = error ?? "No session.";
                SessionActive = false;
                return false;
            }

            _session = session;
            _session.MessagesChanged -= OnSessionMessagesChanged;
            _session.MessagesChanged += OnSessionMessagesChanged;
            CanSend = true;
            SessionActive = true;
        }
        else
        {
            _session.ApplyChatRow(_chat);
        }

        return true;
    }

    [RelayCommand]
    private void Back()
    {
        DetachSessionEvents();
        _chats.ChatMessageAppended -= OnMessageAppended;
        _shell?.ShowChats();
    }

    private void DetachSessionEvents()
    {
        if (_session != null)
            _session.MessagesChanged -= OnSessionMessagesChanged;
    }
}

public enum FilePickKind
{
    Images,
    Documents
}

public sealed record PickedChatFile(string FileName, byte[] Bytes);
