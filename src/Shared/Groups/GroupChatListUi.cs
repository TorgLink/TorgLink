using System;

namespace TorgLink.Groups;

/// <summary>
/// Chat-list presentation for groups (badges, synthetic peer keys, open gate).
/// Stub overlay until group chats are persisted as first-class chat rows.
/// </summary>
public static class GroupChatListUi
{
    public const string PeerKeySourceKind = "group";
    public const string NetworkIdPrefix = "grp:";

    /// <summary>Road stop sign (U+1F6D1) for rejected join.</summary>
    public const string RejectedBadge = "\U0001F6D1";

    /// <summary>Exclamation for pending join approval.</summary>
    public const string PendingBadge = "!";

    public static string NetworkIdKey(Guid groupId) => NetworkIdPrefix + groupId.ToString("N");

    public static bool TryParseGroupId(string? peerNetworkIdShort, out Guid groupId)
    {
        groupId = Guid.Empty;
        if (string.IsNullOrWhiteSpace(peerNetworkIdShort))
            return false;
        var s = peerNetworkIdShort.Trim();
        if (!s.StartsWith(NetworkIdPrefix, StringComparison.OrdinalIgnoreCase))
            return false;
        return Guid.TryParseExact(s.Substring(NetworkIdPrefix.Length), "N", out groupId) && groupId != Guid.Empty;
    }

    public static bool IsGroupPeerKey(string? peerNetworkIdShort) =>
        TryParseGroupId(peerNetworkIdShort, out _);

    /// <summary>Stable negative synthetic chat id so list sync can key group rows without SQLite.</summary>
    public static int SyntheticChatId(Guid groupId)
    {
        unchecked
        {
            var h = groupId.GetHashCode();
            if (h >= 0)
                h = ~h;
            if (h == 0)
                h = int.MinValue;
            return h;
        }
    }

    public static string MembershipBadge(GroupMemberStatus status) => status switch
    {
        GroupMemberStatus.PendingJoin => PendingBadge,
        GroupMemberStatus.IncomingInvite => PendingBadge,
        GroupMemberStatus.Rejected => RejectedBadge,
        _ => ""
    };

    /// <summary>
    /// Owner and approved members (Active) open the group chat like a normal conversation.
    /// IncomingInvite / PendingJoin / Rejected stay listed with a badge but must not open the chat window.
    /// </summary>
    public static bool CanOpenGroupChat(GroupMemberStatus status) =>
        status == GroupMemberStatus.Active;

    public static bool NeedsInviteDecision(GroupMemberStatus status) =>
        status == GroupMemberStatus.IncomingInvite;

    public static string DisplayName(string name, GroupMemberStatus status)
    {
        var n = string.IsNullOrWhiteSpace(name) ? "Group" : name.Trim();
        var badge = MembershipBadge(status);
        return badge.Length == 0 ? n : n + " " + badge;
    }
}
