namespace Lyra.Core.Markup;

/// <summary>One line of a slide: text runs, or one picture.</summary>
public sealed record DocLine(IReadOnlyList<Run> Runs, SongImage? Image = null)
{
    public static DocLine Picture(SongImage image) => new([], image);

    public string PlainText => string.Concat(Runs.Where(r => !r.IsAnchor).Select(r => r.Text));

    public bool IsBlank => Image is null && string.IsNullOrWhiteSpace(PlainText);

    /// <summary>The indent in reference pixels: the indent of the first visible run.</summary>
    public int Indent =>
        (
            Runs.FirstOrDefault(r => !r.IsAnchor && !string.IsNullOrWhiteSpace(r.Text))
            ?? Runs.FirstOrDefault(r => !r.IsAnchor)
        )?.Indent
        ?? 0;

    /// <summary>True when each visible run of the line has the style.</summary>
    public bool Has(RunStyle style)
    {
        var visible = Runs.Where(r => !r.IsAnchor && !string.IsNullOrWhiteSpace(r.Text)).ToList();
        return visible.Count > 0 && visible.All(r => r.Style.HasFlag(style));
    }
}
