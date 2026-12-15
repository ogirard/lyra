namespace Lyra.Core.Markup;

/// <summary>
/// One page of a song. The first slide is the song itself and has no name. A later slide starts
/// with <c>&lt;slide name="…" /&gt;</c> and covers the slide before it on the projector. A slide can have a background picture.
/// </summary>
public sealed record Slide(
    string Name,
    IReadOnlyList<DocLine> Lines,
    SlideBackground? Background = null
)
{
    public IReadOnlyList<Anchor> Anchors { get; } =
        Lines
            .SelectMany(
                (line, index) =>
                    line.Runs.Where(r => r.IsAnchor).Select(r => new Anchor(r.AnchorName!, index))
            )
            .ToList();
}
