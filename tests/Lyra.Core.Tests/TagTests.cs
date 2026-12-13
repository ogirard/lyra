using Lyra.Core.Model;
using Lyra.Core.Search;
using Lyra.Core.Storage;

namespace Lyra.Core.Tests;

public class TagTests
{
    [Theory]
    [InlineData("#Advent", "advent")]
    [InlineData("  #Neues Jahr ", "neues-jahr")]
    [InlineData("#kids_2!", "kids_2")]
    [InlineData("#", "")]
    public void Normalize_makes_one_lower_case_word(string text, string tag) =>
        Assert.Equal(tag, SongTags.Normalize(text));

    [Fact]
    public void Add_keeps_each_tag_once_in_order()
    {
        var tags = SongTags.Add(["kids"], "#Advent");
        Assert.Equal(["advent", "kids"], SongTags.Add(tags, "#kids"));
    }

    [Fact]
    public void Search_with_a_tag_finds_the_songs_with_that_tag()
    {
        var index = new SongIndex([
            Song.Create(1, "Macht hoch die Tür") with
            {
                Tags = ["advent"],
            },
            Song.Create(2, "Stille Nacht") with
            {
                Tags = ["weihnachten"],
            },
            Song.Create(3, "Tochter Zion") with
            {
                Tags = ["advent", "kids"],
            },
        ]);

        Assert.Equal([1, 3], index.Search("#advent").Select(h => h.Song.Number));
        Assert.Equal([2], index.Search("#weih").Select(h => h.Song.Number));
        Assert.Equal([3], index.Search("#advent #kids").Select(h => h.Song.Number));
        Assert.Equal([3], index.Search("#advent zion").Select(h => h.Song.Number));
        Assert.Equal(["advent", "kids", "weihnachten"], index.Tags.Select(t => t.Tag));
    }

    [Fact]
    public void Tags_and_search_lists_persist()
    {
        using var dir = new TempDir();
        var store = LyraStore.Open(dir.Path, "1.0.0");
        store.SaveSong(Song.Create(1, "A") with { Tags = ["advent"] });
        store.SaveList(SongList.CreateSearch("Advent", "#advent", titleOnly: false));

        var again = LyraStore.Open(dir.Path, "1.0.0");
        Assert.Equal(["advent"], again.Songs.Single().Tags);
        var list = again.Lists.Single();
        Assert.True(list.IsSearch);
        Assert.Equal("#advent", list.Query);
    }
}
