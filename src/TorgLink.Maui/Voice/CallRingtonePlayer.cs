using Microsoft.Extensions.Logging;

namespace TorgLink.Maui.Voice;

/// <summary>
///     Loops the packaged "zoomer" ringback while an outgoing call is waiting for an answer.
///     The packaged loop assets already contain a cosine fade-in and fade-out at the repeat boundary.
/// </summary>
internal sealed class CallRingtonePlayer : IAsyncDisposable
{
    private const string WindowsAsset = "zoomer_loop.wav";
    private const string AndroidAsset = "zoomer_loop.ogg";

    private readonly ILogger _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private int _generation;
    private volatile bool _playing;
    private bool _disposed;

#if WINDOWS
    private global::Windows.Media.Playback.MediaPlayer? _windowsPlayer;
#elif ANDROID
    private Android.Media.MediaPlayer? _androidPlayer;
#endif

    public CallRingtonePlayer(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>Starts or keeps the ringback running. Safe to call repeatedly from state polling.</summary>
    public void Start()
    {
        if (_disposed)
            return;
        var generation = Interlocked.Increment(ref _generation);
        _ = StartCoreAsync(generation);
    }

    /// <summary>Stops the ringback; safe to call when no ringback is playing.</summary>
    public async Task StopAsync()
    {
        var generation = Interlocked.Increment(ref _generation);
        await StopCoreAsync(generation).ConfigureAwait(false);
    }

    private async Task StartCoreAsync(int generation)
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_disposed || generation != Volatile.Read(ref _generation) || _playing)
                return;

#if WINDOWS
            var fileName = WindowsAsset;
#elif ANDROID
            var fileName = AndroidAsset;
#else
            return;
#endif

            var cache = await CopyPackageSoundToCacheAsync(fileName).ConfigureAwait(false);
            if (_disposed || generation != Volatile.Read(ref _generation))
                return;

            await MainThread.InvokeOnMainThreadAsync(() => StartPlayer(cache)).ConfigureAwait(false);
            _playing = true;
            _logger.LogInformation("Call ringtone started: file={File} loop=faded", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Call ringtone start failed");
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task StopCoreAsync(int stopGeneration)
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            // A newer Start() superseded this Stop(); leave the ringback running.
            if (Volatile.Read(ref _generation) != stopGeneration)
                return;
            if (!_playing)
                return;

            await MainThread.InvokeOnMainThreadAsync(StopPlayer).ConfigureAwait(false);
            _playing = false;
            _logger.LogInformation("Call ringtone stopped");
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Call ringtone stop failed");
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<string> CopyPackageSoundToCacheAsync(string fileName)
    {
        var cache = Path.Combine(FileSystem.CacheDirectory, fileName);
        if (File.Exists(cache) && new FileInfo(cache).Length > 0)
            return cache;

        await using var src = await OpenPackageSoundAsync(fileName).ConfigureAwait(false);
        var tmp = cache + ".tmp";
        await using (var dst = File.Create(tmp))
            await src.CopyToAsync(dst).ConfigureAwait(false);
        File.Copy(tmp, cache, overwrite: true);
        try
        {
            File.Delete(tmp);
        }
        catch
        {
            // ignored
        }

        return cache;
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

        throw new FileNotFoundException("Packaged call ringtone not found: " + fileName);
    }

#if WINDOWS
    private void StartPlayer(string cache)
    {
        StopPlayer();
        var player = new global::Windows.Media.Playback.MediaPlayer
        {
            AudioCategory = global::Windows.Media.Playback.MediaPlayerAudioCategory.SoundEffects,
            IsLoopingEnabled = true,
            Volume = 1
        };
        _windowsPlayer = player;
        player.MediaFailed += (_, _) =>
        {
            _logger.LogWarning("Call ringtone playback failed on Windows");
            StopPlayer();
            _playing = false;
        };
        player.Source = global::Windows.Media.Core.MediaSource.CreateFromUri(new Uri(cache));
        player.Play();
    }

    private void StopPlayer()
    {
        var player = _windowsPlayer;
        _windowsPlayer = null;
        if (player is null)
            return;
        try
        {
            player.Pause();
        }
        catch
        {
            // ignored
        }

        try
        {
            player.Dispose();
        }
        catch
        {
            // ignored
        }
    }
#elif ANDROID
    private void StartPlayer(string cache)
    {
        StopPlayer();
        var player = new Android.Media.MediaPlayer();
        _androidPlayer = player;
        var attrs = new Android.Media.AudioAttributes.Builder()
            .SetUsage(Android.Media.AudioUsageKind.Media)
            .SetContentType(Android.Media.AudioContentType.Sonification)
            .Build();
        if (attrs != null)
            player.SetAudioAttributes(attrs);
        player.Looping = true;
        player.SetVolume(1f, 1f);
        player.SetDataSource(cache);
        player.Prepare();
        player.Error += (_, args) =>
        {
            _logger.LogWarning(
                "Call ringtone playback failed on Android: what={What} extra={Extra}",
                args.What,
                args.Extra);
            StopPlayer();
            _playing = false;
        };
        player.Start();
    }

    private void StopPlayer()
    {
        var player = _androidPlayer;
        _androidPlayer = null;
        if (player is null)
            return;
        try
        {
            player.Stop();
        }
        catch
        {
            // ignored
        }

        try
        {
            player.Release();
        }
        catch
        {
            // ignored
        }

        try
        {
            player.Dispose();
        }
        catch
        {
            // ignored
        }
    }
#else
    private void StartPlayer(string cache)
    {
    }

    private void StopPlayer()
    {
    }
#endif

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;
        _disposed = true;
        var generation = Interlocked.Increment(ref _generation);
        await StopCoreAsync(generation).ConfigureAwait(false);
    }
}
