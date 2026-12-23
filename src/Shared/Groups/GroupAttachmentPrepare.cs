using System;
using System.Threading;
using System.Threading.Tasks;
using ShortP2P.Client.ChatMedia;

namespace TorgLink.Groups;

/// <summary>
/// Shared local attach gate for group chat stubs: policy evaluate → optional compress mode picker + encode.
/// Does not send on the network (GroupSession comes later).
/// </summary>
public static class GroupAttachmentPrepare
{
    public static async Task<GroupAttachmentPrepareResult> PrepareAsync(
        IGroupAttachmentCompressOffer compressOffer,
        Guid groupId,
        GroupAttachmentKind kind,
        byte[] bytes,
        string mimeType,
        string fileName,
        Func<GroupMediaCompressPickerRequest, Task<GroupMediaCompressMode?>> pickCompressModeAsync,
        IGroupMediaVideoEncoder? videoEncoder = null,
        IGroupMediaVoiceEncoder? voiceEncoder = null,
        CancellationToken ct = default)
    {
        if (compressOffer == null)
            throw new ArgumentNullException(nameof(compressOffer));
        if (bytes == null)
            throw new ArgumentNullException(nameof(bytes));
        if (pickCompressModeAsync == null)
            throw new ArgumentNullException(nameof(pickCompressModeAsync));

        // Preserve caller sync context before UI picker (WinUI ContentDialog requires UI thread).
        var offer = await compressOffer.EvaluateAsync(groupId, kind, bytes.Length, ct).ConfigureAwait(true);
        switch (offer.Decision)
        {
            case GroupAttachmentSendDecision.TypeDisabled:
                return GroupAttachmentPrepareResult.Fail("groups.attach.disabled", offer.Reason);

            case GroupAttachmentSendDecision.Allowed:
                return GroupAttachmentPrepareResult.Success(bytes, mimeType, fileName);

            case GroupAttachmentSendDecision.OfferAutoCompress:
            {
                var target = offer.AutoTargetBytes ?? offer.MaxBytes;
                var duration = GroupMediaDuration.TryGet(bytes, mimeType, fileName);
                var modes = GroupMediaCompressModeCatalog.BuildFittingModes(
                    kind,
                    bytes.Length,
                    target,
                    duration?.TotalSeconds);

                if (modes.Count == 0)
                    return GroupAttachmentPrepareResult.Fail("groups.attach.no_compress_mode", offer.Reason);

                var sizeSummary = string.Format(
                    System.Globalization.CultureInfo.CurrentCulture,
                    "{0} → {1}",
                    GroupAttachmentPolicyInfoFormatter.FormatSize(bytes.Length),
                    GroupAttachmentPolicyInfoFormatter.FormatSize(target));

                var request = new GroupMediaCompressPickerRequest
                {
                    Kind = kind,
                    SourceBytes = bytes.Length,
                    MaxBytes = target,
                    SizeSummary = sizeSummary,
                    Modes = modes,
                    DurationSeconds = duration?.TotalSeconds
                };

                var selected = await pickCompressModeAsync(request).ConfigureAwait(true);
                if (selected == null)
                    return GroupAttachmentPrepareResult.Cancel();

                if (kind == GroupAttachmentKind.Photo)
                    return EncodePhoto(bytes, fileName, selected);

                if (kind == GroupAttachmentKind.Video)
                    return await EncodeWithAsync(
                        bytes, mimeType, fileName, selected, target, videoEncoder, ct).ConfigureAwait(true);

                if (kind == GroupAttachmentKind.Voice)
                    return await EncodeWithAsync(
                        bytes, mimeType, fileName, selected, target, voiceEncoder, ct).ConfigureAwait(true);

                if (bytes.Length > target)
                    return GroupAttachmentPrepareResult.Fail("chat.compress_fail", offer.Reason);
                return GroupAttachmentPrepareResult.Success(bytes, mimeType, fileName);
            }

            default:
                return GroupAttachmentPrepareResult.Fail("groups.attach.disabled", offer.Reason);
        }
    }

    private static GroupAttachmentPrepareResult EncodePhoto(
        byte[] bytes,
        string fileName,
        GroupMediaCompressMode mode)
    {
        var budget = Math.Max(4096, Math.Min(mode.TargetMaxBytes, mode.EstimatedBytes));
        if (!ImageAttachmentCompressor.TryCompressToMaxBytes(bytes, budget, out var compressed, out var err))
            return GroupAttachmentPrepareResult.Fail("chat.compress_fail", err);
        var outName = System.IO.Path.ChangeExtension(fileName, ".jpg") ?? "photo.jpg";
        return GroupAttachmentPrepareResult.Success(
            compressed,
            ImageAttachmentCompressor.SuggestMimeAfterCompression(),
            outName);
    }

    private static async Task<GroupAttachmentPrepareResult> EncodeWithAsync(
        byte[] bytes,
        string mimeType,
        string fileName,
        GroupMediaCompressMode mode,
        int maxBytes,
        IGroupMediaVideoEncoder? videoEncoder,
        CancellationToken ct)
    {
        if (videoEncoder == null)
            return GroupAttachmentPrepareResult.Fail("chat.video_transcode_fail", mode.QualityLabel);

        return await EncodeResultAsync(
            () => videoEncoder.EncodeAsync(bytes, fileName, mimeType, mode, ct),
            maxBytes,
            "chat.video_transcode_fail",
            mode.QualityLabel,
            "video/mp4",
            System.IO.Path.ChangeExtension(fileName, ".mp4") ?? "video.mp4").ConfigureAwait(false);
    }

    private static async Task<GroupAttachmentPrepareResult> EncodeWithAsync(
        byte[] bytes,
        string mimeType,
        string fileName,
        GroupMediaCompressMode mode,
        int maxBytes,
        IGroupMediaVoiceEncoder? voiceEncoder,
        CancellationToken ct)
    {
        if (voiceEncoder == null)
            return GroupAttachmentPrepareResult.Fail("chat.compress_fail", mode.QualityLabel);

        return await EncodeResultAsync(
            () => voiceEncoder.EncodeAsync(bytes, fileName, mimeType, mode, ct),
            maxBytes,
            "chat.compress_fail",
            mode.QualityLabel,
            "audio/ogg",
            System.IO.Path.ChangeExtension(fileName, ".ogg") ?? "voice.ogg").ConfigureAwait(false);
    }

    private static async Task<GroupAttachmentPrepareResult> EncodeResultAsync(
        Func<Task<GroupMediaEncodeResult>> encode,
        int maxBytes,
        string failKey,
        string failDetail,
        string defaultMime,
        string defaultFileName)
    {
        GroupMediaEncodeResult encoded;
        try
        {
            encoded = await encode().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            return GroupAttachmentPrepareResult.Fail("chat.compress_fail", ex.Message);
        }

        if (!encoded.Ok || encoded.Bytes == null)
            return GroupAttachmentPrepareResult.Fail(failKey, encoded.Error ?? failDetail);

        if (encoded.Bytes.Length > maxBytes)
            return GroupAttachmentPrepareResult.Fail("chat.size_still", null);

        return GroupAttachmentPrepareResult.Success(
            encoded.Bytes,
            encoded.MimeType ?? defaultMime,
            encoded.FileName ?? defaultFileName);
    }
}
