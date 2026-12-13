using System.ComponentModel;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Lyra.App.Controls;

namespace Lyra.App.Services;

/// <summary>
/// Key caps on visible controls show only while the user holds Alt for a moment (as in Blockwerk).
/// <c>KeyHints.Keys="Ctrl+F"</c> on a control adds the caps as an adorner at its top right corner,
/// so the control keeps its size and nothing moves.
/// </summary>
public sealed class KeyHints : INotifyPropertyChanged
{
    /// <summary>How long the user holds Alt before the caps show.</summary>
    public static readonly TimeSpan RevealDelay = TimeSpan.FromSeconds(0.8);

    public static readonly AttachedProperty<string?> KeysProperty =
        AvaloniaProperty.RegisterAttached<KeyHints, Control, string?>("Keys");

    private readonly DispatcherTimer _timer;
    private bool _isShown;

    static KeyHints()
    {
        KeysProperty.Changed.AddClassHandler<Control>(OnKeysChanged);
    }

    private KeyHints()
    {
        _timer = new DispatcherTimer { Interval = RevealDelay };
        _timer.Tick += (_, _) =>
        {
            _timer.Stop();
            IsShown = true;
        };
    }

    public static KeyHints Instance { get; } = new();

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>True while the caps show. The setting AlwaysShow (screenshots) keeps it true.</summary>
    public bool IsShown
    {
        get => _isShown || AlwaysShow;
        private set
        {
            if (_isShown != value)
            {
                _isShown = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsShown)));
            }
        }
    }

    /// <summary>Shows all caps at all times, for screenshots.</summary>
    public static bool AlwaysShow
    {
        get => _alwaysShow;
        set
        {
            _alwaysShow = value;
            Instance.PropertyChanged?.Invoke(
                Instance,
                new PropertyChangedEventArgs(nameof(IsShown))
            );
        }
    }

    private static bool _alwaysShow;

    public static string? GetKeys(Control control) => control.GetValue(KeysProperty);

    public static void SetKeys(Control control, string? value) =>
        control.SetValue(KeysProperty, value);

    /// <summary>Alt went down. Ctrl + Alt is AltGr on a Swiss keyboard, so it shows nothing.</summary>
    public void AltDown(bool ctrl)
    {
        if (ctrl)
        {
            Hide();
            return;
        }
        if (!_timer.IsEnabled && !_isShown)
        {
            _timer.Start();
        }
    }

    /// <summary>Alt went up, another key went down, or the window lost the focus.</summary>
    public void Hide()
    {
        _timer.Stop();
        IsShown = false;
    }

    private static void OnKeysChanged(Control control, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.OldValue is null && e.NewValue is not null)
        {
            control.AttachedToVisualTree += (_, _) => Attach(control);
            control.DetachedFromVisualTree += (_, _) => Detach(control);
            if (TopLevel.GetTopLevel(control) is not null)
            {
                Attach(control);
            }
        }
        if (AdornerLayer.GetAdorner(control) is KeyCaps caps)
        {
            caps.Keys = e.NewValue as string;
        }
    }

    private static void Attach(Control control)
    {
        if (AdornerLayer.GetAdorner(control) is not null || GetKeys(control) is not { } keys)
        {
            return;
        }
        var caps = new KeyCaps
        {
            Keys = keys,
            Classes = { "hint" },
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, -11, -8, 0),
            IsHitTestVisible = false,
            Opacity = ShowsOn(control) ? 1 : 0,
            Transitions =
            [
                new DoubleTransition
                {
                    Property = Visual.OpacityProperty,
                    Duration = TimeSpan.FromMilliseconds(120),
                },
            ],
        };
        PropertyChangedEventHandler update = (_, _) => caps.Opacity = ShowsOn(control) ? 1 : 0;
        Instance.PropertyChanged += update;
        caps.Tag = update;
        AdornerLayer.SetIsClipEnabled(caps, false);
        AdornerLayer.SetAdorner(control, caps);
    }

    /// <summary>
    /// An adorner draws even when a parent of its control is hidden. So a cap shows only on a
    /// control that the user sees and can use.
    /// </summary>
    private static bool ShowsOn(Control control) =>
        Instance.IsShown && control.IsEffectivelyVisible && control.IsEffectivelyEnabled;

    private static void Detach(Control control)
    {
        if (AdornerLayer.GetAdorner(control) is KeyCaps { Tag: PropertyChangedEventHandler update })
        {
            Instance.PropertyChanged -= update;
            AdornerLayer.SetAdorner(control, null);
        }
    }
}
