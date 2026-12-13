namespace Lyra.Core.Help;

/// <summary>One page of the help, with a stable <see cref="Id"/> for links and F1.</summary>
public sealed record HelpTopic(string Id, string Title, IReadOnlyList<HelpBlock> Blocks)
{
    /// <summary>True when the title or a block contains the text (case is ignored).</summary>
    public bool Matches(string text) =>
        text.Length == 0
        || Title.Contains(text, StringComparison.OrdinalIgnoreCase)
        || Blocks.Any(b =>
            b.Text.Contains(text, StringComparison.OrdinalIgnoreCase)
            || b.Keys.Contains(text, StringComparison.OrdinalIgnoreCase)
        );
}
