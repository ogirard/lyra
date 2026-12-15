using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
using AvaloniaEdit.Document;
using AvaloniaEdit.Rendering;
using Lyra.Core.Markup;

namespace Lyra.App.Views;

/// <summary>
/// Colours the song markup in the editor: tags quiet, anchors warm, slides, pictures, backgrounds and notes in the
/// accent colour, and the styled text bold, italic or quiet as on the projector. The spans come from <see cref="MarkupHighlighter"/>.
/// </summary>
public sealed class MarkupColorizer : DocumentColorizingTransformer
{
    public ThemeVariant? Theme { get; set; }

    public IReadOnlyList<MarkupSpan> Spans { get; private set; } = [];

    /// <summary>Reads the spans again after a change of the text.</summary>
    public void Update(TextDocument document) => Spans = MarkupHighlighter.Spans(document.Text);

    protected override void ColorizeLine(DocumentLine line)
    {
        var tag = Brush("Lyra.TextQuiet");
        var anchor = Brush("Lyra.WarmBase");
        var aside = Brush("Lyra.TextQuiet");
        var refrain = Brush("Lyra.AccentStrong");
        var image = Brush("Lyra.AccentBase");
        foreach (var span in Spans)
        {
            var start = Math.Max(span.Start, line.Offset);
            var end = Math.Min(span.End, line.EndOffset);
            if (start >= end)
            {
                continue;
            }
            ChangeLinePart(start, end, element =>
            {
                var props = element.TextRunProperties;
                var face = props.Typeface;
                switch (span.Kind)
                {
                    case MarkupSpanKind.Tag:
                        props.SetForegroundBrush(tag);
                        break;
                    case MarkupSpanKind.AnchorTag:
                        props.SetForegroundBrush(anchor);
                        props.SetTypeface(
                            new Typeface(face.FontFamily, face.Style, FontWeight.SemiBold)
                        );
                        break;
                    case MarkupSpanKind.SlideTag:
                        props.SetForegroundBrush(refrain);
                        props.SetTypeface(
                            new Typeface(face.FontFamily, face.Style, FontWeight.Bold)
                        );
                        break;
                    case MarkupSpanKind.ImageTag:
                    case MarkupSpanKind.BackgroundTag:
                    case MarkupSpanKind.Note:
                        props.SetForegroundBrush(image);
                        break;
                    case MarkupSpanKind.Quote:
                        props.SetTypeface(
                            new Typeface(face.FontFamily, FontStyle.Italic, face.Weight)
                        );
                        break;
                    case MarkupSpanKind.Bold:
                        props.SetTypeface(
                            new Typeface(face.FontFamily, face.Style, FontWeight.Bold)
                        );
                        break;
                    case MarkupSpanKind.Italic:
                        props.SetTypeface(
                            new Typeface(face.FontFamily, FontStyle.Italic, face.Weight)
                        );
                        break;
                    case MarkupSpanKind.Refrain:
                        props.SetForegroundBrush(refrain);
                        break;
                    case MarkupSpanKind.Aside:
                        props.SetForegroundBrush(aside);
                        props.SetTypeface(
                            new Typeface(face.FontFamily, FontStyle.Italic, face.Weight)
                        );
                        break;
                }
            });
        }
    }

    private IBrush Brush(string key) =>
        Application.Current?.TryGetResource(key, Theme, out var value) == true
        && value is IBrush brush
            ? brush
            : Brushes.Gray;
}
