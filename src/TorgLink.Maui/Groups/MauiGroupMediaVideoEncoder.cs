using TorgLink.Groups;
using TorgLink.Maui.Services;

namespace TorgLink.Maui;

/// <summary>MAUI Windows Media Foundation encoder for group compress modes.</summary>
internal sealed class MauiGroupMediaVideoEncoder : IGroupMediaVideoEncoder
{
    public async Task<GroupMediaEncodeResult> EncodeAsync(
        byte[] sourceBytes,
        string sourceFileName,
        string sourceMime,
        GroupMediaCompressMode mode,
        CancellationToken ct = default)
    {
        if (sourceBytes == null || sourceBytes.Length == 0)
            return GroupMediaEncodeResult.Fail("Empty video.");

        var ext = Path.GetExtension(sourceFileName);
        if (string.IsNullOrWhiteSpace(ext))
            ext = ".mp4";
        var temp = Path.Combine(FileSystem.CacheDirectory,
            $"torglink_group_vid_{DateTime.UtcNow.Ticks}{ext}");
        try
        {
            await File.WriteAllBytesAsync(temp, sourceBytes, ct).ConfigureAwait(false);
            var prepared = await Video144pTranscoder.PrepareAsync(
                    temp,
                    sourceFileName,
                    sourceMime,
                    mode.Width,
                    mode.Height,
                    mode.VideoBitrateBps)
                .ConfigureAwait(false);

            if (!prepared.Ok || prepared.Bytes == null)
                return GroupMediaEncodeResult.Fail(prepared.Error ?? "Video transcode failed.");

            return GroupMediaEncodeResult.Success(prepared.Bytes, prepared.Mime, prepared.FileName);
        }
        finally
        {
            try
            {
                File.Delete(temp);
            }
            catch
            {
                // ignore
            }
        }
    }
}
