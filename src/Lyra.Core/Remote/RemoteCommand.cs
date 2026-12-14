using System.Text.Json;

namespace Lyra.Core.Remote;

/// <summary>
/// A command from the phone remote, for example <c>{"cmd":"anchor","index":2}</c>. Only the names
/// in <see cref="Names"/> are valid. The app does the same as for a click in the live zone.
/// </summary>
public sealed record RemoteCommand(string Name, int Index = -1, Guid ThemeId = default)
{
    public const string Anchor = "anchor";
    public const string Slide = "slide";
    public const string Theme = "theme";

    /// <summary>All valid command names.</summary>
    public static readonly IReadOnlySet<string> Names = new HashSet<string>
    {
        "nextSong",
        "previousSong",
        "top",
        "end",
        "pageUp",
        "pageDown",
        Anchor,
        Slide,
        "nextSlide",
        "previousSlide",
        "blank",
        "mode",
        "controls",
        Theme,
        "resetTheme",
        "here",
        "window",
        "off",
        "stop",
    };

    /// <summary>Reads a command. Returns null for each message that is not a valid command.</summary>
    public static RemoteCommand? Parse(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (
                root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("cmd", out var cmd)
                || cmd.ValueKind != JsonValueKind.String
                || cmd.GetString() is not { } name
                || !Names.Contains(name)
            )
            {
                return null;
            }
            switch (name)
            {
                case Anchor or Slide:
                    return
                        root.TryGetProperty("index", out var index)
                        && index.TryGetInt32(out var i)
                        && i >= 0
                        ? new RemoteCommand(name, i)
                        : null;
                case Theme:
                    return
                        root.TryGetProperty("id", out var id)
                        && id.ValueKind == JsonValueKind.String
                        && Guid.TryParse(id.GetString(), out var themeId)
                        ? new RemoteCommand(name, ThemeId: themeId)
                        : null;
                default:
                    return new RemoteCommand(name);
            }
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
