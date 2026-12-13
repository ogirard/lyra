namespace Lyra.Core.Updates;

/// <summary>The answer of GET /api/info on the update server.</summary>
public sealed record UpdateInfo
{
    public string Name { get; init; } = "Lyra";
    public string Version { get; init; } = "";
    public string File { get; init; } = "";
    public long Bytes { get; init; }
    public string Sha256 { get; init; } = "";
    public Dictionary<string, string> Notes { get; init; } = [];
}
