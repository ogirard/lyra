namespace Lyra.Core.Storage;

/// <summary>The paths inside a data folder.</summary>
public sealed class DataFolder(string root)
{
    public string Root { get; } = Path.GetFullPath(root);
    public string InfoFile => Path.Combine(Root, "lyra.json");
    public string SongsFile => Path.Combine(Root, "songs.json");
    public string ThemesFile => Path.Combine(Root, "themes.json");
    public string ListsFile => Path.Combine(Root, "lists.json");
    public string ImagesDir => Path.Combine(Root, "images");
    public string BackupsDir => Path.Combine(Root, "backups");

    /// <summary>The files that hold the data. A backup holds these files and the images.</summary>
    public IEnumerable<string> DataFiles => [InfoFile, SongsFile, ThemesFile, ListsFile];

    public bool Exists => File.Exists(InfoFile);

    /// <summary>True when the folder has no lyra.json and no other data file.</summary>
    public bool IsEmpty => !DataFiles.Any(File.Exists);
}
