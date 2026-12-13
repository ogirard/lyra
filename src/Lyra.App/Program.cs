using System.Reflection;
using Avalonia;
using Lyra.App.Services;
using Lyra.Core;
using Lyra.Core.Diagnostics;

namespace Lyra.App;

internal static class Program
{
    public static string Version { get; } = ReadVersion();

    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Length > 0 && Cli.IsCommand(args[0]))
        {
            return Cli.Run(args, Version);
        }

        using var instance = SingleInstance.TryAcquire();
        if (instance is null)
        {
            SingleInstance.ActivateRunning();
            return 0;
        }

        Log.Initialize(LyraPaths.LogsDir);
        Log.Info($"Lyra {Version} starts.");
        CrashHandler.InstallGlobal();
        var abandoned = RunMarker.FindAbandoned(LyraPaths.RunningDir);
        foreach (var marker in abandoned)
        {
            Log.Warn($"The last run did not end normally ({Path.GetFileName(marker)}).");
            TryDelete(marker);
        }
        using var run = RunMarker.Create(
            LyraPaths.RunningDir,
            $"Lyra {Version}, started {DateTimeOffset.Now:O}"
        );
        try
        {
            return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        catch (Exception ex)
        {
            CrashHandler.WriteFatal(ex, "Main");
            return 1;
        }
        finally
        {
            Log.Info("Lyra ends.");
        }
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UsePlatformDetect().WithInterFont().LogToTrace();

    private static string ReadVersion()
    {
        var info = typeof(Program)
            .Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion
            ?? "0.0.0";
        var plus = info.IndexOf('+');
        return plus < 0 ? info : info[..plus];
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            // Keep it.
        }
    }
}
