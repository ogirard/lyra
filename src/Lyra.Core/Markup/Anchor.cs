namespace Lyra.Core.Markup;

/// <summary>A named jump target at a line of a song.</summary>
public sealed record Anchor(string Name, int LineIndex);
