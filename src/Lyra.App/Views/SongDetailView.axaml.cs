using Avalonia.Controls;
using Lyra.App.Services;
using Lyra.App.ViewModels;

namespace Lyra.App.Views;

public partial class SongDetailView : UserControl
{
    public SongDetailView()
    {
        InitializeComponent();
        if (MoreButton.Flyout is MenuFlyout menu)
        {
            menu.Opening += (_, _) => BuildMenu(menu);
        }
    }

    private void BuildMenu(MenuFlyout menu)
    {
        if (DataContext is not MainViewModel vm)
        {
            return;
        }
        menu.Items.Clear();
        menu.Items.Add(
            new MenuItem
            {
                Header = Loc.T("detail.duplicate"),
                Command = vm.DuplicateSelectedCommand,
            }
        );
        var add = new MenuItem { Header = Loc.T("detail.addToList") };
        foreach (var list in vm.AllLists)
        {
            var target = list;
            var item = new MenuItem { Header = list.Name };
            item.Click += (_, _) => vm.AddToList(target);
            add.Items.Add(item);
        }
        add.IsEnabled = add.Items.Count > 0;
        menu.Items.Add(add);
        menu.Items.Add(new Separator());
        menu.Items.Add(
            new MenuItem { Header = Loc.T("detail.delete"), Command = vm.DeleteSelectedCommand }
        );
    }
}
