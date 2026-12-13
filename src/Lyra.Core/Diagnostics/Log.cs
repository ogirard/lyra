using System.Collections.Concurrent;
using System.Globalization;

namespace Lyra.Core.Diagnostics;

/// <summary>
/// A small file log: one file for each day in the logs folder, the newest 14 files are kept.
/// The log also keeps the last 200 lines in memory for a crash report.
/// </summary>
public static class Log
{
    private static readonly object Gate = new();
    private static readonly ConcurrentQueue<string> Recent = new();
    private static string? _dir;

    public static void Initialize(string dir)
    {
        lock (Gate)
        {
            _dir = dir;
            try
            {
                Directory.CreateDirectory(dir);
                foreach (
                    var old in Directory
                        .EnumerateFiles(dir, "lyra-*.log")
                        .OrderDescending()
                        .Skip(14)
                )
                {
                    File.Delete(old);
                }
            }
            catch (IOException)
            {
                // A log problem must never stop the app.
            }
        }
    }

    public static string? LogDir => _dir;

    public static void Info(string message) => Write("INFO", message);

    public static void Warn(string message) => Write("WARN", message);

    public static void Error(string message, Exception? ex = null) =>
        Write("ERROR", ex is null ? message : $"{message}\n{ex}");

    /// <summary>The last lines of the log, oldest first.</summary>
    public static IReadOnlyList<string> RecentLines => Recent.ToArray();

    private static void Write(string level, string message)
    {
        var line =
            $"{DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture)} {level, -5} {message}";
        Recent.Enqueue(line);
        while (Recent.Count > 200 && Recent.TryDequeue(out _)) { }

        lock (Gate)
        {
            if (_dir is null)
            {
                return;
            }
            try
            {
                var file = Path.Combine(_dir, $"lyra-{DateTime.Now:yyyy-MM-dd}.log");
                File.AppendAllText(file, line + Environment.NewLine);
            }
            catch (IOException)
            {
                // A log problem must never stop the app.
            }
        }
    }
}
