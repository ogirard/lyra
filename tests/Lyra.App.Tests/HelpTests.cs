using Lyra.Core.Help;

namespace Lyra.App.Tests;

public sealed class HelpTests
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
            return dir?.FullName ?? throw new InvalidOperationException("Repo root not found.");
        }
    }

    private static IReadOnlyList<HelpTopic> Read(string lang) =>
        HelpDocument.Parse(
            File.ReadAllText(Path.Combine(Root, "src", "Lyra.App", "Help", lang + ".md"))
        );

    [Fact]
    public void BothLanguagesHaveTheSameTopicsInTheSameOrder()
    {
        Assert.Equal(Read("de").Select(t => t.Id), Read("en").Select(t => t.Id));
    }

    [Fact]
    public void EveryTopicLinkPointsToATopic()
    {
        foreach (var lang in new[] { "de", "en" })
        {
            var topics = Read(lang);
            var ids = topics.Select(t => t.Id).ToHashSet();
            var links = topics
                .SelectMany(t => t.Blocks)
                .Where(b => b.Kind == HelpBlockKind.TopicLink)
                .Select(b => b.Target);
            Assert.All(links, id => Assert.Contains(id, ids));
        }
    }

    [Fact]
    public void TheKeysTopicExistsForF1AndAllKeys()
    {
        Assert.Contains(Read("de"), t => t.Id == "keys");
    }

    [Fact]
    public void GermanHelpUsesSwissSpelling()
    {
        Assert.DoesNotContain(
            "ß",
            File.ReadAllText(Path.Combine(Root, "src", "Lyra.App", "Help", "de.md"))
        );
    }
}
