namespace TorgLink.Groups;

/// <summary>
/// UI-facing result of evaluating a payload against group attachment limits (TRL-97).
/// When <see cref="Decision"/> is <see cref="GroupAttachmentSendDecision.OfferAutoCompress"/>,
/// compression quality/level is chosen automatically (dialog confirms or cancels only).
/// </summary>
public sealed class GroupAttachmentCompressOffer
{
    public required GroupAttachmentSendDecision Decision { get; init; }

    public required GroupAttachmentKind Kind { get; init; }

    public required int PayloadBytes { get; init; }

    public required int MaxBytes { get; init; }

    /// <summary>Auto compress-to-fit target (usually <see cref="MaxBytes"/>).</summary>
    public int? AutoTargetBytes { get; init; }

    public string? Reason { get; init; }
}
