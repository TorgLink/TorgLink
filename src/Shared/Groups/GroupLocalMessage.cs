using System;

namespace TorgLink.Groups;

/// <summary>
/// Durable group chat row (SQLite-backed). Network fan-out is attempted by
/// <see cref="GroupLocalMessageSendWorker"/> for outgoing rows.
/// </summary>
public sealed class GroupLocalMessage
{
    public Guid MessageId { get; init; } = Guid.NewGuid();

    public GroupLocalMessageKind Kind { get; init; }

    public string SenderDisplayName { get; init; } = "";

    public string? SenderNetworkId { get; init; }

    public DateTimeOffset CreatedUtc { get; init; } = DateTimeOffset.UtcNow;

    public string? Text { get; init; }

    public string? FileName { get; init; }

    public string? MimeType { get; init; }

    /// <summary>Raw payload for local preview/open. Null for text-only rows.</summary>
    public byte[]? Bytes { get; init; }

    public bool IsOutgoing { get; init; }

    public GroupAggregateDeliveryStatus DeliveryStatus { get; set; } = GroupAggregateDeliveryStatus.Pending;

    public int AttemptCount { get; set; }

    public DateTimeOffset? NextAttemptUtc { get; set; }

    public DateTimeOffset? LastAttemptUtc { get; set; }

    public string? LastError { get; set; }

    public static GroupLocalMessageKind FromAttachmentKind(GroupAttachmentKind kind) =>
        kind switch
        {
            GroupAttachmentKind.Photo => GroupLocalMessageKind.Photo,
            GroupAttachmentKind.Video => GroupLocalMessageKind.Video,
            GroupAttachmentKind.Voice => GroupLocalMessageKind.Voice,
            _ => GroupLocalMessageKind.OtherBinary
        };

    public string FormatListLine()
    {
        var nick = string.IsNullOrWhiteSpace(SenderDisplayName) ? "Me" : SenderDisplayName.Trim();
        string body;
        if (Kind == GroupLocalMessageKind.Text)
            body = nick + ": " + (Text ?? "");
        else
        {
            var name = string.IsNullOrWhiteSpace(FileName) ? Kind.ToString() : FileName!.Trim();
            var size = Bytes == null ? "" : " (" + GroupAttachmentPolicyInfoFormatter.FormatSize(Bytes.Length) + ")";
            body = nick + ": [" + KindLabel() + "] " + name + size;
        }

        if (!IsOutgoing)
            return body;

        var glyph = GroupDeliveryStatusUi.Glyph(DeliveryStatus);
        return body + " " + glyph;
    }

    public bool CanRetrySend =>
        IsOutgoing && DeliveryStatus == GroupAggregateDeliveryStatus.Failed;

    private string KindLabel() => Kind switch
    {
        GroupLocalMessageKind.Photo => "Photo",
        GroupLocalMessageKind.Video => "Video",
        GroupLocalMessageKind.Voice => "Voice",
        GroupLocalMessageKind.OtherBinary => "File",
        _ => "Text"
    };
}
