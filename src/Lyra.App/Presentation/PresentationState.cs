using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Lyra.Core.Markup;
using Lyra.Core.Model;

namespace Lyra.App.Presentation;

/// <summary>
/// What the projector shows. The projector window and the live preview draw the same state.
/// Scroll moves animate the <see cref="Offset"/> in reference pixels.
/// </summary>
public sealed partial class PresentationState : ObservableObject
{
    private static readonly TimeSpan ScrollTime = TimeSpan.FromMilliseconds(260);
    private static readonly TimeSpan FadeTime = TimeSpan.FromMilliseconds(220);

    private readonly DispatcherTimer _timer;
    private double _fromOffset;
    private double _targetOffset;
    private DateTime _scrollStart;
    private double _fromOpacity;
    private double _targetOpacity = 1;
    private DateTime _fadeStart;
    private DispatcherTimer? _splashTimer;

    // Themes that the user chose in the live zone, by song id. They are not saved and stay
    // until the app closes.
    private readonly Dictionary<Guid, Guid> _themeOverrides = [];

    public PresentationState()
    {
        _timer = new DispatcherTimer(
            TimeSpan.FromMilliseconds(15),
            DispatcherPriority.Render,
            (_, _) => Tick()
        );
    }

    [ObservableProperty]
    public partial Song? Song { get; private set; }

    [ObservableProperty]
    public partial Theme? Theme { get; private set; }

    [ObservableProperty]
    public partial ColorMode Mode { get; set; } = ColorMode.Dark;

    /// <summary>Width divided by height of the projector screen.</summary>
    [ObservableProperty]
    public partial double Aspect { get; set; } = 16.0 / 9.0;

    [ObservableProperty]
    public partial double Offset { get; private set; }

    [ObservableProperty]
    public partial double TextOpacity { get; private set; } = 1;

    [ObservableProperty]
    public partial bool IsBlank { get; private set; }

    /// <summary>
    /// The controls of "full screen here" (the bar and the song title at the top left). Off: a mouse
    /// move shows only a small button that switches them on again. For this session only.
    /// </summary>
    [ObservableProperty]
    public partial bool ControlsOn { get; set; } = true;

    [ObservableProperty]
    public partial int? SplashNumber { get; private set; }

    [ObservableProperty]
    public partial PresentationSource? Source { get; private set; }

    [ObservableProperty]
    public partial int SourceIndex { get; private set; }

    [ObservableProperty]
    public partial DateTimeOffset? ShownSince { get; private set; }

    /// <summary>The slide of the song on show. Anchors and scrolling work inside this slide.</summary>
    [ObservableProperty]
    public partial int SlideIndex { get; private set; }

    /// <summary>The names of the slides of the song on show. The first slide is the song itself.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<string> SlideNames { get; private set; } = [];

    /// <summary>Gives the theme of a song. Set by the app at start.</summary>
    public Func<Song?, Theme>? ThemeResolver { get; set; }

    /// <summary>Finds a theme by its id. Set by the app at start.</summary>
    public Func<Guid, Theme?>? ThemeById { get; set; }

    /// <summary>The song on show has a theme from the live zone, not its saved theme.</summary>
    public bool HasThemeOverride => Song is not null && _themeOverrides.ContainsKey(Song.Id);

    /// <summary>Shows the song on show with another theme, for this session only.</summary>
    public void OverrideTheme(Guid themeId)
    {
        if (Song is null)
        {
            return;
        }
        _themeOverrides[Song.Id] = themeId;
        ApplyTheme();
    }

    /// <summary>Shows the song on show with its saved theme again.</summary>
    public void ResetTheme()
    {
        if (Song is not null && _themeOverrides.Remove(Song.Id))
        {
            ApplyTheme();
        }
    }

    private Theme ThemeOf(Song song) =>
        _themeOverrides.TryGetValue(song.Id, out var id) && ThemeById?.Invoke(id) is { } chosen
            ? chosen
            : ThemeResolver?.Invoke(song) ?? BuiltInThemes.Night;

    private void ApplyTheme()
    {
        Theme = Song is null ? Theme : ThemeOf(Song);
        OnPropertyChanged(nameof(HasThemeOverride));
        OnPropertyChanged(nameof(Layout));
        ScrollTo(Math.Min(_targetOffset, Layout?.MaxOffset ?? 0), animate: false);
    }

    public bool IsLive => Song is not null;

    public Song? Next => Neighbor(+1);

    public Song? Previous => Neighbor(-1);

    public SongLayout? Layout =>
        Song is { } s && Theme is { } t
            ? SongLayoutEngine.Layout(s, SlideIndex, t, Mode, Aspect)
            : null;

    public event EventHandler<Song>? SongShown;

    public void Show(
        Song song,
        PresentationSource? source = null,
        bool splash = false,
        double splashSeconds = 2
    )
    {
        source ??= PresentationSource.Single(song);
        var index = IndexOf(source, song);
        Source = source;
        SourceIndex = Math.Max(0, index);
        Song = song;
        SlideNames = ReadSlideNames(song);
        SlideIndex = 0;
        Theme = ThemeOf(song);
        OnPropertyChanged(nameof(HasThemeOverride));
        ShownSince = DateTimeOffset.Now;
        _timer.Stop();
        Offset = 0;
        _targetOffset = 0;
        IsBlank = false;
        TextOpacity = 0;
        FadeTo(1);
        if (splash)
        {
            SplashNumber = song.Number;
            _splashTimer?.Stop();
            _splashTimer = new DispatcherTimer(
                TimeSpan.FromSeconds(Math.Clamp(splashSeconds, 0.5, 10)),
                DispatcherPriority.Normal,
                (_, _) =>
                {
                    SplashNumber = null;
                    _splashTimer?.Stop();
                }
            );
            _splashTimer.Start();
        }
        else
        {
            SplashNumber = null;
        }
        NotifyNeighbors();
        SongShown?.Invoke(this, song);
    }

    /// <summary>Draws the song again after an edit or a theme change, at the same place.</summary>
    public void Refresh(Song? changed = null)
    {
        if (Song is null)
        {
            return;
        }
        if (changed is not null && changed.Id == Song.Id)
        {
            Song = changed;
            SlideNames = ReadSlideNames(changed);
            SlideIndex = Math.Min(SlideIndex, SlideNames.Count - 1);
        }
        Theme = ThemeOf(Song);
        OnPropertyChanged(nameof(Layout));
        ScrollTo(Math.Min(_targetOffset, Layout?.MaxOffset ?? 0), animate: false);
    }

    public void Clear()
    {
        _timer.Stop();
        Song = null;
        SlideNames = [];
        SlideIndex = 0;
        Source = null;
        ShownSince = null;
        SplashNumber = null;
        IsBlank = false;
        Offset = 0;
        _targetOffset = 0;
        NotifyNeighbors();
    }

    public void ScrollLines(int lines)
    {
        if (Layout is { } l)
        {
            ScrollTo(_targetOffset + lines * l.LineStep);
        }
    }

    public void ScrollPage(int pages)
    {
        if (Layout is { } l)
        {
            ScrollTo(_targetOffset + pages * l.PageStep);
        }
    }

    public void ScrollToTop() => ScrollTo(0);

    public void ScrollToEnd()
    {
        if (Layout is { } l)
        {
            ScrollTo(l.EndOffset);
        }
    }

    public void JumpToAnchor(int index)
    {
        if (Layout is { } l && index >= 0 && index < l.Anchors.Count)
        {
            ScrollTo(l.Anchors[index].Top);
        }
    }

    /// <summary>The anchor at or above the current place, or -1.</summary>
    public int CurrentAnchorIndex
    {
        get
        {
            if (Layout is not { } l)
            {
                return -1;
            }
            var result = -1;
            for (var i = 0; i < l.Anchors.Count; i++)
            {
                if (l.Anchors[i].Top <= _targetOffset + 1)
                {
                    result = i;
                }
            }
            return result;
        }
    }

    public void NextAnchor(int direction)
    {
        if (Layout is not { } l || l.Anchors.Count == 0)
        {
            return;
        }
        var current = CurrentAnchorIndex;
        var target =
            direction > 0
                ? current + 1
                : (
                    l.Anchors.ElementAtOrDefault(current).Top < _targetOffset - 1
                        ? current
                        : current - 1
                );
        JumpToAnchor(Math.Clamp(target, 0, l.Anchors.Count - 1));
    }

    public void ShowNeighbor(int direction, bool splash = false, double splashSeconds = 2)
    {
        if (Source is null || Source.Songs.Count == 0)
        {
            return;
        }
        var index =
            ((SourceIndex + direction) % Source.Songs.Count + Source.Songs.Count)
            % Source.Songs.Count;
        var song = Source.Songs[index];
        var source = Source;
        Show(song, source, splash, splashSeconds);
        SourceIndex = index;
        NotifyNeighbors();
    }

    /// <summary>Shows a slide of the song from its top. The text fades in, as for a new song.</summary>
    public void ShowSlide(int index)
    {
        if (Song is null || index < 0 || index >= SlideNames.Count || index == SlideIndex)
        {
            return;
        }
        SlideIndex = index;
        SplashNumber = null;
        Offset = 0;
        _fromOffset = 0;
        _targetOffset = 0;
        if (!IsBlank)
        {
            TextOpacity = 0;
            FadeTo(1);
        }
        OnPropertyChanged(nameof(Layout));
    }

    public void NextSlide(int direction) => ShowSlide(SlideIndex + direction);

    public void ToggleBlank()
    {
        IsBlank = !IsBlank;
        FadeTo(IsBlank ? 0 : 1);
    }

    public void ScrollTo(double target, bool animate = true)
    {
        var max = Layout?.MaxOffset ?? 0;
        target = Math.Clamp(target, 0, max);
        _targetOffset = target;
        if (!animate)
        {
            Offset = target;
            return;
        }
        _fromOffset = Offset;
        _scrollStart = DateTime.UtcNow;
        _timer.Start();
    }

    private void FadeTo(double target)
    {
        _fromOpacity = TextOpacity;
        _targetOpacity = target;
        _fadeStart = DateTime.UtcNow;
        _timer.Start();
    }

    private void Tick()
    {
        var now = DateTime.UtcNow;
        var scrollT = Math.Clamp((now - _scrollStart) / ScrollTime, 0, 1);
        var fadeT = Math.Clamp((now - _fadeStart) / FadeTime, 0, 1);
        Offset = _fromOffset + (_targetOffset - _fromOffset) * Ease(scrollT);
        TextOpacity = _fromOpacity + (_targetOpacity - _fromOpacity) * Ease(fadeT);
        if (scrollT >= 1 && fadeT >= 1)
        {
            Offset = _targetOffset;
            TextOpacity = _targetOpacity;
            _timer.Stop();
        }
    }

    private static double Ease(double t) => 1 - Math.Pow(1 - t, 3);

    private Song? Neighbor(int direction)
    {
        if (Source is null || Source.Songs.Count < 2)
        {
            return null;
        }
        var index =
            ((SourceIndex + direction) % Source.Songs.Count + Source.Songs.Count)
            % Source.Songs.Count;
        return Source.Songs[index];
    }

    private void NotifyNeighbors()
    {
        OnPropertyChanged(nameof(Next));
        OnPropertyChanged(nameof(Previous));
        OnPropertyChanged(nameof(IsLive));
        OnPropertyChanged(nameof(Layout));
    }

    private static IReadOnlyList<string> ReadSlideNames(Song song) =>
        SongDocument.Parse(song.Text).Slides.Select(s => s.Name).DefaultIfEmpty("").ToList();

    private static int IndexOf(PresentationSource source, Song song)
    {
        for (var i = 0; i < source.Songs.Count; i++)
        {
            if (source.Songs[i].Id == song.Id)
            {
                return i;
            }
        }
        return -1;
    }

    partial void OnModeChanged(ColorMode value) => OnPropertyChanged(nameof(Layout));

    partial void OnAspectChanged(double value) => OnPropertyChanged(nameof(Layout));
}
