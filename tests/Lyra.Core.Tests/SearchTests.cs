using Lyra.Core.Model;
using Lyra.Core.Search;

namespace Lyra.Core.Tests;

public class SearchTests
{
    private static readonly SongIndex Index = new([
        Song.Create(1, "Jubilate Deo", "Jubilate Deo, jubilate Deo. Alleluja!"),
        Song.Create(
            12,
            "Grosser Gott, wir loben dich",
            "Grosser Gott, wir loben dich,\nHerr, wir preisen deine Stärke."
        ),
        Song.Create(120, "Müde bin ich, geh zur Ruh", "Müde bin ich, geh zur Ruh"),
        Song.Create(
            1203,
            "Amazing Grace",
            "Amazing grace, how sweet the sound\n<aside>Erstaunliche Gnade</aside>"
        ),
        Song.Create(
            3001,
            "Herr, deine Liebe",
            "<refrain>Herr, deine Liebe ist wie Gras und Ufer</refrain>"
        ),
    ]);

    [Fact]
    public void Number_finds_exact_song_first_then_prefix()
    {
        var hits = Index.Search("12");
        Assert.Equal(12, hits[0].Song.Number);
        Assert.Equal(HitKind.ExactNumber, hits[0].Kind);
        Assert.Equal([12, 120, 1203], hits.Select(h => h.Song.Number));
    }

    [Fact]
    public void Words_must_all_match_as_prefix()
    {
        Assert.Equal([12], Index.Search("gott lob").Select(h => h.Song.Number));
        Assert.Empty(Index.Search("gott gnade"));
    }

    [Fact]
    public void Umlauts_and_their_spelled_forms_match()
    {
        Assert.Equal(120, Index.Search("mude").Single().Song.Number);
        Assert.Equal(120, Index.Search("muede").Single().Song.Number);
        Assert.Equal(12, Index.Search("Stärke").Single().Song.Number);
        Assert.Equal(12, Index.Search("staerke").Single().Song.Number);
    }

    [Fact]
    public void Title_ranks_above_text()
    {
        var hits = Index.Search("herr");
        Assert.Equal(3001, hits[0].Song.Number);
    }

    [Fact]
    public void Phrase_needs_the_words_in_order()
    {
        Assert.Single(Index.Search("\"wie gras\""));
        Assert.Empty(Index.Search("\"gras wie\""));
    }

    [Fact]
    public void Aside_text_is_found_and_snippet_shows_the_line()
    {
        var hit = Index.Search("erstaunliche").Single();
        Assert.Equal(1203, hit.Song.Number);
        Assert.Equal("Erstaunliche Gnade", hit.Snippet);
    }

    [Fact]
    public void Title_only_ignores_text()
    {
        Assert.Empty(Index.Search("sweet", titleOnly: true));
        Assert.Single(Index.Search("sweet"));
    }

    [Fact]
    public void Number_and_word_combine()
    {
        var hits = Index.Search("1 gott");
        Assert.Equal(1, hits[0].Song.Number);
        Assert.Equal(12, hits[1].Song.Number);
    }

    [Fact]
    public void Empty_query_gives_all_songs_in_number_order() =>
        Assert.Equal([1, 12, 120, 1203, 3001], Index.Search("  ").Select(h => h.Song.Number));
}
