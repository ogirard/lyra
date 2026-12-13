using Lyra.Core.Model;

namespace Lyra.Core.Storage;

/// <summary>The content of lyra.json: the version of the data folder.</summary>
public sealed record DataInfo
{
    public required int DataVersion { get; init; }
    public string CreatedWith { get; init; } = "";
    public string LastWrittenWith { get; init; } = "";
}

public sealed record SongsFile
{
    public IReadOnlyList<Song> Songs { get; init; } = [];
}

public sealed record ThemesFile
{
    public Guid? DefaultThemeId { get; init; }
    public IReadOnlyList<Theme> Themes { get; init; } = [];
}

public sealed record ListsFile
{
    public IReadOnlyList<SongList> Lists { get; init; } = [];
}
