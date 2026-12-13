using Lyra.Core.Model;

namespace Lyra.App.Presentation;

/// <summary>The list that started the presentation. Next and previous move in it and wrap at the ends.</summary>
public sealed record PresentationSource(string Label, IReadOnlyList<Song> Songs)
{
    public static PresentationSource Single(Song song) => new("", [song]);
}
