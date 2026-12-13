namespace Lyra.Core.Legacy;

/// <summary>What the legacy import found and changed.</summary>
public sealed class ImportReport
{
    public int Songs { get; set; }
    public int Anchors { get; set; }
    public int Themes { get; set; }
    public int Lists { get; set; }
    public int ListEntries { get; set; }
    public int Translations { get; set; }
    public int RepairedTexts { get; set; }
    public int TrimmedTexts { get; set; }
    public int IgnoredOldElements { get; set; }
    public List<string> Warnings { get; } = [];
}
