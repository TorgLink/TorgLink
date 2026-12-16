namespace TorgLink.Groups;

/// <summary>
/// UI dialog payload for group attach compress-to-fit (TRL-97).
/// Quality is pre-chosen; the dialog only confirms compress / cancel / pick another file.
/// </summary>
public sealed class GroupAttachCompressOffer
{
    public Guid GroupId { get; init; }
    public string Mime { get; init; } = "";
    public int SourceBytes { get; init; }
    public int MaxBytes { get; init; }
    public bool TypeAllowed { get; init; }
    public bool NeedsCompression { get; init; }

    /// <summary>Auto-chosen JPEG quality (28–90) for image compress-to-fit.</summary>
    public int SuggestedJpegQuality { get; init; }
}
