using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using TorgLink.Localization;
using TorgLink.Maui.Services;

namespace TorgLink.Maui.Voice;

/// <summary>Plays the localized female-voice “recording started/stopped” notice in the listener's language.</summary>
internal static class RecordingNoticePlayer
{
    private static readonly ConcurrentDictionary<string, byte[]> Cache = new(StringComparer.Ordinal);

    public static async Task PlayAsync(bool started, ILogger? logger = null)
    {
        try
        {
            var language = LanguageCode(LanguageService.Current);
            var fileName = (started ? "recording_started_" : "recording_stopped_") + language + ".ogg";
            var bytes = await LoadAsync(fileName).ConfigureAwait(false);
            VoiceMessagePlayer.Stop();
            await VoiceMessagePlayer.PlayAsync(bytes, logger).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            logger?.LogWarning(ex, "Recording voice notice failed: started={Started}", started);
        }
    }

    private static string LanguageCode(AppLanguage language) => language switch
    {
        AppLanguage.Russian => "ru",
        AppLanguage.English => "en",
        AppLanguage.Spanish => "es",
        AppLanguage.German => "de",
        AppLanguage.French => "fr",
        AppLanguage.ChineseSimplified => "zh",
        _ => "en"
    };

    private static async Task<byte[]> LoadAsync(string fileName)
    {
        if (Cache.TryGetValue(fileName, out var cached))
            return cached;

        await using var stream = await OpenPackageSoundAsync(fileName).ConfigureAwait(false);
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer).ConfigureAwait(false);
        var bytes = buffer.ToArray();
        Cache[fileName] = bytes;
        return bytes;
    }

    private static async Task<Stream> OpenPackageSoundAsync(string fileName)
    {
        foreach (var name in new[] { fileName, "Resources/Raw/" + fileName })
        {
            try
            {
                if (await FileSystem.AppPackageFileExistsAsync(name).ConfigureAwait(false))
                    return await FileSystem.OpenAppPackageFileAsync(name).ConfigureAwait(false);
            }
            catch
            {
                // try next
            }

            try
            {
                return await FileSystem.OpenAppPackageFileAsync(name).ConfigureAwait(false);
            }
            catch
            {
                // try next
            }
        }

        throw new FileNotFoundException("Packaged recording notice not found: " + fileName);
    }
}
