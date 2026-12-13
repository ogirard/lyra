using Lyra.App.Controls;

namespace Lyra.App.Tests;

public sealed class KeyCapsTests
{
    private static string Show(string keys) =>
        string.Join(" ", KeyCaps.Parse(keys).Select(p => p.IsCap ? $"[{p.Text}]" : p.Text));

    [Theory]
    [InlineData("Ctrl+F", "[Ctrl] + [F]")]
    [InlineData("Shift+Space", "[Shift] + [Space]")]
    [InlineData("PgDn / PgUp", "[PgDn] / [PgUp]")]
    [InlineData("Ctrl+F / /", "[Ctrl] + [F] / [/]")]
    [InlineData("1–9", "[1–9]")]
    [InlineData("Ctrl++", "[Ctrl] + [+]")]
    [InlineData("", "")]
    public void KeysBecomeCapsWithSignsBetween(string keys, string expected) =>
        Assert.Equal(expected, Show(keys));
}
