using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using Lyra.App.Services;
using Lyra.Core.Markup;
using Run = Avalonia.Controls.Documents.Run;

namespace Lyra.App.Views;

/// <summary>Shows a song document as styled text in the app: refrain bold, aside quiet and italic, a note in the accent colour, a quote italic.</summary>
public sealed class SongText : SelectableTextBlock
{
    public static readonly StyledProperty<SongDocument?> DocumentProperty =
        AvaloniaProperty.Register<SongText, SongDocument?>(nameof(Document));

    public SongText()
    {
        TextWrapping = TextWrapping.Wrap;
        FontSize = 17;
        LineHeight = 27;
        ActualThemeVariantChanged += (_, _) => Build();
    }

    public SongDocument? Document
    {
        get => GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == DocumentProperty)
        {
            Build();
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Build();
    }

    private IBrush Res(string key) =>
        this.TryFindResource(key, ActualThemeVariant, out var v) && v is IBrush b
            ? b
            : Brushes.Gray;

    private FontFamily IconFont =>
        this.TryFindResource("Lyra.IconFont", out var v) && v is FontFamily f
            ? f
            : FontFamily.Default;

    private string Icon(string key) =>
        this.TryFindResource(key, out var v) && v is string s ? s : "";

    private void Build()
    {
        var inlines = new InlineCollection();
        var slides = Document?.Slides ?? [];
        for (var s = 0; s < slides.Count; s++)
        {
            var slide = slides[s];
            if (s > 0 || slide.Name.Length > 0)
            {
                if (s > 0)
                {
                    inlines.Add(new LineBreak());
                }
                Label(
                    inlines,
                    "Icon.Slide",
                    slide.Name.Length > 0 ? slide.Name : (s + 1).ToString()
                );
            }
            if (slide.Background is not null)
            {
                Label(inlines, "Icon.Background", Loc.T("background.label"));
            }
            for (var i = 0; i < slide.Lines.Count; i++)
            {
                foreach (var anchor in slide.Anchors.Where(a => a.LineIndex == i))
                {
                    Label(inlines, "Icon.Anchor", anchor.Name);
                }
                AddLine(inlines, slide.Lines[i]);
                if (i < slide.Lines.Count - 1)
                {
                    inlines.Add(new LineBreak());
                }
            }
        }
        Inlines = inlines;
    }

    // A small line in the accent colour: an icon of the icon font and a name.
    private void Label(InlineCollection inlines, string icon, string text, bool lineBreak = true)
    {
        var brush = Res("Lyra.AccentStrong");
        inlines.Add(
            new Run(Icon(icon) + " ")
            {
                Foreground = brush,
                FontFamily = IconFont,
                FontSize = 11,
                BaselineAlignment = BaselineAlignment.Center,
            }
        );
        inlines.Add(
            new Run(text)
            {
                Foreground = brush,
                FontSize = 12,
                FontWeight = FontWeight.SemiBold,
            }
        );
        if (lineBreak)
        {
            inlines.Add(new LineBreak());
        }
    }

    private void AddLine(InlineCollection inlines, DocLine line)
    {
        if (line.Image is { } image)
        {
            Label(
                inlines,
                "Icon.Image",
                $"{Loc.T("image.preview")} · {image.WidthText}",
                lineBreak: false
            );
            return;
        }
        if (line.Indent > 0)
        {
            inlines.Add(new Run(new string(' ', line.Indent * 4)));
        }
        foreach (var run in line.Runs.Where(r => r.Text.Length > 0))
        {
            var r = new Run(run.Text) { Foreground = Res("Lyra.TextStrong") };
            if (run.Style.HasFlag(RunStyle.Refrain) || run.Style.HasFlag(RunStyle.Bold))
            {
                r.FontWeight = FontWeight.SemiBold;
            }
            if (run.Style.HasFlag(RunStyle.Italic) || run.Style.HasFlag(RunStyle.Quote))
            {
                r.FontStyle = FontStyle.Italic;
            }
            if (run.Style.HasFlag(RunStyle.Note))
            {
                r.Foreground = Res("Lyra.AccentStrong");
            }
            if (run.Style.HasFlag(RunStyle.Aside))
            {
                r.FontStyle = FontStyle.Italic;
                r.Foreground = Res("Lyra.TextQuiet");
                r.FontSize = 15;
            }
            inlines.Add(r);
        }
    }
}
