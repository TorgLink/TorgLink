using System;
using System.Threading;
using System.Threading.Tasks;

namespace TorgLink.Groups;

/// <summary>
/// TRL-97 hook: read group AttachmentPolicy via <see cref="IGroupService"/> and
/// build a compress-to-fit offer with automatic quality.
/// Wire from group chat attach flows (WinForms / MAUI / Web) before send.
/// </summary>
public static class GroupAttachCompressToFit
{
    public const int MinJpegQuality = 28;
    public const int MaxJpegQuality = 90;

    /// <summary>
    /// Returns null when the file already fits and the type is allowed (no dialog).
    /// Returns an offer when compression is needed, or when the type is blocked
    /// (UI should refuse without a compress dialog).
    /// </summary>
    public static async Task<GroupAttachCompressOffer?> TryCreateOfferAsync(
        IGroupService groups,
        Guid groupId,
        string? mime,
        int sourceBytes,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(groups);
        if (sourceBytes < 0)
            throw new ArgumentOutOfRangeException(nameof(sourceBytes));

        var policy = await groups.GetAttachmentPolicyAsync(groupId, ct).ConfigureAwait(false)
                     ?? new GroupAttachmentPolicy();

        ResolveLimit(policy, mime, out var maxBytes, out var allowed);
        var needs = allowed && sourceBytes > maxBytes;
        if (allowed && !needs)
            return null;

        return new GroupAttachCompressOffer
        {
            GroupId = groupId,
            Mime = mime ?? "",
            SourceBytes = sourceBytes,
            MaxBytes = maxBytes,
            TypeAllowed = allowed,
            NeedsCompression = needs,
            SuggestedJpegQuality = SuggestJpegQuality(sourceBytes, maxBytes)
        };
    }

    public static int SuggestJpegQuality(int sourceBytes, int maxBytes)
    {
        if (maxBytes <= 0)
            return MinJpegQuality;
        if (sourceBytes <= maxBytes)
            return MaxJpegQuality;

        var ratio = (double)maxBytes / Math.Max(1, sourceBytes);
        var q = (int)Math.Round(MinJpegQuality + (MaxJpegQuality - MinJpegQuality) * Math.Clamp(ratio, 0.05, 1.0));
        return Math.Clamp(q, MinJpegQuality, MaxJpegQuality);
    }

    private static void ResolveLimit(GroupAttachmentPolicy policy, string? mime, out int maxBytes, out bool allowed)
    {
        var m = mime ?? "";
        if (m.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
        {
            maxBytes = policy.MaxPhotoBytes;
            allowed = policy.AllowPhoto;
            return;
        }

        if (m.StartsWith("video/", StringComparison.OrdinalIgnoreCase))
        {
            maxBytes = policy.MaxVideoBytes;
            allowed = policy.AllowVideo;
            return;
        }

        if (m.StartsWith("audio/", StringComparison.OrdinalIgnoreCase))
        {
            maxBytes = policy.MaxVoiceBytes;
            allowed = policy.AllowVoice;
            return;
        }

        maxBytes = policy.MaxOtherBinaryBytes;
        allowed = policy.AllowOtherBinary;
    }
}
