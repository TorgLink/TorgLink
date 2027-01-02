#if ANDROID
using Android.Media;

namespace TorgLink.Maui.Voice;

/// <summary>Encodes 16 kHz mono PCM WAV into an AAC-LC M4A file using Android MediaCodec/MediaMuxer.</summary>
internal static class AndroidAacEncoder
{
    private const string Mime = "audio/mp4a-latm";
    private const long TimeoutUs = 10_000;
    private const int InputChunkBytes = 2048;

    public static void EncodeToM4a(string wavPath, string outputPath, int sampleRate, int bitrateKbps)
    {
        MediaFormat? format = MediaFormat.CreateAudioFormat(Mime, sampleRate, 1);
        if (format is null)
            throw new InvalidOperationException("MediaFormat.CreateAudioFormat returned null.");
        format.SetInteger(MediaFormat.KeyAacProfile, (int)MediaCodecProfileType.Aacobjectlc);
        format.SetInteger(MediaFormat.KeyBitRate, bitrateKbps * 1000);
        format.SetInteger(MediaFormat.KeyMaxInputSize, InputChunkBytes);

        MediaCodec? codec = null;
        MediaMuxer? muxer = null;
        FileStream? pcm = null;
        var muxerStarted = false;
        try
        {
            codec = MediaCodec.CreateEncoderByType(Mime)
                    ?? throw new InvalidOperationException("No AAC encoder is available.");
            codec.Configure(format, null, null, MediaCodecConfigFlags.Encode);
            codec.Start();

            muxer = new MediaMuxer(outputPath, MuxerOutputType.Mpeg4);
            pcm = new FileStream(wavPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            pcm.Seek(44, SeekOrigin.Begin); // our PcmWavWriter uses a fixed 44-byte canonical PCM header

            var input = new byte[InputChunkBytes];
            var bufferInfo = new MediaCodec.BufferInfo();
            var trackIndex = -1;
            long samplesQueued = 0;
            var inputDone = false;
            var outputDone = false;

            while (!outputDone)
            {
                if (!inputDone)
                {
                    var inputIndex = codec.DequeueInputBuffer(TimeoutUs);
                    if (inputIndex >= 0)
                    {
                        var inputBuffer = codec.GetInputBuffer(inputIndex)
                                          ?? throw new InvalidOperationException("AAC input buffer is null.");
                        inputBuffer.Clear();
                        var read = pcm.Read(input, 0, input.Length);
                        if (read <= 0)
                        {
                            codec.QueueInputBuffer(
                                inputIndex,
                                0,
                                0,
                                samplesQueued * 1_000_000L / sampleRate,
                                MediaCodecBufferFlags.EndOfStream);
                            inputDone = true;
                        }
                        else
                        {
                            inputBuffer.Put(input, 0, read);
                            codec.QueueInputBuffer(
                                inputIndex,
                                0,
                                read,
                                samplesQueued * 1_000_000L / sampleRate,
                                MediaCodecBufferFlags.None);
                            samplesQueued += read / 2;
                        }
                    }
                }

                var outputIndex = codec.DequeueOutputBuffer(bufferInfo, TimeoutUs);
                if (outputIndex == (int)MediaCodecInfoState.TryAgainLater ||
                    outputIndex == (int)MediaCodecInfoState.OutputBuffersChanged)
                    continue;
                if (outputIndex == (int)MediaCodecInfoState.OutputFormatChanged)
                {
                    var outputFormat = codec.GetOutputFormat(outputIndex)
                                       ?? throw new InvalidOperationException("AAC output format is null.");
                    trackIndex = muxer.AddTrack(outputFormat);
                    muxer.Start();
                    muxerStarted = true;
                    continue;
                }

                if (outputIndex < 0)
                    continue;

                var endOfStream = (bufferInfo.Flags & MediaCodecBufferFlags.EndOfStream) != 0;
                if ((bufferInfo.Flags & MediaCodecBufferFlags.CodecConfig) == 0 && bufferInfo.Size > 0)
                {
                    if (!muxerStarted || trackIndex < 0)
                        throw new InvalidOperationException("AAC muxer has not started.");
                    var outputBuffer = codec.GetOutputBuffer(outputIndex)
                                       ?? throw new InvalidOperationException("AAC output buffer is null.");
                    outputBuffer.Position(bufferInfo.Offset);
                    outputBuffer.Limit(bufferInfo.Offset + bufferInfo.Size);
                    muxer.WriteSampleData(trackIndex, outputBuffer, bufferInfo);
                }

                codec.ReleaseOutputBuffer(outputIndex, false);
                if (endOfStream)
                    outputDone = true;
            }
        }
        finally
        {
            pcm?.Dispose();
            if (codec is not null)
            {
                try { codec.Stop(); } catch { }
                try { codec.Release(); } catch { }
                try { codec.Dispose(); } catch { }
            }

            if (muxer is not null)
            {
                if (muxerStarted)
                {
                    try { muxer.Stop(); } catch { }
                }

                try { muxer.Release(); } catch { }
                try { muxer.Dispose(); } catch { }
            }
        }
    }
}
#endif
