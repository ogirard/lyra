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

    public event EventHandler? StateChanged;

    public bool IsOpen => _window is not null;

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
            _window.ShowWindowed();
        }
        else
        {
            IsWindowed = false;
            host.Presentation.Aspect = target.Bounds.Width / (double)target.Bounds.Height;
            _window.ShowOn(target);
        }
        _window.Closed += (_, _) =>
        {
            _window = null;
            StateChanged?.Invoke(this, EventArgs.Empty);
        };
        _owner.Activate();
        Log.Info($"Projector opened on {(target is null ? "a window" : target.DisplayName)}.");
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Close()
    {
        _window?.Close();
        _window = null;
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
