using Avalonia.Media.Imaging;

namespace Lyra.App.Presentation;

/// <summary>
/// Loads the pictures of the data folder by key, for songs and theme backgrounds. A key names
/// a file that never changes, so a loaded picture stays valid.
/// </summary>
public static class Pictures
{
    private const int MaxDecodeWidth = 2560;
    private const int MaxCached = 32;
    private static readonly Dictionary<string, Bitmap?> Cache = new(
        StringComparer.OrdinalIgnoreCase
    );
    private static Func<string, string?> _resolve = _ => null;

    /// <summary>Gives the file path of a key. The app sets it for the open data folder.</summary>
    public static Func<string, string?> Resolve
    {
        get => _resolve;
        set
        {
            _resolve = value;
            lock (Cache)
            {
                Cache.Clear();
            }
        }
    }

    public static Bitmap? Get(string? key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return null;
        }
        lock (Cache)
        {
            if (Cache.TryGetValue(key, out var cached))
            {
                return cached;
            }
        }
        var bitmap = Load(_resolve(key));
        lock (Cache)
        {
            if (Cache.Count >= MaxCached)
            {
                Cache.Clear();
            }
            Cache[key] = bitmap;
        }
        return bitmap;
    }

    private static Bitmap? Load(string? path)
    {
        if (path is null || !File.Exists(path))
        {
            return null;
        }
        try
        {
            using var probe = File.OpenRead(path);
            var bitmap = new Bitmap(probe);
            if (bitmap.PixelSize.Width <= MaxDecodeWidth)
            {
                return bitmap;
            }
            bitmap.Dispose();
            using var stream = File.OpenRead(path);
            return Bitmap.DecodeToWidth(stream, MaxDecodeWidth);
        }
        catch (Exception)
        {
            return null;
        }
    }
}
