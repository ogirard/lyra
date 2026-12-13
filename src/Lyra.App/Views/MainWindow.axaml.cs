using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Lyra.App.ViewModels;
using Lyra.Core.Diagnostics;

namespace Lyra.App.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        AddHandler(KeyDownEvent, OnPreviewKeyDown, RoutingStrategies.Tunnel);
        SearchBox.AddHandler(KeyDownEvent, OnSearchKeyDown, RoutingStrategies.Tunnel);
        DataContextChanged += (_, _) =>
        {
            if (DataContext is MainViewModel vm)
            {
                vm.FocusSearchRequested += (_, _) => FocusSearch();
                vm.FocusLiveRequested += (_, _) => Dispatcher.UIThread.Post(() => LivePane.Focus());
            }
        };
        Opened += (_, _) => FocusSearch();
    }

    private MainViewModel? Vm => DataContext as MainViewModel;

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

    private void OnPreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (Vm is not { } vm)
        {
            return;
        }
        var ctrl = e.KeyModifiers.HasFlag(KeyModifiers.Control);
        var shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
        var focused = FocusManager?.GetFocusedElement();
        var inText = focused is TextBox;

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
        if (inText || ctrl || e.KeyModifiers.HasFlag(KeyModifiers.Alt))
        {
            return;
        }
        if (focused is ComboBox or Slider or CheckBox || IsInsideEditor(focused))
        {
            return;
        }

        var live = vm.Live;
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

        var reverse = vm.Host.Settings.ReversePageKeys;
        var handled = true;
        switch (e.Key)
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
            case Key.PageDown:
                (reverse ? live.PreviousSongCommand : live.NextSongCommand).Execute(null);
                break;
            case Key.PageUp:
                (reverse ? live.NextSongCommand : live.PreviousSongCommand).Execute(null);
                break;
            case Key.B:
                live.ToggleBlankCommand.Execute(null);
                break;
            case Key.Escape:
                live.StopCommand.Execute(null);
                FocusSearch();
                break;
            default:
                if (DigitOf(e.Key) is { } digit and > 0)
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
            ActionTrail.Add("Key " + e.Key);
        }
        e.Handled = handled;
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
        Vm?.Themes.Flush();
        Vm?.Projector.Close();
        base.OnClosing(e);
    }
}
