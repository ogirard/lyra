namespace Lyra.Core.Storage;

public sealed class SongNumberTakenException(int number, string title)
    : Exception($"The number {number} is already in use by \"{title}\".")
{
    public int Number { get; } = number;
    public string Title { get; } = title;
}
