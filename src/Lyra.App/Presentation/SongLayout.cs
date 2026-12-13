using Avalonia;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Avalonia.Utilities;
using Lyra.Core.Markup;
using Lyra.Core.Model;

namespace Lyra.App.Presentation;

/// <summary>One laid-out line of a song, in reference pixels.</summary>
public sealed record LaidOutLine(
    DocLine Source,
    TextLayout? Layout,
    double Top,
    double Height,
    double Left,
    bool Refrain
);

/// <summary>
/// The layout of one song on a virtual canvas of <see cref="Theme.ReferenceHeight"/> pixels height.
/// The projector, the live preview and the editor preview all draw this layout, scaled to their size.
/// </summary>
public sealed class SongLayout
{
    public required double Width { get; init; }
    public double Height => Theme.ReferenceHeight;
    public required Rect TitleBand { get; init; }
    public required Rect TextArea { get; init; }
    public required IReadOnlyList<LaidOutLine> Lines { get; init; }
    public required IReadOnlyList<(Anchor Anchor, double Top)> Anchors { get; init; }
    public required double ContentHeight { get; init; }
    public required double LineStep { get; init; }
    public TextLayout? Title { get; init; }
    public TextLayout? Number { get; init; }

    /// <summary>The largest scroll offset: the last lines can move up to the top of the text area.</summary>
    public double MaxOffset => Math.Max(0, ContentHeight - LineStep * 2);

    /// <summary>The offset that shows the end of the text at the bottom of the text area.</summary>
    public double EndOffset => Math.Clamp(ContentHeight - TextArea.Height, 0, MaxOffset);

    public double PageStep => Math.Max(LineStep, TextArea.Height * 0.8);
}

public static class SongLayoutEngine
{
    private const double SideMargin = 0.07;
    private const double TopPadding = 54;
    private const double BottomPadding = 40;

    private static readonly Dictionary<
        (Guid, DateTimeOffset, Theme, ColorMode, double),
        SongLayout
    > Cache = new();

    public static SongLayout Layout(Song song, Theme theme, ColorMode mode, double aspect)
    {
        aspect = Math.Clamp(aspect, 1.0, 3.0);
        var key = (song.Id, song.Modified, theme, mode, Math.Round(aspect, 3));
        lock (Cache)
        {
            if (Cache.TryGetValue(key, out var cached) && cached is not null)
            {
                return cached;
            }
        }
        var layout = Build(song, theme, mode, aspect);
        lock (Cache)
        {
            if (Cache.Count > 64)
            {
                Cache.Clear();
            }
            Cache[key] = layout;
        }
        return layout;
    }

    public static FontFamily FontOf(string name) =>
        string.IsNullOrWhiteSpace(name)
            ? new FontFamily("fonts:Inter#Inter, $Default")
            : new FontFamily(name + ", fonts:Inter#Inter, $Default");

    private static SongLayout Build(Song song, Theme theme, ColorMode mode, double aspect)
    {
        var colors = theme.Colors(mode);
        var width = Theme.ReferenceHeight * aspect;
        var side = width * SideMargin;

        TextLayout? title = null;
        TextLayout? number = null;
        var titleBand = new Rect(0, 0, width, 0);
        if (theme.TitleMode != TitleMode.None)
        {
            var titleFont = FontOf(
                string.IsNullOrWhiteSpace(theme.TitleFontFamily)
                    ? theme.FontFamily
                    : theme.TitleFontFamily
            );
            var titleBrush = Brush(colors.TitleText);
            var size = theme.TitleFontSize;
            var bandHeight = size * 2.1;
            double numberWidth = 0;
            if (theme.TitleMode == TitleMode.NumberAndTitle)
            {
                number = Simple(
                    song.Number.ToString(),
                    new Typeface(titleFont, FontStyle.Normal, FontWeight.SemiBold),
                    size,
                    titleBrush,
                    double.PositiveInfinity
                );
                numberWidth = number.Width + size;
            }
            title = Simple(
                song.Title,
                new Typeface(titleFont, FontStyle.Normal, FontWeight.Medium),
                size,
                titleBrush,
                width - 2 * side - numberWidth,
                TextTrimming.CharacterEllipsis
            );
            titleBand = new Rect(0, 0, width, bandHeight);
        }

        var textTop = titleBand.Height + TopPadding;
        var textArea = new Rect(
            side,
            textTop,
            width - 2 * side,
            Theme.ReferenceHeight - textTop - BottomPadding
        );

        var family = FontOf(theme.FontFamily);
        var size0 = theme.FontSize;
        var lineStep = size0 * theme.LineHeight;
        var doc = SongDocument.Parse(song.Text);
        var lines = new List<LaidOutLine>();
        var anchors = new List<(Anchor, double)>();
        var y = 0.0;
        var refrainInset = theme.RefrainStyle is RefrainStyle.AccentBar or RefrainStyle.BoldAndBar
            ? size0 * 0.6
            : 0;

        for (var i = 0; i < doc.Lines.Count; i++)
        {
            var line = doc.Lines[i];
            foreach (var a in doc.Anchors.Where(a => a.LineIndex == i))
            {
                anchors.Add((a, y));
            }
            if (line.IsBlank)
            {
                lines.Add(new LaidOutLine(line, null, y, lineStep * 0.6, 0, false));
                y += lineStep * 0.6;
                continue;
            }
            var refrain = line.Has(RunStyle.Refrain);
            var aside = line.Has(RunStyle.Aside);
            var indent = line.Indent * (size0 / 40.0) + (refrain ? refrainInset : 0);
            var maxWidth = Math.Max(size0 * 4, textArea.Width - indent);
            var layout = BuildLine(line, theme, colors, family, size0, maxWidth);
            var height = Math.Max(layout.Height, aside ? lineStep * theme.AsideScale : lineStep);
            lines.Add(new LaidOutLine(line, layout, y, height, indent, refrain));
            y += height;
        }

        return new SongLayout
        {
            Width = width,
            TitleBand = titleBand,
            TextArea = textArea,
            Lines = lines,
            Anchors = anchors,
            ContentHeight = y,
            LineStep = lineStep,
            Title = title,
            Number = number,
        };
    }

    private static TextLayout BuildLine(
        DocLine line,
        Theme theme,
        ThemeColors colors,
        FontFamily family,
        double size,
        double maxWidth
    )
    {
        var text = new System.Text.StringBuilder();
        var spans = new List<ValueSpan<TextRunProperties>>();
        var refrainBold = theme.RefrainStyle is RefrainStyle.Bold or RefrainStyle.BoldAndBar;
        foreach (var run in line.Runs.Where(r => !r.IsAnchor && r.Text.Length > 0))
        {
            var aside = run.Style.HasFlag(RunStyle.Aside);
            var bold =
                run.Style.HasFlag(RunStyle.Bold)
                || (run.Style.HasFlag(RunStyle.Refrain) && refrainBold && !aside);
            var italic = run.Style.HasFlag(RunStyle.Italic) || aside;
            var typeface = new Typeface(
                family,
                italic ? FontStyle.Italic : FontStyle.Normal,
                bold ? FontWeight.Bold : FontWeight.Normal
            );
            var runSize = aside ? size * theme.AsideScale : size;
            var brush = Brush(aside ? colors.Aside : colors.Text);
            spans.Add(
                new ValueSpan<TextRunProperties>(
                    text.Length,
                    run.Text.Length,
                    new GenericTextRunProperties(typeface, runSize, foregroundBrush: brush)
                )
            );
            text.Append(run.Text);
        }
        var baseTypeface = new Typeface(family);
        return new TextLayout(
            text.ToString(),
            baseTypeface,
            size,
            Brush(colors.Text),
            theme.CenterText ? TextAlignment.Center : TextAlignment.Left,
            TextWrapping.Wrap,
            TextTrimming.None,
            null,
            FlowDirection.LeftToRight,
            maxWidth,
            double.PositiveInfinity,
            size * theme.LineHeight,
            0,
            0,
            null,
            spans
        );
    }

    private static TextLayout Simple(
        string text,
        Typeface typeface,
        double size,
        IBrush brush,
        double maxWidth,
        TextTrimming? trimming = null
    ) =>
        new(
            text,
            typeface,
            size,
            brush,
            TextAlignment.Left,
            TextWrapping.NoWrap,
            trimming ?? TextTrimming.None,
            null,
            FlowDirection.LeftToRight,
            Math.Max(1, maxWidth),
            double.PositiveInfinity,
            0,
            0,
            1,
            null,
            null
        );

    public static IBrush Brush(string hex) =>
        Color.TryParse(hex, out var c) ? new SolidColorBrush(c) : Brushes.Gray;
}
