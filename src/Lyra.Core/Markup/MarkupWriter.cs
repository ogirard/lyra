using System.Text;

namespace Lyra.Core.Markup;

/// <summary>Writes a song document as canonical Lyra markup.</summary>
public static class MarkupWriter
{
    // A tag on the stack: a style flag, or an indent (Style == None, Indent > 0).
    private readonly record struct OpenTag(RunStyle Style, int Indent);

    // The order in which tags open. A tag that comes later nests inside a tag that comes earlier.
    private static readonly RunStyle[] Order =
    [
        RunStyle.Note,
        RunStyle.Quote,
        RunStyle.Refrain,
        RunStyle.Aside,
        RunStyle.Bold,
        RunStyle.Italic,
    ];

    public static string Write(SongDocument document)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < document.Slides.Count; i++)
        {
            var slide = document.Slides[i];
            if (i > 0)
            {
                sb.Append('\n');
            }
            var head = i > 0 || slide.Name.Length > 0;
            if (head)
            {
                sb.Append(SlideTag(slide.Name));
            }
            if (slide.Background is { } background)
            {
                if (head)
                {
                    sb.Append('\n');
                }
                sb.Append(background.Tag);
                head = true;
            }
            if (head && slide.Lines.Count > 0)
            {
                sb.Append('\n');
            }
            WriteLines(sb, slide.Lines);
        }
        return sb.ToString();
    }

    private static void WriteLines(StringBuilder sb, IReadOnlyList<DocLine> lines)
    {
        var stack = new List<OpenTag>();

        bool Wanted(OpenTag tag, RunStyle style, int indent) =>
            tag.Style == RunStyle.None ? tag.Indent == indent : style.HasFlag(tag.Style);

        void CloseUnwanted(RunStyle style, int indent)
        {
            var firstUnwanted = stack.FindIndex(t => !Wanted(t, style, indent));
            if (firstUnwanted >= 0)
            {
                for (var k = stack.Count - 1; k >= firstUnwanted; k--)
                {
                    sb.Append(CloseTag(stack[k]));
                }
                stack.RemoveRange(firstUnwanted, stack.Count - firstUnwanted);
            }
        }

        // The next run with text after line li, so that tags close before the line break.
        Run? NextTextRun(int li)
        {
            for (var k = li + 1; k < lines.Count; k++)
            {
                var run = lines[k]
                    .Runs.FirstOrDefault(r => !r.IsAnchor && !string.IsNullOrWhiteSpace(r.Text));
                if (run is not null)
                {
                    return run;
                }
            }
            return null;
        }

        void MoveTo(RunStyle style, int indent)
        {
            CloseUnwanted(style, indent);

            if (indent > 0 && !stack.Any(t => t.Style == RunStyle.None))
            {
                // The indent is the outer tag. Reopen all style tags inside it.
                for (var k = stack.Count - 1; k >= 0; k--)
                {
                    sb.Append(CloseTag(stack[k]));
                }
                stack.Clear();
                var tag = new OpenTag(RunStyle.None, indent);
                sb.Append(OpenTagText(tag));
                stack.Add(tag);
            }

            foreach (var flag in Order)
            {
                if (style.HasFlag(flag) && !stack.Any(t => t.Style == flag))
                {
                    var tag = new OpenTag(flag, 0);
                    sb.Append(OpenTagText(tag));
                    stack.Add(tag);
                }
            }
        }

        for (var li = 0; li < lines.Count; li++)
        {
            if (li > 0)
            {
                var next = NextTextRun(li - 1);
                CloseUnwanted(next?.Style ?? RunStyle.None, next?.Indent ?? 0);
                sb.Append('\n');
            }
            if (lines[li].Image is { } image)
            {
                sb.Append(image.Tag);
                continue;
            }
            foreach (var run in lines[li].Runs)
            {
                if (run.AnchorName is { } name)
                {
                    sb.Append("<anchor name=\"").Append(Quote(name)).Append("\" />");
                    continue;
                }
                if (run.Text.Length == 0)
                {
                    continue;
                }
                // Whitespace keeps the open tags: its style is not visible.
                if (!string.IsNullOrWhiteSpace(run.Text))
                {
                    MoveTo(run.Style, run.Indent);
                }
                sb.Append(run.Text);
            }
        }

        MoveTo(RunStyle.None, 0);
    }

    /// <summary>Parses and writes the text again: repairs tags and converts Lyra 2 tags.</summary>
    public static string Normalize(string? text) => Write(MarkupParser.Parse(text));

    private static string SlideTag(string name) =>
        name.Length == 0 ? "<slide />" : $"<slide name=\"{Quote(name)}\" />";

    private static string Quote(string value) => value.Replace('"', '\'');

    private static string OpenTagText(OpenTag tag) =>
        tag.Style switch
        {
            RunStyle.None => $"<indent n=\"{tag.Indent}\">",
            RunStyle.Note => "<note>",
            RunStyle.Quote => "<quote>",
            RunStyle.Refrain => "<refrain>",
            RunStyle.Aside => "<aside>",
            RunStyle.Bold => "<b>",
            RunStyle.Italic => "<i>",
            _ => "",
        };

    private static string CloseTag(OpenTag tag) =>
        tag.Style switch
        {
            RunStyle.None => "</indent>",
            RunStyle.Note => "</note>",
            RunStyle.Quote => "</quote>",
            RunStyle.Refrain => "</refrain>",
            RunStyle.Aside => "</aside>",
            RunStyle.Bold => "</b>",
            RunStyle.Italic => "</i>",
            _ => "",
        };
}
