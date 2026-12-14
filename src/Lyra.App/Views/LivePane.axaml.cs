using Avalonia.Controls;
using Lyra.App.ViewModels;

namespace Lyra.App.Views;

public partial class LivePane : UserControl
{
    public LivePane()
    {
        InitializeComponent();
        // The mouse wheel over the preview scrolls the presentation, two lines a notch.
        PreviewFrame.PointerWheelChanged += (_, e) =>
        {
            if (DataContext is LiveViewModel { IsLive: true } live && e.Delta.Y != 0)
            {
                live.State.ScrollLines(e.Delta.Y > 0 ? -2 : 2);
                e.Handled = true;
            }
        };
        Root.LayoutUpdated += (_, _) => FitJumpBox();
    }

    private bool _following;

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        // The list of slides and anchors scrolls to the current anchor.
        if (!_following && DataContext is LiveViewModel live)
        {
            _following = true;
            FollowCurrent.Attach(JumpScroll, live.State);
        }
    }

    // The box of slides and anchors takes the height that the other parts leave free, at least
    // 96 px. Inside it, the list scrolls.
    private void FitJumpBox()
    {
        var used = 0.0;
        for (var row = 0; row < 3; row++)
        {
            used += Root.RowDefinitions[row].ActualHeight;
        }
        used += ControlsPanel.DesiredSize.Height + JumpBox.Margin.Top + JumpBox.Margin.Bottom;
        var free = Math.Max(96, Math.Floor(Root.Bounds.Height - used));
        if (Math.Abs(JumpBox.MaxHeight - free) >= 1)
        {
            JumpBox.MaxHeight = free;
        }
    }
}
