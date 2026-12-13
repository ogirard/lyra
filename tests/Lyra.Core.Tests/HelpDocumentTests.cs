using Lyra.Core.Help;

namespace Lyra.Core.Tests;

public sealed class HelpDocumentTests
{
    private const string Text = """
        Text before the first topic is ignored.

        # Start {#start}
        Lyra shows songs.
        It is calm.

        ## Keys
        - One bullet
        [keys] Ctrl+F / / :: Search
        [keys] {next} :: Next song
        [link] https://example.ch :: Homepage
        [topic] keys :: All keys
            <refrain>text</refrain>

        # All keys {#keys}
        Nothing else.
        """;

    [Fact]
    public void Topics_have_ids_titles_and_blocks()
    {
        var topics = HelpDocument.Parse(Text, new Dictionary<string, string> { ["next"] = "PgDn" });

        Assert.Equal(["start", "keys"], topics.Select(t => t.Id));
        Assert.Equal("Start", topics[0].Title);
        var b = topics[0].Blocks;
        Assert.Equal(
            [
                HelpBlockKind.Paragraph,
                HelpBlockKind.Heading,
                HelpBlockKind.Bullet,
                HelpBlockKind.Keys,
                HelpBlockKind.Keys,
                HelpBlockKind.Link,
                HelpBlockKind.TopicLink,
                HelpBlockKind.Code,
            ],
            b.Select(x => x.Kind)
        );
        Assert.Equal("Lyra shows songs. It is calm.", b[0].Text);
        Assert.Equal("Ctrl+F / /", b[3].Keys);
        Assert.Equal("Search", b[3].Text);
        Assert.Equal("PgDn", b[4].Keys);
        Assert.Equal("https://example.ch", b[5].Target);
        Assert.Equal("keys", b[6].Target);
        Assert.Equal("<refrain>text</refrain>", b[7].Text);
    }

    [Fact]
    public void A_topic_matches_its_title_its_text_and_its_keys()
    {
        var start = HelpDocument.Parse(Text)[0];

        Assert.True(start.Matches(""));
        Assert.True(start.Matches("calm"));
        Assert.True(start.Matches("ctrl+f"));
        Assert.False(start.Matches("projector"));
    }
}
