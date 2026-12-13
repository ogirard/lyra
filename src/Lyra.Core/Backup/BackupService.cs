using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using Lyra.Core.Storage;

namespace Lyra.Core.Backup;

/// <summary>Makes, lists and restores backup ZIP files of a data folder.</summary>
public static class BackupService
{
    public const string FilePrefix = "lyra-backup-";
    private const string ManifestName = "manifest.json";
    private const string TimeFormat = "yyyy-MM-dd-HHmmss";

    /// <summary>Writes a backup of the folder into <paramref name="targetDir"/> and returns its path.</summary>
    public static string Create(
        DataFolder folder,
        string targetDir,
        string appVersion,
        string label = "manual",
        DateTimeOffset? now = null
    )
    {
        var time = now ?? DateTimeOffset.Now;
        Directory.CreateDirectory(targetDir);
        var path = Path.Combine(
            targetDir,
            $"{FilePrefix}{time.ToString(TimeFormat, CultureInfo.InvariantCulture)}.zip"
        );
        for (var n = 2; File.Exists(path); n++)
        {
            path = Path.Combine(
                targetDir,
                $"{FilePrefix}{time.ToString(TimeFormat, CultureInfo.InvariantCulture)}-{n}.zip"
            );
        }

        var files = new List<(string Source, string Entry)>();
        foreach (var file in folder.DataFiles.Where(File.Exists))
        {
            files.Add((file, Path.GetFileName(file)));
        }
        if (Directory.Exists(folder.ImagesDir))
        {
            foreach (var image in Directory.EnumerateFiles(folder.ImagesDir))
            {
                files.Add((image, "images/" + Path.GetFileName(image)));
            }
        }

        var entries = new List<BackupFileEntry>();
        var temp = path + ".tmp";
        using (var zip = ZipFile.Open(temp, ZipArchiveMode.Create))
        {
            foreach (var (source, entryName) in files)
            {
                var bytes = File.ReadAllBytes(source);
                var entry = zip.CreateEntry(entryName, CompressionLevel.Optimal);
                using (var stream = entry.Open())
                {
                    stream.Write(bytes);
                }
                entries.Add(
                    new BackupFileEntry
                    {
                        Path = entryName,
                        Bytes = bytes.Length,
                        Sha256 = Convert.ToHexStringLower(SHA256.HashData(bytes)),
                    }
                );
            }

            var manifest = new BackupManifest
            {
                CreatedUtc = time.ToUniversalTime(),
                AppVersion = appVersion,
                DataVersion = ReadDataVersion(folder),
                Label = label,
                Machine = Environment.MachineName,
                Counts = Count(folder),
                Files = entries,
            };
            var manifestEntry = zip.CreateEntry(ManifestName, CompressionLevel.Optimal);
            using var writer = new StreamWriter(manifestEntry.Open());
            writer.Write(LyraJson.Serialize(manifest));
        }
        File.Move(temp, path);
        return path;
    }

    /// <summary>Reads the manifest of a backup file. Throws <see cref="BackupException"/> for a bad file.</summary>
    public static BackupManifest ReadManifest(string zipPath)
    {
        try
        {
            using var zip = ZipFile.OpenRead(zipPath);
            var entry = zip.GetEntry(ManifestName)
                ?? throw new BackupException(
                    BackupProblem.NotABackup,
                    "The file has no manifest.json."
                );
            using var reader = new StreamReader(entry.Open());
            var manifest = LyraJson.Deserialize<BackupManifest>(reader.ReadToEnd());
            if (manifest.Format != BackupManifest.FormatName)
            {
                throw new BackupException(
                    BackupProblem.NotABackup,
                    "The file is not a Lyra backup."
                );
            }
            return manifest;
        }
        catch (BackupException)
        {
            throw;
        }
        catch (Exception ex)
            when (ex is InvalidDataException or System.Text.Json.JsonException or IOException)
        {
            throw new BackupException(
                BackupProblem.NotABackup,
                $"The file is not a Lyra backup: {ex.Message}"
            );
        }
    }

    /// <summary>All backups in a folder, newest first. Files that are not backups are skipped.</summary>
    public static IReadOnlyList<BackupInfo> List(string dir)
    {
        if (!Directory.Exists(dir))
        {
            return [];
        }
        var result = new List<BackupInfo>();
        foreach (var file in Directory.EnumerateFiles(dir, FilePrefix + "*.zip"))
        {
            try
            {
                result.Add(new BackupInfo(file, ReadManifest(file)));
            }
            catch (BackupException)
            {
                // Not a backup: skip it.
            }
        }
        return result.OrderByDescending(b => b.Manifest.CreatedUtc).ToList();
    }

    public static bool HasBackupOf(string dir, DateOnly day) =>
        Directory.Exists(dir)
        && Directory.EnumerateFiles(dir, $"{FilePrefix}{day:yyyy-MM-dd}-*.zip").Any();

    /// <summary>Keeps the newest <paramref name="keep"/> backups in the folder and deletes the others.</summary>
    public static void Prune(string dir, int keep)
    {
        if (!Directory.Exists(dir))
        {
            return;
        }
        foreach (
            var old in Directory
                .EnumerateFiles(dir, FilePrefix + "*.zip")
                .OrderDescending()
                .Skip(keep)
        )
        {
            File.Delete(old);
        }
    }

    /// <summary>
    /// Replaces the data folder with the content of a backup. Checks the backup first and makes a
    /// safety backup of the current data. The caller opens the folder again after this, which
    /// runs the data migration when the backup is older.
    /// </summary>
    /// <returns>The path of the safety backup, or null when the folder was empty.</returns>
    public static string? Restore(
        string zipPath,
        DataFolder folder,
        string appVersion,
        int supportedDataVersion = DataMigrations.CurrentVersion
    )
    {
        var manifest = ReadManifest(zipPath);
        if (manifest.FormatVersion > BackupManifest.CurrentFormatVersion)
        {
            throw new BackupException(
                BackupProblem.FormatTooNew,
                $"The backup has format version {manifest.FormatVersion}. Update Lyra first."
            );
        }
        if (manifest.DataVersion > supportedDataVersion)
        {
            throw new BackupException(
                BackupProblem.DataTooNew,
                $"The backup has data version {manifest.DataVersion}. Update Lyra first."
            );
        }

        var staging = Path.Combine(
            Path.GetTempPath(),
            "lyra-restore-" + Guid.NewGuid().ToString("N")
        );
        try
        {
            ExtractVerified(zipPath, manifest, staging);

            string? safety = null;
            if (!folder.IsEmpty)
            {
                safety = Create(folder, folder.BackupsDir, appVersion, "before-restore");
            }

            foreach (var file in folder.DataFiles.Where(File.Exists))
            {
                File.Delete(file);
            }
            if (Directory.Exists(folder.ImagesDir))
            {
                Directory.Delete(folder.ImagesDir, recursive: true);
            }
            foreach (var entry in manifest.Files)
            {
                var target = Path.Combine(
                    folder.Root,
                    entry.Path.Replace('/', Path.DirectorySeparatorChar)
                );
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(
                    Path.Combine(staging, entry.Path.Replace('/', Path.DirectorySeparatorChar)),
                    target,
                    overwrite: true
                );
            }
            return safety;
        }
        finally
        {
            if (Directory.Exists(staging))
            {
                Directory.Delete(staging, recursive: true);
            }
        }
    }

    private static void ExtractVerified(string zipPath, BackupManifest manifest, string staging)
    {
        using var zip = ZipFile.OpenRead(zipPath);
        foreach (var file in manifest.Files)
        {
            if (file.Path.Contains("..") || Path.IsPathRooted(file.Path))
            {
                throw new BackupException(
                    BackupProblem.Damaged,
                    $"Bad path in the backup: {file.Path}"
                );
            }
            var entry = zip.GetEntry(file.Path)
                ?? throw new BackupException(
                    BackupProblem.Damaged,
                    $"The backup has no {file.Path}."
                );
            using var memory = new MemoryStream();
            using (var stream = entry.Open())
            {
                stream.CopyTo(memory);
            }
            var bytes = memory.ToArray();
            if (
                !string.IsNullOrEmpty(file.Sha256)
                && !Convert
                    .ToHexStringLower(SHA256.HashData(bytes))
                    .Equals(file.Sha256, StringComparison.OrdinalIgnoreCase)
            )
            {
                throw new BackupException(
                    BackupProblem.Damaged,
                    $"The file {file.Path} in the backup is damaged."
                );
            }
            var target = Path.Combine(staging, file.Path.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.WriteAllBytes(target, bytes);
        }
        if (!manifest.Files.Any(f => f.Path == "lyra.json"))
        {
            throw new BackupException(BackupProblem.Damaged, "The backup has no lyra.json.");
        }
    }

    private static int ReadDataVersion(DataFolder folder) =>
        File.Exists(folder.InfoFile)
            ? LyraJson.Deserialize<DataInfo>(File.ReadAllText(folder.InfoFile)).DataVersion
            : 0;

    private static BackupCounts Count(DataFolder folder)
    {
        int CountOf<T>(string path, Func<T, int> count)
        {
            try
            {
                return File.Exists(path)
                    ? count(LyraJson.Deserialize<T>(File.ReadAllText(path)))
                    : 0;
            }
            catch (Exception)
            {
                // The counts are for display only. A file of an older data version may not read.
                return 0;
            }
        }

        return new BackupCounts
        {
            Songs = CountOf<SongsFile>(folder.SongsFile, f => f.Songs.Count),
            Themes = CountOf<ThemesFile>(folder.ThemesFile, f => f.Themes.Count),
            Lists = CountOf<ListsFile>(folder.ListsFile, f => f.Lists.Count),
        };
    }
}
