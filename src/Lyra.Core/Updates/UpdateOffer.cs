namespace Lyra.Core.Updates;

/// <summary>A newer version that the server offers.</summary>
public sealed record UpdateOffer(
    string Source,
    UpdateInfo Info,
    AppVersion Version,
    AppVersion Current
)
{
    public Uri DownloadUri => new(new Uri(Source.TrimEnd('/') + "/"), "download/" + Info.File);

    public string NotesFor(string language) =>
        Info.Notes.TryGetValue(language, out var text) ? text
        : Info.Notes.TryGetValue("en", out var en) ? en
        : "";
}
