namespace TorgLink.Maui.Voice;

/// <summary>Creates the platform audio engine for the experimental call screen.</summary>
public static class VoiceCallAudioEngineFactory
{
    public static IVoiceCallAudioEngine Create()
    {
#if ANDROID
        return new AndroidVoiceCallAudioEngine();
#else
        return new WindowsVoiceCallAudioEngine();
#endif
    }
}
