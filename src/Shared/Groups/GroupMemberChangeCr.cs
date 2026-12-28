namespace TorgLink.Groups;

/// <summary>Validated body of AddMember, ApproveMember, BanMember, or UnbanMember CR (TRL-109).</summary>
public sealed class GroupMemberChangeCr
{
    public Guid CrId { get; init; }
    public Guid GroupId { get; init; }
    public string ChangeType { get; init; } = "";
    public string InitiatorNetworkId { get; init; } = "";
    public string TargetNetworkId { get; init; } = "";
    public DateTime CreatedUtc { get; init; }
    public BanReasonCode? BanReason { get; init; }
    public string? BanComment { get; init; }
}
