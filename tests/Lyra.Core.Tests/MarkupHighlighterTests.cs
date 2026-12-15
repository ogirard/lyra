using Lyra.Core.Markup;

namespace Lyra.Core.Tests;

public class MarkupHighlighterTests
{
    private static string Show(string text) =>
        string.Join(
            " | ",
            MarkupHighlighter
                .Spans(text)
                .Select(s => $"{s.Kind}:{text.Substring(s.Start, s.Length)}")
        );

    [Fact]
    public void Finds_tags_and_styled_text()
    {
        Assert.Equal("Tag:<b> | Bold:one | Tag:</b>", Show("<b>one</b>"));
        Assert.Equal(
            "AnchorTag:<anchor name=\"Strophe 1\" />",
            Show("<anchor name=\"Strophe 1\" />")
        );
    }

    [Fact]
    public void A_refrain_spans_lines_and_nests_bold()
    {
        var spans = MarkupHighlighter.Spans("<refrain>A\n<b>B</b></refrain>");

        Assert.Contains(spans, s =>
            s.Kind == MarkupSpanKind.Refrain && s.Start == 9 && s.Length == 10
        );
        Assert.Contains(spans, s =>
            s.Kind == MarkupSpanKind.Bold && s.Start == 14 && s.Length == 1
        );
    }

    [Fact]
    public void An_open_tag_styles_to_the_end_and_nothing_fails()
    {
        Assert.Equal("Tag:<i> | Italic:open", Show("<i>open"));
        Assert.Equal("", Show("a < b > c"));
        Assert.Equal("", Show(""));
        Assert.Equal("Tag:</b>", Show("</b>"));
    }

    [Fact]
    public void Finds_notes_quotes_and_the_background_tag()
    {
        Assert.Equal("Tag:<note> | Note:N | Tag:</note>", Show("<note>N</note>"));
        Assert.Equal("Tag:<quote> | Quote:Q | Tag:</quote>", Show("<quote>Q</quote>"));
        Assert.Equal(
            "BackgroundTag:<background key=\"a.jpg\" />",
            Show("<background key=\"a.jpg\" />")
        );
    }
}
