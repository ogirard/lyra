namespace Lyra.Core.Diagnostics;

/// <summary>
/// A file that exists while Lyra runs. A normal end deletes it. A marker that a new start finds
/// shows that the last run did not end normally.
/// </summary>
public sealed class RunMarker : IDisposable
{
    private readonly string _path;
    private FileStream? _stream;

    private RunMarker(string path, FileStream stream)
    {
        _path = path;
        _stream = stream;
    }

    /// <summary>Markers of earlier runs that did not end. Markers of running instances are skipped.</summary>
    public static IReadOnlyList<string> FindAbandoned(string dir)
    {
        if (!Directory.Exists(dir))
        {
            return [];
        }
        var result = new List<string>();
        foreach (var file in Directory.EnumerateFiles(dir, "run-*.txt"))
        {
            try
            {
                using (new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                { }
                result.Add(file);
            }
            catch (IOException)
            {
                // Another running instance holds this marker.
            }
        }
        return result;
    }

    public static RunMarker Create(string dir, string content)
    {
        Directory.CreateDirectory(dir);
        var path = Path.Combine(
            dir,
            $"run-{Environment.ProcessId}-{DateTime.Now:yyyyMMddHHmmss}.txt"
        );
        var stream = new FileStream(path, FileMode.Create, FileAccess.ReadWrite, FileShare.Read);
        using (var writer = new StreamWriter(stream, leaveOpen: true))
        {
            writer.Write(content);
        }
        stream.Flush();
        return new RunMarker(path, stream);
    }

    public void Dispose()
    {
        _stream?.Dispose();
        _stream = null;
        try
        {
            File.Delete(_path);
        }
        catch (IOException)
        {
            // The next start treats the marker as abandoned. That is acceptable.
        }
    }
}
