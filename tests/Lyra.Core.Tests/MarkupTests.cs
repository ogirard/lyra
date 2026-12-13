using Lyra.Core.Markup;

namespace Lyra.Core.Tests;

public class MarkupTests
{
    [Fact]
    public void Parses_styles_anchors_and_lines()
    {
        var doc = SongDocument.Parse(
            "<anchor name=\"Strophe 1\" />Line <b>one</b>\n<refrain>Ref\nrain</refrain>\n<aside>not sung</aside>"
        );

        Assert.Equal(4, doc.Lines.Count);
        Assert.Equal("Line one", doc.Lines[0].PlainText);
        Assert.Single(doc.Anchors);
        Assert.Equal(new Anchor("Strophe 1", 0), doc.Anchors[0]);
        Assert.Contains(doc.Lines[0].Runs, r => r.Text == "one" && r.Style == RunStyle.Bold);
        Assert.True(doc.Lines[1].Has(RunStyle.Refrain));
        Assert.True(doc.Lines[2].Has(RunStyle.Refrain));
        Assert.True(doc.Lines[3].Has(RunStyle.Aside));
        Assert.Equal("Line one", doc.FirstLine);
    }

    [Fact]
    public void Reads_lyra2_tags()
    {
        var doc = SongDocument.Parse(
            "<jumpmark name=\"Anfang\" />A\n<special>B</special>\n<p16>C</p16><pagebreak />"
        );

        Assert.Equal("Anfang", doc.Anchors[0].Name);
        Assert.True(doc.Lines[1].Has(RunStyle.Aside));
        Assert.Equal(16, doc.Lines[2].Indent);
        Assert.Equal("C", doc.Lines[2].PlainText);
    }

    [Theory]
    [InlineData("<refrain>open only", "<refrain>open only</refrain>")]
    [InlineData("close only</refrain>", "close only")]
    [InlineData("<b>a</b></b>b", "<b>a</b>b")]
    [InlineData("x <unknown> y", "x <unknown> y")]
    [InlineData("3 < 4 > 2", "3 < 4 > 2")]
    public void Repairs_bad_tags(string input, string expected) =>
        Assert.Equal(expected, MarkupWriter.Normalize(input));

    [Theory]
    [InlineData("plain\ntext")]
    [InlineData("<refrain>A\n\nB</refrain>\nC")]
    [InlineData("<anchor name=\"X\" /><refrain><b>bold</b> refrain</refrain>")]
    [InlineData("<indent n=\"16\">in <i>dent</i></indent>\nout")]
    [InlineData("<aside>a <b>b</b> c</aside>")]
    [InlineData("tab\tbefore (2x)")]
    public void Writes_canonical_markup_unchanged(string text) =>
        Assert.Equal(text, MarkupWriter.Normalize(text));

    [Fact]
    public void Converts_lyra2_markup_to_current_tags()
    {
        var result = MarkupWriter.Normalize(
            "<jumpmark name=\"Englisch\" />O let\n<special>Oh lasst</special>\n<p8>x</p8>"
        );
        Assert.Equal(
            "<anchor name=\"Englisch\" />O let\n<aside>Oh lasst</aside>\n<indent n=\"8\">x</indent>",
            result
        );
    }

    [Fact]
    public void Nests_tags_that_change_in_the_middle()
    {
        var text = "<refrain>a <b>b</b></refrain><b> c</b>";
        var normalized = MarkupWriter.Normalize(text);
        var doc = SongDocument.Parse(normalized);
        Assert.Equal(
            SongDocument.Parse(text).Lines[0].Runs.Select(r => (r.Text, r.Style)),
            doc.Lines[0].Runs.Select(r => (r.Text, r.Style))
        );
    }

    [Fact]
    public void Never_fails_on_random_input()
    {
        var random = new Random(7);
        var pieces = new[]
        {
            "<b>",
            "</b>",
            "<refrain>",
            "</refrain>",
            "<special>",
            "</aside>",
            "<p8>",
            "</p8>",
            "<jumpmark name=\"a\" />",
            "x",
            "\n",
            "<",
            ">",
            "\"",
        };
        for (var n = 0; n < 500; n++)
        {
            var text = string.Concat(
                Enumerable.Range(0, 30).Select(_ => pieces[random.Next(pieces.Length)])
            );
            var once = MarkupWriter.Normalize(text);
            Assert.Equal(once, MarkupWriter.Normalize(once));
        }
    }
}
