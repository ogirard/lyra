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
    [InlineData("Song\n<slide name=\"Prayer\" />\nAmen")]
    [InlineData("A\n<image key=\"img-1.jpg\" align=\"left\" width=\"480px\" />\nB")]
    [InlineData("<slide name=\"Start\" />\nA\n<slide />")]
    [InlineData("<note>Please stand.</note>")]
    [InlineData("<quote>The Lord is\nmy shepherd.</quote>\nPsalm 23")]
    [InlineData("<note><refrain><b>all</b> three</refrain></note>")]
    [InlineData("<slide name=\"Psalm\" />\n<background key=\"bg.jpg\" dim=\"45\" />\nText")]
    [InlineData("<background key=\"bg.jpg\" dim=\"60\" />\nText")]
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
            "<slide name=\"s\" />",
            "<image key=\"k\" width=\"50%\" />",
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

    [Fact]
    public void A_text_without_slide_tags_is_one_slide()
    {
        var doc = SongDocument.Parse("A\nB");

        var slide = Assert.Single(doc.Slides);
        Assert.Equal("", slide.Name);
        Assert.Equal(2, slide.Lines.Count);
    }

    [Fact]
    public void Slide_tags_start_new_slides_with_their_own_anchors_and_styles()
    {
        var doc = SongDocument.Parse(
            "<anchor name=\"V1\" />Song <refrain>open\n<slide name=\"Prayer\" />\n<anchor name=\"P1\" />Amen"
        );

        Assert.Equal(["", "Prayer"], doc.Slides.Select(s => s.Name));
        Assert.Equal([new Anchor("V1", 0)], doc.Slides[0].Anchors);
        Assert.Equal([new Anchor("P1", 0)], doc.Slides[1].Anchors);
        Assert.False(doc.Slides[1].Lines[0].Has(RunStyle.Refrain));
    }

    [Fact]
    public void A_leading_slide_tag_names_the_first_slide()
    {
        var doc = SongDocument.Parse("<slide name=\"Welcome\" />\nHello");

        Assert.Equal("Welcome", Assert.Single(doc.Slides).Name);
    }

    [Theory]
    [InlineData("<image key=\"a.jpg\" />", ImageAlign.Center, 100, true)]
    [InlineData(
        "<image key=\"a.jpg\" align=\"right\" width=\"40%\" />",
        ImageAlign.Right,
        40,
        true
    )]
    [InlineData(
        "<image key=\"a.jpg\" align=\"left\" width=\"300px\" />",
        ImageAlign.Left,
        300,
        false
    )]
    [InlineData("<image key=\"a.jpg\" width=\"250\" />", ImageAlign.Center, 250, false)]
    public void Reads_a_picture_on_a_line_of_its_own(
        string tag,
        ImageAlign align,
        double width,
        bool percent
    )
    {
        var doc = SongDocument.Parse("Before" + tag + "\nAfter");

        Assert.Equal(3, doc.Lines.Count);
        Assert.Equal(new SongImage("a.jpg", align, width, percent), doc.Lines[1].Image);
        Assert.Equal("After", doc.Lines[2].PlainText);
        Assert.Equal(["a.jpg"], doc.ImageKeys);
    }

    [Fact]
    public void A_picture_without_a_key_is_ignored()
    {
        Assert.Equal("AB", SongDocument.Parse("A<image />B").PlainText);
    }

    [Fact]
    public void Note_and_quote_style_their_lines()
    {
        var doc = SongDocument.Parse("<note>N</note>\n<quote>Q1\nQ2</quote>\nplain");

        Assert.True(doc.Lines[0].Has(RunStyle.Note));
        Assert.True(doc.Lines[1].Has(RunStyle.Quote));
        Assert.True(doc.Lines[2].Has(RunStyle.Quote));
        Assert.False(doc.Lines[3].Has(RunStyle.Note | RunStyle.Quote));
        Assert.Equal("N\nQ1\nQ2\nplain", doc.PlainText);
    }

    [Theory]
    [InlineData("<background key=\"a.jpg\" />", 60)]
    [InlineData("<background key=\"a.jpg\" dim=\"20\" />", 20)]
    [InlineData("<background key=\"a.jpg\" dim=\"900\" />", 100)]
    [InlineData("<background key=\"a.jpg\" dim=\"x\" />", 60)]
    public void Reads_the_background_of_a_slide(string tag, int dim)
    {
        var doc = SongDocument.Parse($"First\n<slide name=\"S\" />\n{tag}\nText");

        Assert.Null(doc.Slides[0].Background);
        Assert.Equal(new SlideBackground("a.jpg", dim), doc.Slides[1].Background);
        Assert.Equal("Text", doc.Slides[1].Lines.Single(l => l.PlainText.Length > 0).PlainText);
    }

    [Fact]
    public void A_slide_with_only_a_background_stays()
    {
        var doc = SongDocument.Parse("A\n<slide />\n<background key=\"a.jpg\" />");

        Assert.Equal(2, doc.Slides.Count);
        Assert.NotNull(doc.Slides[1].Background);
    }

    [Fact]
    public void The_picture_keys_include_the_backgrounds()
    {
        var doc = SongDocument.Parse(
            "<background key=\"bg.jpg\" />\n<image key=\"pic.png\" />\nText"
        );

        Assert.Equal(["bg.jpg", "pic.png"], doc.ImageKeys.Order());
    }
}
