using System;

namespace TorgLink.Groups;

/// <summary>Authorization rules for group message edits and deletions (TRL-107).</summary>
public static class GroupMessagePolicy
{
    /// <summary>Only an Active author may edit their own message.</summary>
    public static bool CanEdit(
        GroupMemberStatus actorStatus,
        string? actorNetworkId,
        string? authorNetworkId)
    {
        if (actorStatus != GroupMemberStatus.Active)
            return false;
        return IsSameActor(actorNetworkId, authorNetworkId);
    }

    /// <summary>
    /// An Active author may delete their own message; an Active Owner or Admin may delete any
    /// other member's message. Moderation rights never grant editing.
    /// </summary>
    public static bool CanDelete(
        GroupMemberRole actorRole,
        GroupMemberStatus actorStatus,
        string? actorNetworkId,
        string? authorNetworkId)
    {
        if (actorStatus != GroupMemberStatus.Active || string.IsNullOrWhiteSpace(actorNetworkId))
            return false;
        if (IsSameActor(actorNetworkId, authorNetworkId))
            return true;
        return actorRole is GroupMemberRole.Owner or GroupMemberRole.Admin;
    }

    public static GroupMessageActionPermissions GetPermissions(
        GroupMemberRole actorRole,
        GroupMemberStatus actorStatus,
        string? actorNetworkId,
        string? authorNetworkId,
        bool isDeletePending,
        bool isDeleted)
    {
        if (isDeleted || isDeletePending)
            return GroupMessageActionPermissions.None;

        var canEdit = CanEdit(actorStatus, actorNetworkId, authorNetworkId);
        var canDelete = CanDelete(actorRole, actorStatus, actorNetworkId, authorNetworkId);
        return new GroupMessageActionPermissions
        {
            CanEdit = canEdit,
            CanDelete = canDelete,
            DeleteRequiresQuorum = canDelete && !IsSameActor(actorNetworkId, authorNetworkId)
        };
    }

    private static bool IsSameActor(string? actorNetworkId, string? authorNetworkId)
    {
        if (string.IsNullOrWhiteSpace(actorNetworkId) || string.IsNullOrWhiteSpace(authorNetworkId))
            return false;
        return string.Equals(actorNetworkId!.Trim(), authorNetworkId!.Trim(), StringComparison.Ordinal);
    }
}
