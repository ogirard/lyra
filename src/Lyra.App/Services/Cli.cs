using System.Runtime.InteropServices;
using Lyra.Core;
using Lyra.Core.Legacy;
using Lyra.Core.Settings;
using Lyra.Core.Storage;

namespace Lyra.App.Services;

/// <summary>
/// The command line of Lyra.exe. The EXE is a Windows app, so it attaches to the console of the
/// caller before it writes output.
/// </summary>
public static partial class Cli
{
    private static readonly string[] Commands =
    [
        "import-legacy",
        "--version",
        "-v",
        "--help",
        "-h",
        "/?",
    ];

    public static bool IsCommand(string arg) =>
        Commands.Contains(arg, StringComparer.OrdinalIgnoreCase);

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AttachConsole(int processId);

    public static int Run(string[] args, string version)
    {
        if (OperatingSystem.IsWindows())
        {
            AttachConsole(-1);
        }
        var output = Console.Out;
        output.WriteLine();
        try
        {
            switch (args[0].ToLowerInvariant())
            {
                case "--version" or "-v":
                    output.WriteLine($"Lyra {version}");
                    return 0;
                case "import-legacy":
                    return ImportLegacy(args.Skip(1).ToArray(), version, output);
                default:
                    PrintHelp(output, version);
                    return 0;
            }
        }
        catch (Exception ex)
        {
            output.WriteLine($"Error: {ex.Message}");
            return 1;
        }
        finally
        {
            output.Flush();
        }
    }

    private static void PrintHelp(TextWriter o, string version)
    {
        o.WriteLine($"Lyra {version}");
        o.WriteLine();
        o.WriteLine("Usage:");
        o.WriteLine("  Lyra.exe                         Start the app.");
        o.WriteLine(
            "  Lyra.exe import-legacy <folder>  Import the data of Lyra 2 (lyrasongs.xml, lyrastyles.xml, lists.xml)."
        );
        o.WriteLine(
            "      --replace   Replace all data in the data folder (default for an empty folder)."
        );
        o.WriteLine("      --merge     Add songs with a free number. Keep the current data.");
        o.WriteLine("      --dry-run   Read and check only. Write nothing.");
        o.WriteLine(
            "      --data <d>  Use this data folder instead of the folder in the settings."
        );
        o.WriteLine("  Lyra.exe --version               Show the version.");
    }

    private static int ImportLegacy(string[] args, string version, TextWriter o)
    {
        string? folder = null;
        string? dataFolder = null;
        ImportMode? mode = null;
        var dryRun = false;
        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i].ToLowerInvariant())
            {
                case "--replace":
                    mode = ImportMode.Replace;
                    break;
                case "--merge":
                    mode = ImportMode.Merge;
                    break;
                case "--dry-run":
                    dryRun = true;
                    break;
                case "--data" when i + 1 < args.Length:
                    dataFolder = args[++i];
                    break;
                default:
                    folder ??= args[i];
                    break;
            }
        }
        if (folder is null || !Directory.Exists(folder))
        {
            o.WriteLine(
                "Give the folder of Lyra 2, for example: Lyra.exe import-legacy \"C:\\Lyra\\data\" --dry-run"
            );
            return 2;
        }

        var settings = new SettingsStore(LyraPaths.SettingsFile).Load();
        dataFolder ??= string.IsNullOrWhiteSpace(settings.DataFolder)
            ? LyraPaths.DefaultDataFolder
            : settings.DataFolder;
        o.WriteLine($"Legacy folder: {Path.GetFullPath(folder)}");
        o.WriteLine($"Data folder:   {Path.GetFullPath(dataFolder)}");

        LyraStore? store = null;
        if (!dryRun)
        {
            var isNew = new DataFolder(dataFolder).IsEmpty;
            store = LyraStore.Open(dataFolder, version);
            if (mode is null)
            {
                if (!isNew && store.Songs.Count > 0)
                {
                    o.WriteLine();
                    o.WriteLine(
                        $"The data folder has {store.Songs.Count} songs. Add --replace or --merge."
                    );
                    return 2;
                }
                mode = ImportMode.Replace;
            }
            if (mode == ImportMode.Replace && store.Songs.Count > 0)
            {
                o.WriteLine("A backup of the current data is in the folder 'backups'.");
            }
        }

        var report = LegacyImport.Run(folder, store, mode ?? ImportMode.Replace, dryRun);
        o.WriteLine();
        o.WriteLine(dryRun ? "Check only. Nothing was written." : $"Import done ({mode}).");
        o.WriteLine($"  Songs:         {report.Songs}");
        o.WriteLine($"  Anchors:       {report.Anchors}");
        o.WriteLine($"  Translations:  {report.Translations}");
        o.WriteLine($"  Themes:        {report.Themes}");
        o.WriteLine($"  Lists:         {report.Lists} ({report.ListEntries} entries)");
        o.WriteLine($"  Repaired text: {report.RepairedTexts}");
        o.WriteLine($"  Trimmed text:  {report.TrimmedTexts}");
        if (report.Warnings.Count > 0)
        {
            o.WriteLine();
            o.WriteLine($"Warnings ({report.Warnings.Count}):");
            foreach (var w in report.Warnings)
            {
                o.WriteLine("  - " + w);
            }
        }
        return 0;
    }
}
