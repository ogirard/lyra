using System.Text.RegularExpressions;

namespace Lyra.Core.Markup;

/// <summary>What the editor proposes at the caret: the tags after "&lt;", the values of a picture or background attribute.</summary>
public static partial class MarkupCompletion
{
    private static readonly CompletionItem[] Tags =
    [
        Tag("refrain", "<refrain>|</refrain>", "editor.tool.refrainTip"),
        Tag("aside", "<aside>|</aside>", "editor.tool.asideTip"),
        Tag("anchor", "<anchor name=\"|\" />", "editor.tool.anchorTip"),
        Tag("slide", "<slide name=\"|\" />", "editor.tool.slideTip"),
        new("image", "", 0, "editor.tool.imageTip", PicksImage: true),
        Tag("note", "<note>|</note>", "editor.tool.noteTip"),
        Tag("quote", "<quote>|</quote>", "editor.tool.quoteTip"),
        Tag("b", "<b>|</b>", "editor.tool.bold"),
        Tag("i", "<i>|</i>", "editor.tool.italic"),
        Tag("indent", "<indent n=\"1\">|</indent>", "editor.tool.indent"),
    ];

    private static readonly Dictionary<string, string[]> Values = new()
    {
        ["align"] = ["left", "center", "right"],
        ["width"] = ["100%", "75%", "50%", "25%"],
        ["dim"] = ["40", "60", "80"],
    };

    /// <summary>The start of the text to replace and the proposals, or no proposal.</summary>
    public static (int Start, IReadOnlyList<CompletionItem> Items) At(string text, int caret)
    {
        if (caret < 1 || caret > text.Length)
        {
            return (caret, []);
        }
        if (text[caret - 1] == '<')
        {
            return (caret - 1, Tags);
        }
        var match = ImageAttribute().Match(text[..caret]);
        if (match.Success)
        {
            var name = match.Groups[1].Value;
            return (
                caret,
                Values[name]
                    .Select(v => new CompletionItem(v, v, v.Length, $"editor.{name}"))
                    .ToList()
            );
        }
        return (caret, []);
    }

    private static CompletionItem Tag(string label, string snippet, string helpKey) =>
        new(label, snippet.Replace("|", ""), snippet.IndexOf('|'), helpKey);

    [GeneratedRegex(@"<(?:image|background)\b[^<>]*\b(align|width|dim)=""$")]
    private static partial Regex ImageAttribute();
}
