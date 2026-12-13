namespace Lyra.Core.Help;

/// <summary>One part of a help topic: a paragraph, a heading, a key row or a link.</summary>
public sealed record HelpBlock(
    HelpBlockKind Kind,
    string Text,
    string Keys = "",
    string Target = ""
);
