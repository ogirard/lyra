namespace Lyra.Core.Markup;

/// <summary>A part of the markup text: <see cref="Start"/> and <see cref="Length"/> in characters.</summary>
public readonly record struct MarkupSpan(int Start, int Length, MarkupSpanKind Kind)
{
    public int End => Start + Length;
}
