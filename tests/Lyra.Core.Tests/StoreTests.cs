using Lyra.Core.Backup;
using Lyra.Core.Model;
using Lyra.Core.Storage;

namespace Lyra.Core.Tests;

public class StoreTests
{
    private static readonly DateTimeOffset Day1 = new(2026, 12, 13, 9, 0, 0, TimeSpan.FromHours(1));

    [Fact]
    public void New_folder_gets_seed_data_and_built_in_themes()
    {
        using var dir = new TempDir();
        var store = LyraStore.Open(dir.Path, "1.0.0", () =>
            new SeedData { Songs = [Song.Create(1, "A")] }
        );

        Assert.Single(store.Songs);
        Assert.Equal(3, store.Themes.Count);
        Assert.Equal(BuiltInThemes.NightId, store.DefaultThemeId);
        Assert.True(File.Exists(Path.Combine(dir.Path, "lyra.json")));
    }

    [Fact]
    public void Changes_persist_and_reload()
    {
        using var dir = new TempDir();
        var store = LyraStore.Open(dir.Path, "1.0.0");
        var song = store.SaveSong(Song.Create(5, "Fünf", "Text mit Ümlaut"));
        store.SaveList(SongList.Create("Sonntag", [song.Id, song.Id]));

        var again = LyraStore.Open(dir.Path, "1.0.0");
        Assert.Equal("Text mit Ümlaut", again.FindByNumber(5)!.Text);
        Assert.Equal(2, again.Lists.Single().SongIds.Count);
        Assert.Contains("Ümlaut", File.ReadAllText(Path.Combine(dir.Path, "songs.json")));
    }

    [Fact]
    public void Number_must_be_unique()
    {
        using var dir = new TempDir();
        var store = LyraStore.Open(dir.Path, "1.0.0");
        store.SaveSong(Song.Create(7, "A"));
        var ex = Assert.Throws<SongNumberTakenException>(() => store.SaveSong(Song.Create(7, "B")));
        Assert.Equal("A", ex.Title);
    }

    [Fact]
    public void Delete_returns_the_song_for_undo()
    {
        using var dir = new TempDir();
        var store = LyraStore.Open(dir.Path, "1.0.0");
        var song = store.SaveSong(Song.Create(1, "A"));
        var deleted = store.DeleteSong(song.Id);
        Assert.Empty(store.Songs);
        store.SaveSong(deleted!);
        Assert.Equal(song.Id, store.Songs.Single().Id);
    }

    [Fact]
    public void First_change_of_a_day_makes_one_backup()
    {
        using var dir = new TempDir();
        var now = Day1;
        var store = LyraStore.Open(dir.Path, "1.0.0", clock: () => now);
        store.SaveSong(Song.Create(1, "A"));
        store.SaveSong(Song.Create(2, "B"));
        Assert.Single(BackupService.List(store.Folder.BackupsDir));

        now = Day1.AddDays(1);
        store.SaveSong(Song.Create(3, "C"));
        Assert.Equal(2, BackupService.List(store.Folder.BackupsDir).Count);
    }

    [Fact]
    public void Deleting_a_theme_moves_its_songs_to_the_default()
    {
        using var dir = new TempDir();
        var store = LyraStore.Open(dir.Path, "1.0.0");
        var own = store.SaveTheme(BuiltInThemes.Paper with { Id = Guid.NewGuid(), Name = "Own" });
        var song = store.SaveSong(Song.Create(1, "A") with { ThemeId = own.Id });
        Assert.False(store.DeleteTheme(store.DefaultThemeId));
        Assert.False(store.DeleteTheme(BuiltInThemes.PaperId));
        Assert.True(store.DeleteTheme(own.Id));
        Assert.Null(store.FindSong(song.Id)!.ThemeId);
        Assert.Equal(store.DefaultTheme, store.ThemeFor(store.FindSong(song.Id)));
    }

    [Fact]
    public void Built_in_themes_stay_after_a_replace_and_a_reload()
    {
        using var dir = new TempDir();
        var store = LyraStore.Open(dir.Path, "1.0.0");
        var legacy = BuiltInThemes.Night with { Id = Guid.NewGuid(), Name = "Legacy" };
        store.ReplaceAll(new SeedData { Themes = [legacy], DefaultThemeId = legacy.Id });

        var again = LyraStore.Open(dir.Path, "1.0.0");
        Assert.Equal(legacy.Id, again.DefaultThemeId);
        Assert.Equal(
            ["Legacy", "Nacht", "Papier", "See"],
            again.Themes.Select(t => t.Name).ToArray()
        );
    }

    [Fact]
    public void Merge_skips_numbers_in_use()
    {
        using var dir = new TempDir();
        var store = LyraStore.Open(dir.Path, "1.0.0");
        store.SaveSong(Song.Create(1, "Old"));
        var skipped = store.Merge(
            new SeedData { Songs = [Song.Create(1, "New"), Song.Create(2, "Two")] }
        );
        Assert.Single(skipped);
        Assert.Equal("Old", store.FindByNumber(1)!.Title);
        Assert.NotNull(store.FindByNumber(2));
    }

    [Fact]
    public void Folder_with_data_but_no_info_file_is_refused()
    {
        using var dir = new TempDir();
        File.WriteAllText(Path.Combine(dir.Path, "songs.json"), "{}");
        Assert.Throws<InvalidDataException>(() => LyraStore.Open(dir.Path, "1.0.0"));
    }

    [Fact]
    public void A_damaged_file_gives_a_clear_error_and_changes_nothing()
    {
        using var dir = new TempDir();
        LyraStore.Open(dir.Path, "1.0.0", () => SeedData.Empty);
        var songs = Path.Combine(dir.Path, "songs.json");
        File.WriteAllText(songs, "{ \"songs\": [ { broken");

        var ex = Assert.Throws<InvalidDataException>(() => LyraStore.Open(dir.Path, "1.0.0"));

        Assert.Contains("songs.json", ex.Message);
        Assert.Equal("{ \"songs\": [ { broken", File.ReadAllText(songs));
    }

    [Fact]
    public void Display_uses_the_separator_of_the_system()
    {
        var mixed = Path.GetTempPath().TrimEnd('\\', '/') + "/lyra/home/data/";
        var shown = LyraPaths.Display(mixed);

        if (OperatingSystem.IsWindows())
        {
            Assert.DoesNotContain('/', shown);
        }
        Assert.EndsWith(Path.Combine("lyra", "home", "data"), shown);
        Assert.Equal("", LyraPaths.Display(""));
    }

    [Fact]
    public void The_same_picture_gets_the_same_key()
    {
        using var dir = new TempDir();
        var store = LyraStore.Open(dir.Path, "1.0.0");
        var a = Path.Combine(dir.Sub("in"), "a.JPG");
        File.WriteAllBytes(a, [1, 2, 3]);
        var b = Path.Combine(dir.Path, "in", "b.jpg");
        File.WriteAllBytes(b, [1, 2, 3]);

        var key = store.ImportImage(a);

        Assert.Equal(key, store.ImportImage(b));
        Assert.StartsWith("img-", key);
        Assert.EndsWith(".jpg", key);
        Assert.True(File.Exists(store.ImagePath(key)));
    }

    [Fact]
    public void Unused_pictures_go_at_the_next_start_and_used_ones_stay()
    {
        using var dir = new TempDir();
        var store = LyraStore.Open(dir.Path, "1.0.0");
        var source = Path.Combine(dir.Sub("in"), "p.png");
        File.WriteAllBytes(source, [1]);
        var inSong = store.ImportImage(source);
        File.WriteAllBytes(source, [2]);
        var inTheme = store.ImportImage(source);
        File.WriteAllBytes(source, [3]);
        var unused = store.ImportImage(source);
        store.SaveSong(Song.Create(1, "A", $"<image key=\"{inSong}\" />"));
        store.SaveTheme(
            store.DefaultTheme with
            {
                Light = store.DefaultTheme.Light with { BackgroundImage = inTheme },
            }
        );

        Assert.True(File.Exists(store.ImagePath(unused)));

        LyraStore.Open(dir.Path, "1.0.0");

        Assert.True(File.Exists(store.ImagePath(inSong)));
        Assert.True(File.Exists(store.ImagePath(inTheme)));
        Assert.False(File.Exists(store.ImagePath(unused)));
    }

    [Fact]
    public void A_built_in_theme_has_an_original_and_an_own_theme_has_none()
    {
        Assert.Equal(BuiltInThemes.Paper, BuiltInThemes.Original(BuiltInThemes.PaperId));
        Assert.Null(BuiltInThemes.Original(Guid.NewGuid()));
        Assert.Equal("", BuiltInThemes.Night.Dark.Inverted().BackgroundEnd);
    }
}
