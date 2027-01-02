namespace TorgLink.Maui.Services;

/// <summary>Resolves the user-visible call-recording folder: Documents/torgLink or ~/torgLink.</summary>
internal static class RecordingStorage
{
    public const string FolderName = "torgLink";

    public static string ResolveDirectory()
    {
        foreach (var candidate in CandidateDirectories())
        {
            try
            {
                Directory.CreateDirectory(candidate);
                return candidate;
            }
            catch
            {
                // Try the next candidate, then the app-private fallback.
            }
        }

        var fallback = Path.Combine(FileSystem.AppDataDirectory, FolderName);
        Directory.CreateDirectory(fallback);
        return fallback;
    }

    private static IEnumerable<string> CandidateDirectories()
    {
#if ANDROID
        string? publicDocuments = null;
        try
        {
            publicDocuments = Android.OS.Environment
                .GetExternalStoragePublicDirectory(Android.OS.Environment.DirectoryDocuments)?
                .AbsolutePath;
        }
        catch
        {
            // fall through to app storage
        }

        if (!string.IsNullOrWhiteSpace(publicDocuments))
            yield return Path.Combine(publicDocuments, FolderName);

        yield return Path.Combine(FileSystem.AppDataDirectory, FolderName);
#elif WINDOWS
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        if (!string.IsNullOrWhiteSpace(documents))
            yield return Path.Combine(documents, FolderName);

        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!string.IsNullOrWhiteSpace(profile))
            yield return Path.Combine(profile, FolderName);
#else
        // Linux and other desktop targets: ~/torgLink.
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!string.IsNullOrWhiteSpace(profile))
            yield return Path.Combine(profile, FolderName);

        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        if (!string.IsNullOrWhiteSpace(documents))
            yield return Path.Combine(documents, FolderName);
#endif
    }
}
