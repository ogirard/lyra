namespace Lyra.Core.Markup;

/// <summary>
/// A proposal of the editor completion. <see cref="Insert"/> replaces the text from the start of
/// the completion. The caret goes to <see cref="Caret"/> inside the inserted text.
/// <see cref="PicksImage"/> asks for a picture file in place of a text.
/// </summary>
public sealed record CompletionItem(
    string Label,
    string Insert,
    int Caret,
    string HelpKey,
    bool PicksImage = false
);
