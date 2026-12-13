using Avalonia.Controls;
using Avalonia.Input;
using Lyra.App.ViewModels;

namespace Lyra.App.Views;

public partial class LibraryPane : UserControl
{
    public LibraryPane()
    {
        InitializeComponent();
        Results.DoubleTapped += (_, _) =>
            (DataContext as MainViewModel)?.PresentSelectedCommand.Execute(null);
        Results.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && DataContext is MainViewModel vm)
            {
                vm.PresentSelectedCommand.Execute(null);
                e.Handled = true;
            }
        };
    }
}
