using System.Security.Cryptography;
using System.Text.Json;
using Lyra.Core.Updates;

namespace Lyra.Web;

/// <summary>
/// The release in the image: Lyra.exe, its hash and the release notes. The files are read once
/// at start, because they do not change while the container runs.
/// </summary>
public sealed class ReleaseFiles
{
    public const string ExeName = "Lyra.exe";

    private ReleaseFiles(string? exePath, UpdateInfo info)
    {
        ExePath = exePath;
        Info = info;
    }

    public string? ExePath { get; }

    public UpdateInfo Info { get; }

    public bool HasExe => ExePath is not null;

    public static ReleaseFiles Load(string downloadDir, string version, string? notesFile)
    {
        var exe = Path.Combine(downloadDir, ExeName);
        var notes = ReadNotes(notesFile, version);
        if (!File.Exists(exe))
        {
            return new ReleaseFiles(null, new UpdateInfo { Version = version, Notes = notes });
        }
        using var stream = File.OpenRead(exe);
        var sha = Convert.ToHexStringLower(SHA256.HashData(stream));
        return new ReleaseFiles(
            exe,
            new UpdateInfo
            {
                Version = version,
                File = ExeName,
                Bytes = new FileInfo(exe).Length,
                Sha256 = sha,
                Notes = notes,
            }
        );
    }

    /// <summary>Reads release-notes.json: { "0.1.0": { "de": "...", "en": "..." } }.</summary>
    public static Dictionary<string, string> ReadNotes(string? file, string version)
    {
        if (file is null || !File.Exists(file))
        {
            return [];
        }
        var all = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(
            File.ReadAllText(file)
        );
        return all is not null && all.TryGetValue(version, out var notes) ? notes : [];
    }
}
