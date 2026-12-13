namespace Lyra.Core.Model;

/// <summary>A named, ordered set of songs. The same song can occur more than one time.</summary>
public sealed record SongList
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public string Author { get; init; } = "";
    public DateTimeOffset Created { get; init; }
    public IReadOnlyList<Guid> SongIds { get; init; } = [];

    public static SongList Create(string name, IEnumerable<Guid>? songIds = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            Name = name,
            Created = DateTimeOffset.UtcNow,
            SongIds = songIds?.ToList() ?? [],
        };
}
