using TorgLink.Groups;

namespace TorgLink.Groups.Tests;

public class GroupMessagePolicyTests
{
    [Fact]
    public void Active_author_can_edit_and_delete_own_message()
    {
        Assert.True(GroupMessagePolicy.CanEdit(
            GroupMemberStatus.Active, "author", "author"));
        Assert.True(GroupMessagePolicy.CanDelete(
            GroupMemberRole.Member, GroupMemberStatus.Active, "author", "author"));
    }

    [Fact]
    public void Owner_and_admin_cannot_edit_another_authors_message()
    {
        Assert.False(GroupMessagePolicy.CanEdit(
            GroupMemberStatus.Active, "owner", "author"));
        Assert.False(GroupMessagePolicy.CanEdit(
            GroupMemberStatus.Active, "admin", "author"));
    }

    [Fact]
    public void Active_owner_and_admin_can_delete_any_other_authors_message()
    {
        Assert.True(GroupMessagePolicy.CanDelete(
            GroupMemberRole.Owner, GroupMemberStatus.Active, "owner", "author"));
        Assert.True(GroupMessagePolicy.CanDelete(
            GroupMemberRole.Admin, GroupMemberStatus.Active, "admin", "author"));
        Assert.True(GroupMessagePolicy.CanDelete(
            GroupMemberRole.Admin, GroupMemberStatus.Active, "admin", "owner"));
    }

    [Fact]
    public void Ordinary_member_cannot_delete_another_authors_message()
    {
        Assert.False(GroupMessagePolicy.CanDelete(
            GroupMemberRole.Member, GroupMemberStatus.Active, "member", "author"));
    }

    [Theory]
    [InlineData(GroupMemberStatus.Banned)]
    [InlineData(GroupMemberStatus.PendingJoin)]
    [InlineData(GroupMemberStatus.Left)]
    [InlineData(GroupMemberStatus.Rejected)]
    [InlineData(GroupMemberStatus.IncomingInvite)]
    public void Non_active_author_loses_edit_and_delete_rights(GroupMemberStatus status)
    {
        Assert.False(GroupMessagePolicy.CanEdit(status, "author", "author"));
        Assert.False(GroupMessagePolicy.CanDelete(
            GroupMemberRole.Owner, status, "author", "author"));
    }

    [Fact]
    public void Banned_admin_cannot_moderate_with_owner_or_admin_role()
    {
        Assert.False(GroupMessagePolicy.CanDelete(
            GroupMemberRole.Admin, GroupMemberStatus.Banned, "admin", "author"));
    }

    [Fact]
    public void Missing_or_blank_identity_is_denied()
    {
        Assert.False(GroupMessagePolicy.CanEdit(GroupMemberStatus.Active, "", "author"));
        Assert.False(GroupMessagePolicy.CanDelete(
            GroupMemberRole.Member, GroupMemberStatus.Active, "member", " "));
        Assert.True(GroupMessagePolicy.CanDelete(
            GroupMemberRole.Owner, GroupMemberStatus.Active, "owner", " "));
        Assert.False(GroupMessagePolicy.CanEdit(
            GroupMemberStatus.Active, "author", null));
    }

    [Fact]
    public void Permissions_distinguish_self_delete_from_quorum_moderation()
    {
        var own = GroupMessagePolicy.GetPermissions(
            GroupMemberRole.Owner,
            GroupMemberStatus.Active,
            "owner",
            "owner",
            isDeletePending: false,
            isDeleted: false);
        Assert.True(own.CanEdit);
        Assert.True(own.CanDelete);
        Assert.False(own.DeleteRequiresQuorum);

        var other = GroupMessagePolicy.GetPermissions(
            GroupMemberRole.Owner,
            GroupMemberStatus.Active,
            "owner",
            "author",
            isDeletePending: false,
            isDeleted: false);
        Assert.False(other.CanEdit);
        Assert.True(other.CanDelete);
        Assert.True(other.DeleteRequiresQuorum);
    }

    [Fact]
    public void Pending_or_deleted_message_exposes_no_actions()
    {
        var pending = GroupMessagePolicy.GetPermissions(
            GroupMemberRole.Owner,
            GroupMemberStatus.Active,
            "owner",
            "author",
            isDeletePending: true,
            isDeleted: false);
        Assert.False(pending.CanEdit);
        Assert.False(pending.CanDelete);

        var deleted = GroupMessagePolicy.GetPermissions(
            GroupMemberRole.Owner,
            GroupMemberStatus.Active,
            "owner",
            "owner",
            isDeletePending: false,
            isDeleted: true);
        Assert.False(deleted.CanEdit);
        Assert.False(deleted.CanDelete);
    }
}
