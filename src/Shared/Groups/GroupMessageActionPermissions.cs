namespace TorgLink.Groups;

/// <summary>Current-user message actions computed from locally accepted membership (TRL-107).</summary>
public sealed class GroupMessageActionPermissions
{
    public static GroupMessageActionPermissions None { get; } = new();

    public bool CanEdit { get; init; }

    public bool CanDelete { get; init; }

    /// <summary>True when deletion targets another author, so it needs the normal CR quorum.</summary>
    public bool DeleteRequiresQuorum { get; init; }
}
