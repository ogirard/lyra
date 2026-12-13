namespace Lyra.Core.Search;

/// <summary>
/// A parsed query. A word of digits is a song number. Text in double quotes is a phrase.
/// A word that starts with "#" is a tag: the song must have a tag that starts with it.
/// All other words must occur (as the start of a word) in the song.
/// </summary>
public sealed record SearchQuery(
    IReadOnlyList<int> Numbers,
    IReadOnlyList<string> NumberTexts,
    IReadOnlyList<string> Words,
    IReadOnlyList<IReadOnlyList<string>> Phrases,
    IReadOnlyList<string> Tags
)
{
    public bool IsEmpty =>
        Numbers.Count == 0 && Words.Count == 0 && Phrases.Count == 0 && Tags.Count == 0;

    public static SearchQuery Parse(string? query)
    {
        var numbers = new List<int>();
        var numberTexts = new List<string>();
        var words = new List<string>();
        var phrases = new List<IReadOnlyList<string>>();
        var tags = new List<string>();
        query ??= "";

        var parts = query.Split('"');
        for (var i = 0; i < parts.Length; i++)
        {
            var inQuotes = i % 2 == 1;
            if (inQuotes)
            {
                var tokens = TextNormalizer.Tokens(parts[i]);
                if (tokens.Count == 1)
                {
                    words.Add(tokens[0]);
                }
                else if (tokens.Count > 1)
                {
                    phrases.Add(tokens);
                }
                continue;
            }
            foreach (
                var raw in parts[i]
                    .Split((char[])[' ', '\t', ',', ';'], StringSplitOptions.RemoveEmptyEntries)
            )
            {
                if (raw.StartsWith('#'))
                {
                    if (Model.SongTags.Normalize(raw) is { Length: > 0 } tag)
                    {
                        tags.Add(tag);
                    }
                    continue;
                }
                if (raw.All(char.IsAsciiDigit) && raw.Length <= 6 && int.TryParse(raw, out var n))
                {
                    numbers.Add(n);
                    numberTexts.Add(raw.TrimStart('0') is { Length: > 0 } t ? t : "0");
                    continue;
                }
                words.AddRange(TextNormalizer.Tokens(raw));
            }
        }
        return new SearchQuery(
            numbers,
            numberTexts,
            words.Distinct().ToList(),
            phrases,
            tags.Distinct().ToList()
        );
    }
}
