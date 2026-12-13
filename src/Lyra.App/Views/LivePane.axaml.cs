using Avalonia.Controls;
using Avalonia.Input;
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
    }
}
