namespace Lyra.Core.Model;

/// <summary>The look of a theme in one mode: colours ("#RRGGBB") and a background picture.</summary>
public sealed record ThemeColors
{
    public required string Text { get; init; }
    public required string Background { get; init; }
    public required string Aside { get; init; }
    public required string Accent { get; init; }
    public required string TitleText { get; init; }
    public required string TitleBackground { get; init; }

    /// <summary>
    /// The colour at the bottom of the screen ("#RRGGBB"), or empty. With a value, the background
    /// is a soft gradient from <see cref="Background"/> at the top to this colour.
    /// </summary>
    public string BackgroundEnd { get; init; } = "";

    /// <summary>The key of a picture in the images folder, or empty.</summary>
    public string BackgroundImage { get; init; } = "";

    /// <summary>Opacity of the background picture, 0 to 1.</summary>
    public double BackgroundImageOpacity { get; init; } = 1;

    /// <summary>A copy with text and background swapped. Used to derive the other mode.</summary>
    public ThemeColors Inverted() =>
        this with
        {
            Text = Background,
            Background = Text,
            BackgroundEnd = "",
            TitleText = TitleBackground,
            TitleBackground = TitleText,
        };
}
