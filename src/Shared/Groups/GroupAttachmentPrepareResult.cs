namespace TorgLink.Groups;

/// <summary>Outcome of gating a group attachment against policy (+ optional photo compress).</summary>
public sealed class GroupAttachmentPrepareResult
{
    public bool Ok { get; init; }

    public bool Cancelled { get; init; }

    public byte[]? Bytes { get; init; }

    public string? MimeType { get; init; }

    public string? FileName { get; init; }

    public string? ErrorKey { get; init; }

    public string? ErrorDetail { get; init; }

    public static GroupAttachmentPrepareResult Success(byte[] bytes, string mimeType, string fileName) =>
        new()
        {
            Ok = true,
            Bytes = bytes,
            MimeType = mimeType,
            FileName = fileName
        };

    public static GroupAttachmentPrepareResult Fail(string errorKey, string? detail = null) =>
        new() { ErrorKey = errorKey, ErrorDetail = detail };

    public static GroupAttachmentPrepareResult Cancel() =>
        new() { Cancelled = true };
}
