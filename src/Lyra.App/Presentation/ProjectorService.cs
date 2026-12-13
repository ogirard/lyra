using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;
using Lyra.App.Services;
using Lyra.Core.Diagnostics;

namespace Lyra.App.Presentation;

/// <summary>A screen that the user can select for the presentation.</summary>
public sealed record ScreenOption(string Id, string Label, bool IsPrimary)
{
    public override string ToString() => Label;
}

/// <summary>Opens and closes the projector window on the selected screen.</summary>
public sealed class ProjectorService(AppHost host)
{
    private PresentationWindow? _window;
    private Window? _owner;
    private bool _leaving;

    public event EventHandler? StateChanged;

    public bool IsOpen => _window is not null;

    /// <summary>True when the presentation fills the screen of the main window (F5).</summary>
    public bool IsHere { get; private set; }

    /// <summary>The key handler of the main window. The full screen window here uses it too.</summary>
    public Func<Avalonia.Input.KeyEventArgs, bool>? KeyHandler { get; set; }

    /// <summary>Makes the controls for a normal window and for "full screen here".</summary>
    public Func<Control>? ControlsFactory { get; set; }

    /// <summary>True when the projector window is a normal window, because there is only one screen.</summary>
    public bool IsWindowed { get; private set; }

    public void Attach(Window owner) => _owner = owner;

    public IReadOnlyList<ScreenOption> Screens()
    {
        var screens = _owner?.Screens.All ?? [];
        return screens
            .Select((s, i) => new ScreenOption(Id(s, i), Label(s, i), s.IsPrimary))
            .ToList();
    }

    public void EnsureOpen()
    {
        if (_window is not null || _owner is null)
        {
            return;
        }
        var screens = _owner.Screens.All;
        var target = Choose(screens);
        _window = new PresentationWindow(host.Presentation);
        if (target is null)
        {
            IsWindowed = true;
            // One screen: a normal window with controls. A projector screen never shows controls.
            var window = _window;
            window.Closing += (_, _) =>
                host.UpdateSettings(s =>
                    s with
                    {
                        ProjectorWindowPlacement = WindowPlacement.Capture(window),
                    }
                );
            window.ShowWindowed(
                ControlsFactory?.Invoke(),
                KeyHandler,
                host.Settings.ProjectorWindowPlacement
            );
        }
        else
        {
            IsWindowed = false;
            host.Presentation.Aspect = target.Bounds.Width / (double)target.Bounds.Height;
            _window.ShowOn(target);
        }
        var opened = _window;
        _window.Closed += (_, _) =>
        {
            if (_window == opened)
            {
                _window = null;
            }
            StateChanged?.Invoke(this, EventArgs.Empty);
        };
        _owner.Activate();
        Log.Info($"Projector opened on {(target is null ? "a window" : target.DisplayName)}.");
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Close()
    {
        var window = _window;
        _window = null;
        IsHere = false;
        window?.Close();
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Ends the full screen here. A projector window that was open before opens again.</summary>
    public void LeaveHere()
    {
        if (!IsHere)
        {
            return;
        }
        _leaving = true;
        var window = _window;
        _window = null;
        IsHere = false;
        window?.Close();
    }

    /// <summary>
    /// Shows the presentation full screen on the screen of the main window, with controls that
    /// show on a mouse move. Esc or the close button ends it. A projector window that was open
    /// before opens again.
    /// </summary>
    public void OpenHere(Control controls)
    {
        if (_owner is null || IsHere)
        {
            return;
        }
        var reopen = _window is not null;
        Close();
        var screen = _owner.Screens.ScreenFromWindow(_owner) ?? _owner.Screens.Primary;
        if (screen is null)
        {
            return;
        }
        var window = new PresentationWindow(host.Presentation);
        _window = window;
        IsHere = true;
        IsWindowed = false;
        host.Presentation.Aspect = screen.Bounds.Width / (double)screen.Bounds.Height;
        window.Closed += (_, _) =>
        {
            // Esc, F5 or the close button in the window, or LeaveHere: open the projector again.
            // Close (stop the presentation) does not.
            var self = _window == window;
            if (self)
            {
                _window = null;
                IsHere = false;
            }
            _owner?.Activate();
            if ((self || _leaving) && reopen && _window is null)
            {
                EnsureOpen();
            }
            _leaving = false;
            StateChanged?.Invoke(this, EventArgs.Empty);
        };
        window.ShowHere(screen, controls, KeyHandler);
        Log.Info($"Presentation full screen on {screen.DisplayName}.");
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Moves the projector to another screen, when it is open.</summary>
    public void Reopen()
    {
        if (_window is null)
        {
            return;
        }
        Close();
        EnsureOpen();
    }

    private Screen? Choose(IReadOnlyList<Screen> screens)
    {
        var wanted = host.Settings.PresentationScreen;
        if (wanted.Length > 0)
        {
            for (var i = 0; i < screens.Count; i++)
            {
                if (Id(screens[i], i) == wanted)
                {
                    return screens[i].IsPrimary && screens.Count == 1 ? null : screens[i];
                }
            }
        }
        if (screens.Count < 2)
        {
            return null;
        }
        var ownerScreen = _owner?.Screens.ScreenFromWindow(_owner);
        return screens.FirstOrDefault(s => !s.IsPrimary && !Same(s, ownerScreen))
            ?? screens.FirstOrDefault(s => !Same(s, ownerScreen))
            ?? screens.FirstOrDefault(s => !s.IsPrimary);
    }

    private static bool Same(Screen a, Screen? b) => b is not null && a.Bounds == b.Bounds;

    private static string Id(Screen s, int index) =>
        s.DisplayName is { Length: > 0 } name ? name : $"screen-{index}";

    private static string Label(Screen s, int index)
    {
        var name = s.DisplayName is { Length: > 0 } n ? n : Loc.F("screen.name", index + 1);
        var primary = s.IsPrimary ? " · " + Loc.T("screen.primary") : "";
        return $"{name} ({s.Bounds.Width}×{s.Bounds.Height}){primary}";
    }
}
