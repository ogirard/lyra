using System.Collections.Concurrent;

namespace Lyra.Core.Diagnostics;

/// <summary>The last user actions (screen and action names only, never song text), for crash reports.</summary>
public static class ActionTrail
{
    private static readonly ConcurrentQueue<string> Items = new();

    public static void Add(string action)
    {
        Items.Enqueue($"{DateTime.Now:HH:mm:ss} {action}");
        while (Items.Count > 40 && Items.TryDequeue(out _)) { }
    }

    public static IReadOnlyList<string> Recent => Items.ToArray();
}
