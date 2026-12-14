using Avalonia.Headless.XUnit;
using Lyra.App.Presentation;
using Lyra.Core.Model;

namespace Lyra.App.Tests;

public sealed class ThemeOverrideTests
{
    [AvaloniaFact]
    public void A_live_theme_holds_for_its_song_until_a_reset()
    {
        var themes = new[] { BuiltInThemes.Night, BuiltInThemes.Paper };
        var state = new PresentationState
        {
            ThemeResolver = _ => BuiltInThemes.Night,
            ThemeById = id => themes.FirstOrDefault(t => t.Id == id),
        };
        var first = Song.Create(1, "One", "Text");
        var second = Song.Create(2, "Two", "Text");

        state.Show(first);
        state.OverrideTheme(BuiltInThemes.Paper.Id);
        Assert.Equal(BuiltInThemes.Paper.Id, state.Theme!.Id);
        Assert.True(state.HasThemeOverride);

        // Another song keeps its saved theme. Back to the first song: the live theme is still there.
        state.Show(second);
        Assert.Equal(BuiltInThemes.Night.Id, state.Theme!.Id);
        Assert.False(state.HasThemeOverride);
        state.Show(first);
        Assert.Equal(BuiltInThemes.Paper.Id, state.Theme!.Id);

        state.ResetTheme();
        Assert.Equal(BuiltInThemes.Night.Id, state.Theme!.Id);
        Assert.False(state.HasThemeOverride);
    }
}
