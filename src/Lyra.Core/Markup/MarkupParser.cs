using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Lyra.Core.Markup;

/// <summary>
/// Parses Lyra markup, also the tags of Lyra 2. It never fails: an unknown tag stays as text, a
/// close tag without an open tag is ignored, and an open tag without a close tag ends at the end
/// of its slide.
/// </summary>
public static partial class MarkupParser
{
    public static SongDocument Parse(string? text)
    {
        var parser = new Parser((text ?? "").Replace("\r\n", "\n").Replace('\r', '\n'));
        return parser.Run();
    }

    private sealed class Parser(string text)
    {
        private readonly List<Slide> _slides = [];
        private readonly StringBuilder _buffer = new();
        private List<DocLine> _lines = [];
        private List<Run> _runs = [];
        private string _slideName = "";
        private SlideBackground? _background;
        private Styles _styles = new();
        private int _pos;
        private bool _afterBlock;
        private bool _skipBreak;

        public SongDocument Run()
        {
            while (_pos < text.Length)
            {
                var c = text[_pos];
                if (c == '<' && TryTag())
                {
                    continue;
                }
                _afterBlock = false;
                if (c == '\n')
                {
                    EndLine();
                }
                else
                {
                    _buffer.Append(c);
                }
                _pos++;
            }
            if (!_afterBlock || _buffer.Length > 0 || _runs.Count > 0)
            {
                EndLine();
            }
            EndSlide();
            return new SongDocument(_slides);
        }

        private bool TryTag()
        {
            var match = TagPattern().Match(text, _pos);
            if (!match.Success || match.Index != _pos)
            {
                return false;
            }
            var closing = match.Groups["close"].Success;
            var name = match.Groups["name"].Value.ToLowerInvariant();
            var attrs = match.Groups["attrs"].Value;
            if (!Apply(name, closing, attrs))
            {
                return false;
            }
            _pos += match.Length;
            // The line break after a slide or picture tag belongs to the tag.
            if (_skipBreak && _pos < text.Length && text[_pos] == '\n')
            {
                _pos++;
            }
            _skipBreak = false;
            return true;
        }

        private bool Apply(string name, bool closing, string attrs)
        {
            switch (name)
            {
                case "b":
                    Flush();
                    _styles.Bold = Step(_styles.Bold, closing);
                    return true;
                case "i":
                    Flush();
                    _styles.Italic = Step(_styles.Italic, closing);
                    return true;
                case "refrain":
                    Flush();
                    _styles.Refrain = Step(_styles.Refrain, closing);
                    return true;
                case "aside" or "special":
                    Flush();
                    _styles.Aside = Step(_styles.Aside, closing);
                    return true;
                case "note":
                    Flush();
                    _styles.Note = Step(_styles.Note, closing);
                    return true;
                case "quote":
                    Flush();
                    _styles.Quote = Step(_styles.Quote, closing);
                    return true;
                case "indent":
                    Flush();
                    Indent(closing, ReadInt(attrs, "n"));
                    return true;
                case "anchor" or "jumpmark":
                    if (!closing)
                    {
                        Flush();
                        _runs.Add(
                            new Run(
                                "",
                                _styles.Style,
                                _styles.Indent,
                                Attribute(attrs, "name")?.Trim() ?? ""
                            )
                        );
                    }
                    return true;
                case "slide":
                    if (!closing)
                    {
                        StartBlock();
                        EndSlide();
                        _slideName = Attribute(attrs, "name")?.Trim() ?? "";
                        _styles = new Styles();
                        EndBlock();
                    }
                    return true;
                case "image":
                    if (!closing && Image(attrs) is { } image)
                    {
                        StartBlock();
                        _lines.Add(DocLine.Picture(image));
                        EndBlock();
                    }
                    return true;
                case "background":
                    if (!closing)
                    {
                        StartBlock();
                        if (Attribute(attrs, "key")?.Trim() is { Length: > 0 } key)
                        {
                            var dim = int.TryParse(Attribute(attrs, "dim")?.Trim(), out var d)
                                ? Math.Clamp(d, 0, 100)
                                : SlideBackground.DefaultDim;
                            _background = new SlideBackground(key, dim);
                        }
                        EndBlock();
                    }
                    return true;
                case "pagebreak":
                    return true;
            }

            var legacyIndent = LegacyIndentPattern().Match(name);
            if (!legacyIndent.Success)
            {
                return false;
            }
            Flush();
            Indent(closing, int.Parse(legacyIndent.Groups[1].Value, CultureInfo.InvariantCulture));
            return true;
        }

        private void Flush()
        {
            if (_buffer.Length > 0)
            {
                _runs.Add(new Run(_buffer.ToString(), _styles.Style, _styles.Indent));
                _buffer.Clear();
            }
        }

        private void EndLine()
        {
            Flush();
            _lines.Add(new DocLine(_runs));
            _runs = [];
        }

        // A slide or a picture stands on a line of its own: end the text before it.
        private void StartBlock()
        {
            Flush();
            if (_runs.Count > 0)
            {
                EndLine();
            }
        }

        private void EndSlide()
        {
            // An empty first slide means the text starts with a slide tag: that slide is the first.
            if (
                _lines.Count > 0
                || _slides.Count > 0
                || _slideName.Length > 0
                || _background is not null
            )
            {
                _slides.Add(new Slide(_slideName, _lines, _background));
            }
            _lines = [];
            _background = null;
        }

        private void EndBlock()
        {
            _afterBlock = true;
            _skipBreak = true;
        }

        private void Indent(bool closing, int value)
        {
            if (closing)
            {
                _styles.Indents.TryPop(out _);
            }
            else
            {
                _styles.Indents.Push(value);
            }
        }
    }

    private sealed class Styles
    {
        public int Bold;
        public int Italic;
        public int Refrain;
        public int Aside;
        public int Note;
        public int Quote;
        public readonly Stack<int> Indents = new();

        public RunStyle Style =>
            (Bold > 0 ? RunStyle.Bold : RunStyle.None)
            | (Italic > 0 ? RunStyle.Italic : RunStyle.None)
            | (Refrain > 0 ? RunStyle.Refrain : RunStyle.None)
            | (Aside > 0 ? RunStyle.Aside : RunStyle.None)
            | (Note > 0 ? RunStyle.Note : RunStyle.None)
            | (Quote > 0 ? RunStyle.Quote : RunStyle.None);

        public int Indent => Indents.Count > 0 ? Indents.Peek() : 0;
    }

    private static int Step(int counter, bool closing) =>
        closing ? Math.Max(0, counter - 1) : counter + 1;

    private static SongImage? Image(string attrs)
    {
        var key = Attribute(attrs, "key")?.Trim();
        if (string.IsNullOrEmpty(key))
        {
            return null;
        }
        var align = Attribute(attrs, "align")?.Trim().ToLowerInvariant() switch
        {
            "left" => ImageAlign.Left,
            "right" => ImageAlign.Right,
            _ => ImageAlign.Center,
        };
        var width = WidthPattern().Match(Attribute(attrs, "width") ?? "");
        if (!width.Success)
        {
            return new SongImage(key, align, 100, true);
        }
        var value = double.Parse(width.Groups["value"].Value, CultureInfo.InvariantCulture);
        var percent = width.Groups["unit"].Value == "%";
        return new SongImage(key, align, Math.Clamp(value, 1, percent ? 100 : 4000), percent);
    }

    private static string? Attribute(string attrs, string key)
    {
        var m = Regex.Match(attrs, @"\b" + key + @"\s*=\s*(?:""(?<v>[^""]*)""|'(?<v>[^']*)')");
        return m.Success ? m.Groups["v"].Value : null;
    }

    private static int ReadInt(string attrs, string key) =>
        int.TryParse(Attribute(attrs, key), out var value) ? Math.Clamp(value, 0, 400) : 0;

    [GeneratedRegex(@"<(?<close>/)?(?<name>[a-zA-Z][a-zA-Z0-9]*)(?<attrs>(?:\s+[^<>]*?)?)\s*/?>")]
    private static partial Regex TagPattern();

    [GeneratedRegex(@"^p(\d{1,3})$")]
    private static partial Regex LegacyIndentPattern();

    [GeneratedRegex(@"^\s*(?<value>\d+(?:\.\d+)?)\s*(?<unit>%|px)?\s*$")]
    private static partial Regex WidthPattern();
}
