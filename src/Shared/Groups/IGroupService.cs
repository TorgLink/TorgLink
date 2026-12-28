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

    /// <summary>
    /// Owner/Active Admin invites known contacts. One GroupInvite frame + AddMember CR per target.
    /// Idempotent by (GroupId, TargetNetworkId).
    /// </summary>
    Task InviteMembersAsync(InviteMembersRequest request, CancellationToken ct = default);

    /// <summary>Persist a validated incoming GroupInvite as IncomingInvite (no group secrets).</summary>
    Task<GroupSummary> RecordIncomingGroupInviteAsync(
        Guid groupId,
        string inviterNetworkId,
        string? inviterDisplayName,
        CancellationToken ct = default);

    /// <summary>Accept incoming invite → PendingJoin (no read/write until quorum/Active).</summary>
    Task<GroupSummary> AcceptGroupInviteAsync(Guid groupId, CancellationToken ct = default);

    /// <summary>Decline incoming invite locally (no RejectMember CR).</summary>
    Task DeclineGroupInviteAsync(Guid groupId, CancellationToken ct = default);

    /// <summary>
    /// Owner/Active Admin starts ApproveMember CR + server quorum (TRL-102).
    /// When eligible N=0, applies Active immediately.
    /// </summary>
    Task<GroupSummary> ApproveJoinAsync(Guid groupId, string? targetNetworkId = null,
        CancellationToken ct = default);

    /// <summary>Cast encrypted ApproveMember vote; apply locally when quorum is met.</summary>
    Task<GroupSummary> CastApproveVoteAsync(
        Guid groupId,
        Guid crId,
        string targetNetworkId,
        bool approve,
        CancellationToken ct = default);

    /// <summary>Raised when group list membership / invite cards change.</summary>
    event Action? GroupsChanged;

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

    /// <summary>Actions available to the current local user for one group message.</summary>
    Task<GroupMessageActionPermissions> GetMessageActionsAsync(
        Guid groupId,
        Guid messageId,
        CancellationToken ct = default);

    /// <summary>Edit the text/caption of the current author's own message in place.</summary>
    Task EditLocalMessageAsync(
        Guid groupId,
        Guid messageId,
        string newText,
        CancellationToken ct = default);

    /// <summary>
    /// Request deletion of a group message. A self-delete is applied immediately and broadcast;
    /// deletion of another member's message stays pending until the CR reaches quorum.
    /// </summary>
    Task RequestDeleteMessageAsync(
        Guid groupId,
        Guid messageId,
        CancellationToken ct = default);

    /// <summary>
    /// Cast this Active member's encrypted vote for a DeleteMessage quorum.
    /// The server tallies votes; the device applies the hard delete after QuorumMet.
    /// </summary>
    Task CastDeleteMessageVoteAsync(
        Guid groupId,
        Guid crId,
        bool approve,
        CancellationToken ct = default);

    /// <summary>Reset a failed outgoing message to Pending and schedule an immediate retry.</summary>
    Task RetryFailedLocalMessageAsync(Guid groupId, Guid messageId, CancellationToken ct = default);
}
