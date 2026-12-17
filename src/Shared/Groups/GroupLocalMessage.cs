using System;

namespace TorgLink.Groups;

/// <summary>
/// In-process group chat row for the UI stub. Not the future GroupSession/MSG plane.
/// </summary>
public sealed class GroupLocalMessage
{
    public Guid MessageId { get; init; } = Guid.NewGuid();

    public GroupLocalMessageKind Kind { get; init; }

    public string SenderDisplayName { get; init; } = "";

    public DateTimeOffset CreatedUtc { get; init; } = DateTimeOffset.UtcNow;

    public string? Text { get; init; }

    public string? FileName { get; init; }

    public string? MimeType { get; init; }

    /// <summary>Raw payload for local preview/open. Null for text-only rows.</summary>
    public byte[]? Bytes { get; init; }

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
        if (Kind == GroupLocalMessageKind.Text)
            return nick + ": " + (Text ?? "");

        var name = string.IsNullOrWhiteSpace(FileName) ? Kind.ToString() : FileName!.Trim();
        var size = Bytes == null ? "" : " (" + GroupAttachmentPolicyInfoFormatter.FormatSize(Bytes.Length) + ")";
        return nick + ": [" + KindLabel() + "] " + name + size;
    }

    private string KindLabel() => Kind switch
    {
        GroupLocalMessageKind.Photo => "Photo",
        GroupLocalMessageKind.Video => "Video",
        GroupLocalMessageKind.Voice => "Voice",
        GroupLocalMessageKind.OtherBinary => "File",
        _ => "Text"
    };
}
