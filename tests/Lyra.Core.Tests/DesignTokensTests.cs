using System.Globalization;
using Lyra.Core.Design;

namespace Lyra.Core.Tests;

public class DesignTokensTests
{
    private static string Root
    {
        get
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Lyra.slnx")))
            {
                dir = dir.Parent;
            }
            return dir!.FullName;
        }
    }

    private static DesignTokens Tokens =>
        DesignTokens.Parse(File.ReadAllText(Path.Combine(Root, "design", "tokens.json")));

    [Fact]
    public void Generated_files_match_the_tokens()
    {
        Assert.Equal(
            Tokens.ToAxaml(),
            File.ReadAllText(Path.Combine(Root, "src", "Lyra.App", "Styles", "Tokens.axaml"))
                .Replace("\r\n", "\n")
        );
        Assert.Equal(
            Tokens.ToCss(),
            File.ReadAllText(Path.Combine(Root, "src", "Lyra.Web", "wwwroot", "css", "tokens.css"))
                .Replace("\r\n", "\n")
        );
    }

    [Theory]
    [InlineData("text-strong", "surface-base", 7.0)]
    [InlineData("text-normal", "surface-base", 4.5)]
    [InlineData("text-quiet", "surface-base", 4.5)]
    [InlineData("text-strong", "surface-raised", 7.0)]
    [InlineData("text-quiet", "surface-raised", 4.5)]
    [InlineData("accent-on", "accent-base", 4.5)]
    [InlineData("accent-strong", "accent-soft", 4.5)]
    [InlineData("danger-base", "surface-raised", 4.5)]
    [InlineData("warm-base", "surface-raised", 3.0)]
    public void Text_colours_have_enough_contrast(string fore, string back, double minimum)
    {
        var colors = Tokens.Colors.ToDictionary(c => c.Name);
        Assert.True(
            Contrast(colors[fore].Light, colors[back].Light) >= minimum,
            $"light {fore} on {back}: {Contrast(colors[fore].Light, colors[back].Light):F2}"
        );
        Assert.True(
            Contrast(colors[fore].Dark, colors[back].Dark) >= minimum,
            $"dark {fore} on {back}: {Contrast(colors[fore].Dark, colors[back].Dark):F2}"
        );
    }

    private static double Contrast(string a, string b)
    {
        var (la, lb) = (Luminance(a), Luminance(b));
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    private static double Luminance(string hex)
    {
        double C(int i)
        {
            var v = int.Parse(hex.Substring(i, 2), NumberStyles.HexNumber) / 255.0;
            return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * C(1) + 0.7152 * C(3) + 0.0722 * C(5);
    }

    [Theory]
    [InlineData("#FFFFFFD1", "#D1FFFFFF")]
    [InlineData("#1A2428", "#1A2428")]
    public void An_alpha_colour_gets_the_avalonia_order(string web, string axaml) =>
        Assert.Equal(axaml, Lyra.Core.Design.DesignTokens.ToAxamlColor(web));
}
