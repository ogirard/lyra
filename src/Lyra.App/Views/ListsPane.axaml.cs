using Avalonia.Controls;
using Avalonia.Input;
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
