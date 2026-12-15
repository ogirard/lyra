namespace Lyra.Core.Markup;

/// <summary>The parsed form of a song text: one or more slides.</summary>
public sealed record SongDocument(IReadOnlyList<Slide> Slides)
{
    public static SongDocument Parse(string? text) => MarkupParser.Parse(text);

    public IReadOnlyList<DocLine> Lines { get; } = Slides.SelectMany(s => s.Lines).ToList();

    public IReadOnlyList<Anchor> Anchors { get; } = Slides.SelectMany(s => s.Anchors).ToList();

    public string PlainText => string.Join('\n', Lines.Select(l => l.PlainText));

    public string FirstLine => Lines.FirstOrDefault(l => !l.IsBlank)?.PlainText.Trim() ?? "";

    /// <summary>The keys of all pictures of the song: the pictures in the text and the backgrounds.</summary>
    public IEnumerable<string> ImageKeys =>
        Lines
            .Where(l => l.Image is not null)
            .Select(l => l.Image!.Key)
            .Concat(Slides.Where(s => s.Background is not null).Select(s => s.Background!.Key));
}
