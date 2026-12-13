using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Lyra.App.ViewModels;

namespace Lyra.App.Views;

public partial class ListsPane : UserControl
{
    public ListsPane()
    {
        InitializeComponent();
        Items.DoubleTapped += (_, _) => Present();
        Items.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                Present();
                e.Handled = true;
            }
        };
        // Alt+Up and Alt+Down move a song in a song list, Del removes it. The ListBox must not
        // take the arrow keys first, so the handler runs in the tunnel phase.
        Items.AddHandler(
            KeyDownEvent,
            (_, e) =>
            {
                if (DataContext is not ListsViewModel { IsSongList: true } vm)
                {
                    return;
                }
                var alt = e.KeyModifiers == KeyModifiers.Alt;
                if (alt && e.Key == Key.Up)
                {
                    vm.MoveUpCommand.Execute(null);
                }
                else if (alt && e.Key == Key.Down)
                {
                    vm.MoveDownCommand.Execute(null);
                }
                else if (e.Key == Key.Delete && e.KeyModifiers == KeyModifiers.None)
                {
                    vm.RemoveItemCommand.Execute(null);
                }
                else
                {
                    return;
                }
                e.Handled = true;
                Items.Focus();
            },
            RoutingStrategies.Tunnel
        );
        AddBox.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && DataContext is ListsViewModel vm)
            {
                vm.AddByNumberCommand.Execute(null);
                e.Handled = true;
            }
        };
    }

    private void Present()
    {
        if (this.FindAncestorOfType<Window>()?.DataContext is MainViewModel main)
        {
            main.PresentSelectedCommand.Execute(null);
        }
    }
}
