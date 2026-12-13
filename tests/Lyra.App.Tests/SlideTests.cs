using Avalonia.Headless.XUnit;
using Lyra.App.Presentation;
using Lyra.Core.Model;

namespace Lyra.App.Tests;

public sealed class SlideTests
{
    private const string TwoSlides = """
        <anchor name="A" />One
        <slide name="Psalm" />
        <anchor name="B" />Two
        <anchor name="C" />Three
        """;

    [AvaloniaFact]
    public void Arrows_change_the_slide_and_the_anchors_follow_it()
    {
        var state = new PresentationState();
        var song = Song.Create(1, "Song", TwoSlides);
        state.Show(song, splash: true);

        Assert.Equal(["", "Psalm"], state.SlideNames);
        Assert.Single(state.Layout!.Anchors);
        Assert.Equal(1, state.SplashNumber);

        state.NextSlide(+1);

        Assert.Equal(1, state.SlideIndex);
        Assert.Null(state.SplashNumber);
        Assert.Equal(["B", "C"], state.Layout!.Anchors.Select(a => a.Anchor.Name));

        state.NextSlide(+1);
        Assert.Equal(1, state.SlideIndex);
    }

    [AvaloniaFact]
    public void The_next_song_starts_on_its_first_slide()
    {
        var state = new PresentationState();
        var first = Song.Create(1, "First", TwoSlides);
        var second = Song.Create(2, "Second", TwoSlides);
        state.Show(first, new PresentationSource("List", [first, second]));
        state.NextSlide(+1);

        state.ShowNeighbor(+1);

        Assert.Equal(second.Id, state.Song!.Id);
        Assert.Equal(0, state.SlideIndex);
    }
}
