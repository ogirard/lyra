using System.Globalization;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;

namespace Lyra.Core.Diagnostics;

/// <summary>The facts that go into a crash report.</summary>
public sealed record CrashContext
{
    public required string AppVersion { get; init; }
    public string Exception { get; init; } = "";
    public string Source { get; init; } = "";
    public DateTimeOffset Time { get; init; } = DateTimeOffset.Now;
    public IReadOnlyList<string> Screens { get; init; } = [];
    public string SettingsJson { get; init; } = "";
    public IReadOnlyList<string> RecentActions { get; init; } = [];
    public IReadOnlyList<string> RecentLog { get; init; } = [];
    public string? LogDir { get; init; }

    /// <summary>Data files to add, when the user selects "add my song data".</summary>
    public IReadOnlyList<string> DataFiles { get; init; } = [];
}

/// <summary>Writes a crash report as one ZIP file.</summary>
public static class CrashReport
{
    public static string Write(string dir, CrashContext context)
    {
        Directory.CreateDirectory(dir);
        var path = Path.Combine(
            dir,
            $"lyra-crash-{context.Time.ToString("yyyy-MM-dd-HHmmss", CultureInfo.InvariantCulture)}.zip"
        );
        if (File.Exists(path))
        {
            File.Delete(path);
        }
        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
        Add(zip, "report.txt", Summary(context));
        if (context.SettingsJson.Length > 0)
        {
            Add(zip, "settings.json", context.SettingsJson);
        }
        Add(zip, "recent-log.txt", string.Join(Environment.NewLine, context.RecentLog));
        if (context.LogDir is { } logDir && Directory.Exists(logDir))
        {
            foreach (
                var log in Directory.EnumerateFiles(logDir, "lyra-*.log").OrderDescending().Take(3)
            )
            {
                AddFile(zip, log, "logs/" + Path.GetFileName(log));
            }
        }
        foreach (var file in context.DataFiles.Where(File.Exists))
        {
            AddFile(zip, file, "data/" + Path.GetFileName(file));
        }
        return path;
    }

    public static string Summary(CrashContext c)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Lyra crash report");
        sb.AppendLine($"Time:      {c.Time:yyyy-MM-dd HH:mm:ss zzz}");
        sb.AppendLine($"Version:   {c.AppVersion}");
        sb.AppendLine(
            $"OS:        {RuntimeInformation.OSDescription} ({RuntimeInformation.OSArchitecture})"
        );
        sb.AppendLine($"Runtime:   {RuntimeInformation.FrameworkDescription}");
        sb.AppendLine($"Culture:   {CultureInfo.CurrentUICulture.Name}");
        sb.AppendLine($"Source:    {c.Source}");
        sb.AppendLine();
        sb.AppendLine("Screens:");
        foreach (var s in c.Screens)
        {
            sb.AppendLine("  " + s);
        }
        sb.AppendLine();
        sb.AppendLine("Last actions:");
        foreach (var a in c.RecentActions)
        {
            sb.AppendLine("  " + a);
        }
        sb.AppendLine();
        sb.AppendLine("Exception:");
        sb.AppendLine(c.Exception);
        return sb.ToString();
    }

    private static void Add(ZipArchive zip, string name, string content)
    {
        var entry = zip.CreateEntry(name);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        writer.Write(content);
    }

    private static void AddFile(ZipArchive zip, string path, string name)
    {
        try
        {
            using var input = new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite
            );
            var entry = zip.CreateEntry(name);
            using var output = entry.Open();
            input.CopyTo(output);
        }
        catch (IOException)
        {
            // Skip a file that cannot be read.
        }
    }
}
