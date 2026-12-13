using System.IO.Compression;
using Lyra.Core.Diagnostics;

namespace Lyra.Core.Tests;

public class DiagnosticsTests
{
    [Fact]
    public void Crash_report_holds_summary_settings_and_logs()
    {
        using var dir = new TempDir();
        var logs = dir.Sub("logs");
        File.WriteAllText(Path.Combine(logs, "lyra-2026-12-13.log"), "line");
        var path = CrashReport.Write(
            dir.Sub("crash"),
            new CrashContext
            {
                AppVersion = "1.0.0",
                Exception = "System.Exception: boom",
                SettingsJson = "{}",
                LogDir = logs,
                RecentActions = ["Open search"],
            }
        );

        using var zip = ZipFile.OpenRead(path);
        Assert.NotNull(zip.GetEntry("report.txt"));
        Assert.NotNull(zip.GetEntry("settings.json"));
        Assert.NotNull(zip.GetEntry("logs/lyra-2026-12-13.log"));
        using var reader = new StreamReader(zip.GetEntry("report.txt")!.Open());
        var text = reader.ReadToEnd();
        Assert.Contains("boom", text);
        Assert.Contains("Open search", text);
    }

    [Fact]
    public void Run_marker_shows_an_abandoned_run()
    {
        using var dir = new TempDir();
        var marker = RunMarker.Create(dir.Path, "1.0.0");
        Assert.Empty(RunMarker.FindAbandoned(dir.Path));
        marker.Dispose();
        Assert.Empty(RunMarker.FindAbandoned(dir.Path));

        File.WriteAllText(Path.Combine(dir.Path, "run-1-20260101000000.txt"), "old");
        Assert.Single(RunMarker.FindAbandoned(dir.Path));
    }
}
