namespace Lyra.Core.Model;

/// <summary>
/// A named list of songs. A song list keeps an ordered set of songs (the same song can occur more
/// than one time). A search list keeps a search and runs it each time.
/// </summary>
public sealed record SongList
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public string Author { get; init; } = "";
    public DateTimeOffset Created { get; init; }
    public IReadOnlyList<Guid> SongIds { get; init; } = [];

    /// <summary>The search of a search list, for example "#advent". Null for a song list.</summary>
    public string? Query { get; init; }

    /// <summary>The search of a search list looks only in the titles.</summary>
    public bool TitleOnly { get; init; }

    public bool IsSearch => Query is not null;

    public static SongList Create(string name, IEnumerable<Guid>? songIds = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            Name = name,
            Created = DateTimeOffset.UtcNow,
            SongIds = songIds?.ToList() ?? [],
        };

    public static SongList CreateSearch(string name, string query, bool titleOnly) =>
        new()
        {
            Id = Guid.NewGuid(),
            Name = name,
            Created = DateTimeOffset.UtcNow,
            Query = query,
            TitleOnly = titleOnly,
        };
}
