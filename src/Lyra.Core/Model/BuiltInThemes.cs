namespace Lyra.Core.Model;

/// <summary>The three themes that each data folder has. The operator can change them but not delete them.</summary>
public static class BuiltInThemes
{
    public static readonly Guid NightId = new("0b6f6f3e-8c1d-4a52-9d0e-6a2d3c1f0a01");
    public static readonly Guid PaperId = new("0b6f6f3e-8c1d-4a52-9d0e-6a2d3c1f0a02");
    public static readonly Guid LakeId = new("0b6f6f3e-8c1d-4a52-9d0e-6a2d3c1f0a03");

    public static bool Contains(Guid id) => id == NightId || id == PaperId || id == LakeId;

    /// <summary>The given themes, then each built-in theme that is not among them.</summary>
    public static List<Theme> AddMissing(IEnumerable<Theme> themes)
    {
        var result = themes.ToList();
        result.AddRange(All.Where(b => result.All(t => t.Id != b.Id)));
        return result;
    }

    public static Theme Night =>
        new()
        {
            Id = NightId,
            Name = "Nacht",
            Light = new ThemeColors
            {
                Text = "#1B2326",
                Background = "#F6F2EA",
                Aside = "#6B7570",
                Accent = "#1F7A6C",
                TitleText = "#1B2326",
                TitleBackground = "#ECE6DA",
            },
            Dark = new ThemeColors
            {
                Text = "#F3EEE4",
                Background = "#0E1417",
                Aside = "#9AA6A2",
                Accent = "#4DB8A4",
                TitleText = "#F3EEE4",
                TitleBackground = "#172125",
            },
        };

    public static Theme Paper =>
        Night with
        {
            Id = PaperId,
            Name = "Papier",
            FontSize = 52,
            TitleMode = TitleMode.NumberAndTitle,
            RefrainStyle = RefrainStyle.AccentBar,
            Light = new ThemeColors
            {
                Text = "#2A2620",
                Background = "#FBF8F1",
                Aside = "#857B6C",
                Accent = "#B98A4A",
                TitleText = "#2A2620",
                TitleBackground = "#F0E9DB",
            },
            Dark = new ThemeColors
            {
                Text = "#EFE7D8",
                Background = "#1C1A17",
                Aside = "#A59B8B",
                Accent = "#D6A965",
                TitleText = "#EFE7D8",
                TitleBackground = "#26231F",
            },
        };

    public static Theme Lake =>
        Night with
        {
            Id = LakeId,
            Name = "See",
            TitleMode = TitleMode.TitleOnly,
            RefrainStyle = RefrainStyle.BoldAndBar,
            Light = new ThemeColors
            {
                Text = "#123438",
                Background = "#E7F1EE",
                Aside = "#4F6F6B",
                Accent = "#1F7A6C",
                TitleText = "#F4FAF8",
                TitleBackground = "#1F7A6C",
            },
            Dark = new ThemeColors
            {
                Text = "#E4F2EE",
                Background = "#0B2427",
                Aside = "#8FB3AC",
                Accent = "#5CC6B1",
                TitleText = "#E4F2EE",
                TitleBackground = "#10363A",
            },
        };

    public static IReadOnlyList<Theme> All => [Night, Paper, Lake];
}
