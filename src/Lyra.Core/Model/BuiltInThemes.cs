namespace Lyra.Core.Model;

/// <summary>The three themes that each data folder has. The operator can change them but not delete them.</summary>
public static class BuiltInThemes
{
    public static readonly Guid NightId = new("0b6f6f3e-8c1d-4a52-9d0e-6a2d3c1f0a01");
    public static readonly Guid PaperId = new("0b6f6f3e-8c1d-4a52-9d0e-6a2d3c1f0a02");
    public static readonly Guid LakeId = new("0b6f6f3e-8c1d-4a52-9d0e-6a2d3c1f0a03");

    /// <summary>The serif font that Lyra ships in the EXE.</summary>
    public const string SerifFont = "Source Serif 4";

    public static bool Contains(Guid id) => id == NightId || id == PaperId || id == LakeId;

    /// <summary>The given themes, then each built-in theme that is not among them.</summary>
    public static List<Theme> AddMissing(IEnumerable<Theme> themes)
    {
        var result = themes.ToList();
        result.AddRange(All.Where(b => result.All(t => t.Id != b.Id)));
        return result;
    }

    /// <summary>The built-in theme with this id as Lyra ships it, or null.</summary>
    public static Theme? Original(Guid id) => All.FirstOrDefault(t => t.Id == id);

    // Warm white on a deep blue-black. Calm: no title, the refrain is bold.
    public static Theme Night =>
        new()
        {
            Id = NightId,
            Name = "Nacht",
            FontSize = 58,
            LineHeight = 1.38,
            Light = new ThemeColors
            {
                Text = "#1A2226",
                Background = "#F8F5EE",
                BackgroundEnd = "#EDE7DB",
                Aside = "#66716C",
                Accent = "#1F7A6C",
                TitleText = "#1A2226",
                TitleBackground = "#EDE7DB",
            },
            Dark = new ThemeColors
            {
                Text = "#F5F0E6",
                Background = "#0A0F12",
                BackgroundEnd = "#121B20",
                Aside = "#9BA7A3",
                Accent = "#5CC6B1",
                TitleText = "#F5F0E6",
                TitleBackground = "#141D22",
            },
        };

    // Ink on warm paper, with a serif like a hymn book. Number and title, the refrain has a bar.
    public static Theme Paper =>
        Night with
        {
            Id = PaperId,
            Name = "Papier",
            FontFamily = SerifFont,
            FontSize = 56,
            LineHeight = 1.4,
            TitleMode = TitleMode.NumberAndTitle,
            TitleFontSize = 38,
            RefrainStyle = RefrainStyle.AccentBar,
            Light = new ThemeColors
            {
                Text = "#2A2520",
                Background = "#FCF9F2",
                BackgroundEnd = "#F3ECDD",
                Aside = "#82786A",
                Accent = "#A9772F",
                TitleText = "#2A2520",
                TitleBackground = "#F3ECDD",
            },
            Dark = new ThemeColors
            {
                Text = "#F1E9DA",
                Background = "#1A1714",
                BackgroundEnd = "#24201B",
                Aside = "#A89E8E",
                Accent = "#DDB16C",
                TitleText = "#F1E9DA",
                TitleBackground = "#26221D",
            },
        };

    // Soft light text on a deep green-blue, like the lake. Title only, the refrain is bold with a bar.
    public static Theme Lake =>
        Night with
        {
            Id = LakeId,
            Name = "See",
            TitleMode = TitleMode.TitleOnly,
            TitleFontSize = 38,
            RefrainStyle = RefrainStyle.BoldAndBar,
            Light = new ThemeColors
            {
                Text = "#0F3338",
                Background = "#EDF5F2",
                BackgroundEnd = "#D3E7E1",
                Aside = "#4A6B67",
                Accent = "#1F7A6C",
                TitleText = "#F4FAF8",
                TitleBackground = "#1F7A6C",
            },
            Dark = new ThemeColors
            {
                Text = "#E8F4F0",
                Background = "#071E22",
                BackgroundEnd = "#0F3F44",
                Aside = "#94BAB2",
                Accent = "#66D1BB",
                TitleText = "#E8F4F0",
                TitleBackground = "#0A2B30",
            },
        };

    public static IReadOnlyList<Theme> All => [Night, Paper, Lake];
}
