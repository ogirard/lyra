using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Lyra.App.Controls;

/// <summary>
/// Shows a key combination as caps: "Ctrl+F" gives [Ctrl] + [F]. " / " separates alternatives:
/// "PgDn / Space" gives [PgDn] / [Space]. Each cap has a border. The signs between caps are muted.
/// </summary>
public sealed class KeyCaps : StackPanel
{
    public static readonly StyledProperty<string?> KeysProperty = AvaloniaProperty.Register<
        KeyCaps,
        string?
    >(nameof(Keys));

    static KeyCaps()
    {
        KeysProperty.Changed.AddClassHandler<KeyCaps>((c, _) => c.Build());
    }

    public KeyCaps()
    {
        Orientation = Orientation.Horizontal;
        Spacing = 3;
        VerticalAlignment = VerticalAlignment.Center;
    }

    public string? Keys
    {
        get => GetValue(KeysProperty);
        set => SetValue(KeysProperty, value);
    }

    /// <summary>The parts of a key text: caps and the signs between them.</summary>
    public static IReadOnlyList<(string Text, bool IsCap)> Parse(string? keys)
    {
        var parts = new List<(string, bool)>();
        if (string.IsNullOrWhiteSpace(keys))
        {
            return parts;
        }
        var alternatives = keys.Split(" / ", StringSplitOptions.TrimEntries);
        for (var a = 0; a < alternatives.Length; a++)
        {
            if (a > 0)
            {
                parts.Add(("/", false));
            }
            // A "+" alone, or at the end ("Ctrl++"), is the key itself.
            var text = alternatives[a];
            var caps =
                text.Length > 1 && text.EndsWith("++")
                    ? [.. text[..^2].Split('+', StringSplitOptions.TrimEntries), "+"]
                : text == "+" ? ["+"]
                : text.Split('+', StringSplitOptions.TrimEntries);
            for (var c = 0; c < caps.Length; c++)
            {
                if (c > 0)
                {
                    parts.Add(("+", false));
                }
                parts.Add((caps[c], true));
            }
        }
        return parts;
    }

    private void Build()
    {
        Children.Clear();
        foreach (var (text, isCap) in Parse(Keys))
        {
            Children.Add(
                isCap
                    ? new Border
                    {
                        Classes = { "kbd" },
                        Child = new TextBlock { Text = text },
                    }
                    : new TextBlock { Text = text, Classes = { "keySign" } }
            );
        }
    }
}
