using System.Globalization;
using System.Text;

namespace Lyra.Core.Search;

/// <summary>
/// Makes words comparable: lower case, no diacritics, and "ae", "oe", "ue", "ss" folded the same
/// way as "ä", "ö", "ü", "ß". The same rules apply to the song text and to the query.
/// </summary>
public static class TextNormalizer
{
    public static IReadOnlyList<string> Tokens(string? text)
    {
        var tokens = new List<string>();
        if (string.IsNullOrEmpty(text))
        {
            return tokens;
        }
        var word = new StringBuilder();
        foreach (var c in text)
        {
            if (char.IsLetterOrDigit(c))
            {
                word.Append(c);
            }
            else if (word.Length > 0)
            {
                // An apostrophe inside a word ("Heil'ger") joins the parts.
                if (c is '\'' or '’')
                {
                    continue;
                }
                tokens.Add(Normalize(word.ToString()));
                word.Clear();
            }
        }
        if (word.Length > 0)
        {
            tokens.Add(Normalize(word.ToString()));
        }
        return tokens;
    }

    public static string Normalize(string word)
    {
        var lower = word.ToLowerInvariant().Replace("ß", "ss");
        var decomposed = lower.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(c);
            }
        }
        return sb.ToString().Replace("ae", "a").Replace("oe", "o").Replace("ue", "u");
    }
}
