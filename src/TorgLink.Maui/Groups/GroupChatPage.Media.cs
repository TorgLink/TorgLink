using ShortP2P.Client.ChatMedia;
using TorgLink.Groups;
using TorgLink.Localization;
using TorgLink.Maui.Helpers;
using TorgLink.Maui.Services;

namespace TorgLink.Maui;

public sealed partial class GroupChatPage
{
    private VoiceRecordingSession? _voiceSession;
    private IDispatcherTimer? _voiceRecordingTimer;
    private DateTime _voiceRecordingStartedUtc;
    private readonly IGroupMediaVideoEncoder _videoEncoder = new MauiGroupMediaVideoEncoder();
    private readonly IGroupMediaVoiceEncoder _voiceEncoder = new MauiGroupMediaVoiceEncoder();

    private static readonly FilePickerFileType VideoAndDocTypes = new(
        new Dictionary<DevicePlatform, IEnumerable<string>>
        {
            [DevicePlatform.WinUI] =
            [
                ".mp4", ".mov", ".avi", ".wmv", ".webm", ".ogv",
                ".pdf", ".doc", ".docx", ".rtf", ".odt", ".xlsx", ".xls", ".pptx", ".ppt"
            ],
            [DevicePlatform.Android] =
            [
                "video/*",
                "application/pdf",
                "application/msword",
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
            ],
            [DevicePlatform.iOS] = ["public.movie", "public.data"],
            [DevicePlatform.MacCatalyst] = ["public.movie", "public.data"]
        });

    private async void OnVoiceClicked(object? sender, EventArgs e)
    {
        try
        {
            if (_voiceSession is { IsRecording: true })
            {
                await StopVoiceRecordingAndAppendAsync().ConfigureAwait(true);
                return;
            }

            await StartVoiceRecordingAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            await UiAlertAsync(LocalizationUtils.GetStringByKey("chat.voice"), ex.Message).ConfigureAwait(true);
            await DiscardVoiceAsync().ConfigureAwait(true);
        }
    }

    private async Task StartVoiceRecordingAsync()
    {
        var mic = await Permissions.RequestAsync<Permissions.Microphone>().ConfigureAwait(true);
        if (mic != PermissionStatus.Granted)
        {
            await UiAlertAsync(
                LocalizationUtils.GetStringByKey("chat.voice"),
                LocalizationUtils.GetStringByKey("chat.mic_denied")).ConfigureAwait(true);
            return;
        }

        _voiceSession = new VoiceRecordingSession();
        await _voiceSession.StartAsync(MediaEconomy.DefaultSpeechBitrateBps).ConfigureAwait(true);
        _voice.ImageSource = "icon_stop.png";
        _voiceRecordingStartedUtc = DateTime.UtcNow;
        _voiceRecordingBar.IsVisible = true;
        _voiceRecordingLabel.Text = LocalizationUtils.GetStringByKeyWithFormat("chat.voice_recording", 0);
        _voiceRecordingTimer?.Stop();
        _voiceRecordingTimer = Dispatcher.CreateTimer();
        _voiceRecordingTimer.Interval = TimeSpan.FromSeconds(1);
        _voiceRecordingTimer.Tick += (_, _) =>
        {
            var sec = (int)(DateTime.UtcNow - _voiceRecordingStartedUtc).TotalSeconds;
            _voiceRecordingLabel.Text =
                LocalizationUtils.GetStringByKeyWithFormat("chat.voice_recording", sec);
        };
        _voiceRecordingTimer.Start();
    }

    private async Task StopVoiceRecordingAndAppendAsync()
    {
        EndVoiceIndicator();
        var voice = _voiceSession;
        _voiceSession = null;
        _voice.ImageSource = "icon_mic.png";
        if (voice == null)
            return;

        try
        {
            var result = await voice.StopAsync().ConfigureAwait(true);
            await AppendPreparedAttachmentAsync(
                GroupAttachmentKind.Voice,
                result.Bytes,
                result.MimeType,
                result.FileName).ConfigureAwait(true);
        }
        finally
        {
            await voice.DisposeAsync().ConfigureAwait(false);
        }
    }

    private async Task DiscardVoiceAsync()
    {
        EndVoiceIndicator();
        _voice.ImageSource = "icon_mic.png";
        var voice = _voiceSession;
        _voiceSession = null;
        if (voice == null)
            return;
        try
        {
            await voice.DiscardAsync().ConfigureAwait(true);
        }
        catch
        {
            // ignore
        }
        finally
        {
            await voice.DisposeAsync().ConfigureAwait(false);
        }
    }

    private void EndVoiceIndicator()
    {
        _voiceRecordingTimer?.Stop();
        _voiceRecordingTimer = null;
        _voiceRecordingBar.IsVisible = false;
    }

    private async void OnAttachImageClicked(object? sender, EventArgs e)
    {
        try
        {
            var picks = await PickFilesAsync(new PickOptions
            {
                PickerTitle = LocalizationUtils.GetStringByKey("chat.image_picker"),
                FileTypes = FilePickerFileType.Images
            }).ConfigureAwait(true);

            foreach (var pick in picks)
            {
                if (!ImageAttachHelper.TryGetMimeFromExtension(pick.FileName, out var mime))
                {
                    await AlertAsync("chat.file", "chat.only_images").ConfigureAwait(true);
                    continue;
                }

                var bytes = await ReadPickBytesAsync(pick).ConfigureAwait(true);
                if (bytes.Length < 12 ||
                    !ImageAttachHelper.SniffMatchesMime(bytes.AsSpan(0, Math.Min(12, bytes.Length)), mime))
                {
                    await AlertAsync("chat.file", "chat.file_mismatch").ConfigureAwait(true);
                    continue;
                }

                await AppendPreparedAttachmentAsync(GroupAttachmentKind.Photo, bytes, mime, pick.FileName)
                    .ConfigureAwait(true);
            }
        }
        catch (Exception ex)
        {
            await UiAlertAsync(LocalizationUtils.GetStringByKey("chat.file"), ex.Message).ConfigureAwait(true);
        }
    }

    private async void OnAttachCameraClicked(object? sender, EventArgs e)
    {
        var photoLabel = LocalizationUtils.GetStringByKey("preview.photo");
        var videoLabel = LocalizationUtils.GetStringByKey("chat.video");
        var choice = await MainThread.InvokeOnMainThreadAsync(() =>
            DisplayActionSheetAsync(
                LocalizationUtils.GetStringByKey("chat.camera"),
                LocalizationUtils.GetStringByKey("cancel"),
                null,
                photoLabel,
                videoLabel)).ConfigureAwait(true);
        if (string.IsNullOrEmpty(choice) || choice == LocalizationUtils.GetStringByKey("cancel"))
            return;

        try
        {
            if (choice == photoLabel)
                await CapturePhotoAsync().ConfigureAwait(true);
            else if (choice == videoLabel)
                await CaptureVideoAsync().ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            await UiAlertAsync(LocalizationUtils.GetStringByKey("chat.camera"), ex.Message).ConfigureAwait(true);
        }
    }

    private async Task CapturePhotoAsync()
    {
        if (!MediaPicker.Default.IsCaptureSupported)
        {
            await AlertAsync("chat.camera", "chat.camera_unsupported").ConfigureAwait(true);
            return;
        }

        var cam = await Permissions.RequestAsync<Permissions.Camera>().ConfigureAwait(true);
        if (cam != PermissionStatus.Granted)
        {
            await AlertAsync("chat.camera", "chat.camera_perm").ConfigureAwait(true);
            return;
        }

        var photo = await MediaPicker.Default.CapturePhotoAsync().ConfigureAwait(true);
        if (photo == null)
            return;

        await using var stream = await photo.OpenReadAsync().ConfigureAwait(true);
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms).ConfigureAwait(true);
        var bytes = CameraHelper.Normalize(ms.ToArray());
        var name = string.IsNullOrWhiteSpace(photo.FileName) ? "camera.jpg" : photo.FileName;
        if (!ImageAttachHelper.TryGetMimeFromExtension(name, out var mime))
            mime = "image/jpeg";
        await AppendPreparedAttachmentAsync(GroupAttachmentKind.Photo, bytes, mime, name).ConfigureAwait(true);
    }

    private async Task CaptureVideoAsync()
    {
        if (!MediaPicker.Default.IsCaptureSupported)
        {
            await AlertAsync("chat.camera", "chat.camera_unsupported").ConfigureAwait(true);
            return;
        }

        var cam = await Permissions.RequestAsync<Permissions.Camera>().ConfigureAwait(true);
        if (cam != PermissionStatus.Granted)
        {
            await AlertAsync("chat.camera", "chat.camera_perm").ConfigureAwait(true);
            return;
        }

        var video = await MediaPicker.Default.CaptureVideoAsync().ConfigureAwait(true);
        if (video == null)
            return;

        var bytes = await ReadPickBytesAsync(video).ConfigureAwait(true);
        var name = string.IsNullOrWhiteSpace(video.FileName) ? "camera.mp4" : video.FileName;
        if (!TryGetVideoMime(name, out var mime))
            mime = "video/mp4";
        await AppendPreparedAttachmentAsync(GroupAttachmentKind.Video, bytes, mime, name).ConfigureAwait(true);
    }

    private async void OnAttachVideoOrDocClicked(object? sender, EventArgs e)
    {
        try
        {
            var picks = await PickFilesAsync(new PickOptions
            {
                PickerTitle = LocalizationUtils.GetStringByKey("chat.doc_picker"),
                FileTypes = VideoAndDocTypes
            }).ConfigureAwait(true);

            foreach (var pick in picks)
            {
                if (!TryGetVideoOrDocMime(pick.FileName, out var mime))
                {
                    await AlertAsync("chat.file", "chat.only_docs_video").ConfigureAwait(true);
                    continue;
                }

                var bytes = await ReadPickBytesAsync(pick).ConfigureAwait(true);
                if (bytes.Length == 0)
                {
                    await AlertAsync("chat.file", "chat.file_empty").ConfigureAwait(true);
                    continue;
                }

                var kind = Video144pTranscoder.IsVideoMime(mime)
                    ? GroupAttachmentKind.Video
                    : GroupAttachmentKind.OtherBinary;
                await AppendPreparedAttachmentAsync(kind, bytes, mime, pick.FileName).ConfigureAwait(true);
            }
        }
        catch (Exception ex)
        {
            await UiAlertAsync(LocalizationUtils.GetStringByKey("chat.file"), ex.Message).ConfigureAwait(true);
        }
    }

    private async Task AppendPreparedAttachmentAsync(
        GroupAttachmentKind kind,
        byte[] bytes,
        string mime,
        string fileName)
    {
        var prepared = await GroupAttachmentPrepare.PrepareAsync(
            _compressOffer,
            _groupId,
            kind,
            bytes,
            mime,
            fileName,
            PickCompressModeAsync,
            _videoEncoder,
            _voiceEncoder).ConfigureAwait(true);

        if (prepared.Cancelled)
            return;
        if (!prepared.Ok || prepared.Bytes == null)
        {
            var body = LocalizationUtils.GetStringByKey(prepared.ErrorKey ?? "groups.attach.disabled");
            if (!string.IsNullOrWhiteSpace(prepared.ErrorDetail))
                body = body + Environment.NewLine + prepared.ErrorDetail;
            await UiAlertAsync(
                LocalizationUtils.GetStringByKey("chat.file"),
                body).ConfigureAwait(true);
            return;
        }

        var nick = _auth.CurrentUser?.Nickname ?? "Me";
        await AppendAndReloadAsync(new GroupLocalMessage
        {
            Kind = GroupLocalMessage.FromAttachmentKind(kind),
            SenderDisplayName = nick,
            SenderNetworkId = _auth.CurrentUser?.NetworkIdShort,
            FileName = prepared.FileName,
            MimeType = prepared.MimeType,
            Bytes = prepared.Bytes,
            IsOutgoing = true
        }).ConfigureAwait(true);
    }

    private Task<GroupMediaCompressMode?> PickCompressModeAsync(GroupMediaCompressPickerRequest request) =>
        GroupCompressModeDialog.ShowAsync(this, request);

    private Task UiAlertAsync(string title, string body) =>
        MainThread.InvokeOnMainThreadAsync(() =>
            DisplayAlertAsync(title, body, LocalizationUtils.GetStringByKey("ok")));

    private async Task OpenLocalAttachmentAsync(GroupLocalMessage message)
    {
        if (message.Kind == GroupLocalMessageKind.Text || message.Bytes == null || message.Bytes.Length == 0)
            return;

        try
        {
            if (message.Kind == GroupLocalMessageKind.Voice)
            {
                await VoiceMessagePlayer.PlayAsync(message.Bytes, null).ConfigureAwait(true);
                return;
            }

            var ext = Path.GetExtension(message.FileName ?? "");
            if (string.IsNullOrWhiteSpace(ext))
            {
                ext = message.Kind switch
                {
                    GroupLocalMessageKind.Photo => ".jpg",
                    GroupLocalMessageKind.Video => ".mp4",
                    _ => ".bin"
                };
            }

            var path = Path.Combine(FileSystem.CacheDirectory,
                $"group_media_{message.MessageId:N}{ext}");
            await File.WriteAllBytesAsync(path, message.Bytes).ConfigureAwait(true);

            if (message.Kind == GroupLocalMessageKind.Photo)
            {
                await Navigation.PushAsync(new ImagePreviewPage(path, message.FileName, message.CreatedUtc))
                    .ConfigureAwait(true);
                return;
            }

            if (message.Kind == GroupLocalMessageKind.Video)
            {
                await Navigation.PushAsync(new VideoPreviewPage(path, message.FileName, message.CreatedUtc))
                    .ConfigureAwait(true);
                return;
            }

            await Launcher.Default.OpenAsync(new OpenFileRequest(message.FileName ?? "file", new ReadOnlyFile(path)))
                .ConfigureAwait(true);
        }
        catch (Exception ex)
        {
            await UiAlertAsync(
                LocalizationUtils.GetStringByKey("chat.file"),
                LocalizationUtils.GetStringByKey("groups.attach.open_fail") + " " + ex.Message).ConfigureAwait(true);
        }
    }

    private Task AlertAsync(string titleKey, string bodyKey) =>
        UiAlertAsync(
            LocalizationUtils.GetStringByKey(titleKey),
            LocalizationUtils.GetStringByKey(bodyKey));

    private static async Task<IReadOnlyList<FileResult>> PickFilesAsync(PickOptions options)
    {
        try
        {
            var many = await MainThread.InvokeOnMainThreadAsync(() =>
                FilePicker.Default.PickMultipleAsync(options)).ConfigureAwait(true);
            if (many != null)
                return many.Where(p => p != null).Select(p => p!).ToList();
        }
        catch (Exception)
        {
            // Some platforms only support a single pick.
        }

        var one = await MainThread.InvokeOnMainThreadAsync(() =>
            FilePicker.Default.PickAsync(options)).ConfigureAwait(true);
        return one == null ? [] : [one];
    }

    private static async Task<byte[]> ReadPickBytesAsync(FileResult pick)
    {
        await using var stream = await pick.OpenReadAsync().ConfigureAwait(true);
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms).ConfigureAwait(true);
        return ms.ToArray();
    }

    private static bool TryGetVideoOrDocMime(string fileName, out string mime)
    {
        if (DocumentAttachHelper.TryGetMimeFromExtension(fileName, out mime))
            return true;
        return TryGetVideoMime(fileName, out mime);
    }

    private static bool TryGetVideoMime(string fileName, out string mime)
    {
        mime = Path.GetExtension(fileName).ToLowerInvariant() switch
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
}
