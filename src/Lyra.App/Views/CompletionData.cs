using Avalonia.Media;
using AvaloniaEdit.CodeCompletion;
using AvaloniaEdit.Document;
using AvaloniaEdit.Editing;
using Lyra.App.Services;
using Lyra.Core.Markup;

namespace Lyra.App.Views;

/// <summary>One proposal in the completion list of the song editor.</summary>
public sealed class CompletionData(CompletionItem item, Action pickImage) : ICompletionData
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
        textArea.Document.Replace(completionSegment, item.Insert);
        textArea.Caret.Offset = completionSegment.Offset + item.Caret;
        if (item.PicksImage)
        {
            pickImage();
        }
    }
}
