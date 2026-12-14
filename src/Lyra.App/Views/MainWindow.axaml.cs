using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Lyra.App.Services;
using Lyra.App.ViewModels;
using Lyra.Core.Diagnostics;

namespace Lyra.App.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        AddHandler(KeyDownEvent, OnPreviewKeyDown, RoutingStrategies.Tunnel);
        AddHandler(KeyUpEvent, OnPreviewKeyUp, RoutingStrategies.Tunnel);
        Deactivated += (_, _) => KeyHints.Instance.Hide();
        SearchBox.AddHandler(KeyDownEvent, OnSearchKeyDown, RoutingStrategies.Tunnel);
        DataContextChanged += (_, _) =>
        {
            if (DataContext is MainViewModel vm)
            {
                vm.FocusSearchRequested += (_, _) => FocusSearch();
                vm.FocusLiveRequested += (_, _) => Dispatcher.UIThread.Post(() => LivePane.Focus());
                vm.Projector.KeyHandler = e =>
                    !e.KeyModifiers.HasFlag(KeyModifiers.Control)
                    && !e.KeyModifiers.HasFlag(KeyModifiers.Alt)
                    && HandleLiveKey(vm, e.Key, e.KeyModifiers.HasFlag(KeyModifiers.Shift));
                Body.ColumnDefinitions[0].Width = new GridLength(vm.Host.Settings.LeftColumnWidth);
                Body.ColumnDefinitions[4].Width = new GridLength(vm.Host.Settings.LiveColumnWidth);
            }
        };
        Opened += (_, _) => FocusSearch();
    }

    private MainViewModel? Vm => DataContext as MainViewModel;

    /// <summary>Keeps the widths of the left column and the live zone for the next start.</summary>
    private void OnSplitterMoved(object? sender, VectorEventArgs e)
    {
        var left = Math.Round(Body.ColumnDefinitions[0].ActualWidth);
        var live = Math.Round(Body.ColumnDefinitions[4].ActualWidth);
        Vm?.Host.UpdateSettings(s => s with { LeftColumnWidth = left, LiveColumnWidth = live });
    }

    public void FocusSearch()
    {
        SearchBox.Focus();
        SearchBox.SelectAll();
    }

    private void OnSearchKeyDown(object? sender, KeyEventArgs e)
    {
        if (Vm is not { } vm)
        {
            return;
        }
        switch (e.Key)
        {
            case Key.Enter:
                vm.PresentFirstCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.Down:
                var list = this.GetVisualDescendants()
                    .OfType<ListBox>()
                    .FirstOrDefault(l => l.Name is "Results" or "Items" && l.IsEffectivelyVisible);
                if (list is not null && list.ItemCount > 0)
                {
                    list.SelectedIndex = Math.Min(list.SelectedIndex + 1, list.ItemCount - 1);
                    (list.ContainerFromIndex(list.SelectedIndex) as Control)?.Focus();
                    e.Handled = true;
                }
                break;
            case Key.Escape:
                if (vm.Query.Length > 0)
                {
                    vm.Query = "";
                }
                else if (vm.Host.Presentation.IsLive)
                {
                    LivePane.Focus();
                }
                e.Handled = true;
                break;
        }
    }

    private void OnMinimize(object? sender, RoutedEventArgs e) =>
        WindowState = WindowState.Minimized;

    private void OnMaximize(object? sender, RoutedEventArgs e) =>
        WindowState =
            WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void OnClose(object? sender, RoutedEventArgs e) => Close();

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == WindowStateProperty && MaximizeGlyph is not null)
        {
            var key = WindowState == WindowState.Maximized ? "Icon.Restore" : "Icon.Maximize";
            if (this.TryFindResource(key, out var glyph) && glyph is string text)
            {
                MaximizeGlyph.Text = text;
            }
        }
    }

    private void OnPreviewKeyUp(object? sender, KeyEventArgs e)
    {
        if (e.Key is Key.LeftAlt or Key.RightAlt)
        {
            KeyHints.Instance.Hide();
        }
    }

    private void OnPreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key is Key.LeftAlt or Key.RightAlt)
        {
            KeyHints.Instance.AltDown(e.KeyModifiers.HasFlag(KeyModifiers.Control));
            return;
        }
        KeyHints.Instance.Hide();
        if (Vm is not { } vm)
        {
            return;
        }
        var ctrl = e.KeyModifiers.HasFlag(KeyModifiers.Control);
        var shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
        var focused = FocusManager?.GetFocusedElement();
        var inText = focused is TextBox or AvaloniaEdit.Editing.TextArea;

        if (ctrl && e.Key == Key.F)
        {
            FocusSearch();
            e.Handled = true;
            return;
        }
        if (ctrl && e.Key == Key.N && !inText)
        {
            vm.NewSongCommand.Execute(null);
            e.Handled = true;
            return;
        }
        if (e.Key == Key.F1)
        {
            vm.ShowHelp(null);
            e.Handled = true;
            return;
        }
        if (e.Key == Key.F5 && vm.Host.Presentation.IsLive)
        {
            vm.Live.ToggleHereCommand.Execute(null);
            e.Handled = true;
            return;
        }
        if (inText || ctrl || e.KeyModifiers.HasFlag(KeyModifiers.Alt))
        {
            return;
        }
        if (focused is ComboBox or Slider or CheckBox || IsInsideEditor(focused))
        {
            return;
        }

        var isLive = vm.Host.Presentation.IsLive;
        if (e.Key == Key.Oem2 || e.Key == Key.Divide)
        {
            FocusSearch();
            e.Handled = true;
            return;
        }
        if (!isLive)
        {
            if (DigitOf(e.Key) is { } d && vm.IsLibrary)
            {
                vm.Query = d.ToString();
                SearchBox.Focus();
                SearchBox.CaretIndex = SearchBox.Text?.Length ?? 0;
                e.Handled = true;
            }
            return;
        }

        if (e.Key == Key.Escape)
        {
            vm.Live.StopCommand.Execute(null);
            FocusSearch();
            ActionTrail.Add("Key Escape");
            e.Handled = true;
            return;
        }
        e.Handled = HandleLiveKey(vm, e.Key, shift);
    }

    /// <summary>The keys of a running presentation. The full screen window here uses them too.</summary>
    private static bool HandleLiveKey(MainViewModel vm, Key key, bool shift)
    {
        if (!vm.Host.Presentation.IsLive)
        {
            return false;
        }
        var live = vm.Live;
        var reverse = vm.Host.Settings.ReversePageKeys;
        var handled = true;
        switch (key)
        {
            case Key.Down:
                live.LineDownCommand.Execute(null);
                break;
            case Key.Up:
                live.LineUpCommand.Execute(null);
                break;
            case Key.Space:
                (shift ? live.PageUpCommand : live.PageDownCommand).Execute(null);
                break;
            case Key.Home:
                live.TopCommand.Execute(null);
                break;
            case Key.End:
                live.EndCommand.Execute(null);
                break;
            case Key.Tab:
                vm.Host.Presentation.NextAnchor(shift ? -1 : +1);
                break;
            case Key.Right:
                live.NextSlideCommand.Execute(null);
                break;
            case Key.Left:
                live.PreviousSlideCommand.Execute(null);
                break;
            case Key.PageDown:
                (reverse ? live.PreviousSongCommand : live.NextSongCommand).Execute(null);
                break;
            case Key.PageUp:
                (reverse ? live.NextSongCommand : live.PreviousSongCommand).Execute(null);
                break;
            case Key.B:
                live.ToggleBlankCommand.Execute(null);
                break;
            case Key.C:
                live.ToggleControlsCommand.Execute(null);
                break;
            default:
                if (DigitOf(key) is { } digit and > 0)
                {
                    vm.Host.Presentation.JumpToAnchor(digit - 1);
                }
                else
                {
                    handled = false;
                }
                break;
        }
        if (handled)
        {
            ActionTrail.Add("Key " + key);
        }
        return handled;
    }

    private static bool IsInsideEditor(IInputElement? element) =>
        element is Visual v && v.FindAncestorOfType<SongEditorView>() is not null;

    private static int? DigitOf(Key key) =>
        key switch
        {
            >= Key.D0 and <= Key.D9 => key - Key.D0,
            >= Key.NumPad0 and <= Key.NumPad9 => key - Key.NumPad0,
            _ => null,
        };

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        Vm?.Projector.Close();
        base.OnClosing(e);
    }
}
