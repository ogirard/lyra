using System.Collections.ObjectModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lyra.App.Presentation;
using Lyra.App.Services;
using Lyra.Core.Diagnostics;
using Lyra.Core.Model;

namespace Lyra.App.ViewModels;

/// <summary>
/// An entry in the column of lists. The history entry has no list. A song list keeps its songs,
/// a search list keeps a search.
/// </summary>
public sealed record ListEntry(SongList? List, string Name, int Count)
{
    public bool IsHistory => List is null;
    public bool IsSearch => List?.IsSearch == true;
    public bool IsSongList => List is { IsSearch: false };
}

/// <summary>Song lists, search lists and the history of this session.</summary>
public sealed partial class ListsViewModel : ObservableObject
{
    private readonly AppHost _host;
    private readonly Action<string, Action?> _toast;
    private readonly DispatcherTimer _queryTimer;
    private bool _loading;

    public ListsViewModel(AppHost host, Action<string, Action?> toast)
    {
        _host = host;
        _toast = toast;
        _queryTimer = new DispatcherTimer(
            TimeSpan.FromMilliseconds(400),
            DispatcherPriority.Background,
            (_, _) =>
            {
                _queryTimer!.Stop();
                SaveQuery();
            }
        );
        host.StoreChanged += (_, _) => Reload();
        host.StoreReplaced += (_, _) => Reload();
        host.IndexChanged += (_, _) => Reload();
        host.History.Changed += (_, _) => Reload();
        Reload();
    }

    public ObservableCollection<ListEntry> Entries { get; } = [];

    /// <summary>The entries that match <see cref="Filter"/>. "Shown today" always stays.</summary>
    public ObservableCollection<ListEntry> VisibleEntries { get; } = [];

    [ObservableProperty]
    public partial string Filter { get; set; } = "";

    /// <summary>
    /// The selection of the list column. It is null when the filter hides the selected list, but
    /// the selected list stays open below.
    /// </summary>
    [ObservableProperty]
    public partial ListEntry? PickedEntry { get; set; }

    partial void OnPickedEntryChanged(ListEntry? value)
    {
        if (value is not null && !ReferenceEquals(value, SelectedEntry))
        {
            SelectedEntry = value;
        }
    }

    partial void OnFilterChanged(string value) => ApplyFilter();

    private void ApplyFilter()
    {
        var text = Filter.Trim();
        VisibleEntries.Clear();
        foreach (
            var entry in Entries.Where(e =>
                e.IsHistory
                || text.Length == 0
                || e.Name.Contains(text, StringComparison.CurrentCultureIgnoreCase)
            )
        )
        {
            VisibleEntries.Add(entry);
        }
        PickedEntry = VisibleEntries.FirstOrDefault(e => ReferenceEquals(e, SelectedEntry));
    }

    public ObservableCollection<SongItem> Items { get; } = [];

    [ObservableProperty]
    public partial ListEntry? SelectedEntry { get; set; }

    [ObservableProperty]
    public partial SongItem? SelectedItem { get; set; }

    [ObservableProperty]
    public partial string NumberToAdd { get; set; } = "";

    [ObservableProperty]
    public partial string ListName { get; set; } = "";

    [ObservableProperty]
    public partial string ListQuery { get; set; } = "";

    [ObservableProperty]
    public partial bool ListTitleOnly { get; set; }

    [ObservableProperty]
    public partial string AddError { get; private set; } = "";

    public bool HasSelection => SelectedEntry is not null;
    public bool IsRealList => SelectedEntry?.List is not null;
    public bool IsHistory => SelectedEntry?.IsHistory == true;
    public bool IsSongList => SelectedEntry?.IsSongList == true;
    public bool IsSearchList => SelectedEntry?.IsSearch == true;
    public bool HasItems => Items.Count > 0;
    public bool HasAddError => AddError.Length > 0;

    public string KindLabel =>
        IsSearchList ? Loc.T("lists.kind.search")
        : IsSongList ? Loc.T("lists.kind.songs")
        : Loc.T("lists.kind.history");

    public string CountLabel => Loc.F("lists.count", Items.Count);

    public string EmptyText =>
        IsSearchList ? Loc.T("lists.emptySearch")
        : IsHistory ? Loc.T("lists.emptyHistory")
        : Loc.T("lists.empty");

    /// <summary>The song that the middle zone shows: the selected item.</summary>
    public event EventHandler<Song?>? SongSelected;

    partial void OnSelectedEntryChanged(ListEntry? value)
    {
        _loading = true;
        ListName = value?.List?.Name ?? "";
        ListQuery = value?.List?.Query ?? "";
        ListTitleOnly = value?.List?.TitleOnly ?? false;
        _loading = false;
        AddError = "";
        PickedEntry = VisibleEntries.FirstOrDefault(e => ReferenceEquals(e, value));
        LoadItems();
        OnPropertyChanged(nameof(HasSelection));
        OnPropertyChanged(nameof(IsRealList));
        OnPropertyChanged(nameof(IsHistory));
        OnPropertyChanged(nameof(IsSongList));
        OnPropertyChanged(nameof(IsSearchList));
        OnPropertyChanged(nameof(KindLabel));
        OnPropertyChanged(nameof(EmptyText));
    }

    partial void OnAddErrorChanged(string value) => OnPropertyChanged(nameof(HasAddError));

    partial void OnListQueryChanged(string value) => RestartQuery();

    partial void OnListTitleOnlyChanged(bool value) => RestartQuery();

    private void RestartQuery()
    {
        if (_loading || _queryTimer is null)
        {
            return;
        }
        _queryTimer.Stop();
        _queryTimer.Start();
    }

    private void SaveQuery()
    {
        if (SelectedEntry?.List is not { IsSearch: true } entry)
        {
            return;
        }
        var list = _host.Store.Lists.FirstOrDefault(l => l.Id == entry.Id);
        if (list is not null && (list.Query != ListQuery.Trim() || list.TitleOnly != ListTitleOnly))
        {
            _host.Store.SaveList(list with { Query = ListQuery.Trim(), TitleOnly = ListTitleOnly });
        }
    }

    /// <summary>Selects a list, for example after "Save as list" in the library.</summary>
    public void Select(Guid id)
    {
        Reload();
        SelectedEntry = Entries.FirstOrDefault(e => e.List?.Id == id) ?? SelectedEntry;
    }

    partial void OnSelectedItemChanged(SongItem? value) => SongSelected?.Invoke(this, value?.Song);

    partial void OnListNameChanged(string value)
    {
        if (SelectedEntry?.List is { } list && value.Trim().Length > 0 && value.Trim() != list.Name)
        {
            _host.Store.SaveList(list with { Name = value.Trim() });
        }
    }

    public void Reload()
    {
        var selectedId = SelectedEntry?.List?.Id;
        var wasHistory = SelectedEntry?.IsHistory == true;
        Entries.Clear();
        Entries.Add(new ListEntry(null, Loc.T("lists.history"), _host.History.Songs.Count));
        foreach (var list in _host.Store.Lists.OrderByDescending(l => l.Created))
        {
            Entries.Add(new ListEntry(list, list.Name, SongsOf(list).Count));
        }
        SelectedEntry = wasHistory
            ? Entries[0]
            : Entries.FirstOrDefault(e => e.List?.Id == selectedId && selectedId is not null)
                ?? Entries.Skip(1).FirstOrDefault()
                ?? Entries[0];
        ApplyFilter();
        LoadItems();
    }

    private void LoadItems()
    {
        var selected = SelectedItem?.Position;
        Items.Clear();
        foreach (var (song, i) in CurrentSongs().Select((s, i) => (s, i)))
        {
            Items.Add(new SongItem(song, "", Position: i));
        }
        SelectedItem = selected is { } p && p < Items.Count ? Items[p] : Items.FirstOrDefault();
        OnPropertyChanged(nameof(HasItems));
        OnPropertyChanged(nameof(CountLabel));
    }

    /// <summary>The songs of a list: the kept songs, or the current results of the search.</summary>
    private List<Song> SongsOf(SongList list) =>
        list.IsSearch
            ? _host.Index.Search(list.Query, list.TitleOnly).Select(h => h.Song).ToList()
            : list.SongIds.Select(_host.Store.FindSong).OfType<Song>().ToList();

    private List<Song> CurrentSongs()
    {
        if (SelectedEntry is null)
        {
            return [];
        }
        if (SelectedEntry.IsHistory)
        {
            return _host.History.Songs.ToList();
        }
        var list = _host.Store.Lists.FirstOrDefault(l => l.Id == SelectedEntry.List!.Id);
        return list is null ? [] : SongsOf(list);
    }

    public PresentationSource SourceOfCurrent() =>
        new(
            SelectedEntry?.IsHistory == true
                ? Loc.T("lists.history")
                : Loc.F("source.list", SelectedEntry?.Name),
            CurrentSongs()
        );

    [RelayCommand]
    private void NewList()
    {
        var list = _host.Store.SaveList(
            SongList.Create(Loc.F("lists.newName", DateTime.Now.ToString("dd.MM.yyyy"))) with
            {
                Author = Environment.UserName,
            }
        );
        ActionTrail.Add("Lists: new list");
        SelectedEntry = Entries.FirstOrDefault(e => e.List?.Id == list.Id);
    }

    [RelayCommand]
    private void DeleteList()
    {
        if (SelectedEntry?.List is not { } list)
        {
            return;
        }
        var deleted = _host.Store.DeleteList(list.Id);
        ActionTrail.Add("Lists: delete list");
        if (deleted is not null)
        {
            _toast(Loc.F("lists.deleted", deleted.Name), () => _host.Store.SaveList(deleted));
        }
    }

    [RelayCommand]
    private void SaveHistory()
    {
        if (_host.History.Songs.Count == 0)
        {
            return;
        }
        var name = Loc.F(
            "lists.historyName",
            DateTime.Now.ToString("dddd, dd.MM.yyyy", Loc.Instance.Culture)
        );
        var list = _host.Store.SaveList(
            SongList.Create(name, _host.History.Songs.Select(s => s.Id)) with
            {
                Author = Environment.UserName,
            }
        );
        SelectedEntry = Entries.FirstOrDefault(e => e.List?.Id == list.Id);
        _toast(Loc.F("lists.historySaved", name), null);
    }

    /// <summary>Makes a song list with the current songs of a search list.</summary>
    [RelayCommand]
    private void CopyAsSongList()
    {
        if (SelectedEntry?.List is not { IsSearch: true } search)
        {
            return;
        }
        var list = _host.Store.SaveList(
            SongList.Create(search.Name, CurrentSongs().Select(s => s.Id)) with
            {
                Author = Environment.UserName,
            }
        );
        ActionTrail.Add("Lists: copy search as song list");
        Select(list.Id);
        _toast(Loc.F("lists.copied", list.Name), null);
    }

    [RelayCommand]
    private void AddByNumber()
    {
        if (SelectedEntry?.List is not { IsSearch: false })
        {
            return;
        }
        if (
            !int.TryParse(NumberToAdd.Trim(), out var number)
            || _host.Store.FindByNumber(number) is not { } song
        )
        {
            AddError = Loc.F("lists.notFound", NumberToAdd.Trim());
            return;
        }
        AddSong(song);
        NumberToAdd = "";
        AddError = "";
    }

    /// <summary>Adds a song after the selected item, or at the end.</summary>
    public void AddSong(Song song)
    {
        if (SelectedEntry?.List is not { IsSearch: false } entry)
        {
            return;
        }
        var list = _host.Store.Lists.First(l => l.Id == entry.Id);
        var ids = list.SongIds.ToList();
        var at = SelectedItem is { Position: >= 0 } item ? item.Position + 1 : ids.Count;
        ids.Insert(Math.Min(at, ids.Count), song.Id);
        _host.Store.SaveList(list with { SongIds = ids });
        SelectedItem = Items.ElementAtOrDefault(at);
    }

    /// <summary>Adds a song to a list from another place, for example the library.</summary>
    public void AddSongTo(SongList target, Song song)
    {
        var list = _host.Store.Lists.First(l => l.Id == target.Id);
        _host.Store.SaveList(list with { SongIds = [.. list.SongIds, song.Id] });
        _toast(Loc.F("lists.added", song.Number, list.Name), null);
    }

    [RelayCommand]
    private void RemoveItem()
    {
        if (
            SelectedEntry?.List is not { IsSearch: false } entry
            || SelectedItem is not { Position: >= 0 } item
        )
        {
            return;
        }
        var list = _host.Store.Lists.First(l => l.Id == entry.Id);
        var ids = list.SongIds.ToList();
        ids.RemoveAt(item.Position);
        _host.Store.SaveList(list with { SongIds = ids });
        _toast(Loc.F("lists.removed", item.Number), () => _host.Store.SaveList(list));
    }

    [RelayCommand]
    private void MoveUp() => Move(-1);

    [RelayCommand]
    private void MoveDown() => Move(+1);

    private void Move(int direction)
    {
        if (
            SelectedEntry?.List is not { IsSearch: false } entry
            || SelectedItem is not { Position: >= 0 } item
        )
        {
            return;
        }
        var list = _host.Store.Lists.First(l => l.Id == entry.Id);
        var ids = list.SongIds.ToList();
        var to = item.Position + direction;
        if (to < 0 || to >= ids.Count)
        {
            return;
        }
        (ids[item.Position], ids[to]) = (ids[to], ids[item.Position]);
        _host.Store.SaveList(list with { SongIds = ids });
        SelectedItem = Items.ElementAtOrDefault(to);
    }
}
