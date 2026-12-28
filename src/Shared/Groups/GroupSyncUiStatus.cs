namespace TorgLink.Groups;

/// <summary>User-facing sync status for the group chat header (not a second Actual State).</summary>
public enum GroupSyncUiStatus : byte
{
    /// <summary>Create/CR/outbox or outgoing messages still waiting on network delivery.</summary>
    Syncing = 0,

    /// <summary>No unfinished local outbox/message delivery for this group.</summary>
    Working = 1
}
