using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ShortP2P.Auth;
using ShortP2P.Auth.Data;
using ShortP2P.Client.Data;
using ShortP2P.Client.Services;
using ShortP2P.Client.Services.MessengerServers;

namespace TorgLink.Groups;

/// <summary>
/// SQLite-backed <see cref="IGroupService"/>. Create/List are local-first; CR delivery is async via outbox.
/// </summary>
public sealed class SqliteGroupService : IGroupService
{
    private readonly GroupRepository _repo;
    private readonly IMessengerServerRepository _servers;
    private readonly AuthService _auth;
    private readonly object _msgSync = new();
    private readonly Dictionary<Guid, List<GroupLocalMessage>> _localMessages = new();

    public SqliteGroupService(
        GroupRepository repo,
        IMessengerServerRepository servers,
        AuthService auth)
    {
        _repo = repo ?? throw new ArgumentNullException(nameof(repo));
        _servers = servers ?? throw new ArgumentNullException(nameof(servers));
        _auth = auth ?? throw new ArgumentNullException(nameof(auth));
    }

    /// <summary>No-op for call-site compatibility; identity comes from <see cref="AuthService.CurrentUser"/>.</summary>
    public void SetLocalIdentity(string networkId, string displayName)
    {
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

        target.Status = (int)GroupMemberStatus.Active;
        target.Role = (int)GroupMemberRole.Member;
        await _repo.UpsertMemberAsync(target, ct).ConfigureAwait(false);
        group.UpdatedUtcTicks = DateTime.UtcNow.Ticks;
        await _repo.UpdateGroupAsync(group, ct).ConfigureAwait(false);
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
            me.Status is (int)GroupMemberStatus.PendingJoin or (int)GroupMemberStatus.Rejected)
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

    public Task<IReadOnlyList<GroupLocalMessage>> ListLocalMessagesAsync(Guid groupId,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        lock (_msgSync)
        {
            if (!_localMessages.TryGetValue(groupId, out var list))
                return Task.FromResult((IReadOnlyList<GroupLocalMessage>)Array.Empty<GroupLocalMessage>());
            return Task.FromResult((IReadOnlyList<GroupLocalMessage>)list.ToList());
        }
    }

    public Task AppendLocalMessageAsync(Guid groupId, GroupLocalMessage message, CancellationToken ct = default)
    {
        if (message == null)
            throw new ArgumentNullException(nameof(message));
        ct.ThrowIfCancellationRequested();
        lock (_msgSync)
        {
            if (!_localMessages.TryGetValue(groupId, out var list))
            {
                list = new List<GroupLocalMessage>();
                _localMessages[groupId] = list;
            }

            list.Add(message);
            return Task.CompletedTask;
        }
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
