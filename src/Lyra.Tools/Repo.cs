namespace Lyra.Tools;

/// <summary>Finds the repo root: the folder that holds Lyra.slnx.</summary>
internal static class Repo
{
    public static string Root
    {
        get
        {
            var dir = new DirectoryInfo(Environment.CurrentDirectory);
            while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Lyra.slnx")))
            {
                dir = dir.Parent;
            }
            return dir?.FullName
                ?? throw new InvalidOperationException("Run this inside the Lyra repo.");
        }
    }

    public static string TokensJson => Path.Combine(Root, "design", "tokens.json");
    public static string TokensAxaml =>
        Path.Combine(Root, "src", "Lyra.App", "Styles", "Tokens.axaml");
    public static string TokensCss =>
        Path.Combine(Root, "src", "Lyra.Web", "wwwroot", "css", "tokens.css");
}
