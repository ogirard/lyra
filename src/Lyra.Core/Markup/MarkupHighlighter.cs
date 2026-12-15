using System.Text.RegularExpressions;

namespace Lyra.Core.Markup;

/// <summary>
/// Finds the tags and the styled parts of a song text, for the syntax colours in the editor.
/// It never fails: a tag without its end styles the text to the end.
/// </summary>
public static partial class MarkupHighlighter
{
    private static readonly Dictionary<string, MarkupSpanKind> Styles = new(
        StringComparer.OrdinalIgnoreCase
    )
    {
        ["b"] = MarkupSpanKind.Bold,
        ["i"] = MarkupSpanKind.Italic,
        ["refrain"] = MarkupSpanKind.Refrain,
        ["aside"] = MarkupSpanKind.Aside,
        ["special"] = MarkupSpanKind.Aside,
        ["note"] = MarkupSpanKind.Note,
        ["quote"] = MarkupSpanKind.Quote,
    };

    public static IReadOnlyList<MarkupSpan> Spans(string? text)
    {
        var spans = new List<MarkupSpan>();
        if (string.IsNullOrEmpty(text))
        {
            return spans;
        }
        var open = new Dictionary<string, Stack<int>>(StringComparer.OrdinalIgnoreCase);
        foreach (Match m in TagRegex().Matches(text))
        {
            var closing = m.Groups[1].Length > 0;
            var name = m.Groups[2].Value;
            spans.Add(new MarkupSpan(m.Index, m.Length, TagKind(name)));
            if (!Styles.TryGetValue(name, out var kind))
            {
                continue;
            }
            if (!closing)
            {
                if (!open.TryGetValue(name, out var stack))
                {
                    open[name] = stack = new Stack<int>();
                }
                stack.Push(m.Index + m.Length);
            }
            else if (open.TryGetValue(name, out var stack) && stack.Count > 0)
            {
                var start = stack.Pop();
                spans.Add(new MarkupSpan(start, m.Index - start, kind));
            }
        }
        foreach (var (name, stack) in open)
        {
            foreach (var start in stack)
            {
                spans.Add(new MarkupSpan(start, text.Length - start, Styles[name]));
            }
        }
        spans.RemoveAll(s => s.Length <= 0);
        spans.Sort((a, b) => a.Start.CompareTo(b.Start));
        return spans;
    }

    private static MarkupSpanKind TagKind(string name) =>
        name.ToLowerInvariant() switch
        {
            "anchor" or "jumpmark" => MarkupSpanKind.AnchorTag,
            "slide" => MarkupSpanKind.SlideTag,
            "image" => MarkupSpanKind.ImageTag,
            "background" => MarkupSpanKind.BackgroundTag,
            _ => MarkupSpanKind.Tag,
        };

    [GeneratedRegex(@"<(/?)([A-Za-z][A-Za-z0-9]*)\b[^<>]*>")]
    private static partial Regex TagRegex();
}
