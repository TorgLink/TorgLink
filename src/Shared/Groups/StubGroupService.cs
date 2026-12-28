using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace TorgLink.Groups;

/// <summary>
/// In-memory Groups UI stub (tests / offline demos). Prefer <see cref="SqliteGroupService"/> in app hosts.
/// No sync-over-async storage — does not block the UI thread.
/// </summary>
public sealed class StubGroupService : IGroupService
{
    private readonly object _syncObj = new();
    private readonly Dictionary<Guid, GroupRecord> _groups = new();
    private readonly Dictionary<Guid, List<GroupLocalMessage>> _localMessages = new();
    private readonly HashSet<(Guid GroupId, Guid MessageId)> _deletedMessages = new();
    private string _localNetworkId = "local-stub-nid";
    private string _localDisplayName = "Me";

    public event Action<Guid>? LocalMessagesChanged;
    public event Action<Guid>? SyncStatusChanged;
    public event Action? GroupsChanged;

    public void SetLocalIdentity(string networkId, string displayName)
    {
        if (string.IsNullOrWhiteSpace(networkId))
            return;
        lock (_syncObj)
        {
            _localNetworkId = networkId.Trim();
            _localDisplayName = string.IsNullOrWhiteSpace(displayName) ? _localNetworkId : displayName.Trim();
        }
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

            return Task.FromResult(ToSummary(rec));
        }
    }

    public Task InviteMembersAsync(InviteMembersRequest request, CancellationToken ct = default)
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
                throw new InvalidOperationException("Only active owner/admin can invite members.");

            foreach (var raw in request.TargetNetworkIds ?? Array.Empty<string>())
            {
                if (string.IsNullOrWhiteSpace(raw))
                    continue;
                var targetId = raw.Trim();
                if (string.Equals(targetId, _localNetworkId, StringComparison.Ordinal))
                    continue;
                var existing = rec.Members.FirstOrDefault(m => m.NetworkId == targetId);
                if (existing?.Status == GroupMemberStatus.Active)
                    continue;
                if (existing == null)
                {
                    rec.Members.Add(new GroupMemberView
                    {
                        NetworkId = targetId,
                        DisplayName = targetId,
                        Role = GroupMemberRole.Member,
                        Status = GroupMemberStatus.PendingJoin
                    });
                }
                else
                {
                    existing.Status = GroupMemberStatus.PendingJoin;
                    existing.Role = GroupMemberRole.Member;
                }
            }

            GroupsChanged?.Invoke();
            return Task.CompletedTask;
        }
    }

    public Task<GroupSummary> RecordIncomingGroupInviteAsync(
        Guid groupId,
        string inviterNetworkId,
        string? inviterDisplayName,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        lock (_syncObj)
        {
            var id = groupId == Guid.Empty ? Guid.NewGuid() : groupId;
            if (!_groups.TryGetValue(id, out var rec))
            {
                rec = new GroupRecord
                {
                    GroupId = id,
                    Name = "Group invite",
                    OwnerNetworkId = inviterNetworkId.Trim(),
                    Policy = new GroupAttachmentPolicy()
                };
                rec.Members.Add(new GroupMemberView
                {
                    NetworkId = inviterNetworkId.Trim(),
                    DisplayName = string.IsNullOrWhiteSpace(inviterDisplayName)
                        ? inviterNetworkId.Trim()
                        : inviterDisplayName!.Trim(),
                    Role = GroupMemberRole.Admin,
                    Status = GroupMemberStatus.Active
                });
                rec.Members.Add(new GroupMemberView
                {
                    NetworkId = _localNetworkId,
                    DisplayName = _localDisplayName,
                    Role = GroupMemberRole.Member,
                    Status = GroupMemberStatus.IncomingInvite
                });
                _groups[id] = rec;
            }
            else
            {
                var me = rec.Members.FirstOrDefault(m => m.NetworkId == _localNetworkId);
                if (me == null)
                {
                    rec.Members.Add(new GroupMemberView
                    {
                        NetworkId = _localNetworkId,
                        DisplayName = _localDisplayName,
                        Role = GroupMemberRole.Member,
                        Status = GroupMemberStatus.IncomingInvite
                    });
                }
                else if (me.Status != GroupMemberStatus.Active && me.Status != GroupMemberStatus.PendingJoin)
                {
                    me.Status = GroupMemberStatus.IncomingInvite;
                }
            }

            GroupsChanged?.Invoke();
            return Task.FromResult(ToSummary(rec));
        }
    }

    public Task<GroupSummary> AcceptGroupInviteAsync(Guid groupId, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        lock (_syncObj)
        {
            if (!_groups.TryGetValue(groupId, out var rec))
                throw new InvalidOperationException("Group not found.");
            var me = rec.Members.FirstOrDefault(m => m.NetworkId == _localNetworkId)
                     ?? throw new InvalidOperationException("Invite not found.");
            me.Status = GroupMemberStatus.PendingJoin;
            GroupsChanged?.Invoke();
            return Task.FromResult(ToSummary(rec));
        }
    }

    public Task DeclineGroupInviteAsync(Guid groupId, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        lock (_syncObj)
        {
            if (!_groups.TryGetValue(groupId, out var rec))
                return Task.CompletedTask;
            var me = rec.Members.FirstOrDefault(m => m.NetworkId == _localNetworkId);
            if (me?.Status == GroupMemberStatus.IncomingInvite)
                rec.Members.Remove(me);
            GroupsChanged?.Invoke();
            return Task.CompletedTask;
        }
    }

    public Task<GroupSummary> ApproveJoinAsync(Guid groupId, string? targetNetworkId = null,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        lock (_syncObj)
        {
            if (!_groups.TryGetValue(groupId, out var rec))
                throw new InvalidOperationException("Group not found.");
            var targetId = string.IsNullOrWhiteSpace(targetNetworkId) ? _localNetworkId : targetNetworkId!.Trim();
            var target = rec.Members.FirstOrDefault(m => m.NetworkId == targetId)
                         ?? throw new InvalidOperationException("Join request not found.");
            if (target.Status is GroupMemberStatus.PendingJoin or GroupMemberStatus.Rejected)
            {
                target.Status = GroupMemberStatus.Active;
                target.Role = GroupMemberRole.Member;
            }

            GroupsChanged?.Invoke();
            return Task.FromResult(ToSummary(rec));
        }
    }

    public Task<GroupSummary> CastApproveVoteAsync(
        Guid groupId,
        Guid crId,
        string targetNetworkId,
        bool approve,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        _ = crId;
        if (approve)
            return ApproveJoinAsync(groupId, targetNetworkId, ct);
        lock (_syncObj)
        {
            if (!_groups.TryGetValue(groupId, out var rec))
                throw new InvalidOperationException("Group not found.");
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
                me.Status is GroupMemberStatus.PendingJoin
                    or GroupMemberStatus.Rejected
                    or GroupMemberStatus.IncomingInvite)
                return Task.FromResult((IReadOnlyList<GroupMemberView>)Array.Empty<GroupMemberView>());
            var list = rec.Members
                .Where(m => m.Status is GroupMemberStatus.Active or GroupMemberStatus.Banned)
                .Select(CloneMember)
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
            rec.Policy = ClonePolicy(request.Policy);
            return Task.CompletedTask;
        }
    }

    public Task BanMemberAsync(BanMemberRequest request, CancellationToken ct = default)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));
        ct.ThrowIfCancellationRequested();
        lock (_syncObj)
        {
            if (!_groups.TryGetValue(request.GroupId, out var rec))
                throw new InvalidOperationException("Group not found.");
            var target = rec.Members.FirstOrDefault(m => m.NetworkId == request.TargetNetworkId)
                         ?? throw new InvalidOperationException("Member not found.");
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
            var target = rec.Members.FirstOrDefault(m => m.NetworkId == request.TargetNetworkId)
                         ?? throw new InvalidOperationException("Member not found.");
            target.Status = GroupMemberStatus.Active;
            return Task.CompletedTask;
        }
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

    public Task<GroupSyncUiStatus> GetSyncStatusAsync(Guid groupId, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        lock (_syncObj)
        {
            if (_localMessages.TryGetValue(groupId, out var list) &&
                list.Any(m => m.IsOutgoing &&
                    (m.DeliveryStatus == GroupAggregateDeliveryStatus.Pending ||
                     m.DeliveryStatus == GroupAggregateDeliveryStatus.Sent)))
                return Task.FromResult(GroupSyncUiStatus.Syncing);
            return Task.FromResult(GroupSyncUiStatus.Working);
        }
    }

    public Task<IReadOnlyList<GroupLocalMessage>> ListLocalMessagesAsync(Guid groupId, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        lock (_syncObj)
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
        lock (_syncObj)
        {
            if (_deletedMessages.Contains((groupId, message.MessageId)))
                throw new InvalidOperationException("A hard-deleted message cannot be re-added.");
            if (!_localMessages.TryGetValue(groupId, out var list))
            {
                list = new List<GroupLocalMessage>();
                _localMessages[groupId] = list;
            }

            var stored = new GroupLocalMessage
            {
                MessageId = message.MessageId,
                Kind = message.Kind,
                SenderDisplayName = message.SenderDisplayName,
                SenderNetworkId = message.SenderNetworkId ?? _localNetworkId,
                CreatedUtc = message.CreatedUtc,
                Text = message.Text,
                FileName = message.FileName,
                MimeType = message.MimeType,
                Bytes = message.Bytes,
                IsOutgoing = true,
                DeliveryStatus = GroupAggregateDeliveryStatus.Pending,
                AttemptCount = 0,
                NextAttemptUtc = DateTimeOffset.UtcNow
            };
            list.Add(stored);
        }

        LocalMessagesChanged?.Invoke(groupId);
        SyncStatusChanged?.Invoke(groupId);
        return Task.CompletedTask;
    }

    public Task<GroupMessageActionPermissions> GetMessageActionsAsync(
        Guid groupId,
        Guid messageId,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        lock (_syncObj)
        {
            if (!_localMessages.TryGetValue(groupId, out var list))
                return Task.FromResult(GroupMessageActionPermissions.None);
            var message = list.FirstOrDefault(m => m.MessageId == messageId);
            if (message == null)
                return Task.FromResult(GroupMessageActionPermissions.None);
            if (!_groups.TryGetValue(groupId, out var rec))
                return Task.FromResult(GroupMessageActionPermissions.None);
            var me = rec.Members.FirstOrDefault(m => m.NetworkId == _localNetworkId);
            if (me == null)
                return Task.FromResult(GroupMessageActionPermissions.None);
            return Task.FromResult(GroupMessagePolicy.GetPermissions(
                me.Role,
                me.Status,
                _localNetworkId,
                message.SenderNetworkId,
                message.IsDeletePending));
        }
    }

    public Task EditLocalMessageAsync(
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

        ct.ThrowIfCancellationRequested();
        lock (_syncObj)
        {
            var list = GetMessageListOrThrow(groupId);
            var idx = list.FindIndex(m => m.MessageId == messageId);
            if (idx < 0)
            {
                if (_deletedMessages.Contains((groupId, messageId)))
                    throw new InvalidOperationException("A hard-deleted message cannot be edited.");
                throw new InvalidOperationException("Message not found.");
            }
            var old = list[idx];
            if (old.IsDeletePending)
                throw new InvalidOperationException("A message pending deletion cannot be edited.");
            var rec = _groups[groupId];
            var me = rec.Members.FirstOrDefault(m => m.NetworkId == _localNetworkId);
            if (me == null ||
                !GroupMessagePolicy.CanEdit(me.Status, _localNetworkId, old.SenderNetworkId))
                throw new InvalidOperationException("Only the Active author may edit this message.");

            list[idx] = new GroupLocalMessage
            {
                MessageId = old.MessageId,
                Kind = old.Kind,
                SenderDisplayName = old.SenderDisplayName,
                SenderNetworkId = old.SenderNetworkId,
                CreatedUtc = old.CreatedUtc,
                Text = text,
                FileName = old.FileName,
                MimeType = old.MimeType,
                Bytes = old.Bytes,
                IsOutgoing = old.IsOutgoing,
                DeliveryStatus = old.DeliveryStatus,
                AttemptCount = old.AttemptCount,
                NextAttemptUtc = old.NextAttemptUtc,
                LastAttemptUtc = old.LastAttemptUtc,
                LastError = old.LastError,
                IsEdited = true,
                EditedUtc = DateTimeOffset.UtcNow,
                EditId = Guid.NewGuid().ToString("N"),
                PendingDeleteCrId = old.PendingDeleteCrId
            };
        }

        LocalMessagesChanged?.Invoke(groupId);
        SyncStatusChanged?.Invoke(groupId);
        return Task.CompletedTask;
    }

    public Task RequestDeleteMessageAsync(
        Guid groupId,
        Guid messageId,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var changed = false;
        lock (_syncObj)
        {
            var list = GetMessageListOrThrow(groupId);
            var idx = list.FindIndex(m => m.MessageId == messageId);
            if (idx < 0)
            {
                if (_deletedMessages.Contains((groupId, messageId)))
                    return Task.CompletedTask;
                throw new InvalidOperationException("Message not found.");
            }
            var old = list[idx];
            if (old.IsDeletePending)
                return Task.CompletedTask;
            var rec = _groups[groupId];
            var me = rec.Members.FirstOrDefault(m => m.NetworkId == _localNetworkId);
            if (me == null ||
                !GroupMessagePolicy.CanDelete(me.Role, me.Status, _localNetworkId, old.SenderNetworkId))
                throw new InvalidOperationException("Only the Active author, Owner, or Admin may delete this message.");

            var crId = Guid.NewGuid().ToString("N");
            var selfDelete = string.Equals(
                old.SenderNetworkId?.Trim(),
                _localNetworkId.Trim(),
                StringComparison.Ordinal);
            if (selfDelete)
            {
                list.RemoveAt(idx);
                _deletedMessages.Add((groupId, messageId));
                changed = true;
            }
            else
            {
                list[idx] = new GroupLocalMessage
                {
                    MessageId = old.MessageId,
                    Kind = old.Kind,
                    SenderDisplayName = old.SenderDisplayName,
                    SenderNetworkId = old.SenderNetworkId,
                    CreatedUtc = old.CreatedUtc,
                    Text = old.Text,
                    FileName = old.FileName,
                    MimeType = old.MimeType,
                    Bytes = old.Bytes,
                    IsOutgoing = old.IsOutgoing,
                    DeliveryStatus = old.DeliveryStatus,
                    AttemptCount = old.AttemptCount,
                    NextAttemptUtc = old.NextAttemptUtc,
                    LastAttemptUtc = old.LastAttemptUtc,
                    LastError = old.LastError,
                    IsEdited = old.IsEdited,
                    EditedUtc = old.EditedUtc,
                    EditId = old.EditId,
                    PendingDeleteCrId = crId
                };
                changed = true;
            }
        }

        if (changed)
        {
            LocalMessagesChanged?.Invoke(groupId);
            SyncStatusChanged?.Invoke(groupId);
        }
        return Task.CompletedTask;
    }

    public Task CastDeleteMessageVoteAsync(
        Guid groupId,
        Guid crId,
        bool approve,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        _ = groupId;
        _ = crId;
        _ = approve;
        return Task.CompletedTask;
    }

    public Task RetryFailedLocalMessageAsync(Guid groupId, Guid messageId, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        lock (_syncObj)
        {
            if (!_localMessages.TryGetValue(groupId, out var list))
                return Task.CompletedTask;
            var idx = list.FindIndex(m => m.MessageId == messageId);
            if (idx < 0)
                return Task.CompletedTask;
            var old = list[idx];
            if (!old.CanRetrySend)
                return Task.CompletedTask;
            list[idx] = new GroupLocalMessage
            {
                MessageId = old.MessageId,
                Kind = old.Kind,
                SenderDisplayName = old.SenderDisplayName,
                SenderNetworkId = old.SenderNetworkId,
                CreatedUtc = old.CreatedUtc,
                Text = old.Text,
                FileName = old.FileName,
                MimeType = old.MimeType,
                Bytes = old.Bytes,
                IsOutgoing = true,
                DeliveryStatus = GroupAggregateDeliveryStatus.Pending,
                AttemptCount = 0,
                NextAttemptUtc = DateTimeOffset.UtcNow,
                IsEdited = old.IsEdited,
                EditedUtc = old.EditedUtc,
                EditId = old.EditId,
                PendingDeleteCrId = old.PendingDeleteCrId
            };
        }

        LocalMessagesChanged?.Invoke(groupId);
        SyncStatusChanged?.Invoke(groupId);
        return Task.CompletedTask;
    }

    private List<GroupLocalMessage> GetMessageListOrThrow(Guid groupId)
    {
        if (!_groups.ContainsKey(groupId))
            throw new InvalidOperationException("Group not found.");
        if (!_localMessages.TryGetValue(groupId, out var list))
            throw new InvalidOperationException("Message not found.");
        return list;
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
