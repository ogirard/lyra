using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Lyra.App.Services;
using Lyra.App.ViewModels;
using Lyra.Core.Markup;
using Lyra.Core.Model;

namespace Lyra.App.Views;

public partial class SongEditorView : UserControl
{
    private readonly MarkupColorizer _colorizer = new();
    private SongEditorViewModel? _vm;
    private bool _syncing;

    /// <summary>Enter adds the typed (or the proposed) tag. Backspace in an empty field removes the last tag.</summary>
    private void OnTagKey(object? sender, KeyEventArgs e)
    {
        if (_vm is null)
        {
            return;
        }
        if (e.Key == Key.Enter)
        {
            var text =
                TagBox.IsDropDownOpen && TagBox.SelectedItem is string proposal
                    ? proposal
                    : TagBox.Text;
            if (_vm.AddTag(text))
            {
                TagBox.Text = "";
                TagBox.IsDropDownOpen = false;
            }
            e.Handled = true;
        }
        else if (e.Key == Key.Back && string.IsNullOrEmpty(TagBox.Text) && _vm.Tags.Count > 0)
        {
            _vm.RemoveTag(_vm.Tags[^1]);
            e.Handled = true;
        }
    }

    private void OnRemoveTag(object? sender, RoutedEventArgs e)
    {
        if ((sender as Control)?.DataContext is TagItem tag)
        {
            _vm?.RemoveTag(tag);
        }
    }

    public SongEditorView()
    {
        InitializeComponent();
        TextEditor.TextArea.TextView.LineTransformers.Add(_colorizer);
        TextEditor.TextArea.SelectionBrush = Avalonia.Media.Brushes.Transparent;
        TextEditor.Options.EnableHyperlinks = false;
        TextEditor.Options.EnableEmailHyperlinks = false;
        TextEditor.Options.HighlightCurrentLine = false;
        TextEditor.TextChanged += (_, _) =>
        {
            _colorizer.Update(TextEditor.Document);
            TextEditor.TextArea.TextView.Redraw();
            ShowCaretSlide();
            if (!_syncing && _vm is not null)
            {
                _syncing = true;
                _vm.Text = TextEditor.Text;
                _syncing = false;
            }
        };
        TextEditor.TextArea.DoubleTapped += OnDoubleTapped;
        TextEditor.TextArea.TextEntered += (_, _) => ShowCompletion();
        TextEditor.TextArea.Caret.PositionChanged += (_, _) => ShowCaretSlide();
        ActualThemeVariantChanged += (_, _) => ApplyTheme();
        // The tag field proposes the known tags that start with the typed text and that the song
        // does not have yet.
        TagBox.ItemFilter = (search, item) =>
            item is string label
            && label.TrimStart('#').StartsWith(SongTags.Normalize(search), StringComparison.Ordinal)
            && _vm?.Tags.Any(t => t.Label == label) != true;
        TagBox.AddHandler(KeyDownEvent, OnTagKey, RoutingStrategies.Tunnel);
        DataContextChanged += (_, _) =>
        {
            if (_vm is not null)
            {
                _vm.PropertyChanged -= OnVmChanged;
            }
            _vm = DataContext as SongEditorViewModel;
            if (_vm is not null)
            {
                _vm.PropertyChanged += OnVmChanged;
                SetEditorText(_vm.Text);
                TagBox.ItemsSource = _vm.KnownTags;
            }
            if (DataContext is SongEditorViewModel vm)
            {
                Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                    (vm.IsNew ? (Control)TitleBox : TextEditor).Focus()
                );
            }
        };
        KeyDown += (_, e) =>
        {
            if (DataContext is not SongEditorViewModel vm)
            {
                return;
            }
            if (e.Key == Key.Space && e.KeyModifiers.HasFlag(KeyModifiers.Control))
            {
                ShowCompletion(always: true);
                e.Handled = true;
            }
            else if (e.Key == Key.S && e.KeyModifiers.HasFlag(KeyModifiers.Control))
            {
                vm.SaveCommand.Execute(null);
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                vm.CancelCommand.Execute(null);
                e.Handled = true;
            }
        };
    }

    protected override void OnAttachedToVisualTree(Avalonia.VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        ApplyTheme();
    }

    private void ApplyTheme()
    {
        _colorizer.Theme = ActualThemeVariant;
        if (
            Avalonia.Application.Current?.TryGetResource(
                "Lyra.AccentSoft",
                ActualThemeVariant,
                out var soft
            ) == true
            && soft is Avalonia.Media.IBrush brush
        )
        {
            TextEditor.TextArea.SelectionBrush = brush;
        }
        TextEditor.TextArea.TextView.Redraw();
    }

    private void OnVmChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SongEditorViewModel.Text) && !_syncing && _vm is not null)
        {
            SetEditorText(_vm.Text);
        }
    }

    private void SetEditorText(string? text)
    {
        if (TextEditor.Text == (text ?? ""))
        {
            return;
        }
        _syncing = true;
        TextEditor.Text = text ?? "";
        _syncing = false;
        _colorizer.Update(TextEditor.Document);
        TextEditor.TextArea.TextView.Redraw();
    }

    /// <summary>Puts open and close around the selection. One undo step undoes it.</summary>
    private void Wrap(string open, string close, bool wholeLines)
    {
        var text = TextEditor.Text ?? "";
        var start = TextEditor.SelectionStart;
        var end = start + TextEditor.SelectionLength;
        if (wholeLines)
        {
            start = start == 0 ? 0 : text.LastIndexOf('\n', Math.Max(0, start - 1)) + 1;
            if (end > start && end > 0 && text[end - 1] == '\n')
            {
                end--;
            }
            var next = text.IndexOf('\n', end);
            end = next < 0 ? text.Length : next;
        }
        var inner = text[start..end];
        TextEditor.Document.Replace(start, end - start, open + inner + close);
        TextEditor.Select(start + open.Length, inner.Length);
        TextEditor.Focus();
    }

    private void Insert(string value)
    {
        var text = TextEditor.Text ?? "";
        var at = TextEditor.SelectionStart;
        var lineStart = at == 0 ? 0 : text.LastIndexOf('\n', at - 1) + 1;
        TextEditor.Document.Insert(lineStart, value);
        TextEditor.CaretOffset = lineStart + value.Length;
        TextEditor.Focus();
    }

    private void OnRefrain(object? sender, RoutedEventArgs e) =>
        Wrap("<refrain>", "</refrain>", wholeLines: true);

    private void OnAside(object? sender, RoutedEventArgs e) =>
        Wrap("<aside>", "</aside>", wholeLines: false);

    private void OnBold(object? sender, RoutedEventArgs e) =>
        Wrap("<b>", "</b>", wholeLines: false);

    private void OnItalic(object? sender, RoutedEventArgs e) =>
        Wrap("<i>", "</i>", wholeLines: false);

    private void OnNote(object? sender, RoutedEventArgs e) =>
        Wrap("<note>", "</note>", wholeLines: true);

    private void OnQuote(object? sender, RoutedEventArgs e) =>
        Wrap("<quote>", "</quote>", wholeLines: true);

    private void OnIndent(object? sender, RoutedEventArgs e) =>
        Wrap("<indent n=\"1\">", "</indent>", wholeLines: true);

    // The preview shows the slide of the caret. A slide tag at the very start names the first slide.
    private void ShowCaretSlide()
    {
        var text = TextEditor.Text ?? "";
        var tags = _colorizer.Spans.Where(s => s.Kind == MarkupSpanKind.SlideTag).ToList();
        var before = tags.Count(s => s.Start < TextEditor.CaretOffset);
        var leading = tags.Count > 0 && text[..tags[0].Start].Trim().Length == 0 ? 1 : 0;
        Preview.Slide = Math.Max(0, before - leading);
    }

    // After "<" the editor proposes the tags. In an image tag it proposes align and width values.
    // Ctrl+Space proposes the tags at any place.
    private void ShowCompletion(bool always = false)
    {
        var text = TextEditor.Text ?? "";
        var caret = TextEditor.CaretOffset;
        var (start, items) = MarkupCompletion.At(text, caret);
        if (items.Count == 0 && always)
        {
            (start, items) = MarkupCompletion.At(text[..caret] + "<", caret + 1);
            start = caret;
        }
        if (items.Count == 0)
        {
            return;
        }
        var window = new AvaloniaEdit.CodeCompletion.CompletionWindow(TextEditor.TextArea)
        {
            StartOffset = start,
        };
        foreach (var item in items)
        {
            window.CompletionList.CompletionData.Add(
                new CompletionData(item, () => PickImage(), DefaultName(item.Label))
            );
        }
        window.Show();
    }

    private void OnSlide(object? sender, RoutedEventArgs e) =>
        Insert($"<slide name=\"{DefaultName("slide")}\" />\n");

    /// <summary>The next free default name of an anchor ("Strophe 3") or a slide ("Seite 2").</summary>
    private string? DefaultName(string tag)
    {
        var doc = SongDocument.Parse(TextEditor.Text ?? "");
        return tag switch
        {
            "anchor" => Loc.F("editor.anchorDefault", doc.Anchors.Count + 1),
            "slide" => Loc.F("editor.slideDefault", doc.Slides.Count + 1),
            _ => null,
        };
    }

    private void OnImage(object? sender, RoutedEventArgs e) => PickImage();

    private async void PickImage()
    {
        if (TopLevel.GetTopLevel(this) is not { } top || DataContext is not SongEditorViewModel vm)
        {
            return;
        }
        var files = await top.StorageProvider.OpenFilePickerAsync(ImageDialogs.Open());
        if (
            files.FirstOrDefault()?.TryGetLocalPath() is { } path
            && vm.ImportImage(path) is { } tag
        )
        {
            Insert(tag + "\n");
        }
    }

    // The background of the slide of the caret. A slide has one background: a new one replaces it.
    private async void OnBackground(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is not { } top || DataContext is not SongEditorViewModel vm)
        {
            return;
        }
        var files = await top.StorageProvider.OpenFilePickerAsync(ImageDialogs.Open());
        if (
            files.FirstOrDefault()?.TryGetLocalPath() is not { } path
            || vm.ImportBackground(path) is not { } tag
        )
        {
            return;
        }
        var text = TextEditor.Text ?? "";
        var caret = TextEditor.CaretOffset;
        var slides = _colorizer.Spans.Where(s => s.Kind == MarkupSpanKind.SlideTag).ToList();
        var current = slides.LastOrDefault(s => s.Start < caret);
        var next = slides.FirstOrDefault(s => s.Start >= caret);
        var from = current.Length > 0 ? current.End : 0;
        if (from < text.Length && text[from] == '\n')
        {
            from++;
        }
        var to = next.Length > 0 ? next.Start : text.Length;
        var old = _colorizer.Spans.FirstOrDefault(s =>
            s.Kind == MarkupSpanKind.BackgroundTag && s.Start >= from && s.Start < to
        );
        if (old.Length > 0)
        {
            TextEditor.Document.Replace(old.Start, old.Length, tag);
        }
        else
        {
            TextEditor.Document.Insert(from, tag + "\n");
        }
        TextEditor.Focus();
    }

    // A double click on an image tag shows the picture.
    private async void OnDoubleTapped(object? sender, TappedEventArgs e)
    {
        var text = TextEditor.Text ?? "";
        var at = TextEditor.CaretOffset;
        var span = _colorizer.Spans.FirstOrDefault(s =>
            s.Kind is MarkupSpanKind.ImageTag or MarkupSpanKind.BackgroundTag
            && s.Start <= at
            && at <= s.End
        );
        if (span.Length == 0)
        {
            return;
        }
        var tag = SongDocument.Parse(text[span.Start..span.End]);
        var key = tag.Lines.FirstOrDefault()?.Image?.Key
            ?? tag.Slides.FirstOrDefault()?.Background?.Key;
        if (key is not null)
        {
            e.Handled = true;
            await Dialogs.ShowPicture(this, key);
        }
    }

    private void OnAnchor(object? sender, RoutedEventArgs e)
    {
        Insert($"<anchor name=\"{DefaultName("anchor")}\" />\n");
    }
}
