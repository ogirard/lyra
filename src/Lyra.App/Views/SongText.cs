using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using Lyra.App.Services;
using Lyra.Core.Markup;
using Run = Avalonia.Controls.Documents.Run;

namespace Lyra.App.Views;

/// <summary>Shows a song document as styled text in the app: refrain bold, aside quiet and italic.</summary>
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
                inlines.Add(
                    Label("▣ " + (slide.Name.Length > 0 ? slide.Name : (s + 1).ToString()))
                );
                inlines.Add(new LineBreak());
            }
            for (var i = 0; i < slide.Lines.Count; i++)
            {
                foreach (var anchor in slide.Anchors.Where(a => a.LineIndex == i))
                {
                    inlines.Add(Label("▸ " + anchor.Name));
                    inlines.Add(new LineBreak());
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

    private Run Label(string text) =>
        new(text)
        {
            Foreground = Res("Lyra.AccentStrong"),
            FontSize = 12,
            FontWeight = FontWeight.SemiBold,
        };

    private void AddLine(InlineCollection inlines, DocLine line)
    {
        if (line.Image is { } image)
        {
            inlines.Add(Label($"▧ {Loc.T("image.preview")} · {image.WidthText}"));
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
            if (run.Style.HasFlag(RunStyle.Italic))
            {
                r.FontStyle = FontStyle.Italic;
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
