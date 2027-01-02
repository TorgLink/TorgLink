#if ANDROID
using System.Threading.Channels;
using Android.Content;
using Android.Media;
using Android.Media.Audiofx;
using Concentus;
using Concentus.Enums;
using Microsoft.Extensions.Logging;
using Encoding = Android.Media.Encoding;

namespace TorgLink.Maui.Voice;

/// <summary>
///     Android on-device audio path for the experimental call slice.
///     Uses AudioRecord/AudioTrack, the platform AEC/NS effects where available, and Concentus Opus.
///     The server only relays Opus frames.
/// </summary>
public sealed class AndroidVoiceCallAudioEngine : IVoiceCallAudioEngine
{
    private const int SampleRateHz = 48_000;
    private const int MinBitrateKbps = 6;
    private const int MaxBitrateKbps = 12;
    private const int MaxFrameSamples = SampleRateHz * 60 / 1000;
    private const int EncodeBufferBytes = 4096;

    private readonly object _encoderLock = new();
    private readonly Queue<byte[]> _playbackQueue = new();
    private readonly object _playbackLock = new();
    private readonly ILogger? _logger;
    private AudioRecord? _record;
    private AudioTrack? _track;
    private AcousticEchoCanceler? _aec;
    private NoiseSuppressor? _ns;
    private IOpusEncoder? _encoder;
    private IOpusDecoder? _decoder;
    private CancellationTokenSource? _cts;
    private Task? _captureTask;
    private Task? _playbackTask;
    private int _frameSamples = MaxFrameSamples;
    private int _requestedBitrateKbps = 8;
    private volatile bool _running;
    private volatile bool _muted;
    private bool _disposed;
    private long _encodedFrames;
    private long _receivedFrames;
    private long _playedFrames;

    public AndroidVoiceCallAudioEngine(ILogger? logger = null)
    {
        _logger = logger;
    }

    public bool IsSupported => true;
    public bool SupportsEchoCancellation => AcousticEchoCanceler.IsAvailable;
    public bool SupportsNoiseSuppression => NoiseSuppressor.IsAvailable;
    public event Action<byte[]>? EncodedFrameReady;
    public event Action<short[]>? CapturePcmReady;
    public event Action<short[]>? PlaybackPcmReady;
    public event Action<string>? AudioError;

    public Task StartAsync(VoiceCallAudioOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (_disposed)
            throw new ObjectDisposedException(nameof(AndroidVoiceCallAudioEngine));
        if (_running)
            throw new InvalidOperationException("Voice-call audio engine is already running.");
        if (options.FrameMs is not (40 or 60))
            throw new ArgumentOutOfRangeException(nameof(options), "FrameMs must be 40 or 60.");

        _logger?.LogInformation(
            "Android audio start requested: frameMs={FrameMs} bitrate={BitrateKbps} ns={NoiseSuppression} aec={AecEnabled}",
            options.FrameMs,
            options.BitrateKbps,
            options.NoiseSuppressionLevel,
            options.EchoCancellationEnabled);
        try
        {
            _frameSamples = SampleRateHz * options.FrameMs / 1000;
            _requestedBitrateKbps = Math.Clamp(options.BitrateKbps, MinBitrateKbps, MaxBitrateKbps);

            var audioManager = (AudioManager?)Android.App.Application.Context.GetSystemService(Context.AudioService);
            audioManager!.Mode = Mode.InCommunication;
            _logger?.LogInformation("Android audio mode set to InCommunication");

            var minRecordBuffer = AudioRecord.GetMinBufferSize(SampleRateHz, ChannelIn.Mono, Encoding.Pcm16bit);
            var recordBuffer = Math.Max(minRecordBuffer * 2, _frameSamples * sizeof(short) * 2);
            _record = new AudioRecord(
                AudioSource.VoiceCommunication,
                SampleRateHz,
                ChannelIn.Mono,
                Encoding.Pcm16bit,
                recordBuffer);
            if (_record.State != State.Initialized)
                throw new InvalidOperationException("Android AudioRecord is not initialized.");
            _logger?.LogInformation(
                "Android AudioRecord initialized: source=VoiceCommunication state={State} bufferBytes={BufferBytes} sessionId={SessionId} minBuffer={MinBuffer}",
                _record.State,
                recordBuffer,
                _record.AudioSessionId,
                minRecordBuffer);

            _aec = AcousticEchoCanceler.IsAvailable
                ? AcousticEchoCanceler.Create(_record.AudioSessionId)
                : null;
            if (_aec is not null)
                _aec.SetEnabled(options.EchoCancellationEnabled);
            _logger?.LogInformation(
                "Android AEC: available={Available} created={Created} requested={Requested}",
                AcousticEchoCanceler.IsAvailable,
                _aec is not null,
                options.EchoCancellationEnabled);

            _ns = NoiseSuppressor.IsAvailable
                ? NoiseSuppressor.Create(_record.AudioSessionId)
                : null;
            if (_ns is not null)
                _ns.SetEnabled(options.NoiseSuppressionLevel != VoiceNoiseSuppressionLevel.Off);
            _logger?.LogInformation(
                "Android NS: available={Available} created={Created} requested={Requested}",
                NoiseSuppressor.IsAvailable,
                _ns is not null,
                options.NoiseSuppressionLevel);

            var minTrackBuffer = AudioTrack.GetMinBufferSize(SampleRateHz, ChannelOut.Mono, Encoding.Pcm16bit);
            var trackBuffer = Math.Max(minTrackBuffer * 2, _frameSamples * sizeof(short) * 2);
            _track = new AudioTrack(
                Android.Media.Stream.VoiceCall,
                SampleRateHz,
                ChannelConfiguration.Mono,
                Encoding.Pcm16bit,
                trackBuffer,
                AudioTrackMode.Stream);
            if (_track.State != AudioTrackState.Initialized)
                throw new InvalidOperationException("Android AudioTrack is not initialized.");
            _logger?.LogInformation(
                "Android AudioTrack initialized: stream=VoiceCall state={State} bufferBytes={BufferBytes} minBuffer={MinBuffer}",
                _track.State,
                trackBuffer,
                minTrackBuffer);

            lock (_encoderLock)
            {
                _encoder = OpusCodecFactory.CreateEncoder(SampleRateHz, 1, OpusApplication.OPUS_APPLICATION_VOIP);
                _encoder.Bitrate = _requestedBitrateKbps * 1000;
                _encoder.Complexity = 5;
                _encoder.UseVBR = true;
                _encoder.SignalType = OpusSignal.OPUS_SIGNAL_VOICE;
                _decoder = OpusCodecFactory.CreateDecoder(SampleRateHz, 1);
            }

            _cts = new CancellationTokenSource();
            _running = true;
            _record.StartRecording();
            _track.Play();
            _logger?.LogInformation(
                "Android audio started: recordState={RecordState} playState={PlayState}",
                _record.RecordingState,
                _track.PlayState);
            _captureTask = Task.Run(() => CaptureLoopAsync(_cts.Token));
            _playbackTask = Task.Run(() => PlaybackLoopAsync(_cts.Token));
            return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Android audio start failed");
            RaiseAudioError($"Android audio start failed: {ex.Message}");
            Cleanup();
            throw new InvalidOperationException($"Android audio start failed: {ex.Message}", ex);
        }
    }

    public async Task StopAsync()
    {
        if (!_running && _record is null && _track is null)
            return;
        _running = false;
        try
        {
            _cts?.Cancel();
            _record?.Stop();
            _track?.Stop();
        }
        catch
        {
            // Device may already be in an error state.
        }

        try
        {
            if (_captureTask is not null)
                await _captureTask.ConfigureAwait(false);
            if (_playbackTask is not null)
                await _playbackTask.ConfigureAwait(false);
        }
        catch
        {
            // stopping audio must be best-effort
        }

        _logger?.LogInformation(
            "Android audio stopping: encodedFrames={Encoded} receivedFrames={Received} playedFrames={Played}",
            Interlocked.Read(ref _encodedFrames),
            Interlocked.Read(ref _receivedFrames),
            Interlocked.Read(ref _playedFrames));
        Cleanup();
    }

    public void EnqueueEncodedFrame(byte[] opusFrame)
    {
        if (!_running || opusFrame.Length == 0)
            return;
        var received = Interlocked.Increment(ref _receivedFrames);
        if (received == 1 || received % 50 == 0)
            _logger?.LogInformation("Android audio RX queued frame={Frames} bytes={Bytes}", received, opusFrame.Length);
        lock (_playbackLock)
        {
            if (_playbackQueue.Count >= 32)
                _playbackQueue.Dequeue();
            _playbackQueue.Enqueue(opusFrame.ToArray());
        }
    }

    public void SetBitrateKbps(int bitrateKbps)
    {
        var clamped = Math.Clamp(bitrateKbps, MinBitrateKbps, MaxBitrateKbps);
        lock (_encoderLock)
        {
            _requestedBitrateKbps = clamped;
            if (_encoder is null || !_running)
                return;
            try
            {
                _encoder.Bitrate = clamped * 1000;
            }
            catch (Exception ex)
            {
                RaiseAudioError($"Could not change Opus bitrate: {ex.Message}");
            }
        }
    }

    public void SetNoiseSuppression(VoiceNoiseSuppressionLevel level)
    {
        try
        {
            if (_ns is null)
            {
                _logger?.LogWarning(
                    "Android NS unavailable; requested={Requested}",
                    level);
                return;
            }

            _ns.SetEnabled(level != VoiceNoiseSuppressionLevel.Off);
            _logger?.LogInformation(
                "Android NS changed: requested={Requested} created={Created}",
                level,
                _ns is not null);
        }
        catch (Exception ex)
        {
            RaiseAudioError($"Could not change noise suppression: {ex.Message}");
        }
    }

    public void SetEchoCancellation(bool enabled)
    {
        try
        {
            if (_aec is null)
            {
                _logger?.LogWarning(
                    "Android AEC unavailable; requested={Requested}",
                    enabled);
                return;
            }

            _aec.SetEnabled(enabled);
            _logger?.LogInformation(
                "Android AEC changed: enabled={Enabled} created={Created}",
                enabled,
                _aec is not null);
        }
        catch (Exception ex)
        {
            RaiseAudioError($"Could not change echo cancellation: {ex.Message}");
        }
    }

    public void SetMuted(bool muted) => _muted = muted;

    private async Task CaptureLoopAsync(CancellationToken cancellationToken)
    {
        var readBuffer = new short[Math.Max(480, _frameSamples / 2)];
        var frame = new short[_frameSamples];
        var encoded = new byte[EncodeBufferBytes];
        var count = 0;

        while (!cancellationToken.IsCancellationRequested && _running)
        {
            try
            {
                var record = _record;
                if (record is null)
                    break;
                var read = record.Read(readBuffer, 0, readBuffer.Length);
                if (read < 0)
                    throw new InvalidOperationException($"Android AudioRecord.Read failed with code {read}.");
                if (read == 0)
                    continue;

                for (var i = 0; i < read; i++)
                {
                    frame[count++] = _muted ? (short)0 : readBuffer[i];
                    if (count < frame.Length)
                        continue;

                    InvokeCapturePcmReady((short[])frame.Clone());

                    int written;
                    lock (_encoderLock)
                    {
                        if (_encoder is null)
                            break;
                        written = _encoder.Encode(frame.AsSpan(), frame.Length, encoded.AsSpan(), encoded.Length);
                    }

                    if (written > 0)
                    {
                        var encodedFrames = Interlocked.Increment(ref _encodedFrames);
                        if (encodedFrames == 1 || encodedFrames % 50 == 0)
                        {
                            _logger?.LogInformation(
                                "Android audio capture encoded frame={Frames} bytes={Bytes}",
                                encodedFrames,
                                written);
                        }

                        EncodedFrameReady?.Invoke(encoded.AsSpan(0, written).ToArray());
                    }
                    count = 0;
                }
            }
            catch (Exception ex) when (cancellationToken.IsCancellationRequested == false)
            {
                _logger?.LogWarning(ex, "Android audio capture failed");
                RaiseAudioError($"Android capture failed: {ex.Message}");
                break;
            }
        }
    }

    private async Task PlaybackLoopAsync(CancellationToken cancellationToken)
    {
        var decoded = new short[MaxFrameSamples];
        while (!cancellationToken.IsCancellationRequested && _running)
        {
            byte[]? frame = null;
            lock (_playbackLock)
            {
                if (_playbackQueue.Count > 0)
                    frame = _playbackQueue.Dequeue();
            }

            if (frame is null)
            {
                try
                {
                    await Task.Delay(10, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                continue;
            }

            try
            {
                int samples;
                lock (_encoderLock)
                {
                    if (_decoder is null)
                        break;
                    samples = _decoder.Decode(frame.AsSpan(), decoded.AsSpan(), decoded.Length, false);
                }

                if (samples > 0)
                {
                    var pcmCopy = new short[samples];
                    Array.Copy(decoded, pcmCopy, samples);
                    InvokePlaybackPcmReady(pcmCopy);

                    var written = _track?.Write(decoded, 0, samples) ?? 0;
                    if (written < 0)
                        throw new InvalidOperationException($"Android AudioTrack.Write failed with code {written}.");
                    var played = Interlocked.Increment(ref _playedFrames);
                    if (played == 1 || played % 50 == 0)
                        _logger?.LogInformation("Android audio playback frame={Frames} samples={Samples}", played, written);
                }
            }
            catch (Exception ex) when (cancellationToken.IsCancellationRequested == false)
            {
                _logger?.LogWarning(ex, "Android audio playback failed");
                RaiseAudioError($"Android playback failed: {ex.Message}");
            }
        }
    }

    private void Cleanup()
    {
        _running = false;
        try { _aec?.SetEnabled(false); } catch { }
        try { _ns?.SetEnabled(false); } catch { }
        _aec?.Release();
        _ns?.Release();
        _aec = null;
        _ns = null;
        _record?.Release();
        _record = null;
        _track?.Release();
        _track = null;
        lock (_encoderLock)
        {
            _encoder = null;
            _decoder = null;
        }
        _cts?.Dispose();
        _cts = null;
        _captureTask = null;
        _playbackTask = null;
        try
        {
            var audioManager = (AudioManager?)Android.App.Application.Context.GetSystemService(Context.AudioService);
            if (audioManager is not null)
                audioManager.Mode = Mode.Normal;
        }
        catch
        {
            // best-effort mode reset
        }
    }

    private void RaiseAudioError(string message)
    {
        try { AudioError?.Invoke(message); } catch { }
    }

    private void InvokeCapturePcmReady(short[] pcm)
    {
        try
        {
            CapturePcmReady?.Invoke(pcm);
        }
        catch (Exception ex)
        {
            RaiseAudioError($"Capture recording tap failed: {ex.Message}");
        }
    }

    private void InvokePlaybackPcmReady(short[] pcm)
    {
        try
        {
            PlaybackPcmReady?.Invoke(pcm);
        }
        catch (Exception ex)
        {
            RaiseAudioError($"Playback recording tap failed: {ex.Message}");
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;
        _disposed = true;
        await StopAsync().ConfigureAwait(false);
    }
}
#endif
