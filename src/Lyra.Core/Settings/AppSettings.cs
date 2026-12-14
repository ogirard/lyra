using Lyra.Core.Model;

namespace Lyra.Core.Settings;

public enum AppThemeMode
{
    Auto,
    Light,
    Dark,
}

/// <summary>
/// The settings of this PC. They live in %LOCALAPPDATA%\Lyra\settings.json, outside the data
/// folder, because one of them is the place of the data folder.
/// </summary>
public sealed record AppSettings
{
    /// <summary>"de", "en", or empty for the language of Windows.</summary>
    public string Language { get; init; } = "";
    public AppThemeMode AppTheme { get; init; } = AppThemeMode.Auto;
    public ColorMode PresentationMode { get; init; } = ColorMode.Dark;

    /// <summary>Empty means the default data folder.</summary>
    public string DataFolder { get; init; } = "";

    /// <summary>The folder for manual backups, for example in OneDrive. Empty means not set.</summary>
    public string BackupFolder { get; init; } = "";

    /// <summary>The device name of the projector screen. Empty means "a screen that is not the primary one".</summary>
    public string PresentationScreen { get; init; } = "";

    /// <summary>True gives the Lyra 2 direction: PageUp loads the next song.</summary>
    public bool ReversePageKeys { get; init; }

    public bool ShowNumberSplash { get; init; }
    public double NumberSplashSeconds { get; init; } = 2;

    /// <summary>The address of the update server. Empty means the address of the install.</summary>
    public string UpdateSource { get; init; } = "";
    public bool CheckForUpdates { get; init; } = true;

    public string CrashMailAddress { get; init; } = "";

    /// <summary>Main window placement, "x,y,width,height,maximized".</summary>
    public string WindowPlacement { get; init; } = "";

    /// <summary>Placement of the projector window when it is a normal window (one screen only).</summary>
    public string ProjectorWindowPlacement { get; init; } = "";

    /// <summary>The width of the left column (songs, lists, themes), set with the splitter.</summary>
    public double LeftColumnWidth { get; init; } = 330;

    /// <summary>The width of the live zone, set with the splitter.</summary>
    public double LiveColumnWidth { get; init; } = 400;

    /// <summary>The phone remote: a web page in the local network that controls the live zone.</summary>
    public bool RemoteOn { get; init; }

    /// <summary>The TCP port of the phone remote.</summary>
    public int RemotePort { get; init; } = DefaultRemotePort;

    /// <summary>The secret key of the phone remote. Empty: Lyra makes one when the remote starts.</summary>
    public string RemoteKey { get; init; } = "";

    public const int DefaultRemotePort = 5170;
}
