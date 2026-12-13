using System.IO.Compression;
using Avalonia.Threading;
using Lyra.Core;
using Lyra.Core.Diagnostics;
using Lyra.Core.Settings;

namespace Lyra.App.Services;

/// <summary>
/// Catches errors that no code handles. An error on the UI thread does not stop the app, so that
/// a presentation keeps running. Lyra writes a crash report and shows it in a dialog. A fatal
/// error writes the report, and the next start shows it.
/// </summary>
public static class CrashHandler
{
    private const string PendingFile = "pending.txt";
    private static int _shown;

    /// <summary>Shows the dialog for a report. Set by the app when the main window exists.</summary>
    public static Action<string, bool>? ShowDialog { get; set; }

    public static Func<IReadOnlyList<string>>? Screens { get; set; }

    public static void InstallGlobal()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex)
            {
                WriteFatal(ex, "AppDomain");
            }
        };
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Log.Error("Unobserved task exception.", e.Exception);
            e.SetObserved();
        };
    }

    public static void InstallUiThread()
    {
        Dispatcher.UIThread.UnhandledException += (_, e) =>
        {
            e.Handled = true;
            Report(e.Exception, "UI thread");
        };
    }

    /// <summary>Writes a report and shows the dialog. The app keeps running.</summary>
    public static void Report(Exception ex, string source)
    {
        Log.Error($"Unhandled error ({source}).", ex);
        string path;
        try
        {
            path = CrashReport.Write(LyraPaths.CrashDir, Context(ex, source));
        }
        catch (Exception writeError)
        {
            Log.Error("Cannot write the crash report.", writeError);
            return;
        }
        // Show one dialog at a time. More errors go to the log and the crash folder.
        if (Interlocked.Exchange(ref _shown, 1) == 0 && ShowDialog is { } show)
        {
            Dispatcher.UIThread.Post(() => show(path, false));
        }
    }

    public static void DialogClosed() => Interlocked.Exchange(ref _shown, 0);

    public static void WriteFatal(Exception ex, string source)
    {
        try
        {
            Log.Error($"Fatal error ({source}).", ex);
            var path = CrashReport.Write(LyraPaths.CrashDir, Context(ex, source));
            File.WriteAllText(Path.Combine(LyraPaths.CrashDir, PendingFile), path);
        }
        catch
        {
            // Nothing more is possible here.
        }
    }

    /// <summary>The report of a fatal error in the last run, once.</summary>
    public static string? TakePending()
    {
        var file = Path.Combine(LyraPaths.CrashDir, PendingFile);
        try
        {
            if (!File.Exists(file))
            {
                return null;
            }
            var path = File.ReadAllText(file).Trim();
            File.Delete(file);
            return File.Exists(path) ? path : null;
        }
        catch (IOException)
        {
            return null;
        }
    }

    public static CrashContext Context(
        Exception? ex,
        string source,
        IReadOnlyList<string>? dataFiles = null
    )
    {
        string settings = "";
        try
        {
            settings = File.Exists(LyraPaths.SettingsFile)
                ? File.ReadAllText(LyraPaths.SettingsFile)
                : "";
        }
        catch (IOException)
        {
            // Leave it out.
        }
        IReadOnlyList<string> screens = [];
        try
        {
            screens = Screens?.Invoke() ?? [];
        }
        catch
        {
            // Leave it out.
        }
        return new CrashContext
        {
            AppVersion = Program.Version,
            Exception = ex?.ToString() ?? "",
            Source = source,
            Screens = screens,
            SettingsJson = settings,
            RecentActions = ActionTrail.Recent,
            RecentLog = Log.RecentLines,
            LogDir = Log.LogDir,
            DataFiles = dataFiles ?? [],
        };
    }

    /// <summary>Writes the same report again with the data files of the data folder.</summary>
    public static string AddData(string reportPath)
    {
        var dataDir = AppHost.Current?.DataFolder ?? LyraPaths.DefaultDataFolder;
        var files = new[] { "lyra.json", "songs.json", "themes.json", "lists.json" }
            .Select(f => Path.Combine(dataDir, f))
            .ToList();
        var dir = Path.GetDirectoryName(reportPath)!;
        var name = Path.GetFileNameWithoutExtension(reportPath) + "-with-data.zip";
        var target = Path.Combine(dir, name);
        File.Copy(reportPath, target, overwrite: true);
        using var zip = ZipFile.Open(target, ZipArchiveMode.Update);
        foreach (var file in files.Where(File.Exists))
        {
            zip.CreateEntryFromFile(file, "data/" + Path.GetFileName(file));
        }
        return target;
    }
}
