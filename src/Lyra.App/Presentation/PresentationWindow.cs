using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Platform;

namespace Lyra.App.Presentation;

/// <summary>
/// The window on the projector. It has no frame, no cursor and no controls. All keys go to the
/// main window, except when this window has the focus.
/// </summary>
public sealed class PresentationWindow : Window
{
    private readonly PresentationState _state;

    public PresentationWindow(PresentationState state)
    {
        _state = state;
        Title = "Lyra";
        ShowInTaskbar = false;
        CanResize = true;
        Background = Avalonia.Media.Brushes.Black;
        var canvas = new SongCanvas();
        canvas.Bind(
            SongCanvas.SongProperty,
            new Binding(nameof(PresentationState.Song)) { Source = state }
        );
        canvas.Bind(
            SongCanvas.SongThemeProperty,
            new Binding(nameof(PresentationState.Theme)) { Source = state }
        );
        canvas.Bind(
            SongCanvas.ModeProperty,
            new Binding(nameof(PresentationState.Mode)) { Source = state }
        );
        canvas.Bind(
            SongCanvas.OffsetProperty,
            new Binding(nameof(PresentationState.Offset)) { Source = state }
        );
        canvas.Bind(
            SongCanvas.TextOpacityProperty,
            new Binding(nameof(PresentationState.TextOpacity)) { Source = state }
        );
        canvas.Bind(
            SongCanvas.SplashNumberProperty,
            new Binding(nameof(PresentationState.SplashNumber)) { Source = state }
        );
        state.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(PresentationState.Theme) or nameof(PresentationState.Song))
            {
                canvas.ImagePath = state.Theme is { } t
                    ? state.ImageResolver?.Invoke(t.BackgroundImage)
                    : null;
            }
        };
        Content = canvas;
    }

    public void ShowOn(Screen screen)
    {
        WindowDecorations = WindowDecorations.None;
        Topmost = true;
        Cursor = new Cursor(StandardCursorType.None);
        WindowStartupLocation = WindowStartupLocation.Manual;
        Position = screen.Bounds.Position;
        Width = screen.Bounds.Width / screen.Scaling;
        Height = screen.Bounds.Height / screen.Scaling;
        ShowActivated = false;
        Show();
        WindowState = WindowState.FullScreen;
    }

    public void ShowWindowed()
    {
        Width = 960;
        Height = 540;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ShowActivated = false;
        SizeChanged += (_, e) =>
        {
            if (e.NewSize.Height > 0)
            {
                _state.Aspect = e.NewSize.Width / e.NewSize.Height;
            }
        };
        Show();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
            e.Handled = true;
            return;
        }
        base.OnKeyDown(e);
    }
}
