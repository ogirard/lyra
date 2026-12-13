using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Lyra.App.Services;
using Lyra.App.ViewModels;

namespace Lyra.App.Views;

public partial class SongDetailView : UserControl
{
    public SongDetailView() => InitializeComponent();

    /// <summary>
    /// Builds the menu at each click, so that it shows the current lists. A MenuFlyout that is
    /// empty when it opens stays empty, so the items must exist before ShowAt.
    /// </summary>
    private void OnMore(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm)
        {
            return;
        }
        var menu = new MenuFlyout { Placement = PlacementMode.BottomEdgeAlignedRight };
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
        menu.ShowAt(MoreButton);
    }
}
