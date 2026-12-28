namespace TorgLink.Groups;

public sealed class GroupMemberView
{
    public string NetworkId { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public GroupMemberRole Role { get; set; }
    public GroupMemberStatus Status { get; set; }
    public bool IsBot { get; set; }
    public BanReasonCode? BanReason { get; set; }
    public string? BanComment { get; set; }
}
