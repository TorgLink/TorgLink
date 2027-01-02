namespace TorgLink.Maui.Voice;

/// <summary>
///     Device-side audio path for the experimental voice-call prototype.
///     Capture, acoustic echo cancellation, noise suppression and Opus encode/decode all happen on the device.
///     The server only relays encoded frames and never processes audio.
/// </summary>
public interface IVoiceCallAudioEngine : IAsyncDisposable
{
    /// <summary>False when this platform has no implemented audio path in the prototype.</summary>
    bool IsSupported { get; }

    /// <summary>True when this platform can enable/disable acoustic echo cancellation at runtime.</summary>
    bool SupportsEchoCancellation { get; }

    /// <summary>True when this platform can enable/disable noise suppression at runtime.</summary>
    bool SupportsNoiseSuppression { get; }

    /// <summary>Raised on the capture worker with one encoded Opus frame (payload, without transport header).</summary>
    event Action<byte[]>? EncodedFrameReady;

    /// <summary>Raised with post-AEC/NS near-end PCM at 48 kHz mono (for call recording).</summary>
    event Action<short[]>? CapturePcmReady;

    /// <summary>Raised with decoded far-end PCM at 48 kHz mono before playback (for call recording).</summary>
    event Action<short[]>? PlaybackPcmReady;

    /// <summary>Raised with a user-readable audio-device or codec error.</summary>
    event Action<string>? AudioError;

    /// <summary>Opens the microphone and speaker and starts full-duplex capture/playback.</summary>
    Task StartAsync(VoiceCallAudioOptions options, CancellationToken cancellationToken = default);

    /// <summary>Stops capture/playback and releases the audio devices.</summary>
    Task StopAsync();

    /// <summary>Queues one received Opus frame for decode and playback. Must not block the network loop.</summary>
    void EnqueueEncodedFrame(byte[] opusFrame);

    /// <summary>Changes the Opus target bitrate for subsequent frames.</summary>
    void SetBitrateKbps(int bitrateKbps);

    /// <summary>Applies a new on-device noise-suppression level at runtime.</summary>
    void SetNoiseSuppression(VoiceNoiseSuppressionLevel level);

    /// <summary>Enables or disables on-device acoustic echo cancellation at runtime.</summary>
    void SetEchoCancellation(bool enabled);

    /// <summary>Turns local capture on or off without stopping playback.</summary>
    void SetMuted(bool muted);
}
