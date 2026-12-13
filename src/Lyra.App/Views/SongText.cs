using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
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
        ActualThemeVariantChanged += (_, _) => Build();
        Build();
    }

    private IBrush Res(string key) =>
        this.TryFindResource(key, ActualThemeVariant, out var v) && v is IBrush b
            ? b
            : Brushes.Gray;

    private void Build()
    {
        var inlines = new InlineCollection();
        if (Document is { } doc)
        {
            var anchorBrush = Res("Lyra.AccentStrong");
            var asideBrush = Res("Lyra.TextQuiet");
            var normal = Res("Lyra.TextStrong");
            for (var i = 0; i < doc.Lines.Count; i++)
            {
                var line = doc.Lines[i];
                foreach (var anchor in doc.Anchors.Where(a => a.LineIndex == i))
                {
                    inlines.Add(
                        new Run("▸ " + anchor.Name)
                        {
                            Foreground = anchorBrush,
                            FontSize = 12,
                            FontWeight = FontWeight.SemiBold,
                        }
                    );
                    inlines.Add(new LineBreak());
                }
                if (line.Indent > 0)
                {
                    inlines.Add(new Run(new string(' ', line.Indent * 4)));
                }
                foreach (var run in line.Runs)
                {
                    if (run.Text.Length == 0)
                    {
                        continue;
                    }
                    var r = new Run(run.Text) { Foreground = normal };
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
                        r.Foreground = asideBrush;
                        r.FontSize = 15;
                    }
                    inlines.Add(r);
                }
                if (i < doc.Lines.Count - 1)
                {
                    inlines.Add(new LineBreak());
                }
            }
        }
        Inlines = inlines;
    }
}
