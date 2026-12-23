namespace TorgLink.Groups;

/// <summary>One YouTube-style compress step offered when a group attachment exceeds the limit.</summary>
public sealed class GroupMediaCompressMode
{
    public required string Id { get; init; }

    /// <summary>Display label such as 144p, 240p, or below144.</summary>
    public required string QualityLabel { get; init; }

    public int Width { get; init; }

    public int Height { get; init; }

    /// <summary>Target video bitrate in bits/s (0 for photo modes).</summary>
    public int VideoBitrateBps { get; init; }

    /// <summary>Target audio bitrate in bits/s (0 for photo modes).</summary>
    public int AudioBitrateBps { get; init; }

    /// <summary>Estimated output size for the current payload.</summary>
    public int EstimatedBytes { get; init; }

    /// <summary>Hard max for this step (photo JPEG budget or video estimate ceiling).</summary>
    public int TargetMaxBytes { get; init; }

    public GroupAttachmentKind Kind { get; init; }

    /// <summary>True when this is a bitrate/size ladder step below 144p.</summary>
    public bool IsBelow144 { get; init; }
}
