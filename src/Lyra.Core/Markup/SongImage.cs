using System.Globalization;

namespace Lyra.Core.Markup;

/// <summary>
/// A picture in a song. <see cref="Key"/> is the file name in the images folder.
/// <see cref="Width"/> is a percent of the text width, or reference pixels.
/// </summary>
public sealed record SongImage(string Key, ImageAlign Align, double Width, bool WidthIsPercent)
{
    public static SongImage Create(string key) => new(key, ImageAlign.Center, 100, true);

    public string WidthText =>
        Width.ToString("0.##", CultureInfo.InvariantCulture) + (WidthIsPercent ? "%" : "px");

    /// <summary>The markup of this picture, as the editor inserts it and the writer writes it.</summary>
    public string Tag =>
        $"<image key=\"{Key.Replace('"', '\'')}\" align=\"{Align.ToString().ToLowerInvariant()}\" width=\"{WidthText}\" />";
}
