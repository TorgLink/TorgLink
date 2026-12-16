namespace TorgLink.Groups;

public sealed class SetAttachmentPolicyRequest
{
    public Guid GroupId { get; set; }
    public GroupAttachmentPolicy Policy { get; set; } = new();
}
