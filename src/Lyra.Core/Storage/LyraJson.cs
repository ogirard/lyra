using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using Lyra.Core.Backup;
using Lyra.Core.Model;
using Lyra.Core.Settings;
using Lyra.Core.Updates;

namespace Lyra.Core.Storage;

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    WriteIndented = true,
    UseStringEnumConverter = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    ReadCommentHandling = JsonCommentHandling.Skip,
    AllowTrailingCommas = true
)]
[JsonSerializable(typeof(DataInfo))]
[JsonSerializable(typeof(SongsFile))]
[JsonSerializable(typeof(ThemesFile))]
[JsonSerializable(typeof(ListsFile))]
[JsonSerializable(typeof(BackupManifest))]
[JsonSerializable(typeof(AppSettings))]
[JsonSerializable(typeof(UpdateInfo))]
[JsonSerializable(typeof(Dictionary<string, string>))]
internal sealed partial class LyraJsonContext : JsonSerializerContext;

/// <summary>JSON settings for all Lyra files: camelCase, indented, readable umlauts.</summary>
public static class LyraJson
{
    internal static readonly LyraJsonContext Context = new(
        new JsonSerializerOptions(LyraJsonContext.Default.Options)
        {
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
        }
    );

    public static string Serialize<T>(T value) =>
        JsonSerializer.Serialize(
            value,
            (System.Text.Json.Serialization.Metadata.JsonTypeInfo<T>)Context.GetTypeInfo(typeof(T))!
        );

    public static T Deserialize<T>(string json) =>
        JsonSerializer.Deserialize(
            json,
            (System.Text.Json.Serialization.Metadata.JsonTypeInfo<T>)Context.GetTypeInfo(typeof(T))!
        ) ?? throw new JsonException($"The file holds no {typeof(T).Name}.");
}
