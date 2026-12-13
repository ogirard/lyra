namespace Lyra.Core.Markup;

/// <summary>The parsed form of a song text.</summary>
public sealed record SongDocument(IReadOnlyList<DocLine> Lines)
{
    public IReadOnlyList<Anchor> Anchors { get; } = FindAnchors(Lines);

    public static SongDocument Parse(string? text) => MarkupParser.Parse(text);

    /// <summary>The text without tags, lines joined with a line feed.</summary>
    public string PlainText => string.Join('\n', Lines.Select(l => l.PlainText));

    /// <summary>The first line that has visible text, or an empty string.</summary>
    public string FirstLine => Lines.FirstOrDefault(l => !l.IsBlank)?.PlainText.Trim() ?? "";

    private static List<Anchor> FindAnchors(IReadOnlyList<DocLine> lines)
    {
        var anchors = new List<Anchor>();
        for (var i = 0; i < lines.Count; i++)
        {
            foreach (var run in lines[i].Runs)
            {
                if (run.AnchorName is { } name)
                {
                    anchors.Add(new Anchor(name, i));
                }
            }
        }
        return anchors;
    }
}
