using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using NAudio.Wave;
using ShortP2P.Client.ChatMedia;
using ShortP2P.Discovery;
using TorgLink.Groups;
using TorgLink.Localization;
using Timer = System.Windows.Forms.Timer;

namespace TorgLink.WinForms;

public sealed partial class GroupChatForm
{
    private const int MaxVoiceRecordSeconds = 60;

    private readonly object _voiceCapLock = new();
    private DateTime _voiceRecordStartUtc;
    private Timer? _voiceRecordTimer;
    private WaveInEvent? _voiceWaveIn;
    private MemoryStream? _voiceWaveMs;
    private WaveFileWriter? _voiceWaveWriter;
    private readonly IGroupMediaVideoEncoder _videoEncoder = new WinFormsGroupMediaVideoEncoder();
    private readonly IGroupMediaVoiceEncoder _voiceEncoder = new WinFormsGroupMediaVoiceEncoder();

    private async Task OnAttachImageAsync()
    {
        using var dlg = new OpenFileDialog
        {
            Title = LocalizationUtils.GetStringByKey("chat.image_picker"),
            Filter = "Images|*.jpg;*.jpeg;*.png;*.gif|All|*.*",
            CheckFileExists = true,
            Multiselect = true
        };
        if (dlg.ShowDialog(this) != DialogResult.OK)
            return;

        foreach (var path in dlg.FileNames)
        {
            if (!ImageAttachHelper.TryGetMimeFromExtension(path, out var mime))
            {
                MessageBox.Show(this, LocalizationUtils.GetStringByKey("chat.only_images"),
                    LocalizationUtils.GetStringByKey("chat.file"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                continue;
            }

            var bytes = await ReadFileBytesAsync(path).ConfigureAwait(true);
            if (bytes.Length < 12 ||
                !ImageAttachHelper.SniffMatchesMime(bytes.AsSpan(0, Math.Min(12, bytes.Length)), mime))
            {
                MessageBox.Show(this, LocalizationUtils.GetStringByKey("chat.file_mismatch"),
                    LocalizationUtils.GetStringByKey("chat.file"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                continue;
            }

            await AppendPreparedAsync(GroupAttachmentKind.Photo, bytes, mime, Path.GetFileName(path))
                .ConfigureAwait(true);
        }
    }

    private async Task OnAttachVideoAsync()
    {
        using var dlg = new OpenFileDialog
        {
            Title = LocalizationUtils.GetStringByKey("chat.video"),
            Filter = "Video|*.mp4;*.mov;*.avi;*.wmv;*.webm;*.ogv|All|*.*",
            CheckFileExists = true,
            Multiselect = true
        };
        if (dlg.ShowDialog(this) != DialogResult.OK)
            return;

        foreach (var path in dlg.FileNames)
        {
            if (!TryGetVideoMime(path, out var mime))
            {
                MessageBox.Show(this, LocalizationUtils.GetStringByKey("chat.only_docs_video"),
                    LocalizationUtils.GetStringByKey("chat.file"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                continue;
            }

            var bytes = await ReadFileBytesAsync(path).ConfigureAwait(true);
            if (bytes.Length == 0)
            {
                MessageBox.Show(this, LocalizationUtils.GetStringByKey("chat.file_empty"),
                    LocalizationUtils.GetStringByKey("chat.file"),
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                continue;
            }

            await AppendPreparedAsync(GroupAttachmentKind.Video, bytes, mime, Path.GetFileName(path))
                .ConfigureAwait(true);
        }
    }

    private void OnAttachVoice()
    {
        if (_voiceWaveIn != null)
        {
            try
            {
                _voiceWaveIn.StopRecording();
            }
            catch
            {
                CleanupVoiceRecordingHardware();
                ResetVoiceButton();
            }

            return;
        }

        try
        {
            _voiceWaveMs = new MemoryStream();
            var wf = new WaveFormat(16000, 16, 1);
            _voiceWaveWriter = new WaveFileWriter(_voiceWaveMs, wf);
            _voiceWaveIn = new WaveInEvent { WaveFormat = wf, BufferMilliseconds = 100 };
            _voiceWaveIn.DataAvailable += VoiceWaveInOnDataAvailable;
            _voiceWaveIn.RecordingStopped += VoiceWaveInOnRecordingStopped;
            _voiceRecordStartUtc = DateTime.UtcNow;
            _voiceWaveIn.StartRecording();
            _voice.BackColor = Color.MistyRose;
            _voice.Text = "■";
            _voiceRecordTimer?.Dispose();
            _voiceRecordTimer = new Timer { Interval = 400 };
            _voiceRecordTimer.Tick += (_, _) =>
            {
                if (_voiceWaveIn == null)
                    return;
                if ((DateTime.UtcNow - _voiceRecordStartUtc).TotalSeconds >= MaxVoiceRecordSeconds)
                {
                    try
                    {
                        _voiceWaveIn.StopRecording();
                    }
                    catch
                    {
                        // ignore
                    }
                }
            };
            _voiceRecordTimer.Start();
        }
        catch (Exception ex)
        {
            CleanupVoiceRecordingHardware();
            ResetVoiceButton();
            MessageBox.Show(this, ex.Message, LocalizationUtils.GetStringByKey("chat.voice"),
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void VoiceWaveInOnDataAvailable(object? sender, WaveInEventArgs e)
    {
        if (e.BytesRecorded <= 0)
            return;
        lock (_voiceCapLock)
        {
            try
            {
                _voiceWaveWriter?.Write(e.Buffer, 0, e.BytesRecorded);
            }
            catch
            {
                // disposed
            }
        }
    }

    private void VoiceWaveInOnRecordingStopped(object? sender, StoppedEventArgs e)
    {
        byte[] wav;
        lock (_voiceCapLock)
        {
            try
            {
                _voiceWaveWriter?.Dispose();
            }
            catch
            {
                // ignore
            }

            _voiceWaveWriter = null;
            try
            {
                wav = _voiceWaveMs?.ToArray() ?? [];
            }
            catch
            {
                wav = [];
            }

            try
            {
                _voiceWaveMs?.Dispose();
            }
            catch
            {
                // ignore
            }

            _voiceWaveMs = null;
        }

        try
        {
            _voiceWaveIn?.Dispose();
        }
        catch
        {
            // ignore
        }

        _voiceWaveIn = null;

        if (!IsHandleCreated)
            return;

        BeginInvoke(new Action(async () =>
        {
            ResetVoiceButton();
            try
            {
                _voiceRecordTimer?.Stop();
                _voiceRecordTimer?.Dispose();
            }
            catch
            {
                // ignore
            }

            _voiceRecordTimer = null;

            if (e.Exception != null)
            {
                MessageBox.Show(this, e.Exception.Message, LocalizationUtils.GetStringByKey("chat.voice"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (wav.Length < 200)
                return;

            UseWaitCursor = true;
            try
            {
                var bitrate = TrafficQualityModeExtensions.NormalVoiceBitrate;
                var (ok, ogg, err) = await VoiceRecordHelper
                    .EncodeWavPcmToOggOpusAsync(wav, bitrate)
                    .ConfigureAwait(true);
                if (!ok || ogg == null)
                {
                    MessageBox.Show(this, err ?? LocalizationUtils.GetStringByKey("chat.voice_file_fail"),
                        LocalizationUtils.GetStringByKey("chat.voice"),
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                await AppendPreparedAsync(
                        GroupAttachmentKind.Voice,
                        ogg,
                        VoiceRecordHelper.VoiceMessageMime,
                        VoiceRecordHelper.VoiceFileName)
                    .ConfigureAwait(true);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, LocalizationUtils.GetStringByKey("chat.voice"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                UseWaitCursor = false;
            }
        }));
    }

    private void CleanupVoiceRecordingHardware()
    {
        try
        {
            _voiceRecordTimer?.Stop();
            _voiceRecordTimer?.Dispose();
        }
        catch
        {
            // ignore
        }

        _voiceRecordTimer = null;
        try
        {
            _voiceWaveIn?.Dispose();
        }
        catch
        {
            // ignore
        }

        _voiceWaveIn = null;
        lock (_voiceCapLock)
        {
            try
            {
                _voiceWaveWriter?.Dispose();
            }
            catch
            {
                // ignore
            }

            _voiceWaveWriter = null;
            try
            {
                _voiceWaveMs?.Dispose();
            }
            catch
            {
                // ignore
            }

            _voiceWaveMs = null;
        }
    }

    private void ResetVoiceButton()
    {
        _voice.BackColor = SystemColors.Control;
        _voice.Text = LocalizationUtils.GetStringByKey("groups.policy.voice");
    }

    private async Task AppendPreparedAsync(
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
            MessageBox.Show(this, body, LocalizationUtils.GetStringByKey("chat.file"),
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var nick = _auth.CurrentUser?.Nickname ?? "Me";
        await _groups.AppendLocalMessageAsync(_groupId, new GroupLocalMessage
        {
            Kind = GroupLocalMessage.FromAttachmentKind(kind),
            SenderDisplayName = nick,
            SenderNetworkId = _auth.CurrentUser?.NetworkIdShort,
            FileName = prepared.FileName,
            MimeType = prepared.MimeType,
            Bytes = prepared.Bytes,
            IsOutgoing = true
        }).ConfigureAwait(true);
        ReloadMessages();
    }

    private Task<GroupMediaCompressMode?> PickCompressModeAsync(GroupMediaCompressPickerRequest request) =>
        GroupCompressModeDialog.ShowAsync(this, request);

    private void OpenSelectedAttachment()
    {
        var i = _list.SelectedIndex;
        if (i < 0 || i >= _messages.Count)
            return;
        var message = _messages[i];
        if (message.CanRetrySend)
        {
            _groups.RetryFailedLocalMessageAsync(_groupId, message.MessageId).GetAwaiter().GetResult();
            ReloadMessages();
            return;
        }

        if (message.Kind == GroupLocalMessageKind.Text || message.Bytes == null || message.Bytes.Length == 0)
            return;

        try
        {
            var ext = Path.GetExtension(message.FileName ?? "");
            if (string.IsNullOrWhiteSpace(ext))
            {
                ext = message.Kind switch
                {
                    GroupLocalMessageKind.Photo => ".jpg",
                    GroupLocalMessageKind.Video => ".mp4",
                    GroupLocalMessageKind.Voice => ".ogg",
                    _ => ".bin"
                };
            }

            var path = Path.Combine(Path.GetTempPath(), $"torglink_group_{message.MessageId:N}{ext}");
            File.WriteAllBytes(path, message.Bytes);
            Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this,
                LocalizationUtils.GetStringByKey("groups.attach.open_fail") + " " + ex.Message,
                LocalizationUtils.GetStringByKey("chat.file"),
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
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

    private static Task<byte[]> ReadFileBytesAsync(string path) =>
        Task.Run(() => File.ReadAllBytes(path));
}
