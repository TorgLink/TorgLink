using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ShortP2P.Auth;
using ShortP2P.Auth.Data;
using ShortP2P.Client.Data;
using ShortP2P.Client.Routing;
using ShortP2P.Client.Services;
using ShortP2P.Client.Services.MessengerServers;
using ShortP2P.MessengerServer.Contracts;
using ShortP2P.MessengerServer.Contracts.Dtos;

namespace TorgLink.Groups;

/// <summary>
/// SQLite-backed <see cref="IGroupService"/>. Create/List are local-first; CR delivery is async via outbox.
/// </summary>
public sealed class SqliteGroupService : IGroupService
{
    public const int MaxSendAttempts = 5;
    public static readonly TimeSpan SendRetryInterval = TimeSpan.FromSeconds(30);

    private readonly GroupRepository _repo;
    private readonly IMessengerServerRepository _servers;
    private readonly AuthService _auth;
    private readonly ChatRepository? _chats;
    private readonly IGroupInviteWireSender? _inviteSender;
    private readonly GroupQuorumClient? _quorum;

    public SqliteGroupService(
        GroupRepository repo,
        IMessengerServerRepository servers,
        AuthService auth,
        ChatRepository? chats = null,
        IGroupInviteWireSender? inviteSender = null,
        GroupQuorumClient? quorum = null)
    {
        _repo = repo ?? throw new ArgumentNullException(nameof(repo));
        _servers = servers ?? throw new ArgumentNullException(nameof(servers));
        _auth = auth ?? throw new ArgumentNullException(nameof(auth));
        _chats = chats;
        _inviteSender = inviteSender;
        _quorum = quorum;
    }

    public event Action<Guid>? LocalMessagesChanged;
    public event Action<Guid>? SyncStatusChanged;
    public event Action? GroupsChanged;

    /// <summary>No-op for call-site compatibility; identity comes from <see cref="AuthService.CurrentUser"/>.</summary>
    public void SetLocalIdentity(string networkId, string displayName)
    {
    }

    public async Task<GroupSyncUiStatus> GetSyncStatusAsync(Guid groupId, CancellationToken ct = default)
    {
        var user = RequireUser();
        var incomplete = await _repo
            .IsGroupSyncIncompleteAsync(user.Id, GroupRepository.FormatGroupId(groupId), ct)
            .ConfigureAwait(false);
        return incomplete ? GroupSyncUiStatus.Syncing : GroupSyncUiStatus.Working;
    }

    public async Task<IReadOnlyList<GroupSummary>> ListMyGroupsAsync(CancellationToken ct = default)
    {
        var user = RequireUser();
        var groups = await _repo.ListGroupsForUserAsync(user.Id, ct).ConfigureAwait(false);
        var list = new List<GroupSummary>();
        foreach (var g in groups)
        {
            var members = await _repo.ListMembersAsync(user.Id, g.GroupId, ct).ConfigureAwait(false);
            var me = members.FirstOrDefault(m =>
                string.Equals(m.NetworkId, user.NetworkIdShort, StringComparison.Ordinal));
            if (me == null || me.Status == (int)GroupMemberStatus.Left)
                continue;
            list.Add(ToSummary(g, me));
        }

        return list
            .OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task<GroupSummary> CreateGroupAsync(CreateGroupRequest request, CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));
        var name = (request.Name ?? "").Trim();
        if (name.Length == 0)
            throw new ArgumentException("Group name is required.", nameof(request));

        var user = RequireUser();
        var now = DateTime.UtcNow.Ticks;
        var groupId = Guid.NewGuid();
        var groupIdKey = GroupRepository.FormatGroupId(groupId);
        var policy = new GroupAttachmentPolicy();

        var group = new GroupEntity
        {
            GroupId = groupIdKey,
            UserId = user.Id,
            Name = name,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description!.Trim(),
            OwnerNetworkId = user.NetworkIdShort,
            AllowPhoto = policy.AllowPhoto,
            AllowVideo = policy.AllowVideo,
            AllowVoice = policy.AllowVoice,
            AllowOtherBinary = policy.AllowOtherBinary,
            MaxPhotoBytes = policy.MaxPhotoBytes,
            MaxVideoBytes = policy.MaxVideoBytes,
            MaxVoiceBytes = policy.MaxVoiceBytes,
            MaxOtherBinaryBytes = policy.MaxOtherBinaryBytes,
            CreatedUtcTicks = now,
            UpdatedUtcTicks = now
        };

        var members = new List<GroupMemberEntity>
        {
            new()
            {
                UserId = user.Id,
                GroupId = groupIdKey,
                NetworkId = user.NetworkIdShort,
                DisplayName = DisplayNameOf(user),
                Role = (int)GroupMemberRole.Owner,
                Status = (int)GroupMemberStatus.Active,
                IsBot = false
            },
            new()
            {
                UserId = user.Id,
                GroupId = groupIdKey,
                NetworkId = "admin-demo-nid",
                DisplayName = "Demo Admin",
                Role = (int)GroupMemberRole.Admin,
                Status = (int)GroupMemberStatus.Active
            },
            new()
            {
                UserId = user.Id,
                GroupId = groupIdKey,
                NetworkId = "member-demo-nid",
                DisplayName = "Demo Member",
                Role = (int)GroupMemberRole.Member,
                Status = (int)GroupMemberStatus.Active
            },
            new()
            {
                UserId = user.Id,
                GroupId = groupIdKey,
                NetworkId = "bot-demo-nid",
                DisplayName = "Demo Bot",
                Role = (int)GroupMemberRole.Member,
                Status = (int)GroupMemberStatus.Active,
                IsBot = true
            }
        };

        await _repo.UpsertGroupWithMembersAsync(group, members, ct).ConfigureAwait(false);
        await EnqueueStatePublishAsync(user, group, policy, ct).ConfigureAwait(false);

        if (_quorum != null)
        {
            try
            {
                await _quorum.UpsertAdmissionAsync(
                        groupIdKey,
                        user.NetworkIdShort,
                        GroupAdmissionStatusDto.Active,
                        "Owner",
                        ct)
                    .ConfigureAwait(false);
            }
            catch
            {
                // Local create must not fail if server admission is unreachable.
            }
        }

        return new GroupSummary
        {
            GroupId = groupId,
            Name = group.Name,
            Description = group.Description,
            OwnerNetworkId = group.OwnerNetworkId,
            MyStatus = GroupMemberStatus.Active,
            MyRole = GroupMemberRole.Owner
        };
    }

    public async Task<GroupSummary> RequestJoinAsync(JoinGroupRequest request, CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));
        var user = RequireUser();
        var groupId = request.GroupId == Guid.Empty ? Guid.NewGuid() : request.GroupId;
        var groupIdKey = GroupRepository.FormatGroupId(groupId);
        var now = DateTime.UtcNow.Ticks;

        var existing = await _repo.GetGroupAsync(user.Id, groupIdKey, ct).ConfigureAwait(false);
        if (existing == null)
        {
            existing = new GroupEntity
            {
                GroupId = groupIdKey,
                UserId = user.Id,
                Name = "Pending group",
                OwnerNetworkId = "owner-demo-nid",
                CreatedUtcTicks = now,
                UpdatedUtcTicks = now
            };
            await _repo.UpsertGroupWithMembersAsync(existing,
            [
                new GroupMemberEntity
                {
                    UserId = user.Id,
                    GroupId = groupIdKey,
                    NetworkId = "owner-demo-nid",
                    DisplayName = "Owner",
                    Role = (int)GroupMemberRole.Owner,
                    Status = (int)GroupMemberStatus.Active
                }
            ], ct).ConfigureAwait(false);
        }

        var me = await _repo.GetMemberAsync(user.Id, groupIdKey, user.NetworkIdShort, ct).ConfigureAwait(false);
        if (me == null)
        {
            me = new GroupMemberEntity
            {
                UserId = user.Id,
                GroupId = groupIdKey,
                NetworkId = user.NetworkIdShort,
                DisplayName = DisplayNameOf(user),
                Role = (int)GroupMemberRole.Member,
                Status = (int)GroupMemberStatus.PendingJoin
            };
            await _repo.UpsertMemberAsync(me, ct).ConfigureAwait(false);
        }
        else if (me.Status is (int)GroupMemberStatus.Left or (int)GroupMemberStatus.Banned)
        {
            if (me.Status != (int)GroupMemberStatus.Banned)
                me.Status = (int)GroupMemberStatus.PendingJoin;
            me.Role = (int)GroupMemberRole.Member;
            await _repo.UpsertMemberAsync(me, ct).ConfigureAwait(false);
        }

        existing.UpdatedUtcTicks = now;
        await _repo.UpdateGroupAsync(existing, ct).ConfigureAwait(false);
        return ToSummary(existing, me);
    }

    public async Task InviteMembersAsync(InviteMembersRequest request, CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));
        if (request.TargetNetworkIds == null || request.TargetNetworkIds.Count == 0)
            throw new ArgumentException("At least one target NetworkId is required.", nameof(request));

        var user = RequireUser();
        var groupIdKey = GroupRepository.FormatGroupId(request.GroupId);
        var group = await _repo.GetGroupAsync(user.Id, groupIdKey, ct).ConfigureAwait(false)
                    ?? throw new InvalidOperationException("Group not found.");
        var actor = await _repo.GetMemberAsync(user.Id, groupIdKey, user.NetworkIdShort, ct).ConfigureAwait(false);
        if (actor == null || actor.Status != (int)GroupMemberStatus.Active ||
            actor.Role is not ((int)GroupMemberRole.Owner or (int)GroupMemberRole.Admin))
            throw new InvalidOperationException("Only active owner/admin can invite members.");

        var uniqueTargets = request.TargetNetworkIds
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Trim())
            .Where(t => !string.Equals(t, user.NetworkIdShort, StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        foreach (var targetId in uniqueTargets)
        {
            if (_chats != null)
            {
                var chat = await _chats.FindChatByPeerNetworkIdAsync(user.Id, targetId).ConfigureAwait(false);
                if (chat == null || string.IsNullOrWhiteSpace(chat.PeerRsaPublicJson))
                    throw new InvalidOperationException($"Invite target {targetId} must be a known contact.");
            }

            var existing = await _repo.GetMemberAsync(user.Id, groupIdKey, targetId, ct).ConfigureAwait(false);
            if (existing != null && existing.Status == (int)GroupMemberStatus.Active)
                continue;

            // The PendingJoin placeholder is recorded only after the AddMember quorum
            // accepts this invitation (TRL-109). Sending the invite frame itself is not
            // a membership change.
            await EnqueueAddMemberAsync(user, group, targetId, ct).ConfigureAwait(false);

            if (_inviteSender != null)
            {
                var frame = GroupInviteSender.BuildFrame(
                    _auth,
                    request.GroupId,
                    CompressedNetworkId.FromShortString(targetId));
                await _inviteSender.SendAsync(frame, targetId, ct).ConfigureAwait(false);
            }
        }

        group.UpdatedUtcTicks = DateTime.UtcNow.Ticks;
        await _repo.UpdateGroupAsync(group, ct).ConfigureAwait(false);
        await TryProcessQuorumActionsAsync(ct).ConfigureAwait(false);
        RaiseGroupsChanged();
    }

    public async Task<GroupSummary> RecordIncomingGroupInviteAsync(
        Guid groupId,
        string inviterNetworkId,
        string? inviterDisplayName,
        CancellationToken ct = default)
    {
        var user = RequireUser();
        if (groupId == Guid.Empty)
            throw new ArgumentException("GroupId is required.", nameof(groupId));
        var inviter = (inviterNetworkId ?? "").Trim();
        if (inviter.Length == 0)
            throw new ArgumentException("Inviter NetworkId is required.", nameof(inviterNetworkId));

        var groupIdKey = GroupRepository.FormatGroupId(groupId);
        var now = DateTime.UtcNow.Ticks;
        var group = await _repo.GetGroupAsync(user.Id, groupIdKey, ct).ConfigureAwait(false);
        if (group == null)
        {
            group = new GroupEntity
            {
                GroupId = groupIdKey,
                UserId = user.Id,
                Name = "Group invite",
                OwnerNetworkId = inviter,
                CreatedUtcTicks = now,
                UpdatedUtcTicks = now
            };
            await _repo.UpsertGroupWithMembersAsync(group,
            [
                new GroupMemberEntity
                {
                    UserId = user.Id,
                    GroupId = groupIdKey,
                    NetworkId = inviter,
                    DisplayName = string.IsNullOrWhiteSpace(inviterDisplayName) ? inviter : inviterDisplayName!.Trim(),
                    Role = (int)GroupMemberRole.Admin,
                    Status = (int)GroupMemberStatus.Active
                },
                new GroupMemberEntity
                {
                    UserId = user.Id,
                    GroupId = groupIdKey,
                    NetworkId = user.NetworkIdShort,
                    DisplayName = DisplayNameOf(user),
                    Role = (int)GroupMemberRole.Member,
                    Status = (int)GroupMemberStatus.IncomingInvite
                }
            ], ct).ConfigureAwait(false);
        }
        else
        {
            var me = await _repo.GetMemberAsync(user.Id, groupIdKey, user.NetworkIdShort, ct).ConfigureAwait(false);
            if (me != null && me.Status == (int)GroupMemberStatus.Active)
                return ToSummary(group, me);

            if (me == null)
            {
                await _repo.UpsertMemberAsync(new GroupMemberEntity
                {
                    UserId = user.Id,
                    GroupId = groupIdKey,
                    NetworkId = user.NetworkIdShort,
                    DisplayName = DisplayNameOf(user),
                    Role = (int)GroupMemberRole.Member,
                    Status = (int)GroupMemberStatus.IncomingInvite
                }, ct).ConfigureAwait(false);
            }
            else if (me.Status is not ((int)GroupMemberStatus.IncomingInvite or (int)GroupMemberStatus.PendingJoin))
            {
                me.Status = (int)GroupMemberStatus.IncomingInvite;
                await _repo.UpsertMemberAsync(me, ct).ConfigureAwait(false);
            }

            group.UpdatedUtcTicks = now;
            await _repo.UpdateGroupAsync(group, ct).ConfigureAwait(false);
        }

        var self = await _repo.GetMemberAsync(user.Id, groupIdKey, user.NetworkIdShort, ct).ConfigureAwait(false);
        RaiseGroupsChanged();
        return ToSummary(group, self);
    }

    public async Task<GroupSummary> AcceptGroupInviteAsync(Guid groupId, CancellationToken ct = default)
    {
        var user = RequireUser();
        var groupIdKey = GroupRepository.FormatGroupId(groupId);
        var group = await _repo.GetGroupAsync(user.Id, groupIdKey, ct).ConfigureAwait(false)
                    ?? throw new InvalidOperationException("Group not found.");
        var me = await _repo.GetMemberAsync(user.Id, groupIdKey, user.NetworkIdShort, ct).ConfigureAwait(false)
                 ?? throw new InvalidOperationException("Invite not found.");
        if (me.Status != (int)GroupMemberStatus.IncomingInvite &&
            me.Status != (int)GroupMemberStatus.PendingJoin)
            throw new InvalidOperationException("No incoming invite to accept.");

        me.Status = (int)GroupMemberStatus.PendingJoin;
        me.Role = (int)GroupMemberRole.Member;
        await _repo.UpsertMemberAsync(me, ct).ConfigureAwait(false);
        group.UpdatedUtcTicks = DateTime.UtcNow.Ticks;
        await _repo.UpdateGroupAsync(group, ct).ConfigureAwait(false);
        RaiseGroupsChanged();
        return ToSummary(group, me);
    }

    public async Task DeclineGroupInviteAsync(Guid groupId, CancellationToken ct = default)
    {
        var user = RequireUser();
        var groupIdKey = GroupRepository.FormatGroupId(groupId);
        var me = await _repo.GetMemberAsync(user.Id, groupIdKey, user.NetworkIdShort, ct).ConfigureAwait(false);
        if (me == null || me.Status != (int)GroupMemberStatus.IncomingInvite)
            return;

        await _repo.DeleteMemberAsync(user.Id, groupIdKey, user.NetworkIdShort, ct).ConfigureAwait(false);
        RaiseGroupsChanged();
    }

    public Task<GroupSummary> RequestRejectedJoinDemoAsync(CancellationToken ct = default) =>
        CreateJoinDemoAsync("Rejected group", GroupMemberStatus.Rejected, ct);

    public Task<GroupSummary> RequestApprovedMemberDemoAsync(CancellationToken ct = default) =>
        CreateJoinDemoAsync("Approved member group", GroupMemberStatus.Active, ct);

    public async Task<GroupSummary> ApproveJoinAsync(Guid groupId, string? targetNetworkId = null,
        CancellationToken ct = default)
    {
        var user = RequireUser();
        var groupIdKey = GroupRepository.FormatGroupId(groupId);
        var group = await _repo.GetGroupAsync(user.Id, groupIdKey, ct).ConfigureAwait(false)
                    ?? throw new InvalidOperationException("Group not found.");
        var actor = await _repo.GetMemberAsync(user.Id, groupIdKey, user.NetworkIdShort, ct).ConfigureAwait(false);
        if (actor == null || actor.Status != (int)GroupMemberStatus.Active ||
            actor.Role is not ((int)GroupMemberRole.Owner or (int)GroupMemberRole.Admin))
            throw new InvalidOperationException("Only active owner/admin can approve join.");

        var targetId = string.IsNullOrWhiteSpace(targetNetworkId) ? user.NetworkIdShort : targetNetworkId!.Trim();
        var target = await _repo.GetMemberAsync(user.Id, groupIdKey, targetId, ct).ConfigureAwait(false)
                     ?? throw new InvalidOperationException("Join request not found.");
        if (target.Status == (int)GroupMemberStatus.Banned)
            throw new InvalidOperationException("Banned member cannot be approved; unban first.");
        if (target.Status is not ((int)GroupMemberStatus.PendingJoin or (int)GroupMemberStatus.Rejected))
        {
            var meEarly = await _repo.GetMemberAsync(user.Id, groupIdKey, user.NetworkIdShort, ct)
                .ConfigureAwait(false);
            return ToSummary(group, meEarly);
        }

        var crId = Guid.NewGuid();
        await EnqueueApproveMemberAsync(user, group, targetId, crId, ct).ConfigureAwait(false);
        // The pending action is applied only after OpenCrQuorumAsync reports
        // QuorumMet (including the N=0 auto-confirmed case).
        await TryProcessQuorumActionsAsync(ct).ConfigureAwait(false);

        group.UpdatedUtcTicks = DateTime.UtcNow.Ticks;
        await _repo.UpdateGroupAsync(group, ct).ConfigureAwait(false);
        RaiseGroupsChanged();
        var me = await _repo.GetMemberAsync(user.Id, groupIdKey, user.NetworkIdShort, ct).ConfigureAwait(false);
        return ToSummary(group, me);
    }

    /// <summary>
    /// Cast an encrypted ApproveMember vote and apply locally when server reports quorum met.
    /// </summary>
    public async Task<GroupSummary> CastApproveVoteAsync(
        Guid groupId,
        Guid crId,
        string targetNetworkId,
        bool approve,
        CancellationToken ct = default)
    {
        var user = RequireUser();
        var groupIdKey = GroupRepository.FormatGroupId(groupId);
        var group = await _repo.GetGroupAsync(user.Id, groupIdKey, ct).ConfigureAwait(false)
                    ?? throw new InvalidOperationException("Group not found.");
        var actor = await _repo.GetMemberAsync(user.Id, groupIdKey, user.NetworkIdShort, ct).ConfigureAwait(false);
        if (actor == null || actor.Status != (int)GroupMemberStatus.Active || actor.IsBot)
            throw new InvalidOperationException("Only Active human members may vote.");

        var sealedVote = GroupCrPayloadCodec.EncodeVote(crId, groupId, user.NetworkIdShort, approve);
        GroupQuorumStatusDto? status = null;
        if (_quorum != null)
        {
            status = await _quorum.SubmitEncryptedVoteAsync(
                    groupIdKey,
                    crId.ToString("N"),
                    user.NetworkIdShort,
                    approve,
                    sealedVote,
                    ct)
                .ConfigureAwait(false);
        }

        if (status is { QuorumMet: true, Expired: false } && approve)
        {
            var target = await _repo.GetMemberAsync(user.Id, groupIdKey, targetNetworkId.Trim(), ct)
                .ConfigureAwait(false);
            if (target != null)
            {
                target.Status = (int)GroupMemberStatus.Active;
                target.Role = (int)GroupMemberRole.Member;
                await _repo.UpsertMemberAsync(target, ct).ConfigureAwait(false);
            }
        }

        RaiseGroupsChanged();
        var me = await _repo.GetMemberAsync(user.Id, groupIdKey, user.NetworkIdShort, ct).ConfigureAwait(false);
        return ToSummary(group, me);
    }

    public async Task<GroupSummary?> GetGroupAsync(Guid groupId, CancellationToken ct = default)
    {
        var user = RequireUser();
        var group = await _repo.GetGroupAsync(user.Id, GroupRepository.FormatGroupId(groupId), ct)
            .ConfigureAwait(false);
        if (group == null)
            return null;
        var me = await _repo.GetMemberAsync(user.Id, group.GroupId, user.NetworkIdShort, ct)
            .ConfigureAwait(false);
        return ToSummary(group, me);
    }

    public async Task<IReadOnlyList<GroupMemberView>> GetVisibleMembersAsync(Guid groupId,
        CancellationToken ct = default)
    {
        var user = RequireUser();
        var groupIdKey = GroupRepository.FormatGroupId(groupId);
        var me = await _repo.GetMemberAsync(user.Id, groupIdKey, user.NetworkIdShort, ct).ConfigureAwait(false);
        if (me == null ||
            me.Status is (int)GroupMemberStatus.PendingJoin
                or (int)GroupMemberStatus.Rejected
                or (int)GroupMemberStatus.IncomingInvite)
            return Array.Empty<GroupMemberView>();

        var members = await _repo.ListMembersAsync(user.Id, groupIdKey, ct).ConfigureAwait(false);
        return members
            .Where(m => m.Status is (int)GroupMemberStatus.Active or (int)GroupMemberStatus.Banned)
            .Where(m => !(m.IsBot && m.Role is (int)GroupMemberRole.Owner or (int)GroupMemberRole.Admin))
            .Select(ToView)
            .OrderBy(m => RoleOrder(m.Role))
            .ThenBy(m => m.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task<GroupAttachmentPolicy> GetAttachmentPolicyAsync(Guid groupId,
        CancellationToken ct = default)
    {
        var user = RequireUser();
        var group = await _repo.GetGroupAsync(user.Id, GroupRepository.FormatGroupId(groupId), ct)
            .ConfigureAwait(false);
        return group == null ? new GroupAttachmentPolicy() : PolicyFromEntity(group);
    }

    public async Task SetAttachmentPolicyAsync(SetAttachmentPolicyRequest request, CancellationToken ct = default)
    {
        if (request?.Policy == null)
            throw new ArgumentNullException(nameof(request));
        var user = RequireUser();
        var groupIdKey = GroupRepository.FormatGroupId(request.GroupId);
        var group = await _repo.GetGroupAsync(user.Id, groupIdKey, ct).ConfigureAwait(false)
                    ?? throw new InvalidOperationException("Group not found.");
        var me = await _repo.GetMemberAsync(user.Id, groupIdKey, user.NetworkIdShort, ct).ConfigureAwait(false);
        if (me == null || me.Role != (int)GroupMemberRole.Owner || me.Status != (int)GroupMemberStatus.Active)
            throw new InvalidOperationException("Only the active owner can set attachment policy.");

        var crId = Guid.NewGuid();
        var payload = GroupCrPayloadCodec.EncodeSetAttachmentPolicy(
            crId, request.GroupId, user.NetworkIdShort, request.Policy);
        await EnqueueQuorumActionAsync(
                user, group, crId, GroupCrChangeType.SetAttachmentPolicy, payload, ct)
            .ConfigureAwait(false);
        await TryProcessQuorumActionsAsync(ct).ConfigureAwait(false);
    }

    public async Task BanMemberAsync(BanMemberRequest request, CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));
        if (!BanReasonCatalog.IsValidForNewBan(request.Reason))
            throw new ArgumentException("BanReasonCode 1–15 is required for a new ban.", nameof(request));

        var user = RequireUser();
        var groupIdKey = GroupRepository.FormatGroupId(request.GroupId);
        var actor = await _repo.GetMemberAsync(user.Id, groupIdKey, user.NetworkIdShort, ct).ConfigureAwait(false);
        if (actor == null || actor.Status != (int)GroupMemberStatus.Active ||
            actor.Role is not ((int)GroupMemberRole.Owner or (int)GroupMemberRole.Admin))
            throw new InvalidOperationException("Only active owner/admin can ban.");

        var target = await _repo.GetMemberAsync(user.Id, groupIdKey, request.TargetNetworkId, ct)
                         .ConfigureAwait(false)
                     ?? throw new InvalidOperationException("Member not found.");
        if (target.Role is (int)GroupMemberRole.Owner or (int)GroupMemberRole.Admin &&
            actor.Role != (int)GroupMemberRole.Owner)
            throw new InvalidOperationException("Admin cannot ban owner or another admin.");
        if (target.Role == (int)GroupMemberRole.Owner)
            throw new InvalidOperationException("Cannot ban the owner.");

        var group = await _repo.GetGroupAsync(user.Id, groupIdKey, ct).ConfigureAwait(false)
                    ?? throw new InvalidOperationException("Group not found.");
        var crId = Guid.NewGuid();
        var payload = GroupCrPayloadCodec.EncodeBanMember(
            crId,
            request.GroupId,
            user.NetworkIdShort,
            request.TargetNetworkId,
            request.Reason,
            request.Comment);
        await EnqueueQuorumActionAsync(
                user, group, crId, GroupCrChangeType.BanMember, payload, ct)
            .ConfigureAwait(false);
        await TryProcessQuorumActionsAsync(ct).ConfigureAwait(false);
    }

    public async Task UnbanMemberAsync(UnbanMemberRequest request, CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));
        var user = RequireUser();
        var groupIdKey = GroupRepository.FormatGroupId(request.GroupId);
        var actor = await _repo.GetMemberAsync(user.Id, groupIdKey, user.NetworkIdShort, ct).ConfigureAwait(false);
        if (actor == null || actor.Status != (int)GroupMemberStatus.Active ||
            actor.Role is not ((int)GroupMemberRole.Owner or (int)GroupMemberRole.Admin))
            throw new InvalidOperationException("Only active owner/admin can unban.");

        var target = await _repo.GetMemberAsync(user.Id, groupIdKey, request.TargetNetworkId, ct)
                         .ConfigureAwait(false)
                     ?? throw new InvalidOperationException("Member not found.");
        var group = await _repo.GetGroupAsync(user.Id, groupIdKey, ct).ConfigureAwait(false)
                    ?? throw new InvalidOperationException("Group not found.");
        var crId = Guid.NewGuid();
        var payload = GroupCrPayloadCodec.EncodeUnbanMember(
            crId, request.GroupId, user.NetworkIdShort, request.TargetNetworkId);
        await EnqueueQuorumActionAsync(
                user, group, crId, GroupCrChangeType.UnbanMember, payload, ct)
            .ConfigureAwait(false);
        await TryProcessQuorumActionsAsync(ct).ConfigureAwait(false);
    }

    public bool CanOpenDirectChat(GroupMemberView member, GroupMemberStatus myStatus)
    {
        if (member == null || member.IsBot)
            return false;
        if (member.Role is GroupMemberRole.Owner or GroupMemberRole.Admin &&
            member.Status == GroupMemberStatus.Active)
            return myStatus is GroupMemberStatus.Active or GroupMemberStatus.Banned;
        return false;
    }

    public async Task<IReadOnlyList<GroupLocalMessage>> ListLocalMessagesAsync(Guid groupId,
        CancellationToken ct = default)
    {
        var user = RequireUser();
        var groupKey = GroupRepository.FormatGroupId(groupId);
        var rows = await _repo.ListLocalMessagesAsync(user.Id, groupKey, ct).ConfigureAwait(false);
        return rows.Select(FromEntity).ToList();
    }

    public async Task AppendLocalMessageAsync(Guid groupId, GroupLocalMessage message,
        CancellationToken ct = default)
    {
        if (message == null)
            throw new ArgumentNullException(nameof(message));
        var user = RequireUser();
        var groupKey = GroupRepository.FormatGroupId(groupId);
        if (await _repo.IsMessageDeletedAsync(user.Id, groupKey, message.MessageId.ToString("N"), ct)
                .ConfigureAwait(false))
            throw new InvalidOperationException("A hard-deleted message cannot be re-added.");
        var me = await _repo.GetMemberAsync(user.Id, groupKey, user.NetworkIdShort, ct).ConfigureAwait(false);
        if (me == null || me.Status != (int)GroupMemberStatus.Active)
            throw new InvalidOperationException("Only Active members may write to the group.");

        var now = DateTimeOffset.UtcNow;
        var outgoing = true;
        var entity = new GroupLocalMessageEntity
        {
            MessageId = message.MessageId.ToString("N"),
            UserId = user.Id,
            GroupId = groupKey,
            Kind = (int)message.Kind,
            SenderDisplayName = string.IsNullOrWhiteSpace(message.SenderDisplayName)
                ? DisplayNameOf(user)
                : message.SenderDisplayName.Trim(),
            SenderNetworkId = message.SenderNetworkId ?? user.NetworkIdShort,
            CreatedUtcTicks = message.CreatedUtc.UtcTicks,
            Text = message.Text,
            FileName = message.FileName,
            MimeType = message.MimeType,
            PayloadBlob = message.Bytes,
            IsOutgoing = outgoing,
            DeliveryStatus = (int)GroupAggregateDeliveryStatus.Pending,
            AttemptCount = 0,
            NextAttemptUtcTicks = now.UtcTicks,
            LastAttemptUtcTicks = 0,
            LastError = null
        };
        await _repo.UpsertLocalMessageAsync(entity, ct).ConfigureAwait(false);
        RaiseLocalMessagesChanged(groupId);
    }

    public async Task<GroupMessageActionPermissions> GetMessageActionsAsync(
        Guid groupId,
        Guid messageId,
        CancellationToken ct = default)
    {
        var user = RequireUser();
        var groupKey = GroupRepository.FormatGroupId(groupId);
        var row = await _repo.GetLocalMessageAsync(user.Id, messageId.ToString("N"), ct)
            .ConfigureAwait(false);
        if (row == null || !string.Equals(row.GroupId, groupKey, StringComparison.Ordinal))
            return GroupMessageActionPermissions.None;

        var me = await _repo.GetMemberAsync(user.Id, groupKey, user.NetworkIdShort, ct)
            .ConfigureAwait(false);
        return BuildMessagePermissions(user, row, me);
    }

    public async Task EditLocalMessageAsync(
        Guid groupId,
        Guid messageId,
        string newText,
        CancellationToken ct = default)
    {
        if (newText == null)
            throw new ArgumentNullException(nameof(newText));
        var text = newText.Trim();
        if (text.Length == 0)
            throw new ArgumentException("Message text cannot be empty. Delete the message instead.", nameof(newText));

        var user = RequireUser();
        var groupKey = GroupRepository.FormatGroupId(groupId);
        var row = await _repo.GetLocalMessageAsync(user.Id, messageId.ToString("N"), ct)
            .ConfigureAwait(false);
        if (row == null)
        {
            if (await _repo.IsMessageDeletedAsync(user.Id, groupKey, messageId.ToString("N"), ct)
                    .ConfigureAwait(false))
                throw new InvalidOperationException("A hard-deleted message cannot be edited.");
            throw new InvalidOperationException("Message not found.");
        }
        if (!string.Equals(row.GroupId, groupKey, StringComparison.Ordinal))
            throw new InvalidOperationException("Message not found.");
        if (!string.IsNullOrWhiteSpace(row.PendingDeleteCrId))
            throw new InvalidOperationException("A message pending deletion cannot be edited.");

        var me = await _repo.GetMemberAsync(user.Id, groupKey, user.NetworkIdShort, ct)
            .ConfigureAwait(false);
        if (me == null ||
            !GroupMessagePolicy.CanEdit((GroupMemberStatus)me.Status, user.NetworkIdShort, row.SenderNetworkId))
            throw new InvalidOperationException("Only the Active author may edit this message.");

        row.Text = text;
        row.IsEdited = true;
        row.EditedUtcTicks = DateTimeOffset.UtcNow.UtcTicks;
        row.EditId = Guid.NewGuid().ToString("N");
        await _repo.UpsertLocalMessageAsync(row, ct).ConfigureAwait(false);
        RaiseLocalMessagesChanged(groupId);
    }

    public async Task RequestDeleteMessageAsync(
        Guid groupId,
        Guid messageId,
        CancellationToken ct = default)
    {
        var user = RequireUser();
        var groupKey = GroupRepository.FormatGroupId(groupId);
        var messageIdKey = messageId.ToString("N");
        var row = await _repo.GetLocalMessageAsync(user.Id, messageIdKey, ct)
            .ConfigureAwait(false);
        if (row == null)
        {
            if (await _repo.IsMessageDeletedAsync(user.Id, groupKey, messageIdKey, ct).ConfigureAwait(false))
                return;
            throw new InvalidOperationException("Message not found.");
        }
        if (!string.Equals(row.GroupId, groupKey, StringComparison.Ordinal))
            throw new InvalidOperationException("Message not found.");
        if (!string.IsNullOrWhiteSpace(row.PendingDeleteCrId))
            return;

        var me = await _repo.GetMemberAsync(user.Id, groupKey, user.NetworkIdShort, ct)
            .ConfigureAwait(false);
        if (me == null ||
            !GroupMessagePolicy.CanDelete(
                (GroupMemberRole)me.Role,
                (GroupMemberStatus)me.Status,
                user.NetworkIdShort,
                row.SenderNetworkId))
            throw new InvalidOperationException("Only the Active author, Owner, or Admin may delete this message.");

        if (!GroupRepository.TryParseGroupId(row.GroupId, out var groupGuid))
            throw new InvalidOperationException("Group identifier is invalid.");

        var crId = Guid.NewGuid();
        var payload = GroupCrPayloadCodec.EncodeDeleteMessage(
            crId,
            groupGuid,
            user.NetworkIdShort,
            messageId,
            row.SenderNetworkId);
        var targets = await ListActiveServerTargetsAsync(user, ct).ConfigureAwait(false);
        var now = DateTimeOffset.UtcNow;
        var outbox = new GroupCrOutboxEntity
        {
            OutboxId = Guid.NewGuid().ToString("N"),
            UserId = user.Id,
            GroupId = row.GroupId,
            CrId = crId.ToString("N"),
            ChangeType = GroupCrChangeType.DeleteMessage,
            PayloadBlob = payload,
            RetentionClass = 0,
            CreatedUtcTicks = now.UtcTicks,
            NextAttemptUtcTicks = now.UtcTicks
        };

        var selfDelete = !string.IsNullOrWhiteSpace(row.SenderNetworkId)
                         && string.Equals(
                             row.SenderNetworkId!.Trim(),
                             user.NetworkIdShort.Trim(),
                             StringComparison.Ordinal);
        if (selfDelete)
        {
            var deletionMarker = new GroupMessageDeletionEntity
            {
                MessageId = messageIdKey,
                UserId = user.Id,
                GroupId = row.GroupId,
                DeletedUtcTicks = now.UtcTicks,
                DeletedByNetworkId = user.NetworkIdShort,
                DeleteCrId = crId.ToString("N")
            };
            var enqueued = await _repo
                .TryEnqueueOutboxAndDeleteLocalMessageAsync(outbox, targets, deletionMarker, ct)
                .ConfigureAwait(false);
            if (enqueued)
                RaiseLocalMessagesChanged(groupId);
            return;
        }

        row.PendingDeleteCrId = crId.ToString("N");
        var pendingEnqueued = await _repo
            .TryEnqueueOutboxAndUpsertLocalMessageAsync(outbox, targets, row, ct)
            .ConfigureAwait(false);
        if (pendingEnqueued)
        {
            RaiseLocalMessagesChanged(groupId);
            try
            {
                await ProcessDeleteMessageQuorumsAsync(ct).ConfigureAwait(false);
            }
            catch
            {
                // The background worker retries quorum opening and status polling.
            }
        }
    }

    public async Task CastDeleteMessageVoteAsync(
        Guid groupId,
        Guid crId,
        bool approve,
        CancellationToken ct = default)
    {
        var user = RequireUser();
        var groupKey = GroupRepository.FormatGroupId(groupId);
        var me = await _repo.GetMemberAsync(user.Id, groupKey, user.NetworkIdShort, ct).ConfigureAwait(false);
        if (me == null || me.Status != (int)GroupMemberStatus.Active)
            throw new InvalidOperationException("Only Active members may vote.");
        if (_quorum == null)
            throw new InvalidOperationException("Group quorum service is not available.");

        var sealedVote = GroupCrPayloadCodec.EncodeVote(crId, groupId, user.NetworkIdShort, approve);
        await _quorum.SubmitEncryptedVoteAsync(
                groupKey,
                crId.ToString("N"),
                user.NetworkIdShort,
                approve,
                sealedVote,
                ct)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Applies raw group payloads delivered by the messenger server inbox.
    /// Currently handles GLMSG Add and DeleteMessage CR operations.
    /// </summary>
    public async Task<bool> ReceiveIncomingGroupPayloadAsync(
        string groupId,
        string serverMessageId,
        string senderNetworkId,
        byte[] payload,
        DateTime createdUtc,
        CancellationToken ct = default)
    {
        if (payload == null || payload.Length == 0)
            return false;
        var user = RequireUser();
        if (!GroupRepository.TryParseGroupId(groupId, out var groupGuid))
            return false;
        var groupKey = GroupRepository.FormatGroupId(groupGuid);

        if (!GroupSignedEnvelopeCodec.TryParseUnverified(payload, out var envelope) || envelope == null)
            return false;
        if (!GroupSignedEnvelopeCodec.Verify(envelope, out _))
        {
            if (envelope.Kind == GroupSignedEnvelopeCodec.KindChangeRequest)
                await QueuePendingVoteAsync(
                    user, envelope.GroupId, envelope.SubjectId, approve: false,
                    envelope.SenderNetworkId, ct).ConfigureAwait(false);
            return false;
        }
        if (!string.Equals(envelope.SenderNetworkId, senderNetworkId.Trim(), StringComparison.Ordinal) ||
            envelope.GroupId != groupGuid)
        {
            if (envelope.Kind == GroupSignedEnvelopeCodec.KindChangeRequest)
                await QueuePendingVoteAsync(
                    user, envelope.GroupId, envelope.SubjectId, approve: false,
                    envelope.SenderNetworkId, ct).ConfigureAwait(false);
            return false;
        }

        if (envelope.Kind == GroupSignedEnvelopeCodec.KindMessage)
        {
            if (!string.Equals(envelope.SubjectId.ToString("N"), serverMessageId, StringComparison.Ordinal) ||
                !TryParseIncomingAddPayload(envelope.Body, out var payloadGroupId, out var kind, out var fileName,
                    out var body) ||
                !string.Equals(payloadGroupId, groupKey, StringComparison.Ordinal))
                return false;
            return await ReceiveIncomingAddAsync(
                    user,
                    groupGuid,
                    groupKey,
                    serverMessageId,
                    envelope.SenderNetworkId,
                    kind,
                    fileName,
                    body,
                    envelope.CreatedUtc,
                    ct)
                .ConfigureAwait(false);
        }

        if (!GroupCrPayloadCodec.TryReadCrHeader(
                envelope.Body,
                out var changeType,
                out var bodyCrId,
                out var bodyGroupId,
                out var actorNetworkId) ||
            bodyCrId != envelope.SubjectId ||
            bodyGroupId != envelope.GroupId ||
            !string.Equals(actorNetworkId, envelope.SenderNetworkId, StringComparison.Ordinal))
        {
            await QueuePendingVoteAsync(
                user, envelope.GroupId, envelope.SubjectId, approve: false,
                envelope.SenderNetworkId, ct).ConfigureAwait(false);
            return false;
        }

        if (string.Equals(changeType, GroupCrChangeType.DeleteMessage, StringComparison.Ordinal))
        {
            if (!GroupCrPayloadCodec.TryReadDeleteMessage(envelope.Body, out var cr) || cr == null)
            {
                await QueuePendingVoteAsync(
                    user, envelope.GroupId, envelope.SubjectId, approve: false,
                    envelope.SenderNetworkId, ct).ConfigureAwait(false);
                return false;
            }
            return await ReceiveIncomingDeleteCrAsync(
                    user, groupKey, envelope.SenderNetworkId, envelope.Body, cr, envelope.CreatedUtc, ct)
                .ConfigureAwait(false);
        }

        if (IsGatedActionChangeType(changeType))
        {
            return await ReceiveIncomingGatedCrAsync(user, groupKey, envelope, ct)
                .ConfigureAwait(false);
        }

        return false;
    }

    private async Task<bool> ReceiveIncomingGatedCrAsync(
        UserEntity user,
        string groupKey,
        GroupSignedEnvelope envelope,
        CancellationToken ct)
    {
        if (!GroupRepository.TryParseGroupId(groupKey, out var groupGuid) ||
            envelope.GroupId != groupGuid ||
            !TryReadGatedAction(
                envelope.Body,
                out var changeType, out var bodyCrId, out var bodyGroupId,
                out var initiator, out var target, out _, out _) ||
            bodyCrId != envelope.SubjectId ||
            bodyGroupId != envelope.GroupId ||
            !string.Equals(initiator, envelope.SenderNetworkId, StringComparison.Ordinal))
        {
            await QueuePendingVoteAsync(
                user, envelope.GroupId, envelope.SubjectId, approve: false,
                envelope.SenderNetworkId, ct).ConfigureAwait(false);
            return false;
        }

        var me = await _repo.GetMemberAsync(user.Id, groupKey, user.NetworkIdShort, ct).ConfigureAwait(false);
        if (me == null || me.IsBot || me.Status != (int)GroupMemberStatus.Active)
            return false;
        if (!await IsGatedActionInitiatorAuthorizedAsync(
                user, groupKey, changeType, initiator, target, ct).ConfigureAwait(false))
        {
            await QueuePendingVoteAsync(
                user, envelope.GroupId, envelope.SubjectId, approve: false,
                envelope.SenderNetworkId, ct).ConfigureAwait(false);
            return false;
        }

        var pending = await _repo.ListPendingActionsAsync(user.Id, ct).ConfigureAwait(false);
        var alreadyPending = pending.Any(p =>
            string.Equals(p.CrId, envelope.SubjectId.ToString("N"), StringComparison.Ordinal) &&
            string.Equals(p.GroupId, groupKey, StringComparison.Ordinal));
        if (!alreadyPending)
        {
            var created = envelope.CreatedUtc.Kind == DateTimeKind.Utc
                ? envelope.CreatedUtc
                : DateTime.SpecifyKind(envelope.CreatedUtc, DateTimeKind.Utc);
            await _repo.UpsertPendingActionAsync(new GroupPendingActionEntity
            {
                CrId = envelope.SubjectId.ToString("N"),
                UserId = user.Id,
                GroupId = groupKey,
                ChangeType = changeType,
                PayloadBlob = envelope.Body,
                CreatedUtcTicks = created.Ticks
            }, ct).ConfigureAwait(false);
            await _repo.DeletePendingVoteAsync(user.Id, envelope.SubjectId.ToString("N"), ct)
                .ConfigureAwait(false);
            await QueuePendingVoteAsync(
                user, envelope.GroupId, envelope.SubjectId, approve: true,
                envelope.SenderNetworkId, ct).ConfigureAwait(false);
        }

        return true;
    }

    /// <summary>
    /// Best-effort immediate run after a local request; the background worker retries.
    /// </summary>
    private async Task TryProcessQuorumActionsAsync(CancellationToken ct)
    {
        try
        {
            await ProcessQuorumActionsAsync(ct).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The worker retries opening, voting, and status polling.
        }
    }

    /// <summary>
    /// Polls and applies quorum-governed member and policy actions. Called by the CR worker.
    /// Both the initiator's outbox and received pending CRs use the same local apply path.
    /// No state is changed until the server reports QuorumMet without expiry.
    /// </summary>
    public async Task ProcessQuorumActionsAsync(CancellationToken ct = default)
    {
        if (_quorum == null)
            return;
        var user = RequireUser();
        var pending = await _repo.ListPendingActionsAsync(user.Id, ct).ConfigureAwait(false);
        var pendingIds = pending
            .Select(p => p.CrId)
            .ToHashSet(StringComparer.Ordinal);
        foreach (var changeType in GatedActionChangeTypes)
        {
            var outboxes = await _repo
                .ListOutboxesByChangeTypeAsync(user.Id, changeType, ct)
                .ConfigureAwait(false);
            foreach (var outbox in outboxes)
            {
                ct.ThrowIfCancellationRequested();
                if (!pendingIds.Contains(outbox.CrId))
                    continue;
                await ProcessOutgoingQuorumActionAsync(user, outbox, ct).ConfigureAwait(false);
            }
        }

        // Outgoing processing above may have applied and removed rows. Reload so the
        // same action is never applied twice in one tick.
        pending = await _repo.ListPendingActionsAsync(user.Id, ct).ConfigureAwait(false);
        foreach (var row in pending)
        {
            ct.ThrowIfCancellationRequested();
            await ProcessIncomingQuorumActionAsync(user, row, ct).ConfigureAwait(false);
        }
    }

    private async Task ProcessOutgoingQuorumActionAsync(
        UserEntity user,
        GroupCrOutboxEntity outbox,
        CancellationToken ct)
    {
        if (_quorum == null ||
            !Guid.TryParseExact(outbox.CrId, "N", out var crId) ||
            !GroupRepository.TryParseGroupId(outbox.GroupId, out var groupGuid))
        {
            await _repo.DeletePendingActionAsync(user.Id, outbox.CrId, ct).ConfigureAwait(false);
            return;
        }
        if (!TryReadGatedAction(
                outbox.PayloadBlob,
                out var changeType, out var bodyCrId, out var bodyGroupId,
                out var initiator, out var target, out _, out _) ||
            !string.Equals(changeType, outbox.ChangeType, StringComparison.Ordinal) ||
            bodyCrId != crId ||
            bodyGroupId != groupGuid ||
            !string.Equals(initiator, user.NetworkIdShort, StringComparison.Ordinal) ||
            IsQuorumActionExpired(outbox.CreatedUtcTicks) ||
            !await IsGatedActionInitiatorAuthorizedAsync(
                    user, outbox.GroupId, changeType, initiator, target, ct).ConfigureAwait(false))
        {
            await _repo.DeletePendingActionAsync(user.Id, outbox.CrId, ct).ConfigureAwait(false);
            return;
        }

        var eligible = await ListEligibleDeleteVotersAsync(
                user, outbox.GroupId, initiator, ct)
            .ConfigureAwait(false);
        try
        {
            await _quorum.OpenCrQuorumAsync(
                    outbox.GroupId,
                    outbox.CrId,
                    initiator,
                    changeType,
                    string.IsNullOrWhiteSpace(target) ? null : target,
                    eligible,
                    ct)
                .ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // A session may already be open; the status lookup below is authoritative.
        }

        var status = await _quorum.GetQuorumStatusAsync(outbox.GroupId, outbox.CrId, ct)
            .ConfigureAwait(false);
        if (status == null || status.Expired)
        {
            if (status is { Expired: true })
                await _repo.DeletePendingActionAsync(user.Id, outbox.CrId, ct).ConfigureAwait(false);
            return;
        }
        if (!status.QuorumMet)
            return;

        await ApplyAcceptedGatedActionAsync(user, outbox.GroupId, changeType, outbox.PayloadBlob, ct)
            .ConfigureAwait(false);
        await _repo.DeletePendingActionAsync(user.Id, outbox.CrId, ct).ConfigureAwait(false);
    }

    private async Task ProcessIncomingQuorumActionAsync(
        UserEntity user,
        GroupPendingActionEntity pending,
        CancellationToken ct)
    {
        if (_quorum == null ||
            !Guid.TryParseExact(pending.CrId, "N", out var crId) ||
            !GroupRepository.TryParseGroupId(pending.GroupId, out var groupGuid) ||
            !TryReadGatedAction(
                pending.PayloadBlob,
                out var changeType, out var bodyCrId, out var bodyGroupId,
                out var initiator, out var target, out _, out _) ||
            !string.Equals(changeType, pending.ChangeType, StringComparison.Ordinal) ||
            bodyCrId != crId ||
            bodyGroupId != groupGuid ||
            IsQuorumActionExpired(pending.CreatedUtcTicks) ||
            !await IsGatedActionInitiatorAuthorizedAsync(
                    user, pending.GroupId, changeType, initiator, target, ct).ConfigureAwait(false))
        {
            await _repo.DeletePendingActionAsync(user.Id, pending.CrId, ct).ConfigureAwait(false);
            return;
        }

        var status = await _quorum.GetQuorumStatusAsync(pending.GroupId, pending.CrId, ct)
            .ConfigureAwait(false);
        if (status == null)
            return;
        if (status.Expired)
        {
            await _repo.DeletePendingActionAsync(user.Id, pending.CrId, ct).ConfigureAwait(false);
            return;
        }
        if (!status.QuorumMet)
            return;

        await ApplyAcceptedGatedActionAsync(
                user, pending.GroupId, changeType, pending.PayloadBlob, ct)
            .ConfigureAwait(false);
        await _repo.DeletePendingActionAsync(user.Id, pending.CrId, ct).ConfigureAwait(false);
    }

    /// <summary>
    /// Applies one validated and quorum-accepted action. Exposed internally for tests that
    /// simulate the accepted QuorumMet result; production callers only reach it through
    /// ProcessQuorumActionsAsync after checking the server status.
    /// </summary>
    internal Task<bool> ApplyAcceptedGatedActionAsync(
        string groupKey,
        string changeType,
        byte[] payload,
        CancellationToken ct = default) =>
        ApplyAcceptedGatedActionAsync(RequireUser(), groupKey, changeType, payload, ct);

    private async Task<bool> ApplyAcceptedGatedActionAsync(
        UserEntity user,
        string groupKey,
        string changeType,
        byte[] payload,
        CancellationToken ct)
    {
        if (!GroupRepository.TryParseGroupId(groupKey, out var groupGuid) ||
            !IsGatedActionChangeType(changeType) ||
            !TryReadGatedAction(
                payload,
                out var bodyChangeType, out _, out var bodyGroupId,
                out var initiator, out var target,
                out var memberChange, out var policyChange) ||
            !string.Equals(bodyChangeType, changeType, StringComparison.Ordinal) ||
            bodyGroupId != groupGuid)
            return false;

        var group = await _repo.GetGroupAsync(user.Id, groupKey, ct).ConfigureAwait(false);
        if (group == null)
            return false;
        var me = await _repo.GetMemberAsync(user.Id, groupKey, user.NetworkIdShort, ct).ConfigureAwait(false);
        if (me == null || me.IsBot || me.Status != (int)GroupMemberStatus.Active)
            return false;
        if (!await IsGatedActionInitiatorAuthorizedAsync(
                user, groupKey, changeType, initiator, target, ct).ConfigureAwait(false))
            return false;

        if (changeType == GroupCrChangeType.SetAttachmentPolicy)
        {
            if (policyChange == null)
                return false;
            ApplyPolicy(group, policyChange.Policy);
            group.UpdatedUtcTicks = DateTime.UtcNow.Ticks;
            await _repo.UpdateGroupAsync(group, ct).ConfigureAwait(false);
            RaiseGroupsChanged();
            return true;
        }

        if (memberChange == null)
            return false;
        var targetId = memberChange.TargetNetworkId;
        var targetMember = await _repo.GetMemberAsync(user.Id, groupKey, targetId, ct)
            .ConfigureAwait(false);
        var changed = false;
        switch (changeType)
        {
            case GroupCrChangeType.AddMember:
                if (targetMember == null)
                {
                    await _repo.UpsertMemberAsync(new GroupMemberEntity
                    {
                        UserId = user.Id,
                        GroupId = groupKey,
                        NetworkId = targetId,
                        DisplayName = targetId,
                        Role = (int)GroupMemberRole.Member,
                        Status = (int)GroupMemberStatus.PendingJoin
                    }, ct).ConfigureAwait(false);
                    changed = true;
                }
                else if (targetMember.Status is not ((int)GroupMemberStatus.Active
                             or (int)GroupMemberStatus.Banned))
                {
                    targetMember.Status = (int)GroupMemberStatus.PendingJoin;
                    targetMember.Role = (int)GroupMemberRole.Member;
                    await _repo.UpsertMemberAsync(targetMember, ct).ConfigureAwait(false);
                    changed = true;
                }
                break;

            case GroupCrChangeType.ApproveMember:
                if (targetMember == null)
                {
                    await _repo.UpsertMemberAsync(new GroupMemberEntity
                    {
                        UserId = user.Id,
                        GroupId = groupKey,
                        NetworkId = targetId,
                        DisplayName = targetId,
                        Role = (int)GroupMemberRole.Member,
                        Status = (int)GroupMemberStatus.Active
                    }, ct).ConfigureAwait(false);
                    changed = true;
                }
                else if (targetMember.Status == (int)GroupMemberStatus.Banned)
                {
                    return false;
                }
                else if (targetMember.Status != (int)GroupMemberStatus.Active)
                {
                    targetMember.Status = (int)GroupMemberStatus.Active;
                    targetMember.Role = (int)GroupMemberRole.Member;
                    await _repo.UpsertMemberAsync(targetMember, ct).ConfigureAwait(false);
                    changed = true;
                }
                break;

            case GroupCrChangeType.BanMember:
                if (targetMember == null || memberChange.BanReason == null)
                    return false;
                targetMember.Status = (int)GroupMemberStatus.Banned;
                targetMember.BanReason = (int)memberChange.BanReason.Value;
                targetMember.BanComment = memberChange.BanComment ?? "";
                await _repo.UpsertMemberAsync(targetMember, ct).ConfigureAwait(false);
                changed = true;
                break;

            case GroupCrChangeType.UnbanMember:
                if (targetMember == null)
                    return false;
                if (targetMember.Status != (int)GroupMemberStatus.Active)
                {
                    targetMember.Status = (int)GroupMemberStatus.Active;
                    await _repo.UpsertMemberAsync(targetMember, ct).ConfigureAwait(false);
                    changed = true;
                }
                break;

            default:
                return false;
        }

        if (changed)
            RaiseGroupsChanged();
        return true;
    }

    private async Task<bool> IsGatedActionInitiatorAuthorizedAsync(
        UserEntity user,
        string groupKey,
        string changeType,
        string initiatorNetworkId,
        string targetNetworkId,
        CancellationToken ct)
    {
        var actor = await _repo.GetMemberAsync(user.Id, groupKey, initiatorNetworkId, ct)
            .ConfigureAwait(false);
        if (actor == null || actor.IsBot || actor.Status != (int)GroupMemberStatus.Active)
            return false;
        if (changeType == GroupCrChangeType.SetAttachmentPolicy)
            return actor.Role == (int)GroupMemberRole.Owner;
        if (changeType is not (GroupCrChangeType.AddMember
            or GroupCrChangeType.ApproveMember
            or GroupCrChangeType.BanMember
            or GroupCrChangeType.UnbanMember))
            return false;
        if (actor.Role is not ((int)GroupMemberRole.Owner or (int)GroupMemberRole.Admin))
            return false;
        if (changeType is GroupCrChangeType.BanMember or GroupCrChangeType.UnbanMember)
        {
            var target = await _repo.GetMemberAsync(user.Id, groupKey, targetNetworkId, ct)
                .ConfigureAwait(false);
            if (target != null)
            {
                if (target.Role == (int)GroupMemberRole.Owner)
                    return false;
                if (actor.Role != (int)GroupMemberRole.Owner &&
                    target.Role is (int)GroupMemberRole.Owner or (int)GroupMemberRole.Admin)
                    return false;
            }
        }

        return true;
    }

    private static readonly string[] GatedActionChangeTypes =
    [
        GroupCrChangeType.AddMember,
        GroupCrChangeType.ApproveMember,
        GroupCrChangeType.BanMember,
        GroupCrChangeType.UnbanMember,
        GroupCrChangeType.SetAttachmentPolicy
    ];

    private static bool IsGatedActionChangeType(string changeType) =>
        changeType is GroupCrChangeType.AddMember
            or GroupCrChangeType.ApproveMember
            or GroupCrChangeType.BanMember
            or GroupCrChangeType.UnbanMember
            or GroupCrChangeType.SetAttachmentPolicy;

    internal static bool IsQuorumActionExpired(long createdUtcTicks) =>
        createdUtcTicks > 0 &&
        DateTime.UtcNow - new DateTime(createdUtcTicks, DateTimeKind.Utc) > GroupQuorumRules.OpenCrTimeout;

    private static bool TryReadGatedAction(
        byte[]? payload,
        out string changeType,
        out Guid crId,
        out Guid groupId,
        out string initiator,
        out string target,
        out GroupMemberChangeCr? memberChange,
        out GroupAttachmentPolicyCr? policyChange)
    {
        changeType = "";
        crId = Guid.Empty;
        groupId = Guid.Empty;
        initiator = "";
        target = "";
        memberChange = null;
        policyChange = null;
        if (payload == null || payload.Length == 0 ||
            !GroupCrPayloadCodec.TryReadChangeType(payload, out var parsedType) ||
            !IsGatedActionChangeType(parsedType))
            return false;

        if (parsedType == GroupCrChangeType.SetAttachmentPolicy)
        {
            if (!GroupCrPayloadCodec.TryReadAttachmentPolicy(payload, out policyChange) ||
                policyChange == null)
                return false;
            changeType = parsedType;
            crId = policyChange.CrId;
            groupId = policyChange.GroupId;
            initiator = policyChange.InitiatorNetworkId;
            return true;
        }

        if (!GroupCrPayloadCodec.TryReadMemberChange(payload, out memberChange) ||
            memberChange == null)
            return false;
        changeType = memberChange.ChangeType;
        crId = memberChange.CrId;
        groupId = memberChange.GroupId;
        initiator = memberChange.InitiatorNetworkId;
        target = memberChange.TargetNetworkId;
        return true;
    }

    /// <summary>
    /// Advances outgoing and received DeleteMessage quorums. Called by the group CR worker.
    /// Only a QuorumMet result removes another author's message; self-delete is immediate.
    /// </summary>
    public async Task ProcessDeleteMessageQuorumsAsync(CancellationToken ct = default)
    {
        if (_quorum == null)
            return;
        var user = RequireUser();
        var outboxes = await _repo
            .ListOutboxesByChangeTypeAsync(user.Id, GroupCrChangeType.DeleteMessage, ct)
            .ConfigureAwait(false);
        foreach (var outbox in outboxes)
        {
            ct.ThrowIfCancellationRequested();
            if (!GroupCrPayloadCodec.TryReadDeleteMessage(outbox.PayloadBlob, out var cr) || cr == null)
                continue;
            if (!string.Equals(cr.GroupId.ToString("N"), outbox.GroupId, StringComparison.Ordinal))
                continue;
            if (IsSelfDelete(cr))
                continue;
            if (await _repo.IsMessageDeletedAsync(
                    user.Id, outbox.GroupId, cr.TargetMessageId.ToString("N"), ct).ConfigureAwait(false))
                continue;

            var eligible = await ListEligibleDeleteVotersAsync(user, outbox.GroupId, cr.InitiatorNetworkId, ct)
                .ConfigureAwait(false);
            await _quorum.OpenDeleteMessageQuorumAsync(
                    outbox.GroupId,
                    outbox.CrId,
                    cr.InitiatorNetworkId,
                    eligible,
                    ct)
                .ConfigureAwait(false);
            var status = await _quorum.GetQuorumStatusAsync(outbox.GroupId, outbox.CrId, ct)
                .ConfigureAwait(false);
            if (status is { QuorumMet: true, Expired: false })
                await ApplyAcceptedDeleteCrAsync(user, outbox.GroupId, cr, ct).ConfigureAwait(false);
        }

        var pendingRows = await _repo.ListPendingDeleteCrsAsync(user.Id, ct).ConfigureAwait(false);
        foreach (var pending in pendingRows)
        {
            ct.ThrowIfCancellationRequested();
            if (!GroupCrPayloadCodec.TryReadDeleteMessage(pending.PayloadBlob, out var cr) || cr == null)
            {
                await _repo.DeletePendingDeleteCrAsync(user.Id, pending.CrId, ct).ConfigureAwait(false);
                continue;
            }
            if (!string.Equals(cr.GroupId.ToString("N"), pending.GroupId, StringComparison.Ordinal))
            {
                await _repo.DeletePendingDeleteCrAsync(user.Id, pending.CrId, ct).ConfigureAwait(false);
                continue;
            }
            if (await _repo.IsMessageDeletedAsync(
                    user.Id, pending.GroupId, cr.TargetMessageId.ToString("N"), ct).ConfigureAwait(false))
            {
                await _repo.DeletePendingDeleteCrAsync(user.Id, pending.CrId, ct).ConfigureAwait(false);
                continue;
            }
            // A self-delete CR received before its Add waits for that Add so the author
            // can be verified against real content before a hard-delete marker is created.
            if (IsSelfDelete(cr))
                continue;

            // The CR has already passed NetworkId/GroupId/signature validation when it was
            // stored. Eligible Active human devices now cast their approval automatically.
            await TryCastAutoDeleteVoteAsync(user, pending.GroupId, cr, ct).ConfigureAwait(false);
            var status = await _quorum.GetQuorumStatusAsync(pending.GroupId, pending.CrId, ct)
                .ConfigureAwait(false);
            if (status == null)
                continue;
            if (status.Expired)
            {
                await _repo.DeletePendingDeleteCrAsync(user.Id, pending.CrId, ct).ConfigureAwait(false);
                continue;
            }
            if (status.QuorumMet)
                await ApplyAcceptedDeleteCrAsync(user, pending.GroupId, cr, ct).ConfigureAwait(false);
        }
    }

    private async Task TryCastAutoDeleteVoteAsync(
        UserEntity user,
        string groupKey,
        GroupDeleteMessageCr cr,
        CancellationToken ct)
    {
        if (_quorum == null ||
            string.Equals(cr.InitiatorNetworkId, user.NetworkIdShort, StringComparison.Ordinal))
            return;
        var me = await _repo.GetMemberAsync(user.Id, groupKey, user.NetworkIdShort, ct).ConfigureAwait(false);
        if (me == null || me.IsBot || me.Status != (int)GroupMemberStatus.Active)
            return;
        var initiator = await _repo.GetMemberAsync(user.Id, groupKey, cr.InitiatorNetworkId, ct)
            .ConfigureAwait(false);
        if (initiator == null ||
            initiator.Status != (int)GroupMemberStatus.Active ||
            initiator.Role is not ((int)GroupMemberRole.Owner or (int)GroupMemberRole.Admin))
            return;

        try
        {
            var vote = GroupCrPayloadCodec.EncodeVote(
                cr.CrId, cr.GroupId, user.NetworkIdShort, approve: true);
            await _quorum.SubmitEncryptedVoteAsync(
                    groupKey,
                    cr.CrId.ToString("N"),
                    user.NetworkIdShort,
                    approve: true,
                    vote,
                    ct)
                .ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Retry on the next worker tick; the quorum session may not be open yet.
        }
    }

    /// <summary>
    /// Processes valid and invalid CR vote intents that could not be submitted immediately
    /// (for example, the initiator has not opened the quorum session yet).
    /// </summary>
    public async Task ProcessPendingCrVotesAsync(CancellationToken ct = default)
    {
        if (_quorum == null)
            return;
        var user = RequireUser();
        var votes = await _repo.ListPendingVotesAsync(user.Id, ct).ConfigureAwait(false);
        foreach (var vote in votes)
        {
            ct.ThrowIfCancellationRequested();
            if (!Guid.TryParseExact(vote.CrId, "N", out var crId) ||
                !Guid.TryParseExact(vote.GroupId, "N", out var groupId))
            {
                await _repo.DeletePendingVoteAsync(user.Id, vote.CrId, ct).ConfigureAwait(false);
                continue;
            }
            if (vote.CreatedUtcTicks > 0 &&
                DateTime.UtcNow - new DateTime(vote.CreatedUtcTicks, DateTimeKind.Utc) >
                GroupQuorumRules.OpenCrTimeout)
            {
                await _repo.DeletePendingVoteAsync(user.Id, vote.CrId, ct).ConfigureAwait(false);
                continue;
            }
            var me = await _repo.GetMemberAsync(user.Id, vote.GroupId, user.NetworkIdShort, ct)
                .ConfigureAwait(false);
            if (me == null || me.IsBot || me.Status != (int)GroupMemberStatus.Active)
            {
                await _repo.DeletePendingVoteAsync(user.Id, vote.CrId, ct).ConfigureAwait(false);
                continue;
            }

            try
            {
                var sealedVote = GroupCrPayloadCodec.EncodeVote(
                    crId, groupId, user.NetworkIdShort, vote.Approve);
                var status = await _quorum.SubmitEncryptedVoteAsync(
                        vote.GroupId,
                        vote.CrId,
                        user.NetworkIdShort,
                        vote.Approve,
                        sealedVote,
                        ct)
                    .ConfigureAwait(false);
                if (status != null)
                    await _repo.DeletePendingVoteAsync(user.Id, vote.CrId, ct).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Keep the intent for the next worker tick until the CR timeout.
            }
        }
    }

    private async Task QueuePendingVoteAsync(
        UserEntity user,
        Guid groupId,
        Guid crId,
        bool approve,
        string? initiatorNetworkId,
        CancellationToken ct)
    {
        if (groupId == Guid.Empty || crId == Guid.Empty)
            return;
        if (!string.IsNullOrWhiteSpace(initiatorNetworkId) &&
            string.Equals(initiatorNetworkId.Trim(), user.NetworkIdShort.Trim(), StringComparison.Ordinal))
            return;
        var groupKey = GroupRepository.FormatGroupId(groupId);
        var me = await _repo.GetMemberAsync(user.Id, groupKey, user.NetworkIdShort, ct).ConfigureAwait(false);
        if (me == null || me.IsBot || me.Status != (int)GroupMemberStatus.Active)
            return;

        var crIdKey = crId.ToString("N");
        if (!approve)
        {
            var existing = await _repo.GetPendingVoteAsync(user.Id, crIdKey, ct).ConfigureAwait(false);
            if (existing is { Approve: true })
                return;
            var pendingDeletes = await _repo.ListPendingDeleteCrsAsync(user.Id, ct).ConfigureAwait(false);
            if (pendingDeletes.Any(p =>
                    string.Equals(p.CrId, crIdKey, StringComparison.Ordinal) &&
                    string.Equals(p.GroupId, groupKey, StringComparison.Ordinal)))
                return;
        }

        await _repo.UpsertPendingVoteAsync(new GroupPendingVoteEntity
        {
            CrId = crIdKey,
            UserId = user.Id,
            GroupId = groupKey,
            Approve = approve,
            CreatedUtcTicks = DateTimeOffset.UtcNow.UtcTicks
        }, ct).ConfigureAwait(false);
    }

    private async Task<bool> ReceiveIncomingAddAsync(
        UserEntity user,
        Guid groupGuid,
        string groupKey,
        string serverMessageId,
        string senderNetworkId,
        int kind,
        string? fileName,
        ReadOnlyMemory<byte> body,
        DateTime createdUtc,
        CancellationToken ct)
    {
        if (!Guid.TryParseExact(serverMessageId, "N", out var messageId))
            return false;
        var senderId = senderNetworkId.Trim();
        if (string.Equals(senderId, user.NetworkIdShort.Trim(), StringComparison.Ordinal))
            return true;
        var sender = await _repo.GetMemberAsync(user.Id, groupKey, senderId, ct).ConfigureAwait(false);
        if (sender == null || sender.Status != (int)GroupMemberStatus.Active)
            return false;
        if (await TryApplyPendingSelfDeleteAsync(
                user, groupKey, messageId.ToString("N"), senderId, ct).ConfigureAwait(false))
            return true;
        if (await _repo.IsMessageDeletedAsync(user.Id, groupKey, messageId.ToString("N"), ct).ConfigureAwait(false))
            return true;
        if (await _repo.GetLocalMessageAsync(user.Id, messageId.ToString("N"), ct).ConfigureAwait(false) != null)
            return true;

        var textOnly = kind == (int)GroupLocalMessageKind.Text;
        var entity = new GroupLocalMessageEntity
        {
            MessageId = messageId.ToString("N"),
            UserId = user.Id,
            GroupId = groupKey,
            Kind = kind,
            SenderDisplayName = sender.DisplayName,
            SenderNetworkId = sender.NetworkId,
            CreatedUtcTicks = createdUtc.Kind == DateTimeKind.Utc
                ? createdUtc.Ticks
                : DateTime.SpecifyKind(createdUtc, DateTimeKind.Utc).Ticks,
            Text = textOnly ? Encoding.UTF8.GetString(body.ToArray()) : null,
            FileName = fileName,
            MimeType = null,
            PayloadBlob = textOnly ? null : body.ToArray(),
            IsOutgoing = false,
            DeliveryStatus = (int)GroupAggregateDeliveryStatus.Delivered,
            AttemptCount = 0,
            NextAttemptUtcTicks = 0,
            LastAttemptUtcTicks = 0,
            LastError = null
        };
        await _repo.UpsertLocalMessageAsync(entity, ct).ConfigureAwait(false);
        RaiseLocalMessagesChanged(groupGuid);
        return true;
    }

    private async Task<bool> ReceiveIncomingDeleteCrAsync(
        UserEntity user,
        string groupKey,
        string senderNetworkId,
        byte[] payload,
        GroupDeleteMessageCr cr,
        DateTime createdUtc,
        CancellationToken ct)
    {
        if (!string.Equals(cr.InitiatorNetworkId, senderNetworkId.Trim(), StringComparison.Ordinal))
            return false;
        var me = await _repo.GetMemberAsync(user.Id, groupKey, user.NetworkIdShort, ct).ConfigureAwait(false);
        if (me == null || me.Status != (int)GroupMemberStatus.Active)
            return false;
        var actor = await _repo.GetMemberAsync(user.Id, groupKey, cr.InitiatorNetworkId, ct).ConfigureAwait(false);
        if (actor == null || actor.Status != (int)GroupMemberStatus.Active)
            return false;
        await _repo.DeletePendingVoteAsync(user.Id, cr.CrId.ToString("N"), ct).ConfigureAwait(false);

        var targetId = cr.TargetMessageId.ToString("N");
        var row = await _repo.GetLocalMessageAsync(user.Id, targetId, ct).ConfigureAwait(false);
        if (row != null && !string.Equals(row.GroupId, groupKey, StringComparison.Ordinal))
            return false;
        var rowAuthor = row?.SenderNetworkId;
        var selfDelete = string.Equals(
            cr.InitiatorNetworkId,
            rowAuthor ?? cr.TargetAuthorNetworkId,
            StringComparison.Ordinal);
        if (selfDelete)
        {
            if (row == null)
            {
                await StorePendingDeleteCrAsync(user, groupKey, payload, cr, createdUtc, ct).ConfigureAwait(false);
                return true;
            }
            if (!string.Equals(rowAuthor, cr.InitiatorNetworkId, StringComparison.Ordinal))
                return false;
            var marker = new GroupMessageDeletionEntity
            {
                MessageId = targetId,
                UserId = user.Id,
                GroupId = groupKey,
                DeletedUtcTicks = DateTimeOffset.UtcNow.UtcTicks,
                DeletedByNetworkId = cr.InitiatorNetworkId,
                DeleteCrId = cr.CrId.ToString("N")
            };
            await _repo.ApplyIncomingHardDeleteAsync(marker, null, ct).ConfigureAwait(false);
            if (GroupRepository.TryParseGroupId(groupKey, out var gid))
                RaiseLocalMessagesChanged(gid);
            return true;
        }

        if (actor.Role is not ((int)GroupMemberRole.Owner or (int)GroupMemberRole.Admin))
            return false;

        await StorePendingDeleteCrAsync(user, groupKey, payload, cr, createdUtc, ct).ConfigureAwait(false);
        return true;
    }

    private Task StorePendingDeleteCrAsync(
        UserEntity user,
        string groupKey,
        byte[] payload,
        GroupDeleteMessageCr cr,
        DateTime createdUtc,
        CancellationToken ct) =>
        _repo.UpsertPendingDeleteCrAsync(new GroupPendingDeleteCrEntity
        {
            CrId = cr.CrId.ToString("N"),
            UserId = user.Id,
            GroupId = groupKey,
            PayloadBlob = payload,
            CreatedUtcTicks = createdUtc.Kind == DateTimeKind.Utc
                ? createdUtc.Ticks
                : DateTime.SpecifyKind(createdUtc, DateTimeKind.Utc).Ticks
        }, ct);

    private async Task<bool> TryApplyPendingSelfDeleteAsync(
        UserEntity user,
        string groupKey,
        string messageId,
        string senderNetworkId,
        CancellationToken ct)
    {
        var pendingRows = await _repo.ListPendingDeleteCrsAsync(user.Id, ct).ConfigureAwait(false);
        foreach (var pending in pendingRows)
        {
            if (!string.Equals(pending.GroupId, groupKey, StringComparison.Ordinal) ||
                !GroupCrPayloadCodec.TryReadDeleteMessage(pending.PayloadBlob, out var cr) ||
                cr == null ||
                !IsSelfDelete(cr) ||
                !string.Equals(cr.TargetMessageId.ToString("N"), messageId, StringComparison.Ordinal))
                continue;

            if (!string.Equals(cr.InitiatorNetworkId, senderNetworkId, StringComparison.Ordinal))
            {
                await _repo.DeletePendingDeleteCrAsync(user.Id, pending.CrId, ct).ConfigureAwait(false);
                continue;
            }

            var marker = new GroupMessageDeletionEntity
            {
                MessageId = messageId,
                UserId = user.Id,
                GroupId = groupKey,
                DeletedUtcTicks = DateTimeOffset.UtcNow.UtcTicks,
                DeletedByNetworkId = cr.InitiatorNetworkId,
                DeleteCrId = cr.CrId.ToString("N")
            };
            await _repo.ApplyIncomingHardDeleteAsync(marker, cr.CrId.ToString("N"), ct).ConfigureAwait(false);
            if (GroupRepository.TryParseGroupId(groupKey, out var gid))
                RaiseLocalMessagesChanged(gid);
            return true;
        }

        return false;
    }

    internal async Task ApplyAcceptedDeleteCrAsync(
        UserEntity user,
        string groupKey,
        GroupDeleteMessageCr cr,
        CancellationToken ct)
    {
        if (!GroupRepository.TryParseGroupId(groupKey, out var groupGuid) || groupGuid != cr.GroupId)
            return;
        var me = await _repo.GetMemberAsync(user.Id, groupKey, user.NetworkIdShort, ct).ConfigureAwait(false);
        if (me == null || me.Status != (int)GroupMemberStatus.Active)
            return;
        var actor = await _repo.GetMemberAsync(user.Id, groupKey, cr.InitiatorNetworkId, ct).ConfigureAwait(false);
        if (actor == null || actor.Status != (int)GroupMemberStatus.Active)
            return;

        var targetId = cr.TargetMessageId.ToString("N");
        var row = await _repo.GetLocalMessageAsync(user.Id, targetId, ct).ConfigureAwait(false);
        var selfDelete = row != null
            ? string.Equals(row.SenderNetworkId, cr.InitiatorNetworkId, StringComparison.Ordinal)
            : IsSelfDelete(cr);
        if (selfDelete)
        {
            if (row == null)
                return;
        }
        else if (actor.Role is not ((int)GroupMemberRole.Owner or (int)GroupMemberRole.Admin))
        {
            return;
        }

        var marker = new GroupMessageDeletionEntity
        {
            MessageId = targetId,
            UserId = user.Id,
            GroupId = groupKey,
            DeletedUtcTicks = DateTimeOffset.UtcNow.UtcTicks,
            DeletedByNetworkId = cr.InitiatorNetworkId,
            DeleteCrId = cr.CrId.ToString("N")
        };
        await _repo.ApplyIncomingHardDeleteAsync(marker, cr.CrId.ToString("N"), ct).ConfigureAwait(false);
        RaiseLocalMessagesChanged(groupGuid);
    }

    private async Task<IReadOnlyList<string>> ListEligibleDeleteVotersAsync(
        UserEntity user,
        string groupKey,
        string initiatorNetworkId,
        CancellationToken ct)
    {
        var members = await _repo.ListMembersAsync(user.Id, groupKey, ct).ConfigureAwait(false);
        return members
            .Where(m =>
                m.Status == (int)GroupMemberStatus.Active &&
                !m.IsBot &&
                !string.Equals(m.NetworkId, initiatorNetworkId, StringComparison.Ordinal))
            .Select(m => m.NetworkId)
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    private static bool IsSelfDelete(GroupDeleteMessageCr cr) =>
        !string.IsNullOrWhiteSpace(cr.TargetAuthorNetworkId) &&
        string.Equals(cr.TargetAuthorNetworkId, cr.InitiatorNetworkId, StringComparison.Ordinal);

    private static bool TryParseIncomingAddPayload(
        byte[] payload,
        out string groupId,
        out int kind,
        out string? fileName,
        out ReadOnlyMemory<byte> body)
    {
        groupId = "";
        kind = 0;
        fileName = null;
        body = default;
        var prefix = Encoding.ASCII.GetBytes("GLMSG|");
        if (payload.Length <= prefix.Length)
            return false;
        for (var i = 0; i < prefix.Length; i++)
        {
            if (payload[i] != prefix[i])
                return false;
        }

        var pos = prefix.Length;
        var p1 = Array.IndexOf(payload, (byte)'|', pos);
        if (p1 < 0)
            return false;
        var p2 = Array.IndexOf(payload, (byte)'|', p1 + 1);
        if (p2 < 0)
            return false;
        var p3 = Array.IndexOf(payload, (byte)'|', p2 + 1);
        if (p3 < 0)
            return false;
        groupId = Encoding.UTF8.GetString(payload, pos, p1 - pos);
        var kindText = Encoding.UTF8.GetString(payload, p1 + 1, p2 - p1 - 1);
        if (!int.TryParse(kindText, NumberStyles.None, CultureInfo.InvariantCulture, out kind) ||
            kind < (int)GroupLocalMessageKind.Text ||
            kind > (int)GroupLocalMessageKind.OtherBinary)
            return false;
        var name = Encoding.UTF8.GetString(payload, p2 + 1, p3 - p2 - 1);
        fileName = string.IsNullOrWhiteSpace(name) ? null : name;
        body = payload.AsMemory(p3 + 1);
        return groupId.Length > 0;
    }

    public async Task RetryFailedLocalMessageAsync(Guid groupId, Guid messageId,
        CancellationToken ct = default)
    {
        var user = RequireUser();
        var row = await _repo.GetLocalMessageAsync(user.Id, messageId.ToString("N"), ct)
            .ConfigureAwait(false);
        if (row == null ||
            !string.Equals(row.GroupId, GroupRepository.FormatGroupId(groupId), StringComparison.Ordinal) ||
            !row.IsOutgoing ||
            row.DeliveryStatus != (int)GroupAggregateDeliveryStatus.Failed)
            return;

        row.DeliveryStatus = (int)GroupAggregateDeliveryStatus.Pending;
        row.AttemptCount = 0;
        row.LastError = null;
        row.NextAttemptUtcTicks = DateTimeOffset.UtcNow.UtcTicks;
        await _repo.UpsertLocalMessageAsync(row, ct).ConfigureAwait(false);
        RaiseLocalMessagesChanged(groupId);
    }

    internal void RaiseLocalMessagesChanged(Guid groupId)
    {
        try
        {
            LocalMessagesChanged?.Invoke(groupId);
        }
        catch
        {
            // UI subscribers must not break persistence.
        }

        RaiseSyncStatusChanged(groupId);
    }

    private void RaiseGroupsChanged()
    {
        try
        {
            GroupsChanged?.Invoke();
        }
        catch
        {
            // subscribers must not break group flows
        }
    }

    internal void RaiseSyncStatusChanged(Guid groupId)
    {
        try
        {
            SyncStatusChanged?.Invoke(groupId);
        }
        catch
        {
            // UI subscribers must not break persistence.
        }
    }

    internal static GroupLocalMessage FromEntity(GroupLocalMessageEntity row)
    {
        Guid.TryParseExact(row.MessageId, "N", out var mid);
        if (mid == Guid.Empty)
            Guid.TryParse(row.MessageId, out mid);
        return new GroupLocalMessage
        {
            MessageId = mid == Guid.Empty ? Guid.NewGuid() : mid,
            Kind = (GroupLocalMessageKind)row.Kind,
            SenderDisplayName = row.SenderDisplayName ?? "",
            SenderNetworkId = row.SenderNetworkId,
            CreatedUtc = new DateTimeOffset(row.CreatedUtcTicks, TimeSpan.Zero),
            Text = row.Text,
            FileName = row.FileName,
            MimeType = row.MimeType,
            Bytes = row.PayloadBlob,
            IsOutgoing = row.IsOutgoing,
            DeliveryStatus = (GroupAggregateDeliveryStatus)row.DeliveryStatus,
            AttemptCount = row.AttemptCount,
            NextAttemptUtc = row.NextAttemptUtcTicks > 0
                ? new DateTimeOffset(row.NextAttemptUtcTicks, TimeSpan.Zero)
                : null,
            LastAttemptUtc = row.LastAttemptUtcTicks > 0
                ? new DateTimeOffset(row.LastAttemptUtcTicks, TimeSpan.Zero)
                : null,
            LastError = row.LastError,
            IsEdited = row.IsEdited,
            EditedUtc = row.EditedUtcTicks > 0
                ? new DateTimeOffset(row.EditedUtcTicks, TimeSpan.Zero)
                : null,
            EditId = row.EditId,
            PendingDeleteCrId = row.PendingDeleteCrId
        };
    }

    private static GroupMessageActionPermissions BuildMessagePermissions(
        UserEntity user,
        GroupLocalMessageEntity row,
        GroupMemberEntity? me)
    {
        var role = me == null ? GroupMemberRole.Member : (GroupMemberRole)me.Role;
        var status = me == null ? GroupMemberStatus.Left : (GroupMemberStatus)me.Status;
        return GroupMessagePolicy.GetPermissions(
            role,
            status,
            user.NetworkIdShort,
            row.SenderNetworkId,
            !string.IsNullOrWhiteSpace(row.PendingDeleteCrId));
    }

    private async Task<GroupSummary> CreateJoinDemoAsync(string name, GroupMemberStatus myStatus,
        CancellationToken ct)
    {
        var user = RequireUser();
        var groupId = Guid.NewGuid();
        var groupIdKey = GroupRepository.FormatGroupId(groupId);
        var now = DateTime.UtcNow.Ticks;
        var group = new GroupEntity
        {
            GroupId = groupIdKey,
            UserId = user.Id,
            Name = name,
            OwnerNetworkId = "owner-demo-nid",
            CreatedUtcTicks = now,
            UpdatedUtcTicks = now
        };
        await _repo.UpsertGroupWithMembersAsync(group,
        [
            new GroupMemberEntity
            {
                UserId = user.Id,
                GroupId = groupIdKey,
                NetworkId = "owner-demo-nid",
                DisplayName = "Owner",
                Role = (int)GroupMemberRole.Owner,
                Status = (int)GroupMemberStatus.Active
            },
            new GroupMemberEntity
            {
                UserId = user.Id,
                GroupId = groupIdKey,
                NetworkId = user.NetworkIdShort,
                DisplayName = DisplayNameOf(user),
                Role = (int)GroupMemberRole.Member,
                Status = (int)myStatus
            }
        ], ct).ConfigureAwait(false);

        return new GroupSummary
        {
            GroupId = groupId,
            Name = name,
            OwnerNetworkId = "owner-demo-nid",
            MyStatus = myStatus,
            MyRole = GroupMemberRole.Member
        };
    }

    private async Task<IReadOnlyList<GroupCrOutboxTargetEntity>> ListActiveServerTargetsAsync(
        UserEntity user,
        CancellationToken ct)
    {
        var servers = await _servers.ListByUserAsync(user.Id, ct).ConfigureAwait(false);
        return servers
            .Where(s => s.Active)
            .Select(s => new GroupCrOutboxTargetEntity
            {
                TargetKind = GroupCrOutboxTargetKind.MessengerServer,
                TargetKey = GroupRepository.MessengerServerTargetKey(s.BaseUrl, s.FingerprintSha256),
                Status = (int)GroupCrOutboxTargetStatus.Pending
            })
            .ToList();
    }

    private async Task EnqueueApproveMemberAsync(
        UserEntity user,
        GroupEntity group,
        string targetNetworkId,
        Guid crId,
        CancellationToken ct)
    {
        if (!GroupRepository.TryParseGroupId(group.GroupId, out var groupGuid))
            return;

        var payload = GroupCrPayloadCodec.EncodeApproveMember(
            crId, groupGuid, user.NetworkIdShort, targetNetworkId);
        await EnqueueQuorumActionAsync(
                user, group, crId, GroupCrChangeType.ApproveMember, payload, ct)
            .ConfigureAwait(false);
    }

    private async Task EnqueueAddMemberAsync(
        UserEntity user,
        GroupEntity group,
        string targetNetworkId,
        CancellationToken ct)
    {
        if (!GroupRepository.TryParseGroupId(group.GroupId, out var groupGuid))
            return;

        var crId = Guid.NewGuid();
        var payload = GroupCrPayloadCodec.EncodeAddMember(
            crId, groupGuid, user.NetworkIdShort, targetNetworkId);
        // Peer CR transports (UdpPeer/Bluetooth/LoRa) are not driven yet.
        // GroupInvite (0x34) already goes through IGroupInviteWireSender; do not enqueue
        // placeholder peer targets — they stay Pending forever and pin the sync UI.
        await EnqueueQuorumActionAsync(
                user, group, crId, GroupCrChangeType.AddMember, payload, ct)
            .ConfigureAwait(false);
    }

    private async Task EnqueueQuorumActionAsync(
        UserEntity user,
        GroupEntity group,
        Guid crId,
        string changeType,
        byte[] payload,
        CancellationToken ct)
    {
        var targets = await ListActiveServerTargetsAsync(user, ct).ConfigureAwait(false);
        var now = DateTime.UtcNow.Ticks;
        var outbox = new GroupCrOutboxEntity
        {
            OutboxId = Guid.NewGuid().ToString("N"),
            UserId = user.Id,
            GroupId = group.GroupId,
            CrId = crId.ToString("N"),
            ChangeType = changeType,
            PayloadBlob = payload,
            RetentionClass = 0,
            CreatedUtcTicks = now,
            NextAttemptUtcTicks = now
        };
        await _repo.TryEnqueueOutboxAsync(outbox, targets, ct).ConfigureAwait(false);
        await _repo.UpsertPendingActionAsync(new GroupPendingActionEntity
        {
            CrId = crId.ToString("N"),
            UserId = user.Id,
            GroupId = group.GroupId,
            ChangeType = changeType,
            PayloadBlob = payload,
            CreatedUtcTicks = now
        }, ct).ConfigureAwait(false);
        if (GroupRepository.TryParseGroupId(group.GroupId, out var gid))
            RaiseSyncStatusChanged(gid);
    }

    private async Task EnqueueStatePublishAsync(
        UserEntity user,
        GroupEntity group,
        GroupAttachmentPolicy policy,
        CancellationToken ct)
    {
        if (!GroupRepository.TryParseGroupId(group.GroupId, out var groupGuid))
            return;

        var crId = Guid.NewGuid();
        var payload = GroupCrPayloadCodec.EncodeStatePublish(
            crId, groupGuid, group.OwnerNetworkId, group.Name, group.Description, policy);

        var servers = await _servers.ListByUserAsync(user.Id, ct).ConfigureAwait(false);
        var targets = servers
            .Where(s => s.Active)
            .Select(s => new GroupCrOutboxTargetEntity
            {
                TargetKind = GroupCrOutboxTargetKind.MessengerServer,
                TargetKey = GroupRepository.MessengerServerTargetKey(s.BaseUrl, s.FingerprintSha256),
                Status = (int)GroupCrOutboxTargetStatus.Pending
            })
            .ToList();

        // No servers yet: still create outbox with zero targets so future workers can add none;
        // Create stays local-only until servers appear (caller may enqueue again later if needed).
        var now = DateTime.UtcNow.Ticks;
        var outbox = new GroupCrOutboxEntity
        {
            OutboxId = Guid.NewGuid().ToString("N"),
            UserId = user.Id,
            GroupId = group.GroupId,
            CrId = crId.ToString("N"),
            ChangeType = GroupCrChangeType.StatePublish,
            PayloadBlob = payload,
            RetentionClass = 0,
            CreatedUtcTicks = now,
            NextAttemptUtcTicks = now
        };
        await _repo.TryEnqueueOutboxAsync(outbox, targets, ct).ConfigureAwait(false);
        if (GroupRepository.TryParseGroupId(group.GroupId, out var gid))
            RaiseSyncStatusChanged(gid);
    }

    private UserEntity RequireUser() =>
        _auth.CurrentUser ?? throw new InvalidOperationException("Not signed in.");

    private static string DisplayNameOf(UserEntity user) =>
        string.IsNullOrWhiteSpace(user.Nickname) ? user.NetworkIdShort : user.Nickname;

    private static GroupSummary ToSummary(GroupEntity group, GroupMemberEntity? me)
    {
        GroupRepository.TryParseGroupId(group.GroupId, out var id);
        return new GroupSummary
        {
            GroupId = id,
            Name = group.Name,
            Description = group.Description,
            OwnerNetworkId = group.OwnerNetworkId,
            MyStatus = me == null ? GroupMemberStatus.Left : (GroupMemberStatus)me.Status,
            MyRole = me == null ? null : (GroupMemberRole)me.Role
        };
    }

    private static GroupMemberView ToView(GroupMemberEntity m) => new()
    {
        NetworkId = m.NetworkId,
        DisplayName = m.DisplayName,
        Role = (GroupMemberRole)m.Role,
        Status = (GroupMemberStatus)m.Status,
        IsBot = m.IsBot,
        BanReason = m.BanReason < 0 ? null : (BanReasonCode)m.BanReason,
        BanComment = m.BanComment
    };

    private static GroupAttachmentPolicy PolicyFromEntity(GroupEntity g) => new()
    {
        AllowPhoto = g.AllowPhoto,
        AllowVideo = g.AllowVideo,
        AllowVoice = g.AllowVoice,
        AllowOtherBinary = g.AllowOtherBinary,
        MaxPhotoBytes = g.MaxPhotoBytes,
        MaxVideoBytes = g.MaxVideoBytes,
        MaxVoiceBytes = g.MaxVoiceBytes,
        MaxOtherBinaryBytes = g.MaxOtherBinaryBytes
    };

    private static void ApplyPolicy(GroupEntity g, GroupAttachmentPolicy p)
    {
        g.AllowPhoto = p.AllowPhoto;
        g.AllowVideo = p.AllowVideo;
        g.AllowVoice = p.AllowVoice;
        g.AllowOtherBinary = p.AllowOtherBinary;
        g.MaxPhotoBytes = p.MaxPhotoBytes;
        g.MaxVideoBytes = p.MaxVideoBytes;
        g.MaxVoiceBytes = p.MaxVoiceBytes;
        g.MaxOtherBinaryBytes = p.MaxOtherBinaryBytes;
    }

    private static int RoleOrder(GroupMemberRole role) => role switch
    {
        GroupMemberRole.Owner => 0,
        GroupMemberRole.Admin => 1,
        _ => 2
    };
}
