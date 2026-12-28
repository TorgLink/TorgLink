using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Concentus;
using Concentus.Oggfile;
using TorgLink.Groups;

namespace TorgLink.WinForms;

/// <summary>Re-encodes group voice attachments to the selected Opus bitrate.</summary>
internal sealed class WinFormsGroupMediaVoiceEncoder : IGroupMediaVoiceEncoder
{
    private const int OpusSampleRate = 48_000;
    private const int MinGroupVoiceBitrateBps = 4_000;

    public async Task<GroupMediaEncodeResult> EncodeAsync(
        byte[] sourceBytes,
        string sourceFileName,
        string sourceMime,
        GroupMediaCompressMode mode,
        CancellationToken ct = default)
    {
        try
        {
            var bitrate = Math.Min(64_000, Math.Max(MinGroupVoiceBitrateBps, mode.AudioBitrateBps));
            byte[] wav;
            if (IsWav(sourceBytes, sourceMime, sourceFileName))
            {
                wav = sourceBytes;
            }
            else
            {
                var decoded = await Task.Run(() => DecodeOpusOggToPcm16(sourceBytes), ct)
                    .ConfigureAwait(false);
                wav = BuildWav(decoded.PcmBytes, decoded.SampleRateHz);
            }

            var (ok, ogg, err) = await VoiceRecordHelper
                .EncodeWavPcmToOggOpusAsync(wav, bitrate, ct)
                .ConfigureAwait(false);
            if (!ok || ogg == null)
                return GroupMediaEncodeResult.Fail(err ?? "Voice encode failed.");

            var name = Path.ChangeExtension(sourceFileName, ".ogg") ?? VoiceRecordHelper.VoiceFileName;
            return GroupMediaEncodeResult.Success(ogg, VoiceRecordHelper.VoiceMessageMime, name);
        }
        catch (Exception ex)
        {
            return GroupMediaEncodeResult.Fail(ex.Message);
        }
    }

    private static bool IsWav(byte[] bytes, string mime, string fileName) =>
        (mime != null && mime.IndexOf("wav", StringComparison.OrdinalIgnoreCase) >= 0) ||
        (fileName != null && fileName.EndsWith(".wav", StringComparison.OrdinalIgnoreCase)) ||
        (bytes.Length >= 4 && bytes[0] == (byte)'R' && bytes[1] == (byte)'I' &&
         bytes[2] == (byte)'F' && bytes[3] == (byte)'F');

    private static (byte[] PcmBytes, int SampleRateHz) DecodeOpusOggToPcm16(byte[] oggBytes)
    {
        using var mem = new MemoryStream(oggBytes, false);
        var decoder = OpusCodecFactory.CreateDecoder(OpusSampleRate, 1);
        var oggIn = new OpusOggReadStream(decoder, mem);
        var samples = new List<short>();
        while (oggIn.HasNextPacket)
        {
            var pkt = oggIn.DecodeNextPacket();
            if (pkt != null && pkt.Length > 0)
                samples.AddRange(pkt);
        }

        if (samples.Count == 0)
            throw new InvalidOperationException("Empty Opus stream.");

        var pcm = new byte[samples.Count * 2];
        Buffer.BlockCopy(samples.ToArray(), 0, pcm, 0, pcm.Length);
        return (pcm, OpusSampleRate);
    }

    private static byte[] BuildWav(byte[] pcm16, int sampleRateHz)
    {
        using var ms = new MemoryStream(44 + pcm16.Length);
        using var bw = new BinaryWriter(ms);
        bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
        bw.Write(36 + pcm16.Length);
        bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
        bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
        bw.Write(16);
        bw.Write((short)1);
        bw.Write((short)1);
        bw.Write(sampleRateHz);
        bw.Write(sampleRateHz * 2);
        bw.Write((short)2);
        bw.Write((short)16);
        bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
        bw.Write(pcm16.Length);
        bw.Write(pcm16);
        return ms.ToArray();
    }
}
