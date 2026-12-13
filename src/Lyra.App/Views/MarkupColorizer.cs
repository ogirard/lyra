using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
using AvaloniaEdit.Document;
using AvaloniaEdit.Rendering;
using Lyra.Core.Markup;

namespace Lyra.App.Views;

/// <summary>
/// Colours the song markup in the editor: tags quiet, anchors warm, and the styled text bold,
/// italic or quiet as on the projector. The spans come from <see cref="MarkupHighlighter"/>.
/// </summary>
public sealed class MarkupColorizer : DocumentColorizingTransformer
{
    private IReadOnlyList<MarkupSpan> _spans = [];

    public ThemeVariant? Theme { get; set; }

    /// <summary>Reads the spans again after a change of the text.</summary>
    public void Update(TextDocument document) => _spans = MarkupHighlighter.Spans(document.Text);

    protected override void ColorizeLine(DocumentLine line)
    {
        var tag = Brush("Lyra.TextQuiet");
        var anchor = Brush("Lyra.WarmBase");
        var aside = Brush("Lyra.TextQuiet");
        var refrain = Brush("Lyra.AccentStrong");
        foreach (var span in _spans)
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
