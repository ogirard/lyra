using System.Text;
using System.Text.RegularExpressions;

namespace Lyra.Core.Markup;

/// <summary>
/// Parses Lyra markup. It accepts the current tags and the tags of Lyra 2. It never fails:
/// an unknown tag stays as text, a close tag without an open tag is ignored, and an open tag
/// without a close tag ends at the end of the text.
/// </summary>
public static partial class MarkupParser
{
    private sealed class State
    {
        public int Bold;
        public int Italic;
        public int Refrain;
        public int Aside;
        public readonly Stack<int> Indents = new();

        public RunStyle Style =>
            (Bold > 0 ? RunStyle.Bold : RunStyle.None)
            | (Italic > 0 ? RunStyle.Italic : RunStyle.None)
            | (Refrain > 0 ? RunStyle.Refrain : RunStyle.None)
            | (Aside > 0 ? RunStyle.Aside : RunStyle.None);

        public int Indent => Indents.Count > 0 ? Indents.Peek() : 0;
    }

    public static SongDocument Parse(string? text)
    {
        text = (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n');
        var lines = new List<DocLine>();
        var runs = new List<Run>();
        var buffer = new StringBuilder();
        var state = new State();

        void Flush()
        {
            if (buffer.Length > 0)
            {
                runs.Add(new Run(buffer.ToString(), state.Style, state.Indent));
                buffer.Clear();
            }
        }

        var i = 0;
        while (i < text.Length)
        {
            var c = text[i];
            if (c == '\n')
            {
                Flush();
                lines.Add(new DocLine(runs));
                runs = [];
                i++;
                continue;
            }

            if (c == '<')
            {
                var match = TagPattern().Match(text, i);
                if (
                    match.Success
                    && match.Index == i
                    && TryApply(match, state, out var anchor, Flush)
                )
                {
                    if (anchor is not null)
                    {
                        Flush();
                        runs.Add(new Run("", state.Style, state.Indent, anchor));
                    }
                    i += match.Length;
                    continue;
                }
            }

            buffer.Append(c);
            i++;
        }

        Flush();
        lines.Add(new DocLine(runs));
        return new SongDocument(lines);
    }

    private static bool TryApply(Match match, State state, out string? anchor, Action flush)
    {
        anchor = null;
        var closing = match.Groups["close"].Success;
        var name = match.Groups["name"].Value.ToLowerInvariant();
        var attrs = match.Groups["attrs"].Value;

        switch (name)
        {
            case "b":
                flush();
                Step(ref state.Bold, closing);
                return true;
            case "i":
                flush();
                Step(ref state.Italic, closing);
                return true;
            case "refrain":
                flush();
                Step(ref state.Refrain, closing);
                return true;
            case "aside":
            case "special":
                flush();
                Step(ref state.Aside, closing);
                return true;
            case "indent":
                flush();
                if (closing)
                {
                    state.Indents.TryPop(out _);
                }
                else
                {
                    state.Indents.Push(ReadInt(attrs, "n"));
                }
                return true;
            case "anchor":
            case "jumpmark":
                if (closing)
                {
                    return true;
                }
                anchor = ReadAttribute(attrs, "name")?.Trim() ?? "";
                return true;
            case "pagebreak":
                return true;
        }

        var legacyIndent = LegacyIndentPattern().Match(name);
        if (legacyIndent.Success)
        {
            flush();
            if (closing)
            {
                state.Indents.TryPop(out _);
            }
            else
            {
                state.Indents.Push(int.Parse(legacyIndent.Groups[1].Value));
            }
            return true;
        }

        return false;
    }

    private static void Step(ref int counter, bool closing)
    {
        if (closing)
        {
            counter = Math.Max(0, counter - 1);
        }
        else
        {
            counter++;
        }
    }

    private static string? ReadAttribute(string attrs, string key)
    {
        var m = Regex.Match(attrs, key + @"\s*=\s*(?:""(?<v>[^""]*)""|'(?<v>[^']*)')");
        return m.Success ? m.Groups["v"].Value : null;
    }

    private static int ReadInt(string attrs, string key) =>
        int.TryParse(ReadAttribute(attrs, key), out var value) ? Math.Clamp(value, 0, 400) : 0;

    [GeneratedRegex(@"<(?<close>/)?(?<name>[a-zA-Z][a-zA-Z0-9]*)(?<attrs>(?:\s+[^<>]*?)?)\s*/?>")]
    private static partial Regex TagPattern();

    [GeneratedRegex(@"^p(\d{1,3})$")]
    private static partial Regex LegacyIndentPattern();
}
