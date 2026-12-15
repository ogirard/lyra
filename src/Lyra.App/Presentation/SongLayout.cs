using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.TextFormatting;
using Avalonia.Utilities;
using Lyra.Core.Markup;
using Lyra.Core.Model;

namespace Lyra.App.Presentation;

/// <summary>One laid-out line of a slide, in reference pixels. A picture line has a <see cref="Picture"/>.</summary>
public sealed record LaidOutLine(
    DocLine Source,
    TextLayout? Layout,
    double Top,
    double Height,
    double Left,
    bool Refrain,
    Bitmap? Picture = null,
    Rect PictureRect = default
);

/// <summary>A block behind some lines, in reference pixels from the top of the text: a note or quote panel, or a refrain bar.</summary>
public sealed record LaidOutBlock(RunStyle Kind, double Top, double Height);

/// <summary>
/// The layout of one slide of a song on a virtual canvas of <see cref="Theme.ReferenceHeight"/>
/// pixels height. The projector and all previews draw this layout, scaled to their size.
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
    public IReadOnlyList<LaidOutBlock> Blocks { get; init; } = [];
    public SlideBackground? Background { get; init; }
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
        (Guid, DateTimeOffset, string, int, Theme, ColorMode, double),
        SongLayout
    > Cache = new();

    public static SongLayout Layout(
        Song song,
        int slide,
        Theme theme,
        ColorMode mode,
        double aspect
    )
    {
        aspect = Math.Clamp(aspect, 1.0, 3.0);
        var key = (song.Id, song.Modified, song.Text, slide, theme, mode, Math.Round(aspect, 3));
        lock (Cache)
        {
            if (Cache.TryGetValue(key, out var cached) && cached is not null)
            {
                return cached;
            }
        }
        var layout = Build(song, slide, theme, mode, aspect);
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

    /// <summary>The fonts that the EXE holds, so they look the same on each PC.</summary>
    public static IReadOnlyList<string> EmbeddedFonts { get; } = ["Inter", BuiltInThemes.SerifFont];

    public static FontFamily FontOf(string name) =>
        name switch
        {
            _ when string.IsNullOrWhiteSpace(name) => new("fonts:Inter#Inter, $Default"),
            BuiltInThemes.SerifFont => new(
                $"avares://Lyra/Assets/Fonts#{name}, fonts:Inter#Inter, $Default"
            ),
            _ => new(name + ", fonts:Inter#Inter, $Default"),
        };

    private static SongLayout Build(
        Song song,
        int slideIndex,
        Theme theme,
        ColorMode mode,
        double aspect
    )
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
        var slides = SongDocument.Parse(song.Text).Slides;
        var slide =
            slides.Count > 0
                ? slides[Math.Clamp(slideIndex, 0, slides.Count - 1)]
                : new Slide("", []);
        var lines = new List<LaidOutLine>();
        var anchors = new List<(Anchor, double)>();
        var y = 0.0;
        var refrainInset = theme.RefrainStyle is RefrainStyle.AccentBar or RefrainStyle.BoldAndBar
            ? size0 * 0.6
            : 0;
        var panelInset = size0 * 0.7;
        var panelPad = size0 * 0.32;
        var panels = BlockStyles(slide.Lines, RunStyle.Note | RunStyle.Quote);
        var refrains = BlockStyles(slide.Lines, RunStyle.Refrain);
        var blocks = new List<LaidOutBlock>();
        var panelTop = 0.0;
        var refrainTop = 0.0;

        for (var i = 0; i < slide.Lines.Count; i++)
        {
            var line = slide.Lines[i];
            var panel = panels[i];
            var panelStarts = panel != RunStyle.None && (i == 0 || panels[i - 1] != panel);
            var panelEnds =
                panel != RunStyle.None && (i == slide.Lines.Count - 1 || panels[i + 1] != panel);
            if (panelStarts)
            {
                // A gap before the panel, then the inner space above its first line.
                y += i > 0 && !slide.Lines[i - 1].IsBlank ? panelPad : 0;
                panelTop = y;
                y += panelPad;
            }
            if (refrains[i] != RunStyle.None && (i == 0 || refrains[i - 1] == RunStyle.None))
            {
                refrainTop = y;
            }
            foreach (var a in slide.Anchors.Where(a => a.LineIndex == i))
            {
                anchors.Add((a, panelStarts ? panelTop : y));
            }
            LayOut(line, panel);
            if (
                refrains[i] != RunStyle.None
                && (i == slide.Lines.Count - 1 || refrains[i + 1] == RunStyle.None)
            )
            {
                blocks.Add(new LaidOutBlock(RunStyle.Refrain, refrainTop, y - refrainTop));
            }
            if (panelEnds)
            {
                y += panelPad;
                blocks.Add(new LaidOutBlock(panel, panelTop, y - panelTop));
                y += i < slide.Lines.Count - 1 && !slide.Lines[i + 1].IsBlank ? panelPad : 0;
            }
        }

        void LayOut(DocLine line, RunStyle panel)
        {
            if (line.Image is { } image)
            {
                var picture = PictureLine(line, image, textArea, lineStep, y);
                lines.Add(picture);
                y += picture.Height;
                return;
            }
            if (line.IsBlank)
            {
                lines.Add(new LaidOutLine(line, null, y, lineStep * 0.6, 0, false));
                y += lineStep * 0.6;
                return;
            }
            var refrain = line.Has(RunStyle.Refrain);
            var aside = line.Has(RunStyle.Aside);
            var inset = panel != RunStyle.None ? panelInset : 0;
            var indent = line.Indent * (size0 / 40.0) + (refrain ? refrainInset : 0) + inset;
            var maxWidth = Math.Max(size0 * 4, textArea.Width - indent - inset);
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
            Blocks = blocks,
            Background = slide.Background,
            Title = title,
            Number = number,
        };
    }

    // The block style of each line. A blank line between two lines of one block belongs to it.
    private static RunStyle[] BlockStyles(IReadOnlyList<DocLine> lines, RunStyle styles)
    {
        var result = new RunStyle[lines.Count];
        for (var i = 0; i < lines.Count; i++)
        {
            result[i] = Enum.GetValues<RunStyle>()
                .FirstOrDefault(s => s != RunStyle.None && styles.HasFlag(s) && lines[i].Has(s));
        }
        for (var i = 1; i < lines.Count - 1; i++)
        {
            if (!lines[i].IsBlank)
            {
                continue;
            }
            var next = i + 1;
            while (next < lines.Count - 1 && lines[next].IsBlank)
            {
                next++;
            }
            var before = result[i - 1];
            if (before != RunStyle.None && result[next] == before)
            {
                result[i] = before;
            }
        }
        return result;
    }

    // A picture keeps its aspect ratio and is never wider than the text area or higher than it.
    private static LaidOutLine PictureLine(
        DocLine line,
        SongImage image,
        Rect textArea,
        double lineStep,
        double top
    )
    {
        var gap = lineStep * 0.25;
        var bitmap = Pictures.Get(image.Key);
        var size = bitmap?.Size ?? new Size(16, 9);
        var width = Math.Min(
            textArea.Width,
            image.WidthIsPercent ? textArea.Width * image.Width / 100 : image.Width
        );
        var height = width * size.Height / size.Width;
        if (height > textArea.Height - 2 * gap)
        {
            height = textArea.Height - 2 * gap;
            width = height * size.Width / size.Height;
        }
        var left = image.Align switch
        {
            ImageAlign.Left => 0,
            ImageAlign.Right => textArea.Width - width,
            _ => (textArea.Width - width) / 2,
        };
        return new LaidOutLine(
            line,
            null,
            top,
            height + 2 * gap,
            0,
            false,
            bitmap,
            new Rect(left, gap, width, height)
        );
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
            var italic =
                run.Style.HasFlag(RunStyle.Italic) || aside || run.Style.HasFlag(RunStyle.Quote);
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
