using System.Collections.Generic;

namespace TorgLink.Groups;

/// <summary>Input for the combined compression dialog (limit header + selectable modes).</summary>
public sealed class GroupMediaCompressPickerRequest
{
    public required GroupAttachmentKind Kind { get; init; }

    public required int SourceBytes { get; init; }

    public required int MaxBytes { get; init; }

    /// <summary>Preformatted "src → max" for the dialog header.</summary>
    public required string SizeSummary { get; init; }

    public required IReadOnlyList<GroupMediaCompressMode> Modes { get; init; }

    /// <summary>Detected media duration when known (video).</summary>
    public double? DurationSeconds { get; init; }
}
