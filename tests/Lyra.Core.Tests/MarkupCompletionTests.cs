using Lyra.Core.Markup;

namespace Lyra.Core.Tests;

public sealed class MarkupCompletionTests
{
    [Fact]
    public void A_lesser_than_sign_proposes_the_tags()
    {
        var (start, items) = MarkupCompletion.At("Text <", 6);

        Assert.Equal(5, start);
        var refrain = items.Single(i => i.Label == "refrain");
        Assert.Equal("<refrain></refrain>", refrain.Insert);
        Assert.Equal("<refrain>".Length, refrain.Caret);
        Assert.True(items.Single(i => i.Label == "image").PicksImage);
        Assert.Equal("<note></note>", items.Single(i => i.Label == "note").Insert);
        Assert.Equal("<quote></quote>", items.Single(i => i.Label == "quote").Insert);
    }

    [Theory]
    [InlineData("<image key=\"k\" align=\"", "left")]
    [InlineData("<image key=\"k\" align=\"left\" width=\"", "50%")]
    [InlineData("<background key=\"k\" dim=\"", "40")]
    public void A_picture_attribute_proposes_its_values(string text, string expected)
    {
        var (start, items) = MarkupCompletion.At(text, text.Length);

        Assert.Equal(text.Length, start);
        Assert.Contains(items, i => i.Insert == expected);
    }

    [Theory]
    [InlineData("Text", 4)]
    [InlineData("<anchor name=\"", 14)]
    [InlineData("", 0)]
    public void Other_places_propose_nothing(string text, int caret) =>
        Assert.Empty(MarkupCompletion.At(text, caret).Items);
}
