namespace TorgLink.Groups;

public sealed class BanMemberRequest
{
    public Guid GroupId { get; set; }
    public string TargetNetworkId { get; set; } = "";
    public BanReasonCode Reason { get; set; }
    public string? Comment { get; set; }
}
