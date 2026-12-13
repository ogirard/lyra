using Lyra.Core.Model;
using Lyra.Core.Search;

namespace Lyra.App.ViewModels;

/// <summary>One row in a song list.</summary>
public sealed record SongItem(
    Song Song,
    string Snippet,
    HitKind Kind = HitKind.Text,
    int Position = -1
)
{
    public int Number => Song.Number;
    public string Title => Song.Title;
    public bool IsNumberHit => Kind == HitKind.ExactNumber;
    public bool HasSnippet => Snippet.Length > 0;
}
