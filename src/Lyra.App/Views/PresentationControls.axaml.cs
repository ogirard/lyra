using Avalonia.Controls;
using Lyra.App.ViewModels;

namespace Lyra.App.Views;

/// <summary>The controls of "full screen here". The data context is the LiveViewModel.</summary>
public partial class PresentationControls : UserControl
{
    private bool _following;

    public PresentationControls() => InitializeComponent();

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        // The anchor row scrolls to the current anchor.
        if (!_following && DataContext is LiveViewModel live)
        {
            _following = true;
            FollowCurrent.Attach(AnchorScroll, live.State);
        }
    }
}
