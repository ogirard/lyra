using System.Text.Json.Nodes;
using Lyra.Core.Backup;
using Lyra.Core.Model;
using Lyra.Core.Storage;

namespace Lyra.Core.Tests;

public class MigrationTests
{
    private sealed class RenameTitleStep : IDataMigration
    {
        public int FromVersion => 1;
        public string Description => "Upper-case titles";

        public void Apply(MigrationDocuments documents)
        {
            foreach (var song in documents["songs.json"]!["songs"]!.AsArray())
            {
                song!["title"] = song["title"]!.GetValue<string>().ToUpperInvariant();
            }
        }
    }

    private sealed class FailingStep : IDataMigration
    {
        public int FromVersion => 1;
        public string Description => "Fails";

        public void Apply(MigrationDocuments documents)
        {
            documents["songs.json"] = new JsonObject();
            throw new InvalidOperationException("boom");
        }
    }

    [Fact]
    public void Runs_steps_and_makes_a_backup_first()
    {
        using var dir = new TempDir();
        LyraStore.Open(dir.Path, "1.0.0", () => new SeedData { Songs = [Song.Create(1, "abc")] });
        var folder = new DataFolder(dir.Path);

        var result = DataMigrations.Run(folder, "1.1.0", [new RenameTitleStep()], targetVersion: 2);

        Assert.Equal((1, 2), (result.FromVersion, result.ToVersion));
        Assert.NotNull(result.BackupFile);
        Assert.Contains("\"ABC\"", File.ReadAllText(folder.SongsFile));
        Assert.Contains("\"dataVersion\": 2", File.ReadAllText(folder.InfoFile));
        Assert.Equal(1, BackupService.ReadManifest(result.BackupFile!).DataVersion);
    }

    [Fact]
    public void A_failed_step_changes_no_file()
    {
        using var dir = new TempDir();
        LyraStore.Open(dir.Path, "1.0.0", () => new SeedData { Songs = [Song.Create(1, "abc")] });
        var folder = new DataFolder(dir.Path);
        var before = File.ReadAllText(folder.SongsFile);

        Assert.Throws<InvalidOperationException>(() =>
            DataMigrations.Run(folder, "1.1.0", [new FailingStep()], 2)
        );

        Assert.Equal(before, File.ReadAllText(folder.SongsFile));
        Assert.Contains("\"dataVersion\": 1", File.ReadAllText(folder.InfoFile));
    }

    [Fact]
    public void A_newer_folder_is_refused()
    {
        using var dir = new TempDir();
        LyraStore.Open(dir.Path, "1.0.0");
        var folder = new DataFolder(dir.Path);
        File.WriteAllText(folder.InfoFile, "{ \"dataVersion\": 99 }");

        var ex = Assert.Throws<DataTooNewException>(() => LyraStore.Open(dir.Path, "1.0.0"));
        Assert.Equal(99, ex.Found);
    }

    [Fact]
    public void Steps_cover_each_version_up_to_the_current_one()
    {
        for (var v = 1; v < DataMigrations.CurrentVersion; v++)
        {
            Assert.Single(DataMigrations.Steps, s => s.FromVersion == v);
        }
    }
}
