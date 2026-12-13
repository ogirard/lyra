using Lyra.Core.Design;

namespace Lyra.Tools;

internal static class TokensCommand
{
    public static int Run()
    {
        var tokens = DesignTokens.Parse(File.ReadAllText(Repo.TokensJson));
        File.WriteAllText(Repo.TokensAxaml, tokens.ToAxaml());
        File.WriteAllText(Repo.TokensCss, tokens.ToCss());
        Console.WriteLine($"Wrote {Repo.TokensAxaml}");
        Console.WriteLine($"Wrote {Repo.TokensCss}");
        return 0;
    }
}
