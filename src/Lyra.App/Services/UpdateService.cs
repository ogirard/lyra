using System.Diagnostics;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Lyra.Core;
using Lyra.Core.Diagnostics;
using Lyra.Core.Updates;

namespace Lyra.App.Services;

/// <summary>Checks the update server at start and installs a new version on request.</summary>
public sealed class UpdateService(AppHost host)
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(10) };

    /// <summary>A dev build never checks. Release builds check when the setting allows it.</summary>
    public static bool IsDevBuild
    {
        get
        {
#if DEBUG
            return true;
#else
            return false;
#endif
        }
    }

    /// <summary>Asks the server for a newer version. A manual check ignores the setting.</summary>
    public async Task<UpdateOffer?> CheckAsync(bool manual = false)
    {
        if (IsDevBuild || !(manual || host.Settings.CheckForUpdates))
        {
            return null;
        }
        var source = UpdateClient.ResolveSource(host.Settings.UpdateSource, LyraPaths.SourceFile);
        if (source is null || !AppVersion.TryParse(host.Version, out var current))
        {
            return null;
        }
        var offer = await new UpdateClient(Http).CheckAsync(source, current);
        Log.Info(
            offer is null
                ? $"Update check: no new version at {source}."
                : $"Update check: {offer.Version} is ready."
        );
        return offer;
    }

    /// <summary>The error of the last failed update, once. Null when there was none.</summary>
    public static string? TakeLastError()
    {
        try
        {
            if (File.Exists(LyraPaths.UpdateErrorFile))
            {
                var text = File.ReadAllText(LyraPaths.UpdateErrorFile).Trim();
                File.Delete(LyraPaths.UpdateErrorFile);
                return text.Length > 0 ? text : null;
            }
        }
        catch (IOException)
        {
            // Show nothing.
        }
        return null;
    }

    public async Task InstallAsync(UpdateOffer offer, IProgress<double> progress)
    {
        var target = Environment.ProcessPath
            ?? throw new InvalidOperationException("Unknown program path.");
        var dir = Path.Combine(LyraPaths.Home, "update");
        Directory.CreateDirectory(dir);
        var newExe = Path.Combine(dir, "Lyra.new.exe");
        Log.Info($"Update: downloading {offer.DownloadUri}.");
        await new UpdateClient(Http).DownloadAsync(offer, newExe, progress);

        var script = Path.Combine(dir, "update-run.ps1");
        File.WriteAllText(
            script,
            UpdateScript.Build(
                Environment.ProcessId,
                newExe,
                target,
                LyraPaths.UpdateErrorFile,
                Path.Combine(LyraPaths.LogsDir, "update.log")
            )
        );
        Log.Info("Update: starting the helper script and quitting.");
        Process.Start(
            new ProcessStartInfo
            {
                FileName = "powershell.exe",
                ArgumentList =
                {
                    "-NoProfile",
                    "-ExecutionPolicy",
                    "Bypass",
                    "-WindowStyle",
                    "Hidden",
                    "-File",
                    script,
                },
                UseShellExecute = false,
                CreateNoWindow = true,
            }
        );
        if (
            Application.Current?.ApplicationLifetime
            is IClassicDesktopStyleApplicationLifetime desktop
        )
        {
            desktop.Shutdown();
        }
    }
}
