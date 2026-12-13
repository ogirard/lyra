using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Lyra.App.Services;
using Lyra.App.ViewModels;

namespace Lyra.App.Views;

public partial class SongEditorView : UserControl
{
    public SongEditorView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) =>
        {
            if (DataContext is SongEditorViewModel vm)
            {
                Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                    (vm.IsNew ? TitleBox : TextEditor).Focus()
                );
            }
        };
        KeyDown += (_, e) =>
        {
            if (DataContext is not SongEditorViewModel vm)
            {
                return;
            }
            if (e.Key == Key.S && e.KeyModifiers.HasFlag(KeyModifiers.Control))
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

    private void Wrap(string open, string close, bool wholeLines)
    {
        var text = TextEditor.Text ?? "";
        var start = Math.Min(TextEditor.SelectionStart, TextEditor.SelectionEnd);
        var end = Math.Max(TextEditor.SelectionStart, TextEditor.SelectionEnd);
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
        var result = text[..start] + open + inner + close + text[end..];
        TextEditor.Text = result;
        TextEditor.SelectionStart = start + open.Length;
        TextEditor.SelectionEnd = start + open.Length + inner.Length;
        TextEditor.Focus();
    }

    private void Insert(string value)
    {
        var text = TextEditor.Text ?? "";
        var at = Math.Min(TextEditor.SelectionStart, TextEditor.SelectionEnd);
        var lineStart = at == 0 ? 0 : text.LastIndexOf('\n', at - 1) + 1;
        TextEditor.Text = text[..lineStart] + value + text[lineStart..];
        TextEditor.CaretIndex = lineStart + value.Length;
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

    private void OnIndent(object? sender, RoutedEventArgs e) =>
        Wrap("<indent n=\"1\">", "</indent>", wholeLines: true);

    private void OnAnchor(object? sender, RoutedEventArgs e)
    {
        var count = (DataContext as SongEditorViewModel)?.Anchors.Count ?? 0;
        Insert($"<anchor name=\"{Loc.F("editor.anchorDefault", count + 1)}\" />\n");
    }
}
