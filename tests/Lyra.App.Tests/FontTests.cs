using Avalonia;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Lyra.App.Presentation;
using Lyra.Core.Model;

namespace Lyra.App.Tests;

public sealed class FontTests
{
    [AvaloniaTheory]
    [InlineData(FontStyle.Normal, FontWeight.Normal)]
    [InlineData(FontStyle.Italic, FontWeight.Normal)]
    [InlineData(FontStyle.Normal, FontWeight.Bold)]
    [InlineData(FontStyle.Italic, FontWeight.Bold)]
    public void The_serif_font_is_in_the_app(FontStyle style, FontWeight weight)
    {
        var face = new Typeface(
            SongLayoutEngine.FontOf(BuiltInThemes.SerifFont),
            style,
            weight
        ).GlyphTypeface;

        Assert.Equal(BuiltInThemes.SerifFont, face.FamilyName);
        Assert.Equal(style, face.Style);
        Assert.Equal(weight, face.Weight);
    }

    [AvaloniaFact]
    public void Each_icon_has_a_glyph_in_the_icon_font()
    {
        var app = Application.Current!;
        Assert.True(app.TryGetResource("Lyra.IconFont", null, out var family));
        var face = new Typeface((FontFamily)family!).GlyphTypeface;
        Assert.Equal("Lyra Icons", face.FamilyName);

        string[] names = ["Search", "Song", "Slide", "Anchor", "Refrain", "Background", "Quote"];
        foreach (var name in names)
        {
            Assert.True(app.TryGetResource("Icon." + name, null, out var text));
            var code = char.ConvertToUtf32((string)text!, 0);
            Assert.True(face.CharacterToGlyphMap.ContainsGlyph(code), name);
        }
    }
}
