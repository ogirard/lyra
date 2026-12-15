namespace Lyra.Core.Markup;

[Flags]
public enum RunStyle
{
    None = 0,
    Bold = 1,
    Italic = 2,
    Refrain = 4,
    Aside = 8,

    /// <summary>A panel with a soft fill: an announcement or a note for the people.</summary>
    Note = 16,

    /// <summary>A panel with a bar: a quotation, for example a Bible verse.</summary>
    Quote = 32,
}
