using Avalonia.Media;
using AvaloniaEdit.CodeCompletion;
using AvaloniaEdit.Document;
using AvaloniaEdit.Editing;
using Lyra.App.Services;
using Lyra.Core.Markup;

namespace Lyra.App.Views;

/// <summary>
/// One proposal in the completion list of the song editor. A <paramref name="defaultName"/>
/// goes into the name of an anchor or a slide, selected, so that typing replaces it.
/// </summary>
public sealed class CompletionData(
    CompletionItem item,
    Action pickImage,
    string? defaultName = null
) : ICompletionData
{
    public IImage? Image => null;
    public string Text => item.Label;
    public object Content => item.Label;
    public object Description => Loc.T(item.HelpKey);
    public double Priority => 0;

    public void Complete(
        TextArea textArea,
        ISegment completionSegment,
        EventArgs insertionRequestEventArgs
    )
    {
        var name = defaultName ?? "";
        var insert = item.Insert.Insert(item.Caret, name);
        var start = completionSegment.Offset + item.Caret;
        textArea.Document.Replace(completionSegment, insert);
        textArea.Caret.Offset = start + name.Length;
        if (name.Length > 0)
        {
            textArea.Selection = Selection.Create(textArea, start, start + name.Length);
        }
        if (item.PicksImage)
        {
            pickImage();
        }
    }
}
