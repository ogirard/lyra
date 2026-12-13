using Lyra.Core.Model;

namespace Lyra.Core.Search;

public enum HitKind
{
    /// <summary>The song number is exactly the number in the query.</summary>
    ExactNumber,

    /// <summary>The song number starts with the digits of the query.</summary>
    NumberPrefix,

    /// <summary>The words of the query occur in the song.</summary>
    Text,
}

/// <summary>One search result. <see cref="Snippet"/> is the line that matched, or the first line.</summary>
public sealed record SearchHit(Song Song, HitKind Kind, double Score, string Snippet);
