using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lyra.App.Presentation;
using Lyra.App.Services;
using Lyra.Core.Diagnostics;
using Lyra.Core.Model;

namespace Lyra.App.ViewModels;

/// <summary>
/// A button of the live zone that marks the current place. The app changes <see cref="IsCurrent"/>
/// in place and never replaces a button while it shows, so that a click always reaches it.
/// </summary>
public abstract partial class PlaceButton(int index, string name) : ObservableObject
{
    public int Index { get; } = index;
    public string Name { get; } = name;

    [ObservableProperty]
    public partial bool IsCurrent { get; set; }
}

public sealed class AnchorButton(int index, string name) : PlaceButton(index, name)
{
    public string Key => Index < 9 ? (Index + 1).ToString() : "";
}

/// <summary>A slide in the slide row. A slide without a name shows its number.</summary>
public sealed class SlideButton(int index, string name) : PlaceButton(index, name)
{
    public string Label => Name.Length > 0 ? Name : (Index + 1).ToString();
}

/// <summary>The live zone: preview and control of the projector.</summary>
public sealed partial class LiveViewModel : ObservableObject
{
    private readonly AppHost _host;

    public LiveViewModel(AppHost host, ProjectorService projector)
    {
        _host = host;
        Projector = projector;
        State = host.Presentation;
        State.PropertyChanged += OnStateChanged;
        projector.StateChanged += (_, _) => RefreshOutput();
        projector.ControlsFactory = () => new Views.PresentationControls { DataContext = this };
        host.SettingsChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(IsDarkMode));
            OnPropertyChanged(nameof(NextKey));
            OnPropertyChanged(nameof(PreviousKey));
        };
        Loc.Instance.LanguageChanged += (_, _) => RefreshTexts();
        host.StoreChanged += (_, _) => RebuildThemes();
        host.StoreReplaced += (_, _) => RebuildThemes();
        RebuildThemes();
    }

    private bool _syncingTheme;

    /// <summary>All themes, for the theme choice of the live zone.</summary>
    public ObservableCollection<ThemeChoice> ThemeChoices { get; } = [];

    /// <summary>The theme of the song on show. A choice here holds for this session only.</summary>
    [ObservableProperty]
    public partial ThemeChoice? LiveTheme { get; set; }

    public bool HasThemeOverride => State.HasThemeOverride;

    partial void OnLiveThemeChanged(ThemeChoice? value)
    {
        if (_syncingTheme || value?.Id is not { } id || id == State.Theme?.Id)
        {
            return;
        }
        ActionTrail.Add("Live: theme for this session");
        State.OverrideTheme(id);
    }

    [RelayCommand]
    private void ResetTheme()
    {
        ActionTrail.Add("Live: reset theme");
        State.ResetTheme();
    }

    private void RebuildThemes()
    {
        _syncingTheme = true;
        ThemeChoices.Clear();
        foreach (var theme in _host.Store.Themes)
        {
            ThemeChoices.Add(new ThemeChoice(theme.Id, theme.Name));
        }
        _syncingTheme = false;
        SyncTheme();
    }

    private void SyncTheme()
    {
        _syncingTheme = true;
        LiveTheme = ThemeChoices.FirstOrDefault(c => c.Id == State.Theme?.Id);
        _syncingTheme = false;
        OnPropertyChanged(nameof(HasThemeOverride));
    }

    public PresentationState State { get; }

    /// <summary>The phone remote. Set by the main view model.</summary>
    public Remote.RemoteService? Remote { get; set; }
    public ProjectorService Projector { get; }
    public ObservableCollection<AnchorButton> Anchors { get; } = [];
    public ObservableCollection<SlideButton> Slides { get; } = [];

    public bool IsLive => State.Song is not null;
    public bool HasAnchors => Anchors.Count > 0;
    public bool HasSlides => Slides.Count > 1;
    public bool HasJumps => HasAnchors || HasSlides;
    public string SlidePosition => $"{State.SlideIndex + 1} / {Slides.Count}";
    public bool IsHere => Projector.IsHere;

    /// <summary>The projector window shows the song (on a second screen, or as a window).</summary>
    public bool IsWindow => Projector.IsOpen && !Projector.IsHere;
    public bool IsOff => !Projector.IsOpen;

    /// <summary>A song is live and a window shows it: the dot glows red.</summary>
    public bool IsOnAir => IsLive && Projector.IsOpen;

    /// <summary>A song is live, but no window shows it.</summary>
    public bool IsLiveHidden => IsLive && !Projector.IsOpen;

    /// <summary>"Beamer" when a second screen is there, "Fenster" when there is one screen only.</summary>
    public string WindowLabel =>
        Projector.Screens().Count > 1
            ? Loc.T("live.output.projector")
            : Loc.T("live.output.window");

    /// <summary>The key of the next song. A setting swaps PageDown and PageUp.</summary>
    public string NextKey => _host.Settings.ReversePageKeys ? "PgUp" : "PgDn";
    public string PreviousKey => _host.Settings.ReversePageKeys ? "PgDn" : "PgUp";
    public bool IsDarkMode => State.Mode == ColorMode.Dark;
    public string Title => State.Song is { } s ? $"{s.Number} · {s.Title}" : "";
    public string SourceLabel => State.Source is { Label.Length: > 0 } src ? src.Label : "";
    public bool HasSource => SourceLabel.Length > 0;
    public string NextLabel => State.Next is { } n ? $"{n.Number} {n.Title}" : "";
    public string PreviousLabel => State.Previous is { } p ? $"{p.Number} {p.Title}" : "";
    public bool HasNeighbors => State.Next is not null;
    public string ShownSince =>
        State.ShownSince is { } t ? Loc.F("live.since", t.ToString("HH:mm")) : "";

    private void OnStateChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(PresentationState.Offset):
                UpdateCurrentAnchor();
                return;
            case nameof(PresentationState.TextOpacity):
                return;
        }
        RefreshTexts();
        if (
            e.PropertyName
            is nameof(PresentationState.Theme)
                or nameof(PresentationState.HasThemeOverride)
        )
        {
            SyncTheme();
        }
        if (
            e.PropertyName
            is nameof(PresentationState.Song)
                or nameof(PresentationState.Layout)
                or nameof(PresentationState.Theme)
                or nameof(PresentationState.SlideIndex)
        )
        {
            RebuildAnchors();
            RebuildSlides();
        }
    }

    private void RefreshTexts()
    {
        OnPropertyChanged(nameof(IsLive));
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(SourceLabel));
        OnPropertyChanged(nameof(HasSource));
        OnPropertyChanged(nameof(NextLabel));
        OnPropertyChanged(nameof(PreviousLabel));
        OnPropertyChanged(nameof(HasNeighbors));
        OnPropertyChanged(nameof(ShownSince));
        OnPropertyChanged(nameof(IsDarkMode));
        RefreshOutput();
    }

    private void RefreshOutput()
    {
        OnPropertyChanged(nameof(IsHere));
        OnPropertyChanged(nameof(IsWindow));
        OnPropertyChanged(nameof(IsOff));
        OnPropertyChanged(nameof(IsOnAir));
        OnPropertyChanged(nameof(IsLiveHidden));
        OnPropertyChanged(nameof(WindowLabel));
    }

    private void RebuildAnchors()
    {
        var names = State.Layout?.Anchors.Select(a => a.Anchor.Name).ToList() ?? [];
        Replace(Anchors, names, (i, name) => new AnchorButton(i, name));
        MarkCurrent(Anchors, State.CurrentAnchorIndex);
        OnPropertyChanged(nameof(HasAnchors));
        OnPropertyChanged(nameof(HasJumps));
    }

    private void RebuildSlides()
    {
        Replace(Slides, State.SlideNames, (i, name) => new SlideButton(i, name));
        MarkCurrent(Slides, State.SlideIndex);
        OnPropertyChanged(nameof(HasSlides));
        OnPropertyChanged(nameof(HasJumps));
        OnPropertyChanged(nameof(SlidePosition));
    }

    private void UpdateCurrentAnchor() => MarkCurrent(Anchors, State.CurrentAnchorIndex);

    // Keeps the buttons when the names stay the same.
    private static void Replace<T>(
        ObservableCollection<T> buttons,
        IReadOnlyList<string> names,
        Func<int, string, T> create
    )
        where T : PlaceButton
    {
        if (buttons.Select(b => b.Name).SequenceEqual(names))
        {
            return;
        }
        buttons.Clear();
        for (var i = 0; i < names.Count; i++)
        {
            buttons.Add(create(i, names[i]));
        }
    }

    private static void MarkCurrent<T>(IEnumerable<T> buttons, int current)
        where T : PlaceButton
    {
        foreach (var button in buttons)
        {
            button.IsCurrent = button.Index == current;
        }
    }

    private bool Splash => _host.Settings.ShowNumberSplash;

    [RelayCommand]
    private void NextSong()
    {
        ActionTrail.Add("Live: next song");
        State.ShowNeighbor(+1, Splash, _host.Settings.NumberSplashSeconds);
    }

    [RelayCommand]
    private void PreviousSong()
    {
        ActionTrail.Add("Live: previous song");
        State.ShowNeighbor(-1, Splash, _host.Settings.NumberSplashSeconds);
    }

    [RelayCommand]
    private void LineUp() => State.ScrollLines(-1);

    [RelayCommand]
    private void LineDown() => State.ScrollLines(+1);

    [RelayCommand]
    private void PageUp() => State.ScrollPage(-1);

    [RelayCommand]
    private void PageDown() => State.ScrollPage(+1);

    [RelayCommand]
    private void Top() => State.ScrollToTop();

    [RelayCommand]
    private void End() => State.ScrollToEnd();

    [RelayCommand]
    private void JumpTo(AnchorButton? anchor)
    {
        if (anchor is not null)
        {
            State.JumpToAnchor(anchor.Index);
        }
    }

    [RelayCommand]
    private void ShowSlide(SlideButton? slide)
    {
        if (slide is not null)
        {
            State.ShowSlide(slide.Index);
        }
    }

    [RelayCommand]
    private void NextSlide() => State.NextSlide(+1);

    [RelayCommand]
    private void PreviousSlide() => State.NextSlide(-1);

    [RelayCommand]
    private void ToggleControls()
    {
        ActionTrail.Add("Live: controls");
        State.ControlsOn = !State.ControlsOn;
    }

    [RelayCommand]
    private void ToggleBlank()
    {
        ActionTrail.Add("Live: blank");
        State.ToggleBlank();
    }

    [RelayCommand]
    private void ToggleMode() =>
        SetMode(State.Mode == ColorMode.Dark ? ColorMode.Light : ColorMode.Dark);

    /// <summary>Selects the light or the dark mode of the projector.</summary>
    [RelayCommand]
    private void SetMode(ColorMode mode)
    {
        if (mode == State.Mode)
        {
            return;
        }
        _host.UpdateSettings(s => s with { PresentationMode = mode });
        ActionTrail.Add("Live: mode " + mode);
        RefreshTexts();
    }

    /// <summary>Shows the song in the projector window. Ends the full screen here first.</summary>
    [RelayCommand]
    private void ShowWindow()
    {
        ActionTrail.Add("Live: projector window");
        Projector.LeaveHere();
        Projector.EnsureOpen();
    }

    /// <summary>Closes each window. The presentation goes on in the live zone.</summary>
    [RelayCommand]
    private void ShowNowhere()
    {
        ActionTrail.Add("Live: projector off");
        Projector.Close();
    }

    [RelayCommand]
    private void ShowHere()
    {
        if (!Projector.IsHere)
        {
            ToggleHere();
        }
    }

    /// <summary>Shows the presentation full screen on this screen (F5), or ends it.</summary>
    [RelayCommand]
    private void ToggleHere()
    {
        if (Projector.IsHere)
        {
            Projector.LeaveHere();
            return;
        }
        if (!IsLive)
        {
            return;
        }
        ActionTrail.Add("Live: full screen here");
        Projector.OpenHere(Projector.ControlsFactory!());
    }

    [RelayCommand]
    private void Stop()
    {
        ActionTrail.Add("Live: stop");
        Projector.Close();
        State.Clear();
    }
}
