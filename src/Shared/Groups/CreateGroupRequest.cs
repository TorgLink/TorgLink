namespace TorgLink.Groups;

public sealed class CreateGroupRequest
{
    public string Name { get; set; } = "";
    public string? Description { get; set; }
}
