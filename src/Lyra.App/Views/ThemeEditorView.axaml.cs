using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Platform.Storage;
using Lyra.App.Services;
using Lyra.App.ViewModels;
using Lyra.Core.Model;

namespace Lyra.App.Views;

public partial class ThemeEditorView : UserControl
{
    public ThemeEditorView()
    {
        InitializeComponent();
        RefrainBox.ItemTemplate = new FuncDataTemplate<RefrainStyle>(
            (v, _) => new TextBlock { Text = Loc.T("themes.refrain." + v) }
        );
        TitleModeBox.ItemTemplate = new FuncDataTemplate<TitleMode>(
            (v, _) => new TextBlock { Text = Loc.T("themes.titleMode." + v) }
        );
    }

    private async void OnChooseImage(object? sender, RoutedEventArgs e)
    {
        if (
            TopLevel.GetTopLevel(this) is not { } top
            || DataContext is not ThemesViewModel vm
            || (sender as Control)?.DataContext is not ModeFields mode
        )
        {
            return;
        }
        var files = await top.StorageProvider.OpenFilePickerAsync(ImageDialogs.Open());
        if (files.FirstOrDefault()?.TryGetLocalPath() is { } path)
        {
            vm.SetImage(mode, path);
        }
    }

    /// <summary>Opens a colour picker under the swatch. "Apply" writes the hex value.</summary>
    private void OnPickColor(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.DataContext is not ColorField field)
        {
            return;
        }
        var view = new ColorView
        {
            Color = field.Value,
            IsAlphaEnabled = false,
            IsAlphaVisible = false,
            IsColorPaletteVisible = false,
            Width = 320,
        };
        var flyout = new Flyout { Placement = PlacementMode.BottomEdgeAlignedLeft };
        var cancel = new Button { Content = Loc.T("dialog.cancel") };
        var apply = new Button { Classes = { "primary" }, Content = Loc.T("themes.pick.apply") };
        cancel.Click += (_, _) => flyout.Hide();
        apply.Click += (_, _) =>
        {
            field.Pick(view.Color);
            flyout.Hide();
        };
        flyout.Content = new StackPanel
        {
            Spacing = 10,
            Children =
            {
                view,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Spacing = 6,
                    Children = { cancel, apply },
                },
            },
        };
        flyout.ShowAt(button);
    }
}
