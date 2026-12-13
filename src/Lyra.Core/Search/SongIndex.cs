using Lyra.Core.Markup;
using Lyra.Core.Model;

namespace Lyra.Core.Search;

/// <summary>
/// An in-memory index of all songs. Rebuild it after a change (it takes a few milliseconds).
/// </summary>
public sealed class SongIndex
{
    private const double TitleWeight = 5;
    private const double FirstLineWeight = 3;
    private const double TextWeight = 2;
    private const double AsideWeight = 1;

    private sealed record Entry(
        Song Song,
        string[] Title,
        string[] FirstLine,
        string[] Text,
        string[] Aside,
        string[][] LineTokens,
        string[] Lines
    );

    private readonly List<Entry> _entries;

    public SongIndex(IEnumerable<Song> songs)
    {
        _entries = songs.Select(Build).OrderBy(e => e.Song.Number).ToList();
    }

    public int Count => _entries.Count;

    private static Entry Build(Song song)
    {
        var doc = SongDocument.Parse(song.Text);
        var sung = new List<string>();
        var aside = new List<string>();
        var lineTokens = new List<string[]>();
        var lines = new List<string>();
        foreach (var line in doc.Lines)
        {
            if (line.IsBlank)
            {
                continue;
            }
            var all = new List<string>();
            foreach (var run in line.Runs.Where(r => !r.IsAnchor))
            {
                var tokens = TextNormalizer.Tokens(run.Text);
                (run.Style.HasFlag(RunStyle.Aside) ? aside : sung).AddRange(tokens);
                all.AddRange(tokens);
            }
            lineTokens.Add(all.ToArray());
            lines.Add(line.PlainText.Trim());
        }
        return new Entry(
            song,
            TextNormalizer.Tokens(song.Title).ToArray(),
            TextNormalizer.Tokens(doc.FirstLine).ToArray(),
            sung.Distinct().ToArray(),
            aside.Distinct().ToArray(),
            lineTokens.ToArray(),
            lines.ToArray()
        );
    }

    /// <summary>All songs in number order.</summary>
    public IReadOnlyList<Song> All => _entries.Select(e => e.Song).ToList();

    /// <summary>All tags of all songs, with the count of songs, in alphabetical order.</summary>
    public IReadOnlyList<(string Tag, int Count)> Tags =>
        _entries
            .SelectMany(e => e.Song.Tags)
            .GroupBy(t => t)
            .Select(g => (g.Key, g.Count()))
            .OrderBy(t => t.Key, StringComparer.Ordinal)
            .ToList();

    public IReadOnlyList<SearchHit> Search(string? query, bool titleOnly = false, int limit = 500)
    {
        var parsed = SearchQuery.Parse(query);
        var hits = Find(parsed, titleOnly, parsed.Tags.Count == 0 ? limit : int.MaxValue);
        return parsed.Tags.Count == 0
            ? hits
            : hits.Where(h => HasTags(h.Song, parsed.Tags)).Take(limit).ToList();
    }

    /// <summary>The song has, for each tag of the search, a tag that starts with it.</summary>
    private static bool HasTags(Song song, IReadOnlyList<string> tags) =>
        tags.All(t => song.Tags.Any(s => s.StartsWith(t, StringComparison.Ordinal)));

    private List<SearchHit> Find(SearchQuery parsed, bool titleOnly, int limit)
    {
        if (parsed.Numbers.Count == 0 && parsed.Words.Count == 0 && parsed.Phrases.Count == 0)
        {
            return _entries
                .Select(e => new SearchHit(e.Song, HitKind.Text, 0, FirstLineOf(e)))
                .ToList();
        }

        var hits = new List<SearchHit>();
        var seen = new HashSet<Guid>();

        foreach (var number in parsed.Numbers)
        {
            foreach (var e in _entries.Where(e => e.Song.Number == number))
            {
                if (seen.Add(e.Song.Id))
                {
                    hits.Add(
                        new SearchHit(e.Song, HitKind.ExactNumber, double.MaxValue, FirstLineOf(e))
                    );
                }
            }
        }

        if (parsed.Words.Count == 0 && parsed.Phrases.Count == 0)
        {
            // Only digits: also give the songs whose number starts with them.
            foreach (var digits in parsed.NumberTexts)
            {
                foreach (
                    var e in _entries.Where(e =>
                        e.Song.Number.ToString().StartsWith(digits, StringComparison.Ordinal)
                    )
                )
                {
                    if (seen.Add(e.Song.Id))
                    {
                        hits.Add(
                            new SearchHit(
                                e.Song,
                                HitKind.NumberPrefix,
                                1e9 - e.Song.Number,
                                FirstLineOf(e)
                            )
                        );
                    }
                }
            }
            return hits.Take(limit).ToList();
        }

        var textHits = new List<SearchHit>();
        foreach (var e in _entries)
        {
            if (seen.Contains(e.Song.Id))
            {
                continue;
            }
            var score = Score(e, parsed, titleOnly);
            if (score > 0)
            {
                textHits.Add(new SearchHit(e.Song, HitKind.Text, score, SnippetOf(e, parsed)));
            }
        }
        hits.AddRange(textHits.OrderByDescending(h => h.Score).ThenBy(h => h.Song.Number));
        return hits.Take(limit).ToList();
    }

    private static double Score(Entry e, SearchQuery q, bool titleOnly)
    {
        double total = 0;
        foreach (var word in q.Words)
        {
            var best = 0.0;
            best = Math.Max(best, FieldScore(e.Title, word, TitleWeight));
            if (!titleOnly)
            {
                best = Math.Max(best, FieldScore(e.FirstLine, word, FirstLineWeight));
                best = Math.Max(best, FieldScore(e.Text, word, TextWeight));
                best = Math.Max(best, FieldScore(e.Aside, word, AsideWeight));
            }
            if (best == 0)
            {
                return 0;
            }
            total += best;
        }

        foreach (var phrase in q.Phrases)
        {
            var best = 0.0;
            if (ContainsPhrase(e.Title, phrase))
            {
                best = TitleWeight * phrase.Count;
            }
            else if (!titleOnly && e.LineTokens.Any(l => ContainsPhrase(l, phrase)))
            {
                best = TextWeight * phrase.Count;
            }
            if (best == 0)
            {
                return 0;
            }
            total += best;
        }

        // A title that starts with the first word ranks higher.
        if (
            q.Words.Count > 0
            && e.Title.Length > 0
            && e.Title[0].StartsWith(q.Words[0], StringComparison.Ordinal)
        )
        {
            total += 2;
        }
        return total;
    }

    private static double FieldScore(string[] tokens, string word, double weight)
    {
        var result = 0.0;
        foreach (var token in tokens)
        {
            if (token == word)
            {
                return weight * 1.5;
            }
            if (token.StartsWith(word, StringComparison.Ordinal))
            {
                result = weight;
            }
        }
        return result;
    }

    private static bool ContainsPhrase(string[] tokens, IReadOnlyList<string> phrase)
    {
        for (var i = 0; i + phrase.Count <= tokens.Length; i++)
        {
            var ok = true;
            for (var j = 0; j < phrase.Count && ok; j++)
            {
                ok =
                    j == phrase.Count - 1
                        ? tokens[i + j].StartsWith(phrase[j], StringComparison.Ordinal)
                        : tokens[i + j] == phrase[j];
            }
            if (ok)
            {
                return true;
            }
        }
        return false;
    }

    private static string SnippetOf(Entry e, SearchQuery q)
    {
        for (var i = 0; i < e.LineTokens.Length; i++)
        {
            var tokens = e.LineTokens[i];
            if (
                q.Phrases.Any(p => ContainsPhrase(tokens, p))
                || q.Words.Any(w => tokens.Any(t => t.StartsWith(w, StringComparison.Ordinal)))
            )
            {
                return e.Lines[i];
            }
        }
        return FirstLineOf(e);
    }

    private static string FirstLineOf(Entry e) => e.Lines.Length > 0 ? e.Lines[0] : "";
}
