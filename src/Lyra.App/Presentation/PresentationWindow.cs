using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Platform;
using Avalonia.Threading;
using Lyra.App.Services;

namespace Lyra.App.Presentation;

/// <summary>
/// The window on the projector. It has no frame, no cursor and no controls. All keys go to the
/// main window, except when this window has the focus. In the mode "full screen here" it fills the
/// screen of the main window and shows controls on a mouse move.
/// </summary>
public sealed class PresentationWindow : Window
{
    private static readonly TimeSpan ControlsTime = TimeSpan.FromSeconds(2.5);

    private readonly PresentationState _state;
    private readonly SongCanvas _canvas;
    private Control? _controls;
    private Func<KeyEventArgs, bool>? _keys;
    private DispatcherTimer? _hideTimer;

    public PresentationWindow(PresentationState state)
    {
        _state = state;
        Title = "Lyra";
        ShowInTaskbar = false;
        CanResize = true;
        Background = Avalonia.Media.Brushes.Black;
        var canvas = new SongCanvas();
        _canvas = canvas;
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

    /// <summary>Fills the screen of the main window. The controls show on a mouse move.</summary>
    public void ShowHere(Screen screen, Control controls, Func<KeyEventArgs, bool>? keys)
    {
        _keys = keys;
        _controls = controls;
        controls.Opacity = 0;
        controls.IsHitTestVisible = false;
        controls.Transitions =
        [
            new Avalonia.Animation.DoubleTransition
            {
                Property = OpacityProperty,
                Duration = TimeSpan.FromMilliseconds(150),
            },
        ];
        Content = new Panel { Children = { _canvas, controls } };
        WindowDecorations = WindowDecorations.None;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Position = screen.Bounds.Position;
        Width = screen.Bounds.Width / screen.Scaling;
        Height = screen.Bounds.Height / screen.Scaling;
        ShowInTaskbar = true;
        Cursor = new Cursor(StandardCursorType.None);
        _hideTimer = new DispatcherTimer { Interval = ControlsTime };
        _hideTimer.Tick += (_, _) => HideControls();
        PointerMoved += (_, _) => ShowControls();
        PointerPressed += (_, _) => ShowControls();
        PointerWheelChanged += (_, e) =>
        {
            _state.ScrollLines(e.Delta.Y > 0 ? -2 : 2);
            e.Handled = true;
        };
        Deactivated += (_, _) => KeyHints.Instance.Hide();
        Show();
        WindowState = WindowState.FullScreen;
        Activate();
        ShowControls();
    }

    private void ShowControls()
    {
        if (_controls is null || _hideTimer is null)
        {
            return;
        }
        _controls.Opacity = 1;
        _controls.IsHitTestVisible = true;
        Cursor = Cursor.Default;
        _hideTimer.Stop();
        _hideTimer.Start();
    }

    private void HideControls()
    {
        _hideTimer?.Stop();
        if (_controls is null || _controls.IsPointerOver)
        {
            // The pointer rests on the controls: keep them.
            _hideTimer?.Start();
            return;
        }
        _controls.Opacity = 0;
        _controls.IsHitTestVisible = false;
        Cursor = new Cursor(StandardCursorType.None);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key is Key.LeftAlt or Key.RightAlt)
        {
            KeyHints.Instance.AltDown(e.KeyModifiers.HasFlag(KeyModifiers.Control));
            return;
        }
        KeyHints.Instance.Hide();
        if (e.Key is Key.Escape or Key.F5)
        {
            Close();
            e.Handled = true;
            return;
        }
        if (_keys?.Invoke(e) == true)
        {
            e.Handled = true;
            return;
        }
        base.OnKeyDown(e);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (e.Key is Key.LeftAlt or Key.RightAlt)
        {
            KeyHints.Instance.Hide();
        }
        base.OnKeyUp(e);
    }
}
