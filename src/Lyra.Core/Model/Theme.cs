namespace Lyra.Core.Model;

/// <summary>
/// The look of the presentation. Sizes are pixels at a reference screen height of
/// <see cref="ReferenceHeight"/>. The renderer scales them to the real screen.
/// </summary>
public sealed record Theme
{
    public const double ReferenceHeight = 1080;

    public required Guid Id { get; init; }
    public required string Name { get; init; }

    public string FontFamily { get; init; } = "";
    public double FontSize { get; init; } = 56;
    public double LineHeight { get; init; } = 1.35;
    public bool CenterText { get; init; }

    public TitleMode TitleMode { get; init; } = TitleMode.None;
    public string TitleFontFamily { get; init; } = "";
    public double TitleFontSize { get; init; } = 40;

    public RefrainStyle RefrainStyle { get; init; } = RefrainStyle.Bold;

    /// <summary>Size of unsung text relative to the normal text.</summary>
    public double AsideScale { get; init; } = 0.8;

    public required ThemeColors Light { get; init; }
    public required ThemeColors Dark { get; init; }

    /// <summary>File name in the images folder of the data folder, or empty.</summary>
    public string BackgroundImage { get; init; } = "";

    /// <summary>Opacity of the background image, 0 to 1.</summary>
    public double BackgroundImageOpacity { get; init; } = 1;

    public ThemeColors Colors(ColorMode mode) => mode == ColorMode.Dark ? Dark : Light;
}
