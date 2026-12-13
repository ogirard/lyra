namespace Lyra.Core.Backup;

/// <summary>A backup file and its manifest.</summary>
public sealed record BackupInfo(string FilePath, BackupManifest Manifest)
{
    public string FileName => Path.GetFileName(FilePath);
}
