namespace Lyra.Core.Markup;

/// <summary>
/// A piece of one line with one style. A run with <see cref="AnchorName"/> has no text and
/// marks a jump target.
/// </summary>
public sealed record Run(string Text, RunStyle Style, int Indent = 0, string? AnchorName = null)
{
    public bool IsAnchor => AnchorName is not null;
}
