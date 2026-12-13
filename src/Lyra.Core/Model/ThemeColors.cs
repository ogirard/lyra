namespace Lyra.Core.Model;

/// <summary>One colour set of a theme. Each value is "#RRGGBB".</summary>
public sealed record ThemeColors
{
    public required string Text { get; init; }
    public required string Background { get; init; }
    public required string Aside { get; init; }
    public required string Accent { get; init; }
    public required string TitleText { get; init; }
    public required string TitleBackground { get; init; }

    /// <summary>A copy with text and background swapped. Used to derive the other mode.</summary>
    public ThemeColors Inverted() =>
        this with
        {
            Text = Background,
            Background = Text,
            TitleText = TitleBackground,
            TitleBackground = TitleText,
        };
}
