namespace TorgLink.Groups;

/// <summary>UI-facing group summary. Not a second Actual State store — bind to CR engine later.</summary>
public sealed class GroupSummary
{
    public Guid GroupId { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public string OwnerNetworkId { get; set; } = "";
    public GroupMemberStatus MyStatus { get; set; }
    public GroupMemberRole? MyRole { get; set; }
    public bool IsPending => MyStatus == GroupMemberStatus.PendingJoin;
    public bool IsRejected => MyStatus == GroupMemberStatus.Rejected;
    public bool CanOpenGroupChat => GroupChatListUi.CanOpenGroupChat(MyStatus);
    public string ListDisplayName => GroupChatListUi.DisplayName(Name, MyStatus);
}
