namespace TorgLink.Groups;

public static class GroupDeliveryStatusUi
{
    public const string PendingGlyph = "\u23f3";
    public const string SentGlyph = "\u2713";
    public const string DeliveredGlyph = "\u2713\u2713";
    public const string FailedGlyph = "!";

    public static string Glyph(GroupAggregateDeliveryStatus status) => status switch
    {
        GroupAggregateDeliveryStatus.Pending => PendingGlyph,
        GroupAggregateDeliveryStatus.Sent => SentGlyph,
        GroupAggregateDeliveryStatus.Delivered => DeliveredGlyph,
        GroupAggregateDeliveryStatus.Failed => FailedGlyph,
        _ => SentGlyph
    };

    public static string LocalizationKey(GroupAggregateDeliveryStatus status) => status switch
    {
        GroupAggregateDeliveryStatus.Pending => "groups.delivery.pending",
        GroupAggregateDeliveryStatus.Sent => "groups.delivery.sent",
        GroupAggregateDeliveryStatus.Delivered => "groups.delivery.delivered",
        GroupAggregateDeliveryStatus.Failed => "groups.delivery.failed",
        _ => "groups.delivery.sent"
    };
}
