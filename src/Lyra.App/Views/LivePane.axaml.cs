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

    // The box with three anchors: three rows of 30 px, two gaps of 2 px, and 18 px for the frame.
    private const double ThreeAnchorsHeight = 112;
    private const double MinJumpHeight = 76;
    private const double MinPreviewHeight = 90;

    // The box of slides and anchors has room for three anchors. It grows up to the height that the
    // other parts leave free, at least 76 px. Inside it, the list scrolls. In a low window, the preview gets smaller first, so that
    // the buttons at the bottom stay in view.
    private void FitJumpBox()
    {
        var rows = Root.RowDefinitions;
        var box = JumpBox.IsVisible ? JumpBox.Margin.Top + JumpBox.Margin.Bottom : 0;
        var rest =
            Bounds.Height
            - Root.Margin.Top
            - Root.Margin.Bottom
            - rows[0].ActualHeight
            - rows[2].ActualHeight
            - ControlsPanel.DesiredSize.Height
            - box;
        var preview = Math.Max(
            MinPreviewHeight,
            Math.Floor(rest - PreviewFrame.Margin.Top - (JumpBox.IsVisible ? MinJumpHeight : 0))
        );
        if (Math.Abs(PreviewFrame.MaxHeight - preview) >= 1)
        {
            PreviewFrame.MaxHeight = preview;
        }
        var free = Math.Max(MinJumpHeight, Math.Floor(rest - rows[1].ActualHeight));
        if (Math.Abs(JumpBox.MaxHeight - free) >= 1)
        {
            JumpBox.MaxHeight = free;
        }
        // The slides stand above the anchors, so a slide without anchors keeps the same height.
        var slides = SlideRow.IsVisible ? SlideRow.Bounds.Height + JumpStack.Spacing : 0;
        var min = Math.Min(free, ThreeAnchorsHeight + slides);
        if (Math.Abs(JumpBox.MinHeight - min) >= 1)
        {
            JumpBox.MinHeight = min;
        }
    }
}
