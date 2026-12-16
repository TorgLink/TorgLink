namespace TorgLink.Groups;

public sealed class UnbanMemberRequest
{
    public Guid GroupId { get; set; }
    public string TargetNetworkId { get; set; } = "";
}
