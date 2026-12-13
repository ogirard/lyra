using System.Text;
using System.Text.RegularExpressions;

namespace Lyra.Core.Help;

/// <summary>
/// Reads the help text of one language. The format is a small part of Markdown:
/// <list type="bullet">
/// <item><c># Title {#id}</c> starts a topic.</item>
/// <item><c>## Heading</c> is a heading in a topic.</item>
/// <item><c>- text</c> is a bullet.</item>
/// <item><c>[keys] Ctrl+F :: Search</c> is a key row.</item>
/// <item><c>[link] https://… :: Text</c> is a web link, <c>[topic] id :: Text</c> a link to a topic.</item>
/// <item><c>    text</c> (four spaces) is a code line.</item>
/// <item>Other lines are paragraph text. A blank line ends a paragraph.</item>
/// </list>
/// <c>{name}</c> takes the value of the variable with that name.
/// </summary>
public static partial class HelpDocument
{
    public static IReadOnlyList<HelpTopic> Parse(
        string text,
        IReadOnlyDictionary<string, string>? variables = null
    )
    {
        var topics = new List<HelpTopic>();
        string? id = null;
        var title = "";
        var blocks = new List<HelpBlock>();
        var paragraph = new StringBuilder();

        void EndParagraph()
        {
            if (paragraph.Length > 0)
            {
                blocks.Add(new HelpBlock(HelpBlockKind.Paragraph, paragraph.ToString()));
                paragraph.Clear();
            }
        }

        void EndTopic()
        {
            EndParagraph();
            if (id is not null)
            {
                topics.Add(new HelpTopic(id, title, blocks));
            }
            blocks = [];
        }

        foreach (var raw in text.Replace("\r\n", "\n").Split('\n'))
        {
            var line = Fill(raw.TrimEnd(), variables);
            if (line.StartsWith("# ", StringComparison.Ordinal))
            {
                EndTopic();
                var match = TopicLine().Match(line);
                title = match.Success ? match.Groups["title"].Value.Trim() : line[2..].Trim();
                id = match.Success ? match.Groups["id"].Value : Slug(title);
                continue;
            }
            if (id is null)
            {
                continue;
            }
            if (line.Length == 0)
            {
                EndParagraph();
            }
            else if (line.StartsWith("## ", StringComparison.Ordinal))
            {
                EndParagraph();
                blocks.Add(new HelpBlock(HelpBlockKind.Heading, line[3..].Trim()));
            }
            else if (line.StartsWith("- ", StringComparison.Ordinal))
            {
                EndParagraph();
                blocks.Add(new HelpBlock(HelpBlockKind.Bullet, line[2..].Trim()));
            }
            else if (line.StartsWith("    ", StringComparison.Ordinal))
            {
                EndParagraph();
                blocks.Add(new HelpBlock(HelpBlockKind.Code, line[4..]));
            }
            else if (Tagged().Match(line) is { Success: true } tag)
            {
                EndParagraph();
                var left = tag.Groups["left"].Value.Trim();
                var right = tag.Groups["right"].Value.Trim();
                blocks.Add(
                    tag.Groups["tag"].Value switch
                    {
                        "keys" => new HelpBlock(HelpBlockKind.Keys, right, Keys: left),
                        "link" => new HelpBlock(HelpBlockKind.Link, right, Target: left),
                        _ => new HelpBlock(HelpBlockKind.TopicLink, right, Target: left),
                    }
                );
            }
            else
            {
                if (paragraph.Length > 0)
                {
                    paragraph.Append(' ');
                }
                paragraph.Append(line.Trim());
            }
        }
        EndTopic();
        return topics;
    }

    private static string Fill(string line, IReadOnlyDictionary<string, string>? variables) =>
        variables is null || !line.Contains('{')
            ? line
            : Variable()
                .Replace(line, m =>
                    variables.TryGetValue(m.Groups[1].Value, out var v) ? v : m.Value
                );

    private static string Slug(string title) =>
        string.Concat(title.ToLowerInvariant().Where(char.IsLetterOrDigit));

    [GeneratedRegex(@"^#\s+(?<title>.+?)\s*\{#(?<id>[a-z0-9-]+)\}\s*$")]
    private static partial Regex TopicLine();

    [GeneratedRegex(@"^\[(?<tag>keys|link|topic)\]\s+(?<left>.+?)\s+::\s+(?<right>.+)$")]
    private static partial Regex Tagged();

    [GeneratedRegex(@"\{([a-zA-Z]+)\}")]
    private static partial Regex Variable();
}
