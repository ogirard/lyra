using System.Security.Cryptography;
using Lyra.Core.Backup;
using Lyra.Core.Markup;
using Lyra.Core.Model;

namespace Lyra.Core.Storage;

/// <summary>
/// All data of one data folder in memory. Each change writes the affected file at once.
/// Before the first change of a day, the store makes a backup in the backups folder.
/// </summary>
public sealed class LyraStore
{
    private readonly object _gate = new();
    private readonly string _appVersion;
    private readonly Func<DateTimeOffset> _clock;
    private List<Song> _songs;
    private List<Theme> _themes;
    private List<SongList> _lists;
    private Guid _defaultThemeId;
    private DateOnly? _lastBackupDay;
    private readonly HashSet<string> _importedThisSession = new(StringComparer.OrdinalIgnoreCase);

    private LyraStore(
        DataFolder folder,
        string appVersion,
        Func<DateTimeOffset> clock,
        SongsFile songs,
        ThemesFile themes,
        ListsFile lists
    )
    {
        Folder = folder;
        _appVersion = appVersion;
        _clock = clock;
        _songs = songs.Songs.ToList();
        _themes = BuiltInThemes.AddMissing(themes.Themes);
        _lists = lists.Lists.ToList();
        _defaultThemeId =
            themes.DefaultThemeId is { } id && _themes.Any(t => t.Id == id) ? id : _themes[0].Id;
    }

    public DataFolder Folder { get; }

    /// <summary>Raised after each change, on the thread that made the change.</summary>
    public event EventHandler<StoreChange>? Changed;

    public IReadOnlyList<Song> Songs
    {
        get
        {
            lock (_gate)
                return _songs.ToList();
        }
    }

    public IReadOnlyList<Theme> Themes
    {
        get
        {
            lock (_gate)
                return _themes.ToList();
        }
    }

    public IReadOnlyList<SongList> Lists
    {
        get
        {
            lock (_gate)
                return _lists.ToList();
        }
    }

    public Guid DefaultThemeId
    {
        get
        {
            lock (_gate)
                return _defaultThemeId;
        }
    }

    public Theme DefaultTheme => ThemeFor(null);

    /// <summary>The theme of the song, or the default theme.</summary>
    public Theme ThemeFor(Song? song)
    {
        lock (_gate)
        {
            var id = song?.ThemeId ?? _defaultThemeId;
            return _themes.FirstOrDefault(t => t.Id == id)
                ?? _themes.First(t => t.Id == _defaultThemeId);
        }
    }

    public Song? FindSong(Guid id)
    {
        lock (_gate)
            return _songs.FirstOrDefault(s => s.Id == id);
    }

    public Song? FindByNumber(int number)
    {
        lock (_gate)
            return _songs.FirstOrDefault(s => s.Number == number);
    }

    /// <summary>The lowest free number above the highest number in use.</summary>
    public int NextFreeNumber()
    {
        lock (_gate)
            return _songs.Count == 0 ? 1 : _songs.Max(s => s.Number) + 1;
    }

    /// <summary>
    /// Opens a data folder. Migrates an old folder. Makes a new folder with
    /// <paramref name="seed"/> when the folder is empty.
    /// </summary>
    public static LyraStore Open(
        string root,
        string appVersion,
        Func<SeedData>? seed = null,
        Func<DateTimeOffset>? clock = null
    )
    {
        var folder = new DataFolder(root);
        Directory.CreateDirectory(folder.Root);
        if (folder.IsEmpty)
        {
            Initialize(folder, appVersion, seed?.Invoke() ?? SeedData.Empty);
        }
        else if (!folder.Exists)
        {
            throw new InvalidDataException(
                $"The folder {folder.Root} has data files but no lyra.json."
            );
        }

        DataMigrations.Run(folder, appVersion);
        return Load(folder, appVersion, clock ?? (() => DateTimeOffset.Now));
    }

    private static LyraStore Load(DataFolder folder, string appVersion, Func<DateTimeOffset> clock)
    {
        T Read<T>(string path, T fallback)
        {
            if (!File.Exists(path))
            {
                return fallback;
            }
            try
            {
                return LyraJson.Deserialize<T>(File.ReadAllText(path));
            }
            catch (System.Text.Json.JsonException ex)
            {
                throw new InvalidDataException(
                    $"The file {path} is damaged ({ex.Message}). Restore a backup from the folder 'backups'.",
                    ex
                );
            }
        }

        var store = new LyraStore(
            folder,
            appVersion,
            clock,
            Read(folder.SongsFile, new SongsFile()),
            Read(folder.ThemesFile, new ThemesFile()),
            Read(folder.ListsFile, new ListsFile())
        );
        store.RemoveUnusedImages();
        return store;
    }

    private static void Initialize(DataFolder folder, string appVersion, SeedData seed)
    {
        var themes = BuiltInThemes.AddMissing(seed.Themes);
        AtomicFile.WriteAllText(
            folder.SongsFile,
            LyraJson.Serialize(new SongsFile { Songs = seed.Songs })
        );
        AtomicFile.WriteAllText(
            folder.ThemesFile,
            LyraJson.Serialize(new ThemesFile { Themes = themes, DefaultThemeId = themes[0].Id })
        );
        AtomicFile.WriteAllText(
            folder.ListsFile,
            LyraJson.Serialize(new ListsFile { Lists = seed.Lists })
        );
        AtomicFile.WriteAllText(
            folder.InfoFile,
            LyraJson.Serialize(
                new DataInfo
                {
                    DataVersion = DataMigrations.CurrentVersion,
                    CreatedWith = appVersion,
                    LastWrittenWith = appVersion,
                }
            )
        );
    }

    // ----- Songs -----

    /// <summary>Adds or replaces a song. The number must be unique.</summary>
    public Song SaveSong(Song song)
    {
        lock (_gate)
        {
            var clash = _songs.FirstOrDefault(s => s.Number == song.Number && s.Id != song.Id);
            if (clash is not null)
            {
                throw new SongNumberTakenException(song.Number, clash.Title);
            }
            var saved = song with { Modified = _clock() };
            if (saved.Created == default)
            {
                saved = saved with { Created = saved.Modified };
            }
            var index = _songs.FindIndex(s => s.Id == song.Id);
            if (index >= 0)
            {
                _songs[index] = saved;
            }
            else
            {
                _songs.Add(saved);
            }
            WriteSongs();
            Raise(StoreChange.Songs);
            return saved;
        }
    }

    /// <summary>Removes a song. Returns the song, so that the caller can undo with <see cref="SaveSong"/>.</summary>
    public Song? DeleteSong(Guid id)
    {
        lock (_gate)
        {
            var song = _songs.FirstOrDefault(s => s.Id == id);
            if (song is null)
            {
                return null;
            }
            _songs.Remove(song);
            WriteSongs();
            Raise(StoreChange.Songs);
            return song;
        }
    }

    /// <summary>Replaces all data at once. Used by the legacy import.</summary>
    public void ReplaceAll(SeedData data, bool keepThemes = false)
    {
        lock (_gate)
        {
            BackupBeforeChange(force: true, label: "before-replace");
            _songs = data.Songs.ToList();
            _lists = data.Lists.ToList();
            if (!keepThemes && data.Themes.Count > 0)
            {
                _themes = BuiltInThemes.AddMissing(data.Themes);
                _defaultThemeId = data.DefaultThemeId ?? _themes[0].Id;
            }
            WriteSongs();
            WriteThemes();
            WriteLists();
            Raise(StoreChange.All);
        }
    }

    /// <summary>Adds songs, themes and lists. Songs whose number is in use are skipped and returned.</summary>
    public IReadOnlyList<Song> Merge(SeedData data)
    {
        lock (_gate)
        {
            BackupBeforeChange(force: true, label: "before-merge");
            var skipped = new List<Song>();
            var numbers = _songs.Select(s => s.Number).ToHashSet();
            foreach (var song in data.Songs)
            {
                if (numbers.Add(song.Number))
                {
                    _songs.Add(song);
                }
                else
                {
                    skipped.Add(song);
                }
            }
            var skippedIds = skipped.Select(s => s.Id).ToHashSet();
            foreach (var list in data.Lists)
            {
                _lists.Add(
                    list with
                    {
                        SongIds = list.SongIds.Where(id => !skippedIds.Contains(id)).ToList(),
                    }
                );
            }
            foreach (var theme in data.Themes.Where(t => _themes.All(x => x.Id != t.Id)))
            {
                _themes.Add(theme);
            }
            WriteSongs();
            WriteThemes();
            WriteLists();
            Raise(StoreChange.All);
            return skipped;
        }
    }

    // ----- Themes -----

    public Theme SaveTheme(Theme theme)
    {
        lock (_gate)
        {
            var index = _themes.FindIndex(t => t.Id == theme.Id);
            if (index >= 0)
            {
                _themes[index] = theme;
            }
            else
            {
                _themes.Add(theme);
            }
            WriteThemes();
            Raise(StoreChange.Themes);
            return theme;
        }
    }

    /// <summary>Removes a theme. The default theme and a built-in theme stay. Songs with this theme use the default.</summary>
    public bool DeleteTheme(Guid id)
    {
        lock (_gate)
        {
            if (id == _defaultThemeId || BuiltInThemes.Contains(id))
            {
                return false;
            }
            if (_themes.RemoveAll(t => t.Id == id) == 0)
            {
                return false;
            }
            var songsChanged = false;
            for (var i = 0; i < _songs.Count; i++)
            {
                if (_songs[i].ThemeId == id)
                {
                    _songs[i] = _songs[i] with { ThemeId = null };
                    songsChanged = true;
                }
            }
            if (songsChanged)
            {
                WriteSongs();
            }
            WriteThemes();
            Raise(StoreChange.Themes);
            return true;
        }
    }

    public void SetDefaultTheme(Guid id)
    {
        lock (_gate)
        {
            if (_themes.All(t => t.Id != id))
            {
                throw new ArgumentException("Unknown theme.", nameof(id));
            }
            _defaultThemeId = id;
            WriteThemes();
            Raise(StoreChange.Themes);
        }
    }

    /// <summary>
    /// Copies a picture into the images folder and returns its key (the file name). The same
    /// content gives the same key, so a picture is never stored twice.
    /// </summary>
    public string ImportImage(string sourcePath)
    {
        var bytes = File.ReadAllBytes(sourcePath);
        var hash = Convert.ToHexStringLower(SHA256.HashData(bytes))[..16];
        var key = $"img-{hash}{Path.GetExtension(sourcePath).ToLowerInvariant()}";
        Directory.CreateDirectory(Folder.ImagesDir);
        var target = Path.Combine(Folder.ImagesDir, key);
        if (!File.Exists(target))
        {
            File.WriteAllBytes(target, bytes);
        }
        lock (_gate)
        {
            _importedThisSession.Add(key);
        }
        return key;
    }

    public string? ImagePath(string key) =>
        string.IsNullOrEmpty(key) ? null : Path.Combine(Folder.ImagesDir, Path.GetFileName(key));

    /// <summary>
    /// Deletes the pictures that no song and no theme uses. A picture imported in this session
    /// stays until the next start, because an open editor can still use it.
    /// </summary>
    public IReadOnlyList<string> RemoveUnusedImages()
    {
        if (!Directory.Exists(Folder.ImagesDir))
        {
            return [];
        }
        HashSet<string> keep;
        lock (_gate)
        {
            keep = new HashSet<string>(_importedThisSession, StringComparer.OrdinalIgnoreCase);
            keep.UnionWith(
                _themes.SelectMany(t => new[] { t.Light, t.Dark }).Select(c => c.BackgroundImage)
            );
            keep.UnionWith(
                _songs
                    .Where(s => s.Text.Contains("<image", StringComparison.OrdinalIgnoreCase))
                    .SelectMany(s => SongDocument.Parse(s.Text).ImageKeys)
            );
        }
        var removed = new List<string>();
        foreach (var file in Directory.EnumerateFiles(Folder.ImagesDir))
        {
            var key = Path.GetFileName(file);
            if (!keep.Contains(key))
            {
                File.Delete(file);
                removed.Add(key);
            }
        }
        return removed;
    }

    // ----- Lists -----

    public SongList SaveList(SongList list)
    {
        lock (_gate)
        {
            var index = _lists.FindIndex(l => l.Id == list.Id);
            if (index >= 0)
            {
                _lists[index] = list;
            }
            else
            {
                _lists.Add(list);
            }
            WriteLists();
            Raise(StoreChange.Lists);
            return list;
        }
    }

    public SongList? DeleteList(Guid id)
    {
        lock (_gate)
        {
            var list = _lists.FirstOrDefault(l => l.Id == id);
            if (list is null)
            {
                return null;
            }
            _lists.Remove(list);
            WriteLists();
            Raise(StoreChange.Lists);
            return list;
        }
    }

    // ----- Files -----

    private void WriteSongs()
    {
        BackupBeforeChange();
        AtomicFile.WriteAllText(
            Folder.SongsFile,
            LyraJson.Serialize(new SongsFile { Songs = _songs })
        );
        TouchInfo();
    }

    private void WriteThemes()
    {
        BackupBeforeChange();
        AtomicFile.WriteAllText(
            Folder.ThemesFile,
            LyraJson.Serialize(
                new ThemesFile { Themes = _themes, DefaultThemeId = _defaultThemeId }
            )
        );
        TouchInfo();
    }

    private void WriteLists()
    {
        BackupBeforeChange();
        AtomicFile.WriteAllText(
            Folder.ListsFile,
            LyraJson.Serialize(new ListsFile { Lists = _lists })
        );
        TouchInfo();
    }

    private void TouchInfo()
    {
        var info = LyraJson.Deserialize<DataInfo>(File.ReadAllText(Folder.InfoFile));
        if (info.LastWrittenWith != _appVersion)
        {
            AtomicFile.WriteAllText(
                Folder.InfoFile,
                LyraJson.Serialize(info with { LastWrittenWith = _appVersion })
            );
        }
    }

    private void BackupBeforeChange(bool force = false, string label = "daily")
    {
        var today = DateOnly.FromDateTime(_clock().LocalDateTime);
        if (!force && _lastBackupDay == today)
        {
            return;
        }
        if (!force && BackupService.HasBackupOf(Folder.BackupsDir, today))
        {
            _lastBackupDay = today;
            return;
        }
        BackupService.Create(Folder, Folder.BackupsDir, _appVersion, label, _clock());
        BackupService.Prune(Folder.BackupsDir, keep: 30);
        _lastBackupDay = today;
    }

    private void Raise(StoreChange change)
    {
        if ((change & (StoreChange.Songs | StoreChange.Themes)) != 0)
        {
            RemoveUnusedImages();
        }
        Changed?.Invoke(this, change);
    }
}

[Flags]
public enum StoreChange
{
    Songs = 1,
    Themes = 2,
    Lists = 4,
    All = Songs | Themes | Lists,
}
