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

    /// <summary>Raised when local messages for a group change (append / delivery status).</summary>
    event Action<Guid>? LocalMessagesChanged;

    /// <summary>Raised when sync status for a group may have changed (outbox / message delivery).</summary>
    event Action<Guid>? SyncStatusChanged;

    /// <summary>
    /// User-facing sync hint: Syncing while create/CR or outgoing messages are not fully deposited;
    /// Working when local outbox and outgoing delivery are clear.
    /// </summary>
    Task<GroupSyncUiStatus> GetSyncStatusAsync(Guid groupId, CancellationToken ct = default);

    /// <summary>Durable local feed for Active members (SQLite-backed).</summary>
    Task<IReadOnlyList<GroupLocalMessage>> ListLocalMessagesAsync(Guid groupId, CancellationToken ct = default);

    /// <summary>
    /// Append a chat row after policy checks in the UI.
    /// Outgoing rows start as Pending and are retried by the send worker.
    /// </summary>
    Task AppendLocalMessageAsync(Guid groupId, GroupLocalMessage message, CancellationToken ct = default);

    /// <summary>Reset a failed outgoing message to Pending and schedule an immediate retry.</summary>
    Task RetryFailedLocalMessageAsync(Guid groupId, Guid messageId, CancellationToken ct = default);
}
