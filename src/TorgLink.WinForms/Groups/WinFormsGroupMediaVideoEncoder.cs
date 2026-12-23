using System.Threading;
using System.Threading.Tasks;
using TorgLink.Groups;

namespace TorgLink.WinForms;

/// <summary>
/// net472 WinForms has no Windows Media Foundation WinRT transcoder.
/// Photo compress uses ImageSharp; video re-encode is not available on this host yet.
/// </summary>
internal sealed class WinFormsGroupMediaVideoEncoder : IGroupMediaVideoEncoder
{
    public Task<GroupMediaEncodeResult> EncodeAsync(
        byte[] sourceBytes,
        string sourceFileName,
        string sourceMime,
        GroupMediaCompressMode mode,
        CancellationToken ct = default)
    {
        _ = sourceBytes;
        _ = sourceFileName;
        _ = sourceMime;
        _ = mode;
        _ = ct;
        return Task.FromResult(GroupMediaEncodeResult.Fail(
            "Video re-encode is not available in the WinForms client yet."));
    }
}
