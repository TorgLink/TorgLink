namespace TorgLink.Avalonia.Services;

/// <summary>
/// App data under LocalApplicationData/TorgLink/Avalonia (XDG on Linux),
/// or <c>TORGLINK_AVALONIA_DATA_DIR</c>. Directory mode is tightened to 0700 on Unix.
/// </summary>
internal static class AppPaths
{
    public const int MaxConcurrentChatSessions = 3;

    /// <summary>
    /// Prototype: messenger-server delivery only (no UDP/LAN invite/presence, no Bluetooth, no gossip routes).
    /// Flip to false to re-enable LAN/UDP paths later.
    /// </summary>
    public static bool ServerOnlyTransport { get; } = true;

    public static string AppRoot { get; private set; } = "";
    public static string LogsDirectory => Path.Combine(AppRoot, "logs");
    public static string DatabasePath => Path.Combine(AppRoot, "shortp2p.db");
    public static string RoutesDbPath => Path.Combine(AppRoot, "routes.db");
    public static string SessionDirectory => Path.Combine(AppRoot, "session");
    public static string ChatMediaPath => Path.Combine(AppRoot, "chat-media.json");

    public static void Initialize()
    {
        var fromEnv = Environment.GetEnvironmentVariable("TORGLINK_AVALONIA_DATA_DIR");
        if (!string.IsNullOrWhiteSpace(fromEnv))
        {
            AppRoot = Path.GetFullPath(fromEnv);
        }
        else
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            AppRoot = string.IsNullOrWhiteSpace(local)
                ? Path.Combine(AppContext.BaseDirectory, "data")
                : Path.Combine(local, "TorgLink", "Avalonia");
        }

        Directory.CreateDirectory(AppRoot);
        Directory.CreateDirectory(LogsDirectory);
        Directory.CreateDirectory(SessionDirectory);
        RestrictToOwner(AppRoot);
        RestrictToOwner(LogsDirectory);
        RestrictToOwner(SessionDirectory);
    }

    private static void RestrictToOwner(string path)
    {
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS() && !OperatingSystem.IsFreeBSD())
            return;

        try
        {
            File.SetUnixFileMode(
                path,
                UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
        catch (Exception)
        {
            // Non-fatal: data dir still usable if chmod is denied.
        }
    }
}
