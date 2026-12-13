using System.Text.Json;
using System.Text.RegularExpressions;

namespace Lyra.App.Tests;

public sealed partial class LangTests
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

    private static Dictionary<string, string> Read(string lang) =>
        JsonSerializer.Deserialize<Dictionary<string, string>>(
            File.ReadAllText(Path.Combine(Root, "src", "Lyra.App", "Lang", lang + ".json"))
        )!;

    [Fact]
    public void BothLanguagesHaveTheSameKeys()
    {
        var de = Read("de").Keys.Order().ToList();
        var en = Read("en").Keys.Order().ToList();
        Assert.Equal(de, en);
    }

    [Fact]
    public void GermanUsesSwissSpelling()
    {
        var bad = Read("de").Where(p => p.Value.Contains('ß')).Select(p => p.Key).ToList();
        Assert.Empty(bad);
    }

    [Fact]
    public void PlaceholdersMatch()
    {
        var de = Read("de");
        var en = Read("en");
        foreach (var (key, value) in de)
        {
            var a = Placeholder().Matches(value).Select(m => m.Value).Order();
            var b = Placeholder().Matches(en[key]).Select(m => m.Value).Order();
            Assert.True(a.SequenceEqual(b), $"The placeholders of {key} differ.");
        }
    }

    [Fact]
    public void EveryKeyInTheCodeExists()
    {
        var keys = Read("en").Keys.ToHashSet();
        var src = Path.Combine(Root, "src", "Lyra.App");
        var missing = new List<string>();
        foreach (
            var file in Directory
                .EnumerateFiles(src, "*.*", SearchOption.AllDirectories)
                .Where(f => f.EndsWith(".cs") || f.EndsWith(".axaml"))
        )
        {
            if (
                file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                || file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
            )
            {
                continue;
            }
            var text = File.ReadAllText(file);
            foreach (Match m in KeyUse().Matches(text))
            {
                var key = m.Groups["key"].Value;
                if (key.Contains('.') && !key.EndsWith('.') && !keys.Contains(key))
                {
                    missing.Add($"{Path.GetFileName(file)}: {key}");
                }
            }
        }
        Assert.Empty(missing);
    }

    [GeneratedRegex(@"\{\d+\}")]
    private static partial Regex Placeholder();

    [GeneratedRegex(@"(?:l:Tr |Loc\.[TF]\("")(?<key>[a-zA-Z0-9.]+)")]
    private static partial Regex KeyUse();
}
