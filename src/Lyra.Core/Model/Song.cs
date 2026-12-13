namespace Lyra.Core.Model;

/// <summary>A song: number, title and text in Lyra markup.</summary>
public sealed record Song
{
    public required Guid Id { get; init; }
    public required int Number { get; init; }
    public required string Title { get; init; }
    public string Text { get; init; } = "";
    public string Remark { get; init; } = "";

    /// <summary>Short labels without "#", in the form of <see cref="SongTags.Normalize"/>.</summary>
    public IReadOnlyList<string> Tags { get; init; } = [];

    /// <summary>The theme of this song. Null means the default theme.</summary>
    public Guid? ThemeId { get; init; }

    public DateTimeOffset Created { get; init; }
    public DateTimeOffset Modified { get; init; }

    public static Song Create(
        int number,
        string title,
        string text = "",
        DateTimeOffset? now = null
    )
    {
        var time = now ?? DateTimeOffset.UtcNow;
        return new Song
        {
            Id = Guid.NewGuid(),
            Number = number,
            Title = title,
            Text = text,
            Created = time,
            Modified = time,
        };
    }
}
