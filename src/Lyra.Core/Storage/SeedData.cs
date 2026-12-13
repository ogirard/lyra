using Lyra.Core.Model;

namespace Lyra.Core.Storage;

/// <summary>Data for a new data folder or for an import.</summary>
public sealed record SeedData
{
    public IReadOnlyList<Song> Songs { get; init; } = [];
    public IReadOnlyList<Theme> Themes { get; init; } = [];
    public IReadOnlyList<SongList> Lists { get; init; } = [];
    public Guid? DefaultThemeId { get; init; }

    public static SeedData Empty { get; } = new();
}
