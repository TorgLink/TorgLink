using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace TorgLink.Groups;

/// <summary>
/// Thin UI-facing facade for Groups v1. Stub today; TODO bind to Actual State / CR / network later.
/// Do not invent a second Actual State database behind this interface.
/// </summary>
public interface IGroupService
{
    /// <summary>
    /// Optional UI hint for the local NetworkId/display name. SQLite-backed impl uses AuthService.
    /// </summary>
    void SetLocalIdentity(string networkId, string displayName);

    Task<IReadOnlyList<GroupSummary>> ListMyGroupsAsync(CancellationToken ct = default);

    Task<GroupSummary> CreateGroupAsync(CreateGroupRequest request, CancellationToken ct = default);

    /// <summary>Submit join request → Pending UX (no full roster until approved).</summary>
    Task<GroupSummary> RequestJoinAsync(JoinGroupRequest request, CancellationToken ct = default);

    Task<GroupSummary?> GetGroupAsync(Guid groupId, CancellationToken ct = default);

    /// <summary>
    /// Roster for Active/Banned members. Pending/Rejected callers must not receive full roster.
    /// Owner/Admins lists exclude bots as Owner/Admin.
    /// </summary>
    Task<IReadOnlyList<GroupMemberView>> GetVisibleMembersAsync(Guid groupId, CancellationToken ct = default);

    Task<GroupAttachmentPolicy> GetAttachmentPolicyAsync(Guid groupId, CancellationToken ct = default);

    /// <summary>Owner-only; one SetAttachmentPolicy CR packet.</summary>
    Task SetAttachmentPolicyAsync(SetAttachmentPolicyRequest request, CancellationToken ct = default);

    Task BanMemberAsync(BanMemberRequest request, CancellationToken ct = default);

    Task UnbanMemberAsync(UnbanMemberRequest request, CancellationToken ct = default);

    /// <summary>Whether current user may open 1:1 with this member (Owner/Admin; banned may escalate).</summary>
    bool CanOpenDirectChat(GroupMemberView member, GroupMemberStatus myStatus);

    /// <summary>Local stub feed for Active members (process-lifetime; not GroupSession MSG).</summary>
    Task<IReadOnlyList<GroupLocalMessage>> ListLocalMessagesAsync(Guid groupId, CancellationToken ct = default);

    /// <summary>Append a local stub chat row (text or media) after policy checks in the UI.</summary>
    Task AppendLocalMessageAsync(Guid groupId, GroupLocalMessage message, CancellationToken ct = default);
}
