using System.Collections.ObjectModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lyra.App.Presentation;
using Lyra.App.Remote;
using Lyra.App.Services;
using Lyra.Core.Diagnostics;
using Lyra.Core.Model;
using Lyra.Core.Search;

namespace Lyra.App.ViewModels;

/// <summary>The main window: search, sections, the middle zone and the live zone.</summary>
public sealed partial class MainViewModel : ObservableObject
{
    private readonly DispatcherTimer _searchTimer;

    public MainViewModel(AppHost host, ProjectorService projector, UpdateService updates)
    {
        Host = host;
        Projector = projector;
        Toast = new ToastViewModel();
        Live = new LiveViewModel(host, projector);
        Lists = new ListsViewModel(host, ShowToast);
        Themes = new ThemesViewModel(host, ShowToast);
        Settings = new SettingsViewModel(host, ShowToast);
        Remote = new RemoteService(host, Live);
        Live.Remote = Remote;
        Settings.Remote = Remote;
        Update = new UpdateViewModel(updates);
        Help = new HelpViewModel(
            () =>
                new Dictionary<string, string>
                {
                    ["next"] = Live.NextKey,
                    ["previous"] = Live.PreviousKey,
                },
            Update,
            host.Version
        );
        Lists.SongSelected += (_, song) =>
        {
            if (Section == Section.Lists && Editor is null)
            {
                Detail = song is null ? null : new SongDetailViewModel(host, song);
            }
        };
        _searchTimer = new DispatcherTimer(
            TimeSpan.FromMilliseconds(120),
            DispatcherPriority.Background,
            (_, _) =>
            {
                _searchTimer!.Stop();
                RunSearch();
            }
        );
        host.IndexChanged += (_, _) => RunSearch();
        host.Presentation.SongShown += (_, song) =>
        {
            host.History.Add(song);
            MarkLive();
        };
        Loc.Instance.LanguageChanged += (_, _) => OnPropertyChanged(nameof(ResultSummary));
        RunSearch();
    }

    public AppHost Host { get; }
    public ProjectorService Projector { get; }
    public ToastViewModel Toast { get; }
    public LiveViewModel Live { get; }

    /// <summary>The phone remote. <see cref="RemoteService.Apply"/> starts it, by the settings.</summary>
    public RemoteService Remote { get; }
    public ListsViewModel Lists { get; }
    public ThemesViewModel Themes { get; }
    public SettingsViewModel Settings { get; }

    public HelpViewModel Help { get; }
    public UpdateViewModel Update { get; }

    public ObservableCollection<SongItem> Results { get; } = [];

    [ObservableProperty]
    public partial Section Section { get; set; } = Section.Library;

    [ObservableProperty]
    public partial string Query { get; set; } = "";

    [ObservableProperty]
    public partial bool TitleOnly { get; set; }

    [ObservableProperty]
    public partial SongItem? SelectedResult { get; set; }

    [ObservableProperty]
    public partial SongDetailViewModel? Detail { get; set; }

    [ObservableProperty]
    public partial SongEditorViewModel? Editor { get; set; }

    public bool IsLibrary => Section == Section.Library;
    public bool IsLists => Section == Section.Lists;
    public bool IsThemes => Section == Section.Themes;
    public bool IsSettings => Section == Section.Settings;
    public bool IsHelp => Section == Section.Help;

    /// <summary>Settings and help use the left and the middle column together.</summary>
    public bool HasLeftColumn => !IsSettings && !IsHelp;
    public bool ShowSongPane => (IsLibrary || IsLists) && Editor is null;
    public bool IsEditing => Editor is not null && (IsLibrary || IsLists);
    public bool HasDetail => Detail is not null;
    public bool HasNoDetail => Detail is null;
    public bool HasQuery => Query.Length > 0;
    public bool HasNoResults => Results.Count == 0 && Query.Length > 0;

    public string ResultSummary =>
        Query.Trim().Length == 0
            ? Loc.F("library.count.all", Results.Count)
            : Loc.F("library.count.found", Results.Count);

    /// <summary>Opens the help at a topic (F1, "All keys"). Null keeps the last topic.</summary>
    public void ShowHelp(string? topic)
    {
        Help.Show(topic);
        Section = Section.Help;
    }

    public event EventHandler? FocusSearchRequested;

    public event EventHandler? FocusLiveRequested;

    partial void OnSectionChanged(Section value)
    {
        ActionTrail.Add("Section: " + value);
        if (value == Section.Library)
        {
            Detail = SelectedResult is { } r
                ? new SongDetailViewModel(Host, Host.Store.FindSong(r.Song.Id) ?? r.Song)
                : null;
        }
        else if (value == Section.Lists)
        {
            Lists.Reload();
            Detail = Lists.SelectedItem is { } i ? new SongDetailViewModel(Host, i.Song) : null;
        }
        if (value == Section.Settings)
        {
            Settings.Load();
        }
        if (value == Section.Help && Help.Selected is null)
        {
            Help.Show(null);
        }
        NotifySection();
    }

    private void NotifySection()
    {
        OnPropertyChanged(nameof(IsLibrary));
        OnPropertyChanged(nameof(IsLists));
        OnPropertyChanged(nameof(IsThemes));
        OnPropertyChanged(nameof(IsSettings));
        OnPropertyChanged(nameof(IsHelp));
        OnPropertyChanged(nameof(HasLeftColumn));
        OnPropertyChanged(nameof(ShowSongPane));
        OnPropertyChanged(nameof(IsEditing));
    }

    partial void OnQueryChanged(string value)
    {
        OnPropertyChanged(nameof(HasQuery));
        if (Section != Section.Library)
        {
            Section = Section.Library;
        }
        _searchTimer.Stop();
        _searchTimer.Start();
    }

    partial void OnTitleOnlyChanged(bool value) => RunSearch();

    partial void OnSelectedResultChanged(SongItem? value)
    {
        if (Section == Section.Library && Editor is null)
        {
            Detail = value is null ? null : new SongDetailViewModel(Host, value.Song);
        }
    }

    partial void OnDetailChanged(SongDetailViewModel? value)
    {
        OnPropertyChanged(nameof(HasDetail));
        OnPropertyChanged(nameof(HasNoDetail));
    }

    partial void OnEditorChanged(SongEditorViewModel? value)
    {
        OnPropertyChanged(nameof(ShowSongPane));
        OnPropertyChanged(nameof(IsEditing));
    }

    /// <summary>Runs the search now, for example on Enter.</summary>
    public void RunSearch()
    {
        _searchTimer.Stop();
        var selectedId = SelectedResult?.Song.Id;
        var hits = Host.Index.Search(Query, TitleOnly);
        Results.Clear();
        var liveId = Host.Presentation.Song?.Id;
        foreach (var hit in hits)
        {
            Results.Add(
                new SongItem(hit.Song, Query.Trim().Length > 0 ? hit.Snippet : "", hit.Kind)
            );
        }
        SelectedResult =
            Query.Trim().Length > 0
                ? Results.FirstOrDefault()
                : Results.FirstOrDefault(r => r.Song.Id == selectedId)
                    ?? Results.FirstOrDefault(r => r.Song.Id == liveId)
                    ?? Results.FirstOrDefault();
        OnPropertyChanged(nameof(ResultSummary));
        OnPropertyChanged(nameof(HasNoResults));
    }

    private void MarkLive() => OnPropertyChanged(nameof(Live));

    private void ShowToast(string message, Action? undo) => Toast.Show(message, undo);

    private PresentationSource CurrentSource() =>
        Section == Section.Lists
            ? Lists.SourceOfCurrent()
            : new PresentationSource(
                Query.Trim().Length > 0
                    ? Loc.F("source.search", Query.Trim())
                    : Loc.T("source.all"),
                Results.Select(r => r.Song).ToList()
            );

    /// <summary>Shows a song on the projector and opens the projector when it is closed.</summary>
    public void Present(Song song, PresentationSource? source = null)
    {
        ActionTrail.Add("Present song");
        Projector.EnsureOpen();
        Host.Presentation.Show(
            song,
            source ?? CurrentSource(),
            Host.Settings.ShowNumberSplash,
            Host.Settings.NumberSplashSeconds
        );
        FocusLiveRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void PresentSelected()
    {
        var song = Section == Section.Lists ? Lists.SelectedItem?.Song : SelectedResult?.Song;
        if (song is not null)
        {
            Present(song);
        }
    }

    /// <summary>Enter in the search field: shows the first result.</summary>
    [RelayCommand]
    private void PresentFirst()
    {
        RunSearch();
        if (Results.FirstOrDefault() is { } first)
        {
            SelectedResult = first;
            Present(first.Song);
        }
    }

    [RelayCommand]
    private void ClearQuery()
    {
        Query = "";
        RunSearch();
        FocusSearchRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void ShowSection(Section section)
    {
        Section = section;
    }

    [RelayCommand]
    private void NewSong()
    {
        ActionTrail.Add("Editor: new song");
        Section = Section.Library;
        var song = Song.Create(Host.Store.NextFreeNumber(), "");
        OpenEditor(song, isNew: true);
    }

    [RelayCommand]
    private void EditSelected()
    {
        if (Detail?.Song is { } song)
        {
            ActionTrail.Add("Editor: edit song");
            OpenEditor(Host.Store.FindSong(song.Id) ?? song, isNew: false);
        }
    }

    private void OpenEditor(Song song, bool isNew)
    {
        var editor = new SongEditorViewModel(Host, song, isNew);
        editor.Closed += (_, saved) =>
        {
            Editor = null;
            if (saved is not null)
            {
                RunSearch();
                SelectedResult = Results.FirstOrDefault(r => r.Song.Id == saved.Id)
                    ?? SelectedResult;
                Detail = new SongDetailViewModel(Host, saved);
                ShowToast(Loc.F("editor.saved", saved.Number), null);
            }
        };
        Editor = editor;
    }

    [RelayCommand]
    private void DeleteSelected()
    {
        if (Detail?.Song is not { } song)
        {
            return;
        }
        var deleted = Host.Store.DeleteSong(song.Id);
        ActionTrail.Add("Library: delete song");
        if (deleted is not null)
        {
            if (Host.Presentation.Song?.Id == deleted.Id)
            {
                Live.StopCommand.Execute(null);
            }
            ShowToast(Loc.F("library.deleted", deleted.Number, deleted.Title), () =>
            {
                Host.Store.SaveSong(deleted);
                RunSearch();
            });
        }
    }

    [RelayCommand]
    private void DuplicateSelected()
    {
        if (Detail?.Song is not { } song)
        {
            return;
        }
        var copy = Song.Create(
            Host.Store.NextFreeNumber(),
            Loc.F("library.copyTitle", song.Title),
            song.Text
        ) with
        {
            ThemeId = song.ThemeId,
            Remark = song.Remark,
            Tags = song.Tags,
        };
        OpenEditor(copy, isNew: true);
    }

    /// <summary>The song lists for "Add to list". A search list takes no song.</summary>
    public IReadOnlyList<SongList> AllLists =>
        Host.Store.Lists.Where(l => !l.IsSearch).OrderByDescending(l => l.Created).ToList();

    /// <summary>A click on a tag badge: searches all songs with this tag.</summary>
    [RelayCommand]
    private void SearchTag(string tag)
    {
        Section = Section.Library;
        Query = SongTags.Label(tag);
        RunSearch();
        FocusSearchRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Saves the active search as a search list and opens it.</summary>
    [RelayCommand]
    private void SaveSearchAsList()
    {
        var query = Query.Trim();
        if (query.Length == 0)
        {
            return;
        }
        var list = Host.Store.SaveList(
            SongList.CreateSearch(query, query, TitleOnly) with
            {
                Author = Environment.UserName,
            }
        );
        ActionTrail.Add("Lists: save search");
        Section = Section.Lists;
        Lists.Select(list.Id);
        ShowToast(Loc.F("lists.searchSaved", query), null);
    }

    public void AddToList(SongList list)
    {
        if (Detail?.Song is { } song)
        {
            Lists.AddSongTo(list, song);
        }
    }
}
