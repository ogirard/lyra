using System.IO.Compression;
using Lyra.Core.Backup;
using Lyra.Core.Model;
using Lyra.Core.Storage;

namespace Lyra.Core.Tests;

public class BackupTests
{
    [Fact]
    public void Backup_has_a_manifest_with_counts_and_hashes()
    {
        using var dir = new TempDir();
        var store = LyraStore.Open(dir.Sub("data"), "1.2.3", () =>
            new SeedData { Songs = [Song.Create(1, "A"), Song.Create(2, "B")] }
        );

        var path = BackupService.Create(store.Folder, dir.Sub("onedrive"), "1.2.3");
        var manifest = BackupService.ReadManifest(path);

        Assert.Equal("lyra-backup", manifest.Format);
        Assert.Equal(1, manifest.FormatVersion);
        Assert.Equal("1.2.3", manifest.AppVersion);
        Assert.Equal(2, manifest.Counts.Songs);
        Assert.Equal(3, manifest.Counts.Themes);
        Assert.All(manifest.Files, f => Assert.Equal(64, f.Sha256.Length));
        Assert.StartsWith("lyra-backup-", Path.GetFileName(path));
    }

    [Fact]
    public void Restore_puts_the_old_data_back_and_keeps_a_safety_backup()
    {
        using var dir = new TempDir();
        var store = LyraStore.Open(dir.Sub("data"), "1.0.0", () =>
            new SeedData { Songs = [Song.Create(1, "Before")] }
        );
        var backup = BackupService.Create(store.Folder, dir.Sub("b"), "1.0.0");
        store.SaveSong(store.FindByNumber(1)! with { Title = "After" });

        var safety = BackupService.Restore(backup, store.Folder, "1.0.0");

        Assert.NotNull(safety);
        Assert.Equal("Before", LyraStore.Open(store.Folder.Root, "1.0.0").FindByNumber(1)!.Title);
    }

    [Fact]
    public void Restore_refuses_a_damaged_file()
    {
        using var dir = new TempDir();
        var store = LyraStore.Open(dir.Sub("data"), "1.0.0", () =>
            new SeedData { Songs = [Song.Create(1, "A")] }
        );
        var backup = BackupService.Create(store.Folder, dir.Sub("b"), "1.0.0");
        using (var zip = ZipFile.Open(backup, ZipArchiveMode.Update))
        {
            zip.GetEntry("songs.json")!.Delete();
            using var writer = new StreamWriter(zip.CreateEntry("songs.json").Open());
            writer.Write("{ \"songs\": [] }");
        }

        var ex = Assert.Throws<BackupException>(() =>
            BackupService.Restore(backup, store.Folder, "1.0.0")
        );
        Assert.Equal(BackupProblem.Damaged, ex.Problem);
        Assert.Single(LyraStore.Open(store.Folder.Root, "1.0.0").Songs);
    }

    [Fact]
    public void Restore_refuses_a_newer_format_or_data_version()
    {
        using var dir = new TempDir();
        var store = LyraStore.Open(dir.Sub("data"), "1.0.0");
        var backup = BackupService.Create(store.Folder, dir.Sub("b"), "1.0.0");
        ReplaceManifest(backup, m => m.Replace("\"formatVersion\": 1", "\"formatVersion\": 2"));
        Assert.Equal(
            BackupProblem.FormatTooNew,
            Assert
                .Throws<BackupException>(() => BackupService.Restore(backup, store.Folder, "1.0.0"))
                .Problem
        );

        var backup2 = BackupService.Create(store.Folder, dir.Sub("c"), "1.0.0");
        ReplaceManifest(backup2, m => m.Replace("\"dataVersion\": 1", "\"dataVersion\": 5"));
        Assert.Equal(
            BackupProblem.DataTooNew,
            Assert
                .Throws<BackupException>(() =>
                    BackupService.Restore(backup2, store.Folder, "1.0.0")
                )
                .Problem
        );
    }

    [Fact]
    public void Manifest_with_unknown_fields_still_reads()
    {
        using var dir = new TempDir();
        var store = LyraStore.Open(dir.Sub("data"), "1.0.0");
        var backup = BackupService.Create(store.Folder, dir.Sub("b"), "1.0.0");
        ReplaceManifest(backup, m =>
            m.Replace("\"format\":", "\"futureField\": { \"x\": 1 },\n  \"format\":")
        );
        Assert.Equal(1, BackupService.ReadManifest(backup).FormatVersion);
    }

    [Fact]
    public void List_skips_files_that_are_not_backups()
    {
        using var dir = new TempDir();
        var target = dir.Sub("b");
        File.WriteAllText(Path.Combine(target, "lyra-backup-2020-01-01-000000.zip"), "not a zip");
        var store = LyraStore.Open(dir.Sub("data"), "1.0.0");
        BackupService.Create(store.Folder, target, "1.0.0");
        Assert.Single(BackupService.List(target));
    }

    private static void ReplaceManifest(string zipPath, Func<string, string> change)
    {
        using var zip = ZipFile.Open(zipPath, ZipArchiveMode.Update);
        var entry = zip.GetEntry("manifest.json")!;
        string text;
        using (var reader = new StreamReader(entry.Open()))
        {
            text = reader.ReadToEnd();
        }
        entry.Delete();
        using var writer = new StreamWriter(zip.CreateEntry("manifest.json").Open());
        writer.Write(change(text));
    }
}
