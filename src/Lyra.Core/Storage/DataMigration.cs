using System.Text.Json.Nodes;

namespace Lyra.Core.Storage;

/// <summary>
/// One step of the data migration. Step N changes a data folder from version N to N + 1.
/// It works on the JSON documents in memory, so that a failed step changes no file.
/// </summary>
public interface IDataMigration
{
    int FromVersion { get; }
    string Description { get; }
    void Apply(MigrationDocuments documents);
}

/// <summary>The JSON documents of a data folder, by file name. A missing file is null.</summary>
public sealed class MigrationDocuments
{
    public Dictionary<string, JsonNode?> Files { get; } = new(StringComparer.OrdinalIgnoreCase);

    public JsonNode? this[string fileName]
    {
        get => Files.GetValueOrDefault(fileName);
        set => Files[fileName] = value;
    }
}
