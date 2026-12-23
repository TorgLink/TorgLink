using System;
using System.Threading;
using System.Threading.Tasks;

namespace TorgLink.Groups;

/// <summary>
/// TRL-97: evaluate attach against current group policy; offer auto compress-to-fit when over max.
/// </summary>
public interface IGroupAttachmentCompressOffer
{
    /// <summary>
    /// Loads policy via <see cref="IGroupService.GetAttachmentPolicyAsync"/> and decides allow / refuse / offer.
    /// </summary>
    Task<GroupAttachmentCompressOffer> EvaluateAsync(
        Guid groupId,
        GroupAttachmentKind kind,
        int payloadBytes,
        CancellationToken ct = default);
}
