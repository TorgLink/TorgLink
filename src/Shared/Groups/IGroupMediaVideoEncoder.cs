using System.Threading;
using System.Threading.Tasks;

namespace TorgLink.Groups;

/// <summary>
/// Platform video re-encode for a selected <see cref="GroupMediaCompressMode"/>.
/// MAUI Windows uses Media Foundation; hosts without an encoder return failure.
/// </summary>
public interface IGroupMediaVideoEncoder
{
    Task<GroupMediaEncodeResult> EncodeAsync(
        byte[] sourceBytes,
        string sourceFileName,
        string sourceMime,
        GroupMediaCompressMode mode,
        CancellationToken ct = default);
}

/// <summary>Re-encode voice (Ogg Opus / WAV) at the selected speech bitrate.</summary>
public interface IGroupMediaVoiceEncoder
{
    Task<GroupMediaEncodeResult> EncodeAsync(
        byte[] sourceBytes,
        string sourceFileName,
        string sourceMime,
        GroupMediaCompressMode mode,
        CancellationToken ct = default);
}

public sealed class GroupMediaEncodeResult
{
    public bool Ok { get; init; }

    public byte[]? Bytes { get; init; }

    public string? MimeType { get; init; }

    public string? FileName { get; init; }

    public string? Error { get; init; }

    public static GroupMediaEncodeResult Success(byte[] bytes, string mime, string fileName) =>
        new() { Ok = true, Bytes = bytes, MimeType = mime, FileName = fileName };

    public static GroupMediaEncodeResult Fail(string error) =>
        new() { Error = error };
}
