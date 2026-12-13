using Lyra.Core.Legacy;
using Lyra.Core.Markup;
using Lyra.Core.Model;
using Lyra.Core.Storage;

namespace Lyra.Core.Tests;

public class LegacyImportTests
{
    private static string Fixture => Path.Combine(AppContext.BaseDirectory, "Fixtures", "legacy");

    [Fact]
    public void Reads_and_converts_songs_styles_lists_and_translations()
    {
        var (data, report) = LegacyConverter.Convert(LegacyReader.Read(Fixture));

        Assert.Equal(3, report.Songs);
        Assert.Equal(2, report.Themes);
        Assert.Equal(2, report.Lists);
        Assert.Equal(1, report.Translations);

        var first = data.Songs.Single(s => s.Number == 1);
        Assert.Equal(
            "<anchor name=\"Anfang\" />Erste Zeile\n<aside>nicht gesungen</aside>\n<refrain>Refrain ohne Ende</refrain>",
            first.Text
        );

        var second = data.Songs.Single(s => s.Number == 2);
        Assert.Equal("Bemerkung", second.Remark);
        Assert.StartsWith("Text\t(2x)\n<b>fett</b>", second.Text);
        Assert.Contains(
            "<anchor name=\"Übersetzung (en)\" /><b>Second song</b>\n<b>English</b> text",
            second.Text
        );
        Assert.NotNull(second.ThemeId);

        var odd = data.Songs.Single(s => s.Number == 3009);
        Assert.Equal("Übersetzung", SongDocument.Parse(odd.Text).Anchors.Single().Name);

        var history = data.Lists.Single(l => l.Name.StartsWith("History"));
        Assert.Equal([second.Id, odd.Id, first.Id, second.Id], history.SongIds);
        Assert.Contains(report.Warnings, w => w.Contains("s9999"));
        Assert.Contains(report.Warnings, w => w.Contains("background image"));
        Assert.Equal(1, report.IgnoredOldElements);
        Assert.True(report.RepairedTexts >= 2);
    }

    [Fact]
    public void Styles_become_themes_with_a_light_and_a_dark_set()
    {
        var (data, _) = LegacyConverter.Convert(LegacyReader.Read(Fixture));
        var dark = data.Themes.Single(t => t.Name == "Weiss auf Schwarz");

        Assert.Equal(dark.Id, data.DefaultThemeId);
        Assert.Equal("#FFFFFF", dark.Dark.Text);
        Assert.Equal("#000000", dark.Dark.Background);
        Assert.Equal("#000000", dark.Light.Text);
        Assert.Equal("#FFFFFF", dark.Light.Background);
        Assert.Equal(60, dark.FontSize);

        var image = data.Themes.Single(t => t.Name == "Mit Bild");
        Assert.Equal(TitleMode.NumberAndTitle, image.TitleMode);
        Assert.Equal("#4595D2", image.Light.TitleBackground);
    }

    [Fact]
    public void Replace_import_writes_into_the_store_after_a_backup()
    {
        using var dir = new TempDir();
        var store = LyraStore.Open(dir.Path, "1.0.0", () =>
            new SeedData { Songs = [Song.Create(500, "Sample")] }
        );

        var report = LegacyImport.Run(Fixture, store, ImportMode.Replace, dryRun: false);

        Assert.Equal(3, report.Songs);
        Assert.Null(store.FindByNumber(500));
        Assert.NotNull(store.FindByNumber(3009));
        Assert.NotEmpty(Backup.BackupService.List(store.Folder.BackupsDir));
    }

    [Fact]
    public void Dry_run_changes_nothing()
    {
        using var dir = new TempDir();
        var store = LyraStore.Open(dir.Path, "1.0.0");
        LegacyImport.Run(Fixture, store, ImportMode.Replace, dryRun: true);
        Assert.Empty(store.Songs);
    }

    /// <summary>
    /// Runs only on the dev machine, with the real data of the church. The data never goes into the repo.
    /// </summary>
    [Fact]
    public void Real_data_imports_without_loss()
    {
        var folder = Environment.GetEnvironmentVariable("LYRA_LEGACY_DATA") is { Length: > 0 } env
            ? env
            : @"X:\home\lyra-legacy\current-data";
        if (!File.Exists(Path.Combine(folder, LegacyReader.SongsFile)))
        {
            Assert.Skip("The real legacy data is not on this machine.");
        }

        var legacy = LegacyReader.Read(folder);
        var (data, report) = LegacyConverter.Convert(legacy);

        Assert.Equal(legacy.Songs.Count, data.Songs.Count);
        Assert.Equal(legacy.Styles.Count, data.Themes.Count);
        Assert.Equal(legacy.Lists.Count, data.Lists.Count);
        var legacyAnchors =
            legacy.Songs.Sum(s => CountOf(s.Text, "<jumpmark")) + legacy.Translations.Count;
        Assert.Equal(legacyAnchors, report.Anchors);
        Assert.Equal(legacy.Lists.Sum(l => l.SongIds.Count), report.ListEntries);
        foreach (var song in data.Songs)
        {
            Assert.Equal(song.Text, MarkupWriter.Normalize(song.Text));
        }
    }

    private static int CountOf(string text, string value)
    {
        var count = 0;
        for (
            var i = text.IndexOf(value, StringComparison.Ordinal);
            i >= 0;
            i = text.IndexOf(value, i + 1, StringComparison.Ordinal)
        )
        {
            count++;
        }
        return count;
    }
}
