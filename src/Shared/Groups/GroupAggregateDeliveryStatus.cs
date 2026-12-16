namespace TorgLink.Groups;

/// <summary>
/// Aggregate delivery for group MSG/CR in UI (plan §2 №41): one receipt only — never N/M counters.
/// </summary>
public enum GroupAggregateDeliveryStatus : byte
{
    Pending = 0,
    Sent = 1,
    Delivered = 2,
    Failed = 3
}
