using Microsoft.Extensions.Logging;

namespace TorgLink.Maui.Voice;

/// <summary>Creates the platform audio engine for the experimental call screen.</summary>
public static class VoiceCallAudioEngineFactory
{
    public static IVoiceCallAudioEngine Create(ILogger? logger = null)
    {
#if ANDROID
        return new AndroidVoiceCallAudioEngine(logger);
#else
        return new WindowsVoiceCallAudioEngine(logger);
#endif
    }
}
