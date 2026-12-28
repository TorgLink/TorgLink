using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ShortP2P.Auth;
using ShortP2P.Auth.Data;
using ShortP2P.Client.Data;
using ShortP2P.Client.Routing;
using ShortP2P.Client.Services;
using ShortP2P.Client.Services.MessengerServers;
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

            if (existing == null)
            {
                await _repo.UpsertMemberAsync(new GroupMemberEntity
                {
                    UserId = user.Id,
                    GroupId = groupIdKey,
                    NetworkId = targetId,
                    DisplayName = targetId,
                    Role = (int)GroupMemberRole.Member,
                    Status = (int)GroupMemberStatus.PendingJoin
                }, ct).ConfigureAwait(false);
            }
            else if (existing.Status is (int)GroupMemberStatus.Left or (int)GroupMemberStatus.Rejected)
            {
                existing.Status = (int)GroupMemberStatus.PendingJoin;
                existing.Role = (int)GroupMemberRole.Member;
                await _repo.UpsertMemberAsync(existing, ct).ConfigureAwait(false);
            }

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
        var eligible = (await _repo.ListMembersAsync(user.Id, groupIdKey, ct).ConfigureAwait(false))
            .Where(m =>
                m.Status == (int)GroupMemberStatus.Active &&
                !m.IsBot &&
                !string.Equals(m.NetworkId, user.NetworkIdShort, StringComparison.Ordinal))
            .Select(m => m.NetworkId)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        await EnqueueApproveMemberAsync(user, group, targetId, crId, ct).ConfigureAwait(false);

        if (_quorum != null)
        {
            try
            {
                await _quorum.OpenApproveMemberQuorumAsync(
                        groupIdKey,
                        crId.ToString("N"),
                        user.NetworkIdShort,
                        targetId,
                        eligible,
                        ct)
                    .ConfigureAwait(false);
            }
            catch
            {
                // Local CR still proceeds; server tally is best-effort.
            }
        }

        // Apply locally when quorum is auto-met (N=0) or required approvals is already 0.
        if (GroupQuorumClient.RequiredApprovals(eligible.Count) == 0)
        {
            target.Status = (int)GroupMemberStatus.Active;
            target.Role = (int)GroupMemberRole.Member;
            await _repo.UpsertMemberAsync(target, ct).ConfigureAwait(false);
            if (_quorum != null)
            {
                try
                {
                    await _quorum.UpsertAdmissionAsync(
                            groupIdKey,
                            targetId,
                            GroupAdmissionStatusDto.Active,
                            "Member",
                            ct)
                        .ConfigureAwait(false);
                }
                catch
                {
                    // ignore
                }
            }
        }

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

        if (status is { QuorumMet: true } && approve)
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

        ApplyPolicy(group, request.Policy);
        group.UpdatedUtcTicks = DateTime.UtcNow.Ticks;
        await _repo.UpdateGroupAsync(group, ct).ConfigureAwait(false);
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

        target.Status = (int)GroupMemberStatus.Banned;
        target.BanReason = (int)request.Reason;
        target.BanComment = BanReasonCatalog.ClampComment(request.Comment);
        await _repo.UpsertMemberAsync(target, ct).ConfigureAwait(false);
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
        target.Status = (int)GroupMemberStatus.Active;
        await _repo.UpsertMemberAsync(target, ct).ConfigureAwait(false);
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
            RaiseLocalMessagesChanged(groupId);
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

        var now = DateTime.UtcNow.Ticks;
        var outbox = new GroupCrOutboxEntity
        {
            OutboxId = Guid.NewGuid().ToString("N"),
            UserId = user.Id,
            GroupId = group.GroupId,
            CrId = crId.ToString("N"),
            ChangeType = GroupCrChangeType.ApproveMember,
            PayloadBlob = payload,
            RetentionClass = 0,
            CreatedUtcTicks = now,
            NextAttemptUtcTicks = now
        };
        await _repo.TryEnqueueOutboxAsync(outbox, targets, ct).ConfigureAwait(false);
        if (GroupRepository.TryParseGroupId(group.GroupId, out var gid))
            RaiseSyncStatusChanged(gid);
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

        // Peer CR transports (UdpPeer/Bluetooth/LoRa) are not driven yet.
        // GroupInvite (0x34) already goes through IGroupInviteWireSender; do not enqueue
        // placeholder peer targets — they stay Pending forever and pin the sync UI.

        var now = DateTime.UtcNow.Ticks;
        var outbox = new GroupCrOutboxEntity
        {
            OutboxId = Guid.NewGuid().ToString("N"),
            UserId = user.Id,
            GroupId = group.GroupId,
            CrId = crId.ToString("N"),
            ChangeType = GroupCrChangeType.AddMember,
            PayloadBlob = payload,
            RetentionClass = 0,
            CreatedUtcTicks = now,
            NextAttemptUtcTicks = now
        };
        await _repo.TryEnqueueOutboxAsync(outbox, targets, ct).ConfigureAwait(false);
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
