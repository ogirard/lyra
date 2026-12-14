using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Platform;
using Avalonia.Threading;
using Lyra.App.Services;
using Lyra.Core.Model;

namespace Lyra.App.Presentation;

/// <summary>
/// The window on the projector. On a projector screen it has no frame, no cursor and no controls.
/// All keys go to the main window, except when this window has the focus. In the mode "full screen
/// here", and as a normal window on a PC with one screen, it shows controls on a mouse move.
/// </summary>
public sealed class PresentationWindow : Window
{
    private static readonly TimeSpan ControlsTime = TimeSpan.FromSeconds(2.5);

    private readonly PresentationState _state;
    private readonly SongCanvas _canvas;
    private Control? _controls;
    private Panel? _overlay;
    private Button? _showButton;
    private Func<KeyEventArgs, bool>? _keys;
    private DispatcherTimer? _hideTimer;
    private bool _windowed;

    public PresentationWindow(PresentationState state)
    {
        _state = state;
        Title = "Lyra";
        ShowInTaskbar = false;
        CanResize = true;
        Background = Avalonia.Media.Brushes.Black;
        var canvas = SongCanvas.For(state);
        _canvas = canvas;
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

    /// <summary>A normal window on the one screen of the PC, with the controls of "full screen here".</summary>
    /// <param name="placement">The last position and size (see <see cref="WindowPlacement"/>), or empty.</param>
    public void ShowWindowed(Control? controls, Func<KeyEventArgs, bool>? keys, string placement)
    {
        _windowed = true;
        _keys = keys;
        if (controls is not null)
        {
            AddControls(controls);
            WatchPointer();
        }
        Width = 1280;
        Height = 720;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        WindowPlacement.Restore(this, placement);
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
        AddControls(controls);
        ShowHereWindow(screen);
    }

    /// <summary>
    /// Puts the controls and the song number over the song. Both show on a mouse move and hide
    /// together. A permanent number or title is a setting of the theme, not of this overlay.
    /// The controls stay clickable while they fade out, so that one click always acts.
    /// The screenshot tool calls this too.
    /// </summary>
    public void AddControls(Control controls)
    {
        _controls = controls;
        // The song number and title at the top left, with the controls, on the same glass.
        var number = new TextBlock { Classes = { "number" }, FontSize = 18 };
        number.Bind(
            TextBlock.TextProperty,
            new Binding("Song.Number") { Source = _state, StringFormat = "{0}" }
        );
        var title = new TextBlock
        {
            FontSize = 18,
            FontWeight = Avalonia.Media.FontWeight.SemiBold,
            MaxWidth = 720,
            TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
        };
        title.Bind(TextBlock.TextProperty, new Binding("Song.Title") { Source = _state });
        var mark = new Panel
        {
            Margin = new Thickness(24, 20),
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top,
            Opacity = _state.TextOpacity,
            IsHitTestVisible = false,
            Children =
            {
                new BackdropBlur { State = _state, CornerRadius = new CornerRadius(14) },
                new Border
                {
                    Classes = { "overlayBar" },
                    CornerRadius = new CornerRadius(14),
                    Padding = new Thickness(16, 9),
                    Child = new StackPanel
                    {
                        Orientation = Avalonia.Layout.Orientation.Horizontal,
                        Spacing = 8,
                        Children =
                        {
                            new TextBlock { Classes = { "songIcon" }, FontSize = 15 },
                            number,
                            new TextBlock
                            {
                                Text = "·",
                                FontSize = 18,
                                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                            },
                            title,
                        },
                    },
                },
            },
        };
        // The controls and the number follow the presentation mode, not the app.
        void ApplyMode() =>
            RequestedThemeVariant =
                _state.Mode == ColorMode.Dark
                    ? Avalonia.Styling.ThemeVariant.Dark
                    : Avalonia.Styling.ThemeVariant.Light;
        ApplyMode();
        _state.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PresentationState.Mode))
            {
                ApplyMode();
            }
            else if (e.PropertyName == nameof(PresentationState.TextOpacity))
            {
                // The number and title hide with the text (blank).
                mark.Opacity = _state.TextOpacity;
            }
        };
        _overlay = new Panel
        {
            Opacity = 0,
            Transitions =
            [
                new Avalonia.Animation.DoubleTransition
                {
                    Property = OpacityProperty,
                    Duration = TimeSpan.FromMilliseconds(150),
                },
            ],
            Children = { mark, controls, ShowControlsButton(controls) },
        };
        // Controls off: only the small button shows. The number and the title go with the bar.
        void ApplyControls()
        {
            mark.IsVisible = _state.ControlsOn;
            controls.IsVisible = _state.ControlsOn;
        }
        ApplyControls();
        _state.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PresentationState.ControlsOn))
            {
                ApplyControls();
            }
        };
        Content = new Panel { Children = { _canvas, _overlay } };
    }

    // A small flat button at the bottom centre. It shows when the controls are off.
    private Button ShowControlsButton(Control controls)
    {
        var button = new Button
        {
            Classes = { "showControls" },
            Content = new StackPanel
            {
                Orientation = Avalonia.Layout.Orientation.Horizontal,
                Spacing = 6,
                Children =
                {
                    new TextBlock
                    {
                        Classes = { "icon" },
                        FontSize = 11,
                        Text = Application.Current?.FindResource("Icon.Controls") as string,
                    },
                    new TextBlock { Text = Loc.T("live.controls.show") },
                },
            },
        };
        button.Bind(
            IsVisibleProperty,
            new Binding(nameof(PresentationState.ControlsOn))
            {
                Source = _state,
                Converter = Avalonia.Data.Converters.BoolConverters.Not,
            }
        );
        button.Click += (_, _) => _state.ControlsOn = true;
        _showButton = button;
        return button;
    }

    /// <summary>Shows the controls and the number at once, without the fade. For the screenshot tool.</summary>
    public void ShowOverlayNow()
    {
        if (_overlay is not null)
        {
            _overlay.Transitions = null;
            _overlay.Opacity = 1;
        }
    }

    private void ShowHereWindow(Screen screen)
    {
        WindowDecorations = WindowDecorations.None;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Position = screen.Bounds.Position;
        Width = screen.Bounds.Width / screen.Scaling;
        Height = screen.Bounds.Height / screen.Scaling;
        ShowInTaskbar = true;
        Cursor = new Cursor(StandardCursorType.None);
        WatchPointer();
        Deactivated += (_, _) => KeyHints.Instance.Hide();
        Show();
        WindowState = WindowState.FullScreen;
        Activate();
        ShowControls();
    }

    /// <summary>A mouse move shows the controls. The mouse wheel scrolls the text.</summary>
    private void WatchPointer()
    {
        _hideTimer = new DispatcherTimer { Interval = ControlsTime };
        _hideTimer.Tick += (_, _) => HideControls();
        PointerMoved += (_, _) => ShowControls();
        PointerPressed += (_, _) => ShowControls();
        PointerWheelChanged += (_, e) =>
        {
            _state.ScrollLines(e.Delta.Y > 0 ? -2 : 2);
            e.Handled = true;
        };
    }

    private void ShowControls()
    {
        if (_overlay is null || _hideTimer is null)
        {
            return;
        }
        _overlay.Opacity = 1;
        Cursor = Cursor.Default;
        _hideTimer.Stop();
        _hideTimer.Start();
    }

    private void HideControls()
    {
        _hideTimer?.Stop();
        if (
            _overlay is null
            || _controls is null
            || _controls.IsPointerOver
            || _showButton?.IsPointerOver == true
        )
        {
            // The pointer rests on the controls: keep them.
            _hideTimer?.Start();
            return;
        }
        _overlay.Opacity = 0;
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
        if (_windowed && e.Key == Key.F5 && _controls?.DataContext is ViewModels.LiveViewModel live)
        {
            // F5 in the window switches to "full screen here", as in the main window.
            live.ToggleHereCommand.Execute(null);
            e.Handled = true;
            return;
        }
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
