namespace TorgLink.Groups;

/// <summary>Validated body of a SetAttachmentPolicy CR (TRL-109).</summary>
public sealed class GroupAttachmentPolicyCr
{
    public Guid CrId { get; init; }
    public Guid GroupId { get; init; }
    public string InitiatorNetworkId { get; init; } = "";
    public DateTime CreatedUtc { get; init; }
    public GroupAttachmentPolicy Policy { get; init; } = new();
}
