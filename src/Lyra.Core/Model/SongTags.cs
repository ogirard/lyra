namespace Lyra.Core.Model;

/// <summary>
/// The rules of song tags. A tag is one word: letters, digits, "-" and "_". Lyra keeps it in lower
/// case and without "#". The user types and sees it as "#tag".
/// </summary>
public static class SongTags
{
    /// <summary>The tag in its stored form, or empty when nothing is left.</summary>
    public static string Normalize(string? text)
    {
        var chars = (text ?? "")
            .Trim()
            .TrimStart('#')
            .Trim()
            .ToLowerInvariant()
            .Select(c => char.IsWhiteSpace(c) ? '-' : c)
            .Where(c => char.IsLetterOrDigit(c) || c is '-' or '_');
        return new string(chars.ToArray()).Trim('-');
    }

    /// <summary>The tags with an added one, without a double and in alphabetical order.</summary>
    public static IReadOnlyList<string> Add(IEnumerable<string> tags, string text)
    {
        var tag = Normalize(text);
        var all = tags.ToList();
        if (tag.Length > 0 && !all.Contains(tag))
        {
            all.Add(tag);
        }
        return all.Order(StringComparer.Ordinal).ToList();
    }

    public static string Label(string tag) => "#" + tag;
}
