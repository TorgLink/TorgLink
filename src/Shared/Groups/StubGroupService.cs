using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace TorgLink.Groups;

/// <summary>
/// In-memory stub for Groups UI scaffolding. TODO: replace with Actual State + CR/network binding.
/// </summary>
public sealed class StubGroupService : IGroupService
{
    private readonly object _syncObj = new();
    private readonly Dictionary<Guid, GroupRecord> _groups = new();
    private string _localNetworkId = "local-stub-nid";
    private string _localDisplayName = "Me";

    public void SetLocalIdentity(string networkId, string displayName)
    {
        if (string.IsNullOrWhiteSpace(networkId))
            return;
        _localNetworkId = networkId.Trim();
        _localDisplayName = string.IsNullOrWhiteSpace(displayName) ? _localNetworkId : displayName.Trim();
    }

    public Task<IReadOnlyList<GroupSummary>> ListMyGroupsAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        lock (_syncObj)
        {
            var list = _groups.Values
                .Where(g => g.Members.Any(m => m.NetworkId == _localNetworkId && m.Status != GroupMemberStatus.Left))
                .Select(ToSummary)
                .OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
            return Task.FromResult((IReadOnlyList<GroupSummary>)list);
        }
    }

    public Task<GroupSummary> CreateGroupAsync(CreateGroupRequest request, CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));
        var name = (request.Name ?? "").Trim();
        if (name.Length == 0)
            throw new ArgumentException("Group name is required.", nameof(request));

        ct.ThrowIfCancellationRequested();
        lock (_syncObj)
        {
            var id = Guid.NewGuid();
            var rec = new GroupRecord
            {
                GroupId = id,
                Name = name,
                Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description!.Trim(),
                OwnerNetworkId = _localNetworkId,
                Policy = new GroupAttachmentPolicy()
            };
            rec.Members.Add(new GroupMemberView
            {
                NetworkId = _localNetworkId,
                DisplayName = _localDisplayName,
                Role = GroupMemberRole.Owner,
                Status = GroupMemberStatus.Active,
                IsBot = false
            });
            // Sample admins/members for UI walkthrough (not bots as Owner/Admin).
            rec.Members.Add(new GroupMemberView
            {
                NetworkId = "admin-demo-nid",
                DisplayName = "Demo Admin",
                Role = GroupMemberRole.Admin,
                Status = GroupMemberStatus.Active,
                IsBot = false
            });
            rec.Members.Add(new GroupMemberView
            {
                NetworkId = "member-demo-nid",
                DisplayName = "Demo Member",
                Role = GroupMemberRole.Member,
                Status = GroupMemberStatus.Active,
                IsBot = false
            });
            rec.Members.Add(new GroupMemberView
            {
                NetworkId = "bot-demo-nid",
                DisplayName = "Demo Bot",
                Role = GroupMemberRole.Member,
                Status = GroupMemberStatus.Active,
                IsBot = true
            });
            _groups[id] = rec;
            return Task.FromResult(ToSummary(rec));
        }
    }

    public Task<GroupSummary> RequestJoinAsync(JoinGroupRequest request, CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));
        ct.ThrowIfCancellationRequested();
        lock (_syncObj)
        {
            if (!_groups.TryGetValue(request.GroupId, out var rec))
            {
                // Stub: create a placeholder group so Pending UX is navigable without a real invite.
                rec = new GroupRecord
                {
                    GroupId = request.GroupId == Guid.Empty ? Guid.NewGuid() : request.GroupId,
                    Name = "Pending group",
                    OwnerNetworkId = "owner-demo-nid",
                    Policy = new GroupAttachmentPolicy()
                };
                rec.Members.Add(new GroupMemberView
                {
                    NetworkId = "owner-demo-nid",
                    DisplayName = "Owner",
                    Role = GroupMemberRole.Owner,
                    Status = GroupMemberStatus.Active
                });
                _groups[rec.GroupId] = rec;
            }

            var me = rec.Members.FirstOrDefault(m => m.NetworkId == _localNetworkId);
            if (me == null)
            {
                me = new GroupMemberView
                {
                    NetworkId = _localNetworkId,
                    DisplayName = _localDisplayName,
                    Role = GroupMemberRole.Member,
                    Status = GroupMemberStatus.PendingJoin,
                    IsBot = false
                };
                rec.Members.Add(me);
            }
            else if (me.Status == GroupMemberStatus.Left || me.Status == GroupMemberStatus.Banned)
            {
                // Sticky ban preserved on re-join; Left → Pending.
                if (me.Status != GroupMemberStatus.Banned)
                    me.Status = GroupMemberStatus.PendingJoin;
                me.Role = GroupMemberRole.Member;
            }

            return Task.FromResult(ToSummary(rec));
        }
    }

    /// <summary>
    /// Demo helper: create/list a group where the local user is Rejected (stop-sign in chat list).
    /// </summary>
    public Task<GroupSummary> RequestRejectedJoinDemoAsync(CancellationToken ct = default) =>
        CreateJoinDemoAsync("Rejected group", GroupMemberStatus.Rejected, ct);

    /// <summary>
    /// Demo helper: local user is an approved Active member — same open/read/write chat as owner.
    /// </summary>
    public Task<GroupSummary> RequestApprovedMemberDemoAsync(CancellationToken ct = default) =>
        CreateJoinDemoAsync("Approved member group", GroupMemberStatus.Active, ct);

    /// <summary>Owner/Admin stub: PendingJoin → Active for a target (or local user if blank).</summary>
    public Task<GroupSummary> ApproveJoinAsync(Guid groupId, string? targetNetworkId = null,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        lock (_syncObj)
        {
            if (!_groups.TryGetValue(groupId, out var rec))
                throw new InvalidOperationException("Group not found.");
            var actor = rec.Members.FirstOrDefault(m => m.NetworkId == _localNetworkId);
            if (actor == null || actor.Status != GroupMemberStatus.Active ||
                actor.Role is not (GroupMemberRole.Owner or GroupMemberRole.Admin))
                throw new InvalidOperationException("Only active owner/admin can approve join.");

            var targetId = string.IsNullOrWhiteSpace(targetNetworkId) ? _localNetworkId : targetNetworkId!.Trim();
            var target = rec.Members.FirstOrDefault(m => m.NetworkId == targetId);
            if (target == null)
                throw new InvalidOperationException("Join request not found.");
            if (target.Status == GroupMemberStatus.Banned)
                throw new InvalidOperationException("Banned member cannot be approved; unban first.");
            if (target.Status is not (GroupMemberStatus.PendingJoin or GroupMemberStatus.Rejected))
                return Task.FromResult(ToSummary(rec));

            target.Status = GroupMemberStatus.Active;
            target.Role = GroupMemberRole.Member;
            return Task.FromResult(ToSummary(rec));
        }
    }

    private Task<GroupSummary> CreateJoinDemoAsync(string name, GroupMemberStatus myStatus,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        lock (_syncObj)
        {
            var id = Guid.NewGuid();
            var rec = new GroupRecord
            {
                GroupId = id,
                Name = name,
                OwnerNetworkId = "owner-demo-nid",
                Policy = new GroupAttachmentPolicy()
            };
            rec.Members.Add(new GroupMemberView
            {
                NetworkId = "owner-demo-nid",
                DisplayName = "Owner",
                Role = GroupMemberRole.Owner,
                Status = GroupMemberStatus.Active
            });
            rec.Members.Add(new GroupMemberView
            {
                NetworkId = _localNetworkId,
                DisplayName = _localDisplayName,
                Role = GroupMemberRole.Member,
                Status = myStatus,
                IsBot = false
            });
            _groups[id] = rec;
            return Task.FromResult(ToSummary(rec));
        }
    }

    public Task<GroupSummary?> GetGroupAsync(Guid groupId, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        lock (_syncObj)
        {
            return Task.FromResult(_groups.TryGetValue(groupId, out var rec) ? ToSummary(rec) : null);
        }
    }

    public Task<IReadOnlyList<GroupMemberView>> GetVisibleMembersAsync(Guid groupId, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        lock (_syncObj)
        {
            if (!_groups.TryGetValue(groupId, out var rec))
                return Task.FromResult((IReadOnlyList<GroupMemberView>)Array.Empty<GroupMemberView>());

            var me = rec.Members.FirstOrDefault(m => m.NetworkId == _localNetworkId);
            if (me == null ||
                me.Status is GroupMemberStatus.PendingJoin or GroupMemberStatus.Rejected)
            {
                // Pending/Rejected: no full roster.
                return Task.FromResult((IReadOnlyList<GroupMemberView>)Array.Empty<GroupMemberView>());
            }

            // Bots never shown as Owner/Admin in UI.
            var list = rec.Members
                .Where(m => m.Status is GroupMemberStatus.Active or GroupMemberStatus.Banned)
                .Where(m => !(m.IsBot && m.Role is GroupMemberRole.Owner or GroupMemberRole.Admin))
                .Select(CloneMember)
                .OrderBy(m => RoleOrder(m.Role))
                .ThenBy(m => m.DisplayName, StringComparer.OrdinalIgnoreCase)
                .ToList();
            return Task.FromResult((IReadOnlyList<GroupMemberView>)list);
        }
    }

    public Task<GroupAttachmentPolicy> GetAttachmentPolicyAsync(Guid groupId, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        lock (_syncObj)
        {
            if (!_groups.TryGetValue(groupId, out var rec))
                return Task.FromResult(new GroupAttachmentPolicy());
            return Task.FromResult(ClonePolicy(rec.Policy));
        }
    }

    public Task SetAttachmentPolicyAsync(SetAttachmentPolicyRequest request, CancellationToken ct = default)
    {
        if (request?.Policy == null)
            throw new ArgumentNullException(nameof(request));
        ct.ThrowIfCancellationRequested();
        lock (_syncObj)
        {
            if (!_groups.TryGetValue(request.GroupId, out var rec))
                throw new InvalidOperationException("Group not found.");
            var me = rec.Members.FirstOrDefault(m => m.NetworkId == _localNetworkId);
            if (me == null || me.Role != GroupMemberRole.Owner || me.Status != GroupMemberStatus.Active)
                throw new InvalidOperationException("Only the active owner can set attachment policy.");
            rec.Policy = ClonePolicy(request.Policy);
            return Task.CompletedTask;
        }
    }

    public Task BanMemberAsync(BanMemberRequest request, CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));
        if (!BanReasonCatalog.IsValidForNewBan(request.Reason))
            throw new ArgumentException("BanReasonCode 1–15 is required for a new ban.", nameof(request));

        ct.ThrowIfCancellationRequested();
        lock (_syncObj)
        {
            if (!_groups.TryGetValue(request.GroupId, out var rec))
                throw new InvalidOperationException("Group not found.");
            var actor = rec.Members.FirstOrDefault(m => m.NetworkId == _localNetworkId);
            if (actor == null || actor.Status != GroupMemberStatus.Active ||
                actor.Role is not (GroupMemberRole.Owner or GroupMemberRole.Admin))
                throw new InvalidOperationException("Only active owner/admin can ban.");

            var target = rec.Members.FirstOrDefault(m => m.NetworkId == request.TargetNetworkId);
            if (target == null)
                throw new InvalidOperationException("Member not found.");
            if (target.Role is GroupMemberRole.Owner or GroupMemberRole.Admin && actor.Role != GroupMemberRole.Owner)
                throw new InvalidOperationException("Admin cannot ban owner or another admin.");
            if (target.Role == GroupMemberRole.Owner)
                throw new InvalidOperationException("Cannot ban the owner.");

            target.Status = GroupMemberStatus.Banned;
            target.BanReason = request.Reason;
            target.BanComment = BanReasonCatalog.ClampComment(request.Comment);
            return Task.CompletedTask;
        }
    }

    public Task UnbanMemberAsync(UnbanMemberRequest request, CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));
        ct.ThrowIfCancellationRequested();
        lock (_syncObj)
        {
            if (!_groups.TryGetValue(request.GroupId, out var rec))
                throw new InvalidOperationException("Group not found.");
            var actor = rec.Members.FirstOrDefault(m => m.NetworkId == _localNetworkId);
            if (actor == null || actor.Status != GroupMemberStatus.Active ||
                actor.Role is not (GroupMemberRole.Owner or GroupMemberRole.Admin))
                throw new InvalidOperationException("Only active owner/admin can unban.");

            var target = rec.Members.FirstOrDefault(m => m.NetworkId == request.TargetNetworkId);
            if (target == null)
                throw new InvalidOperationException("Member not found.");
            target.Status = GroupMemberStatus.Active;
            // Reason kept for history in stub; UI may still show last reason while banned only.
            return Task.CompletedTask;
        }
    }

    public bool CanOpenDirectChat(GroupMemberView member, GroupMemberStatus myStatus)
    {
        if (member == null || member.IsBot)
            return false;
        // Members (and banned) see Owner/Admins and may open 1:1.
        if (member.Role is GroupMemberRole.Owner or GroupMemberRole.Admin &&
            member.Status == GroupMemberStatus.Active)
            return myStatus is GroupMemberStatus.Active or GroupMemberStatus.Banned;
        return false;
    }

    private GroupSummary ToSummary(GroupRecord rec)
    {
        var me = rec.Members.FirstOrDefault(m => m.NetworkId == _localNetworkId);
        return new GroupSummary
        {
            GroupId = rec.GroupId,
            Name = rec.Name,
            Description = rec.Description,
            OwnerNetworkId = rec.OwnerNetworkId,
            MyStatus = me?.Status ?? GroupMemberStatus.Left,
            MyRole = me?.Role
        };
    }

    private static GroupMemberView CloneMember(GroupMemberView m) => new()
    {
        NetworkId = m.NetworkId,
        DisplayName = m.DisplayName,
        Role = m.Role,
        Status = m.Status,
        IsBot = m.IsBot,
        BanReason = m.BanReason,
        BanComment = m.BanComment
    };

    private static GroupAttachmentPolicy ClonePolicy(GroupAttachmentPolicy p) => new()
    {
        AllowPhoto = p.AllowPhoto,
        AllowVideo = p.AllowVideo,
        AllowVoice = p.AllowVoice,
        AllowOtherBinary = p.AllowOtherBinary,
        MaxPhotoBytes = p.MaxPhotoBytes,
        MaxVideoBytes = p.MaxVideoBytes,
        MaxVoiceBytes = p.MaxVoiceBytes,
        MaxOtherBinaryBytes = p.MaxOtherBinaryBytes
    };

    private static int RoleOrder(GroupMemberRole role) => role switch
    {
        GroupMemberRole.Owner => 0,
        GroupMemberRole.Admin => 1,
        _ => 2
    };

    private sealed class GroupRecord
    {
        public Guid GroupId { get; set; }
        public string Name { get; set; } = "";
        public string? Description { get; set; }
        public string OwnerNetworkId { get; set; } = "";
        public GroupAttachmentPolicy Policy { get; set; } = new();
        public List<GroupMemberView> Members { get; } = new();
    }
}
