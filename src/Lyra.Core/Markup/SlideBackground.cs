namespace Lyra.Core.Markup;

/// <summary>
/// A picture behind the text of one slide. <see cref="Key"/> is the file name in the images
/// folder. <see cref="Dim"/> is the percent of the theme background colour that lies over the
/// picture, so the text stays easy to read: it makes the picture darker in the dark mode and
/// lighter in the light mode.
/// </summary>
public sealed record SlideBackground(string Key, int Dim = SlideBackground.DefaultDim)
{
    public const int DefaultDim = 60;

    /// <summary>The markup of this background, as the editor inserts it and the writer writes it.</summary>
    public string Tag => $"<background key=\"{Key.Replace('"', '\'')}\" dim=\"{Dim}\" />";
}
