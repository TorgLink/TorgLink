using System;
using System.Threading;
using System.Threading.Tasks;

namespace TorgLink.Groups;

/// <summary>
/// Stub compress-offer gate for Groups UI. Uses <see cref="IGroupService.GetAttachmentPolicyAsync"/>.
/// Encoder pipeline is out of scope; parameters for compress-to-fit are auto (target = max bytes).
/// </summary>
public sealed class StubGroupAttachmentCompressOffer(IGroupService groups) : IGroupAttachmentCompressOffer
{
    private readonly IGroupService _groups = groups ?? throw new ArgumentNullException(nameof(groups));

    public async Task<GroupAttachmentCompressOffer> EvaluateAsync(
        Guid groupId,
        GroupAttachmentKind kind,
        int payloadBytes,
        CancellationToken ct = default)
    {
        if (payloadBytes < 0)
            throw new ArgumentOutOfRangeException(nameof(payloadBytes));

        var policy = await _groups.GetAttachmentPolicyAsync(groupId, ct).ConfigureAwait(false);
        var (allowed, maxBytes) = Resolve(policy, kind);

        if (!allowed)
        {
            return new GroupAttachmentCompressOffer
            {
                Decision = GroupAttachmentSendDecision.TypeDisabled,
                Kind = kind,
                PayloadBytes = payloadBytes,
                MaxBytes = maxBytes,
                Reason = "Attachment type is disabled by group policy."
            };
        }

        if (payloadBytes <= maxBytes)
        {
            return new GroupAttachmentCompressOffer
            {
                Decision = GroupAttachmentSendDecision.Allowed,
                Kind = kind,
                PayloadBytes = payloadBytes,
                MaxBytes = maxBytes
            };
        }

        return new GroupAttachmentCompressOffer
        {
            Decision = GroupAttachmentSendDecision.OfferAutoCompress,
            Kind = kind,
            PayloadBytes = payloadBytes,
            MaxBytes = maxBytes,
            AutoTargetBytes = maxBytes,
            Reason =
                "Payload exceeds group max size; offer compress-to-fit with automatically chosen parameters."
        };
    }

    private static (bool Allowed, int MaxBytes) Resolve(GroupAttachmentPolicy policy, GroupAttachmentKind kind) =>
        kind switch
        {
            GroupAttachmentKind.Photo => (policy.AllowPhoto, policy.MaxPhotoBytes),
            GroupAttachmentKind.Video => (policy.AllowVideo, policy.MaxVideoBytes),
            GroupAttachmentKind.Voice => (policy.AllowVoice, policy.MaxVoiceBytes),
            GroupAttachmentKind.OtherBinary => (policy.AllowOtherBinary, policy.MaxOtherBinaryBytes),
            _ => (false, 0)
        };
}
