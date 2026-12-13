using System.Globalization;
using System.Text;
using Lyra.Core.Markup;
using Lyra.Core.Model;
using Lyra.Core.Storage;

namespace Lyra.Core.Legacy;

/// <summary>Converts Lyra 2 data to the current model.</summary>
public static class LegacyConverter
{
    /// <summary>Converts legacy point sizes to reference pixels. Lyra 2 used points on a projector of about 768 pixels height.</summary>
    public const double PointsToReferencePixels = 96.0 / 72.0 * (Theme.ReferenceHeight / 768.0);

    public static (SeedData Data, ImportReport Report) Convert(
        LegacyData legacy,
        DateTimeOffset? now = null
    )
    {
        var time = now ?? DateTimeOffset.UtcNow;
        var report = new ImportReport();

        var themes = new List<Theme>();
        var styleMap = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        Guid? defaultTheme = null;
        foreach (var style in legacy.Styles)
        {
            var theme = ConvertStyle(style);
            themes.Add(theme);
            styleMap[style.Id] = theme.Id;
            if (style.IsDefault && defaultTheme is null)
            {
                defaultTheme = theme.Id;
            }
            if (!string.IsNullOrEmpty(style.ImageUri))
            {
                report.Warnings.Add(
                    $"Theme \"{style.Name}\": the background image {style.ImageUri} is not imported. Add it again in the theme editor."
                );
            }
        }
        report.Themes = themes.Count;

        var translations = legacy.Translations.ToDictionary(
            t => t.Id,
            StringComparer.OrdinalIgnoreCase
        );
        var songs = new List<Song>();
        var idMap = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        var numbers = new HashSet<int>();
        foreach (var ls in legacy.Songs)
        {
            if (
                !int.TryParse(
                    ls.NumberText,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out var number
                )
            )
            {
                report.Warnings.Add(
                    $"Song {ls.Id} \"{ls.Title}\": the number \"{ls.NumberText}\" is not valid. Song skipped."
                );
                continue;
            }
            if (!numbers.Add(number))
            {
                report.Warnings.Add(
                    $"Song {ls.Id} \"{ls.Title}\": the number {number} occurs two times. Song skipped."
                );
                continue;
            }

            var text = ConvertText(ls.Text, report);
            foreach (var transId in ls.TranslationIds)
            {
                if (translations.TryGetValue(transId, out var t))
                {
                    text = AppendTranslation(text, t, report);
                    report.Translations++;
                }
                else
                {
                    report.Warnings.Add(
                        $"Song {number}: the translation {transId} does not exist."
                    );
                }
            }
            if (ls.HasOldChildren)
            {
                report.IgnoredOldElements++;
            }

            Guid? themeId = null;
            if (!string.IsNullOrEmpty(ls.StyleId))
            {
                if (styleMap.TryGetValue(ls.StyleId, out var tid))
                {
                    themeId = tid == defaultTheme ? null : tid;
                }
                else
                {
                    report.Warnings.Add(
                        $"Song {number}: the style {ls.StyleId} does not exist. The song uses the default theme."
                    );
                }
            }

            var song = new Song
            {
                Id = Guid.NewGuid(),
                Number = number,
                Title = ls.Title,
                Text = text,
                Remark = ls.Remark,
                ThemeId = themeId,
                Created = time,
                Modified = time,
            };
            songs.Add(song);
            idMap[ls.Id] = song.Id;
            report.Anchors += SongDocument.Parse(text).Anchors.Count;
        }
        report.Songs = songs.Count;

        var lists = new List<SongList>();
        foreach (var ll in legacy.Lists)
        {
            var ids = new List<Guid>();
            foreach (var legacyId in ll.SongIds)
            {
                if (idMap.TryGetValue(legacyId, out var id))
                {
                    ids.Add(id);
                }
                else
                {
                    report.Warnings.Add(
                        $"List \"{ll.Title}\": the song {legacyId} does not exist. Entry skipped."
                    );
                }
            }
            lists.Add(
                new SongList
                {
                    Id = Guid.NewGuid(),
                    Name = string.IsNullOrWhiteSpace(ll.Title) ? "Liste" : ll.Title,
                    Author = ll.Author,
                    Created = ParseDate(ll.Date) ?? time,
                    SongIds = ids,
                }
            );
            report.ListEntries += ids.Count;
        }
        report.Lists = lists.Count;

        var data = new SeedData
        {
            Songs = songs.OrderBy(s => s.Number).ToList(),
            Themes = themes,
            Lists = lists,
            DefaultThemeId = defaultTheme ?? themes.FirstOrDefault()?.Id,
        };
        return (data, report);
    }

    /// <summary>Converts the markup, repairs tags, and removes trailing blank lines.</summary>
    public static string ConvertText(string legacyText, ImportReport? report = null)
    {
        var source = legacyText.Replace("\r\n", "\n").Replace('\r', '\n');
        var normalized = MarkupWriter.Normalize(source);
        var trimmed = TrimEnd(normalized);
        if (report is not null)
        {
            if (trimmed.Length != normalized.Length)
            {
                report.TrimmedTexts++;
            }
            if (!TagsBalanced(source))
            {
                report.RepairedTexts++;
            }
        }
        return trimmed;
    }

    private static string TrimEnd(string text)
    {
        var lines = text.Split('\n').ToList();
        while (lines.Count > 0 && string.IsNullOrWhiteSpace(lines[^1]))
        {
            lines.RemoveAt(lines.Count - 1);
        }
        return string.Join('\n', lines.Select(l => l.TrimEnd(' ')));
    }

    private static bool TagsBalanced(string text)
    {
        foreach (var tag in new[] { "refrain", "special", "b", "i" })
        {
            var open = CountOf(text, $"<{tag}>");
            var close = CountOf(text, $"</{tag}>");
            if (open != close)
            {
                return false;
            }
        }
        return true;
    }

    private static int CountOf(string text, string value)
    {
        var count = 0;
        for (
            var i = text.IndexOf(value, StringComparison.OrdinalIgnoreCase);
            i >= 0;
            i = text.IndexOf(value, i + value.Length, StringComparison.OrdinalIgnoreCase)
        )
        {
            count++;
        }
        return count;
    }

    private static string AppendTranslation(string text, LegacyTranslation t, ImportReport report)
    {
        var body = t.Unformatted
            ? "<aside>" + TrimEnd(SongDocument.Parse(t.Text).PlainText) + "</aside>"
            : ConvertText(t.Text, report);
        var sb = new StringBuilder(text);
        sb.Append("\n\n<anchor name=\"").Append(TranslationLabel(t.Language)).Append("\" />");
        if (!string.IsNullOrWhiteSpace(t.Title))
        {
            sb.Append("<b>").Append(t.Title).Append("</b>\n");
        }
        sb.Append(body);
        return sb.ToString();
    }

    private static string TranslationLabel(string language) =>
        language.ToLowerInvariant() switch
        {
            "en" => "Übersetzung (en)",
            "fr" => "Übersetzung (fr)",
            "it" => "Übersetzung (it)",
            "es" => "Übersetzung (es)",
            "dt" or "de" => "Übersetzung (de)",
            "lt" => "Übersetzung (la)",
            "hb" => "Übersetzung (he)",
            _ => "Übersetzung",
        };

    private static DateTimeOffset? ParseDate(string value) =>
        DateTime.TryParseExact(
            value,
            "yyyy/MM/dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeLocal,
            out var d
        )
            ? new DateTimeOffset(d)
            : null;

    internal static Theme ConvertStyle(LegacyStyle s)
    {
        var text = Color(s.TextColor, "#000000");
        var background = Color(s.BackgroundColor, "#ffffff");
        var titleText = Color(s.TitleColor, "#4682b4");
        var titleBackground = Color(s.TitleBackground, background);
        var original = new ThemeColors
        {
            Text = text,
            Background = background,
            Aside = Mix(text, background, 0.35),
            Accent = IsDark(background) ? "#4DB8A4" : "#1F7A6C",
            TitleText = titleText,
            TitleBackground = titleBackground,
        };
        var other = original.Inverted() with
        {
            Aside = Mix(background, text, 0.35),
            Accent = IsDark(background) ? "#1F7A6C" : "#4DB8A4",
        };
        var dark = IsDark(background);

        return new Theme
        {
            Id = Guid.TryParse(s.Id, out var id) ? id : Guid.NewGuid(),
            Name = string.IsNullOrWhiteSpace(s.Name) ? "Theme" : s.Name,
            FontFamily = s.Font,
            FontSize = s.FontSize > 0 ? Math.Round(s.FontSize * PointsToReferencePixels) : 56,
            TitleMode = s.TitleMode switch
            {
                "NumberAndTitle" => TitleMode.NumberAndTitle,
                "TitleOnly" => TitleMode.TitleOnly,
                _ => TitleMode.None,
            },
            TitleFontFamily = s.TitleFont,
            TitleFontSize =
                s.TitleFontSize > 0
                    ? Math.Round(s.TitleFontSize * PointsToReferencePixels)
                    : Math.Round(
                        ((s.FontSize > 0 ? s.FontSize : 30) + 2) * PointsToReferencePixels
                    ),
            RefrainStyle = RefrainStyle.Bold,
            Light = dark ? other : original,
            Dark = dark ? original : other,
        };
    }

    private static string Color(string value, string fallback)
    {
        var v = value.Trim();
        if (v.StartsWith('#') && v.Length == 7 && v[1..].All(Uri.IsHexDigit))
        {
            return v.ToUpperInvariant();
        }
        return fallback.ToUpperInvariant();
    }

    private static (int R, int G, int B) Rgb(string hex) =>
        (
            System.Convert.ToInt32(hex[1..3], 16),
            System.Convert.ToInt32(hex[3..5], 16),
            System.Convert.ToInt32(hex[5..7], 16)
        );

    internal static bool IsDark(string hex)
    {
        var (r, g, b) = Rgb(hex);
        return (0.2126 * r + 0.7152 * g + 0.0722 * b) < 128;
    }

    private static string Mix(string a, string b, double amount)
    {
        var (r1, g1, b1) = Rgb(a);
        var (r2, g2, b2) = Rgb(b);
        int M(int x, int y) => (int)Math.Round(x + (y - x) * amount);
        return $"#{M(r1, r2):X2}{M(g1, g2):X2}{M(b1, b2):X2}";
    }
}
