using System.Reflection;
using System.Text.Json;
using Lyra.Core.Markup;
using Lyra.Core.Model;
using Lyra.Core.Storage;

namespace Lyra.App.Services;

/// <summary>The public domain sample songs for a new data folder.</summary>
public static class SampleData
{
    private sealed record SampleSong(int Number, string Title, string Text);

    private sealed record SampleFile(List<SampleSong> Songs);

    public static SeedData Load()
    {
        using var stream = Assembly
            .GetExecutingAssembly()
            .GetManifestResourceStream("Lyra.Samples.songs.json")!;
        var file = JsonSerializer.Deserialize<SampleFile>(
            stream,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
        )!;
        var songs = file
            .Songs.Select(s => Song.Create(s.Number, s.Title, MarkupWriter.Normalize(s.Text)))
            .ToList();
        var list = SongList.Create(
            "Beispiel-Gottesdienst",
            [songs[1].Id, songs[2].Id, songs[9].Id, songs[3].Id]
        );
        return new SeedData { Songs = songs, Lists = [list] };
    }
}
