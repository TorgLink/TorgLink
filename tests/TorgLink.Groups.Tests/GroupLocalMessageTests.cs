using TorgLink.Groups;

namespace TorgLink.Groups.Tests;

public class GroupLocalMessageTests
{
    [Fact]
    public void FormatListLine_includes_edited_and_pending_delete_markers()
    {
        var message = new GroupLocalMessage
        {
            SenderDisplayName = "Alice",
            SenderNetworkId = "alice",
            Kind = GroupLocalMessageKind.Text,
            Text = "corrected text",
            IsEdited = true,
            PendingDeleteCrId = "cr-1"
        };

        var line = message.FormatListLine("edited", "deletion requested");

        Assert.Equal("Alice: corrected text (edited) (deletion requested)", line);
    }

    [Fact]
    public void Pending_delete_message_cannot_retry_delivery()
    {
        var message = new GroupLocalMessage
        {
            IsOutgoing = true,
            DeliveryStatus = GroupAggregateDeliveryStatus.Failed,
            PendingDeleteCrId = "cr-1"
        };

        Assert.False(message.CanRetrySend);
    }

    [Fact]
    public void Deleted_outgoing_message_cannot_retry_delivery()
    {
        var message = new GroupLocalMessage
        {
            IsOutgoing = true,
            DeliveryStatus = GroupAggregateDeliveryStatus.Failed,
            IsDeleted = true
        };

        Assert.False(message.CanRetrySend);
    }
}
