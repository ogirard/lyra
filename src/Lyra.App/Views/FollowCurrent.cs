using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Lyra.App.Presentation;

namespace Lyra.App.Views;

/// <summary>
/// Keeps the current anchor or slide of a scrolling row in view. After each change of the
/// place on show, it brings the button with the class "current" into view.
/// </summary>
public static class FollowCurrent
{
    public static void Attach(ScrollViewer scroll, PresentationState state)
    {
        Button? last = null;
        var pending = false;
        void Bring()
        {
            pending = false;
            var current = scroll
                .GetVisualDescendants()
                .OfType<Button>()
                .LastOrDefault(b => b.Classes.Contains("current"));
            if (current is not null && current != last)
            {
                current.BringIntoView();
            }
            last = current;
        }
        state.PropertyChanged += (_, e) =>
        {
            if (
                !pending
                && e.PropertyName
                    is nameof(PresentationState.Offset)
                        or nameof(PresentationState.SlideIndex)
                        or nameof(PresentationState.Song)
            )
            {
                pending = true;
                Dispatcher.UIThread.Post(Bring, DispatcherPriority.Background);
            }
        };
    }
}
