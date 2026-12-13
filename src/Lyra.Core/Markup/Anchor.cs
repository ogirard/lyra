namespace Lyra.Core.Markup;

/// <summary>A named jump target at a line of its slide.</summary>
public sealed record Anchor(string Name, int LineIndex);
