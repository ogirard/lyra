using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Lyra.Core.Design;

/// <summary>
/// Reads design/tokens.json and writes the Avalonia resources and the CSS variables. A test checks
/// that the generated files match the tokens.
/// </summary>
public sealed class DesignTokens
{
    public required IReadOnlyList<(string Name, string Light, string Dark)> Colors { get; init; }
    public required IReadOnlyList<(string Name, double Value)> Radius { get; init; }
    public required IReadOnlyList<(string Name, double Value)> Space { get; init; }
    public required IReadOnlyList<(string Name, string Value)> Font { get; init; }

    public static DesignTokens Parse(string json)
    {
        using var doc = JsonDocument.Parse(
            json,
            new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip }
        );
        var root = doc.RootElement;
        return new DesignTokens
        {
            Colors = root.GetProperty("color")
                .EnumerateObject()
                .Select(p =>
                    (
                        p.Name,
                        p.Value.GetProperty("light").GetString()!,
                        p.Value.GetProperty("dark").GetString()!
                    )
                )
                .ToList(),
            Radius = root.GetProperty("radius")
                .EnumerateObject()
                .Select(p => (p.Name, p.Value.GetDouble()))
                .ToList(),
            Space = root.GetProperty("space")
                .EnumerateObject()
                .Select(p => (p.Name, p.Value.GetDouble()))
                .ToList(),
            Font = root.GetProperty("font")
                .EnumerateObject()
                .Select(p =>
                    (
                        p.Name,
                        p.Value.ValueKind == JsonValueKind.Number
                            ? p.Value.GetDouble().ToString(CultureInfo.InvariantCulture)
                            : p.Value.GetString()!
                    )
                )
                .ToList(),
        };
    }

    /// <summary>"surface-base" becomes "SurfaceBase".</summary>
    public static string Pascal(string name) =>
        string.Concat(name.Split('-').Select(p => char.ToUpperInvariant(p[0]) + p[1..]));

    public string ToAxaml()
    {
        var sb = new StringBuilder();
        sb.AppendLine(
            "<!-- Generated from design/tokens.json by the Lyra.Tools command \"tokens\". Do not edit. -->"
        );
        sb.AppendLine(
            "<ResourceDictionary xmlns=\"https://github.com/avaloniaui\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">"
        );
        sb.AppendLine("  <ResourceDictionary.ThemeDictionaries>");
        foreach (var variant in new[] { "Light", "Dark" })
        {
            sb.AppendLine($"    <ResourceDictionary x:Key=\"{variant}\">");
            foreach (var (name, light, dark) in Colors)
            {
                var value = ToAxamlColor(variant == "Light" ? light : dark);
                sb.AppendLine($"      <Color x:Key=\"Lyra.{Pascal(name)}.Color\">{value}</Color>");
                sb.AppendLine(
                    $"      <SolidColorBrush x:Key=\"Lyra.{Pascal(name)}\" Color=\"{value}\" />"
                );
            }
            var accent = Colors.First(c => c.Name == "accent-base");
            var accentValue = variant == "Light" ? accent.Light : accent.Dark;
            sb.AppendLine($"      <Color x:Key=\"SystemAccentColor\">{accentValue}</Color>");
            sb.AppendLine($"      <Color x:Key=\"SystemAccentColorDark1\">{accentValue}</Color>");
            sb.AppendLine($"      <Color x:Key=\"SystemAccentColorLight1\">{accentValue}</Color>");
            sb.AppendLine("    </ResourceDictionary>");
        }
        sb.AppendLine("  </ResourceDictionary.ThemeDictionaries>");
        foreach (var (name, value) in Radius)
        {
            var v = value.ToString(CultureInfo.InvariantCulture);
            sb.AppendLine(
                $"  <CornerRadius x:Key=\"Lyra.Radius.{Pascal(name)}\">{v}</CornerRadius>"
            );
        }
        foreach (var (name, value) in Space)
        {
            sb.AppendLine(
                $"  <x:Double x:Key=\"Lyra.Space.{name}\">{value.ToString(CultureInfo.InvariantCulture)}</x:Double>"
            );
        }
        foreach (
            var (name, value) in Font.Where(f =>
                f.Name.StartsWith("size-", StringComparison.Ordinal)
            )
        )
        {
            sb.AppendLine($"  <x:Double x:Key=\"Lyra.Font.{Pascal(name)}\">{value}</x:Double>");
        }
        sb.AppendLine("</ResourceDictionary>");
        return sb.ToString().Replace("\r\n", "\n");
    }

    public string ToCss()
    {
        var sb = new StringBuilder();
        sb.AppendLine(
            "/* Generated from design/tokens.json by `dotnet run --project src/Lyra.Tools -- tokens`. Do not edit. */"
        );
        void Block(string selector, Func<(string Name, string Light, string Dark), string> pick)
        {
            sb.AppendLine(selector + " {");
            foreach (var c in Colors)
            {
                sb.AppendLine($"  --lyra-{c.Name}: {pick(c)};");
            }
            sb.AppendLine("}");
        }
        sb.AppendLine(":root {");
        foreach (var (name, value) in Radius)
        {
            sb.AppendLine(
                $"  --lyra-radius-{name}: {value.ToString(CultureInfo.InvariantCulture)}px;"
            );
        }
        foreach (var (name, value) in Space)
        {
            sb.AppendLine(
                $"  --lyra-space-{name}: {value.ToString(CultureInfo.InvariantCulture)}px;"
            );
        }
        foreach (var (name, value) in Font)
        {
            sb.AppendLine(
                name.StartsWith("size-", StringComparison.Ordinal)
                    ? $"  --lyra-font-{name}: {value}px;"
                    : $"  --lyra-font-{name}: \"{value}\";"
            );
        }
        sb.AppendLine("}");
        Block(":root, :root[data-theme=\"light\"]", c => c.Light);
        sb.AppendLine("@media (prefers-color-scheme: dark) {");
        sb.Append("  ");
        Block(":root:not([data-theme=\"light\"])", c => c.Dark);
        sb.AppendLine("}");
        Block(":root[data-theme=\"dark\"]", c => c.Dark);
        return sb.ToString().Replace("\r\n", "\n");
    }

    /// <summary>
    /// The JSON uses the web form #RRGGBBAA for a colour with alpha. Avalonia reads #AARRGGBB.
    /// </summary>
    public static string ToAxamlColor(string value) =>
        value.Length == 9 && value[0] == '#' ? "#" + value[7..9] + value[1..7] : value;
}
