namespace Lyra.Core;

/// <summary>The standard places of Lyra on a PC.</summary>
public static class LyraPaths
{
    /// <summary>%LOCALAPPDATA%\Lyra, or the value of LYRA_HOME for tests and screenshots.</summary>
    public static string Home =>
        Environment.GetEnvironmentVariable("LYRA_HOME") is { Length: > 0 } home
            ? Display(home)
            : Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Lyra"
            );

    /// <summary>
    /// The full path with the separator of the system (\ on Windows). An empty or bad path stays
    /// as it is.
    /// </summary>
    public static string Display(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return path;
        }
        try
        {
            return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path.Trim()));
        }
        catch (Exception ex)
            when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return path;
        }
    }

    public static string DefaultDataFolder => Path.Combine(Home, "data");
    public static string SettingsFile => Path.Combine(Home, "settings.json");
    public static string LogsDir => Path.Combine(Home, "logs");
    public static string CrashDir => Path.Combine(Home, "crash");
    public static string RunningDir => Path.Combine(Home, "running");
    public static string SourceFile => Path.Combine(Home, "source.txt");
    public static string UpdateErrorFile => Path.Combine(Home, "update-error.txt");
}
