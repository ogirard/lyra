namespace Lyra.Core.Backup;

/// <summary>
/// manifest.json at the root of each backup ZIP. Readers ignore unknown fields, so that a newer
/// Lyra can add fields. <see cref="FormatVersion"/> describes the ZIP layout, and
/// <see cref="DataVersion"/> describes the data files in it.
/// </summary>
public sealed record BackupManifest
{
    public const string FormatName = "lyra-backup";
    public const int CurrentFormatVersion = 1;

    public string Format { get; init; } = FormatName;
    public int FormatVersion { get; init; } = CurrentFormatVersion;
    public DateTimeOffset CreatedUtc { get; init; }
    public string AppVersion { get; init; } = "";
    public int DataVersion { get; init; }
    public string Label { get; init; } = "";
    public string Machine { get; init; } = "";
    public BackupCounts Counts { get; init; } = new();
    public IReadOnlyList<BackupFileEntry> Files { get; init; } = [];
}

public sealed record BackupCounts
{
    public int Songs { get; init; }
    public int Themes { get; init; }
    public int Lists { get; init; }
}

public sealed record BackupFileEntry
{
    public required string Path { get; init; }
    public long Bytes { get; init; }
    public string Sha256 { get; init; } = "";
}
