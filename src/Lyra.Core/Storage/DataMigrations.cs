using System.Text.Json;
using System.Text.Json.Nodes;

namespace Lyra.Core.Storage;

/// <summary>Runs the data migration steps. New steps go at the end of <see cref="Steps"/>.</summary>
public static class DataMigrations
{
    /// <summary>The data version that this build writes.</summary>
    public const int CurrentVersion = 1;

    /// <summary>All steps, in order. Step i changes version i + 1 to version i + 2.</summary>
    public static IReadOnlyList<IDataMigration> Steps { get; } = [];

    public sealed record Result(int FromVersion, int ToVersion, string? BackupFile);

    /// <summary>
    /// Migrates the folder to <paramref name="targetVersion"/>. Makes a backup first.
    /// Refuses a folder with a newer version.
    /// </summary>
    public static Result Run(
        DataFolder folder,
        string appVersion,
        IReadOnlyList<IDataMigration>? steps = null,
        int targetVersion = CurrentVersion
    )
    {
        steps ??= Steps;
        var info = LyraJson.Deserialize<DataInfo>(File.ReadAllText(folder.InfoFile));
        var from = info.DataVersion;
        if (from > targetVersion)
        {
            throw new DataTooNewException(from, targetVersion);
        }
        if (from == targetVersion)
        {
            return new Result(from, from, null);
        }

        var backup = Backup.BackupService.Create(
            folder,
            folder.BackupsDir,
            appVersion,
            $"before-migration-v{from}"
        );

        var documents = new MigrationDocuments();
        foreach (var file in folder.DataFiles)
        {
            documents[Path.GetFileName(file)] = File.Exists(file)
                ? JsonNode.Parse(File.ReadAllText(file))
                : null;
        }

        for (var version = from; version < targetVersion; version++)
        {
            var step = steps.FirstOrDefault(s => s.FromVersion == version)
                ?? throw new InvalidOperationException(
                    $"No migration step from version {version}."
                );
            step.Apply(documents);
        }

        var options = new JsonSerializerOptions(LyraJson.Context.Options) { WriteIndented = true };
        foreach (var (name, node) in documents.Files)
        {
            if (node is null || name.Equals("lyra.json", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            AtomicFile.WriteAllText(Path.Combine(folder.Root, name), node.ToJsonString(options));
        }
        AtomicFile.WriteAllText(
            folder.InfoFile,
            LyraJson.Serialize(
                info with
                {
                    DataVersion = targetVersion,
                    LastWrittenWith = appVersion,
                }
            )
        );
        return new Result(from, targetVersion, backup);
    }
}

public sealed class DataTooNewException(int found, int supported)
    : Exception(
        $"The data folder has version {found}. This Lyra supports version {supported}. Update Lyra."
    )
{
    public int Found { get; } = found;
    public int Supported { get; } = supported;
}
