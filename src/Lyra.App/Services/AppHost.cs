using Lyra.App.Presentation;
using Lyra.Core;
using Lyra.Core.Model;
using Lyra.Core.Search;
using Lyra.Core.Settings;
using Lyra.Core.Storage;

namespace Lyra.App.Services;

/// <summary>The services of the running app. Made once at start.</summary>
public sealed class AppHost
{
    public static AppHost Current { get; private set; } = null!;

    private AppHost(
        SettingsStore settingsStore,
        AppSettings settings,
        LyraStore store,
        string version
    )
    {
        SettingsStore = settingsStore;
        Settings = settings;
        Store = store;
        Version = version;
        Index = new SongIndex(store.Songs);
        Presentation = new PresentationState
        {
            Mode = settings.PresentationMode,
            ThemeResolver = store.ThemeFor,
        };
        Presentation.ThemeById = id => Store.Themes.FirstOrDefault(t => t.Id == id);
        Pictures.Resolve = store.ImagePath;
        Attach(store);
    }

    private void Attach(LyraStore store) =>
        store.Changed += (_, change) =>
        {
            if (change.HasFlag(StoreChange.Songs))
            {
                Index = new SongIndex(store.Songs);
                IndexChanged?.Invoke(this, EventArgs.Empty);
            }
            if (Presentation.Song is { } live)
            {
                Presentation.Refresh(store.FindSong(live.Id));
            }
            StoreChanged?.Invoke(this, change);
        };

    public event EventHandler<StoreChange>? StoreChanged;

    public string Version { get; }
    public SettingsStore SettingsStore { get; }
    public AppSettings Settings { get; private set; }
    public LyraStore Store { get; private set; }
    public SongIndex Index { get; private set; }
    public PresentationState Presentation { get; }
    public SessionHistory History { get; } = new();

    public event EventHandler? IndexChanged;
    public event EventHandler? SettingsChanged;

    public string DataFolder =>
        string.IsNullOrWhiteSpace(Settings.DataFolder)
            ? LyraPaths.DefaultDataFolder
            : Settings.DataFolder;

    public static AppHost Start(string version)
    {
        var settingsStore = new SettingsStore(LyraPaths.SettingsFile);
        var settings = settingsStore.Load();
        var folder = string.IsNullOrWhiteSpace(settings.DataFolder)
            ? LyraPaths.DefaultDataFolder
            : settings.DataFolder;
        var store = LyraStore.Open(folder, version, SampleData.Load);
        Current = new AppHost(settingsStore, settings, store, version);
        return Current;
    }

    public void UpdateSettings(Func<AppSettings, AppSettings> change)
    {
        Settings = change(Settings);
        SettingsStore.Save(Settings);
        Presentation.Mode = Settings.PresentationMode;
        SettingsChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Opens the data folder again, after a restore or a change of the folder.</summary>
    public void Reload()
    {
        Presentation.Clear();
        Store = LyraStore.Open(DataFolder, Version, SampleData.Load);
        Presentation.ThemeResolver = Store.ThemeFor;
        Pictures.Resolve = Store.ImagePath;
        Index = new SongIndex(Store.Songs);
        Attach(Store);
        IndexChanged?.Invoke(this, EventArgs.Empty);
        StoreReplaced?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? StoreReplaced;
}

/// <summary>The songs shown in this session, oldest first. A song shown again moves to the end.</summary>
public sealed class SessionHistory
{
    private readonly List<Song> _songs = [];

    public IReadOnlyList<Song> Songs => _songs;

    public event EventHandler? Changed;

    public void Add(Song song)
    {
        _songs.RemoveAll(s => s.Id == song.Id);
        _songs.Add(song);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
