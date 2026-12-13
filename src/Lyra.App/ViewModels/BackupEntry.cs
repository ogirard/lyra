using Lyra.App.Services;
using Lyra.Core.Backup;

namespace Lyra.App.ViewModels;

/// <summary>A backup in the list of the settings page.</summary>
public sealed record BackupEntry(BackupInfo Info)
{
    public string DisplayName =>
        Info
            .Manifest.CreatedUtc.ToLocalTime()
            .ToString("dddd, d. MMMM yyyy, HH:mm", Loc.Instance.Culture);

    public string Summary =>
        Loc.F(
            "settings.backup.summary",
            Info.Manifest.Counts.Songs,
            Info.Manifest.Counts.Lists,
            Info.Manifest.Machine,
            Info.Manifest.AppVersion,
            Info.Manifest.Label
        );
}
