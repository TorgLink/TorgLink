#if WINDOWS
using NAudio.MediaFoundation;
using NAudio.Wave;
#endif
using Microsoft.Extensions.Logging;

namespace TorgLink.Maui.Voice;

internal sealed record CallRecordingResult(
    bool Ok,
    string? FilePath,
    string? Error,
    int AverageBitrateKbps,
    int EncoderBitrateKbps,
    TimeSpan Duration);

/// <summary>
///     Mixes near-end and far-end call PCM into a 16 kHz mono WAV, then encodes it as M4A/AAC at a low
///     bitrate derived from the average call bitrate. Recording runs on the side that enabled it.
/// </summary>
internal sealed class CallRecordingSession
{
    private const int SourceSampleRate = 48_000;
    private const int OutputSampleRate = 16_000;
    private const int MaxLeadFrames = 5;

    private readonly IVoiceCallAudioEngine _audio;
    private readonly ILogger _logger;
    private readonly string _wavPath;
    private readonly PcmWavWriter _wav;
    private readonly object _gate = new();
    private readonly Queue<short[]> _localFrames = new();
    private readonly Queue<short[]> _remoteFrames = new();
    private readonly List<short> _pending = new();
    private bool _started;
    private bool _stopped;

    public CallRecordingSession(IVoiceCallAudioEngine audio, ILogger logger)
    {
        _audio = audio;
        _logger = logger;
        _wavPath = Path.Combine(FileSystem.CacheDirectory, $"call_rec_{Guid.NewGuid():N}.wav");
        _wav = new PcmWavWriter(_wavPath, OutputSampleRate);
    }

    public void Start()
    {
        if (_started || _stopped)
            return;
        _started = true;
        _audio.CapturePcmReady += OnCapturePcm;
        _audio.PlaybackPcmReady += OnPlaybackPcm;
        _logger.LogInformation(
            "Call recording started: source=48k mono, output=16k M4A/AAC");
    }

    public async Task<CallRecordingResult> StopAsync(
        int averageBitrateKbps,
        string peerNickname,
        string outputDirectory,
        CancellationToken cancellationToken = default)
    {
        if (!_started)
            return new CallRecordingResult(false, null, "Recording was not started.", averageBitrateKbps, 0, TimeSpan.Zero);
        if (_stopped)
            return new CallRecordingResult(false, null, "Recording already stopped.", averageBitrateKbps, 0, TimeSpan.Zero);
        _stopped = true;

        _audio.CapturePcmReady -= OnCapturePcm;
        _audio.PlaybackPcmReady -= OnPlaybackPcm;

        TimeSpan duration;
        try
        {
            lock (_gate)
            {
                while (_localFrames.Count > 0 || _remoteFrames.Count > 0)
                {
                    var local = _localFrames.Count > 0 ? _localFrames.Dequeue() : null;
                    var remote = _remoteFrames.Count > 0 ? _remoteFrames.Dequeue() : null;
                    MixLocked(local, remote);
                }

                if (_pending.Count > 0)
                {
                    var sum = 0;
                    foreach (var sample in _pending)
                        sum += sample;
                    _wav.WriteSamples([(short)(sum / _pending.Count)]);
                    _pending.Clear();
                }

                _wav.Complete();
                duration = _wav.Duration;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Call recording finalize failed while writing PCM");
            _wav.Dispose();
            TryDelete(_wavPath);
            return new CallRecordingResult(false, null, ex.Message, averageBitrateKbps, 0, TimeSpan.Zero);
        }

        _wav.Dispose();
        var clampedAverage = Math.Clamp(averageBitrateKbps, 6, 12);
        // Windows Media Foundation AAC at 16 kHz supports 8 and 12 kbit/s; use the nearest usable
        // target for the average call bitrate.
        var encoderKbps = clampedAverage <= 9 ? 8 : 12;
        var outputPath = BuildOutputPath(outputDirectory, peerNickname, clampedAverage);
        try
        {
            await Task.Run(() => EncodeM4a(_wavPath, outputPath, encoderKbps), cancellationToken).ConfigureAwait(false);
            TryDelete(_wavPath);
            _logger.LogInformation(
                "Call recording saved: path={Path} durationSec={DurationSec} averageKbps={AverageKbps} encoderKbps={EncoderKbps}",
                outputPath,
                Math.Round(duration.TotalSeconds, 1),
                clampedAverage,
                encoderKbps);
            return new CallRecordingResult(true, outputPath, null, clampedAverage, encoderKbps, duration);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Call recording M4A encode failed: {Path}", outputPath);
            TryDelete(outputPath);
            TryDelete(_wavPath);
            return new CallRecordingResult(false, null, ex.Message, clampedAverage, encoderKbps, duration);
        }
    }

    private void OnCapturePcm(short[] pcm)
    {
        if (pcm.Length == 0)
            return;
        var copy = (short[])pcm.Clone();
        lock (_gate)
        {
            if (_stopped)
                return;
            _localFrames.Enqueue(copy);
            DrainLocked();
        }
    }

    private void OnPlaybackPcm(short[] pcm)
    {
        if (pcm.Length == 0)
            return;
        var copy = (short[])pcm.Clone();
        lock (_gate)
        {
            if (_stopped)
                return;
            _remoteFrames.Enqueue(copy);
            DrainLocked();
        }
    }

    private void DrainLocked()
    {
        while (true)
        {
            if (_localFrames.Count > 0 && _remoteFrames.Count > 0)
            {
                MixLocked(_localFrames.Dequeue(), _remoteFrames.Dequeue());
            }
            else if (_localFrames.Count > MaxLeadFrames)
            {
                MixLocked(_localFrames.Dequeue(), null);
            }
            else if (_remoteFrames.Count > MaxLeadFrames)
            {
                MixLocked(null, _remoteFrames.Dequeue());
            }
            else
            {
                break;
            }
        }
    }

    private void MixLocked(short[]? local, short[]? remote)
    {
        var length = Math.Max(local?.Length ?? 0, remote?.Length ?? 0);
        for (var i = 0; i < length; i++)
        {
            var a = local is not null && i < local.Length ? local[i] : 0;
            var b = remote is not null && i < remote.Length ? remote[i] : 0;
            var mixed = a + b;
            if (mixed > short.MaxValue)
                mixed = short.MaxValue;
            else if (mixed < short.MinValue)
                mixed = short.MinValue;
            _pending.Add((short)mixed);
        }

        // 48 kHz -> 16 kHz: average each group of three samples, carrying a partial group across frames.
        var completeGroups = _pending.Count / 3;
        if (completeGroups == 0)
            return;

        var output = new short[completeGroups];
        var source = 0;
        for (var i = 0; i < completeGroups; i++)
        {
            output[i] = (short)((_pending[source] + _pending[source + 1] + _pending[source + 2]) / 3);
            source += 3;
        }

        _wav.WriteSamples(output);
        _pending.RemoveRange(0, completeGroups * 3);
    }

    private static string BuildOutputPath(string directory, string peerNickname, int averageKbps)
    {
        Directory.CreateDirectory(directory);
        var invalid = Path.GetInvalidFileNameChars();
        var safe = new string((peerNickname ?? "").Where(c => !invalid.Contains(c) && !char.IsControl(c)).ToArray()).Trim();
        if (safe.Length == 0)
            safe = "peer";
        if (safe.Length > 32)
            safe = safe[..32];

        var stem = $"call_{DateTime.Now:yyyyMMdd-HHmmss}_{safe}_avg{averageKbps}kbps";
        var path = Path.Combine(directory, stem + ".m4a");
        for (var i = 2; File.Exists(path); i++)
            path = Path.Combine(directory, $"{stem}_{i}.m4a");
        return path;
    }

    private static void EncodeM4a(string wavPath, string outputPath, int encoderKbps)
    {
#if WINDOWS
        MediaFoundationApi.Startup();
        using var reader = new WaveFileReader(wavPath);
        MediaFoundationEncoder.EncodeToAac(reader, outputPath, encoderKbps * 1000);
#elif ANDROID
        AndroidAacEncoder.EncodeToM4a(wavPath, outputPath, OutputSampleRate, encoderKbps);
#else
        throw new PlatformNotSupportedException("Call recording M4A/AAC encoding is not implemented on this platform.");
#endif
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch
        {
            // best effort
        }
    }

    private sealed class PcmWavWriter : IDisposable
    {
        private readonly FileStream _stream;
        private readonly BinaryWriter _writer;
        private readonly int _sampleRate;
        private long _sampleCount;
        private bool _completed;

        public PcmWavWriter(string path, int sampleRate)
        {
            _sampleRate = sampleRate;
            _stream = new FileStream(path, FileMode.Create, FileAccess.ReadWrite, FileShare.Read);
            _writer = new BinaryWriter(_stream, System.Text.Encoding.ASCII, leaveOpen: true);
            WriteHeader(0);
        }

        public TimeSpan Duration => TimeSpan.FromSeconds(_sampleCount / (double)_sampleRate);

        public void WriteSamples(ReadOnlySpan<short> samples)
        {
            if (samples.IsEmpty)
                return;
            var bytes = new byte[samples.Length * 2];
            for (var i = 0; i < samples.Length; i++)
            {
                var value = samples[i];
                bytes[i * 2] = (byte)(value & 0xff);
                bytes[i * 2 + 1] = (byte)((value >> 8) & 0xff);
            }

            _stream.Write(bytes);
            _sampleCount += samples.Length;
        }

        public void Complete()
        {
            if (_completed)
                return;
            _completed = true;
            _stream.Flush();
            _stream.Seek(0, SeekOrigin.Begin);
            WriteHeader(_sampleCount * 2);
            _stream.Flush();
        }

        private void WriteHeader(long dataBytes)
        {
            _writer.Write("RIFF"u8);
            _writer.Write((int)(36 + dataBytes));
            _writer.Write("WAVE"u8);
            _writer.Write("fmt "u8);
            _writer.Write(16);
            _writer.Write((short)1);
            _writer.Write((short)1);
            _writer.Write(_sampleRate);
            _writer.Write(_sampleRate * 2);
            _writer.Write((short)2);
            _writer.Write((short)16);
            _writer.Write("data"u8);
            _writer.Write((int)dataBytes);
        }

        public void Dispose()
        {
            try
            {
                if (!_completed)
                    Complete();
            }
            catch
            {
                // best effort
            }

            _writer.Dispose();
            _stream.Dispose();
        }
    }
}
