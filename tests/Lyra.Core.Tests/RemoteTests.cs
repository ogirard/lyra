using Lyra.Core.Remote;

namespace Lyra.Core.Tests;

public sealed class RemoteTests
{
    [Fact]
    public void A_new_key_is_random_and_url_safe()
    {
        var a = RemoteKey.New();
        var b = RemoteKey.New();

        Assert.NotEqual(a, b);
        Assert.Equal(22, a.Length);
        Assert.Matches("^[A-Za-z0-9_-]+$", a);
    }

    [Theory]
    [InlineData("abc", "abc", true)]
    [InlineData("abc", "abd", false)]
    [InlineData("abc", "ab", false)]
    [InlineData("abc", null, false)]
    [InlineData("", "", false)]
    public void A_key_matches_only_itself(string expected, string? given, bool result) =>
        Assert.Equal(result, RemoteKey.Matches(expected, given));

    [Fact]
    public void The_url_holds_the_key_in_the_fragment() =>
        Assert.Equal("http://192.168.1.20:5170/#k=abc", RemoteKey.Url("192.168.1.20", 5170, "abc"));

    [Theory]
    [InlineData("""{"cmd":"nextSong"}""", "nextSong", -1)]
    [InlineData("""{"cmd":"anchor","index":3}""", "anchor", 3)]
    [InlineData("""{"cmd":"slide","index":0}""", "slide", 0)]
    public void A_valid_command_parses(string json, string name, int index)
    {
        var command = RemoteCommand.Parse(json);

        Assert.NotNull(command);
        Assert.Equal(name, command.Name);
        Assert.Equal(index, command.Index);
    }

    [Fact]
    public void A_theme_command_carries_the_theme_id()
    {
        var id = Guid.NewGuid();

        Assert.Equal(id, RemoteCommand.Parse($$"""{"cmd":"theme","id":"{{id}}"}""")?.ThemeId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("""{"cmd":"delete"}""")]
    [InlineData("""{"cmd":5}""")]
    [InlineData("""{"cmd":"anchor"}""")]
    [InlineData("""{"cmd":"anchor","index":-1}""")]
    [InlineData("""{"cmd":"theme","id":"x"}""")]
    public void Each_other_message_is_no_command(string json) =>
        Assert.Null(RemoteCommand.Parse(json));
}
