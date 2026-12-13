using Lyra.Core.Model;

namespace Lyra.App.ViewModels;

/// <summary>One tag of a song, as a badge. <see cref="Label"/> shows it as "#tag".</summary>
public sealed record TagItem(string Tag)
{
    public string Label => SongTags.Label(Tag);
}
