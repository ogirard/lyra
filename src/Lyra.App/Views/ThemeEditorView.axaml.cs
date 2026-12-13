using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Interactivity;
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
        if (TopLevel.GetTopLevel(this) is not { } top || DataContext is not ThemesViewModel vm)
        {
            return;
        }
        var files = await top.StorageProvider.OpenFilePickerAsync(
            new FilePickerOpenOptions
            {
                Title = Loc.T("themes.chooseImage"),
                AllowMultiple = false,
                FileTypeFilter =
                [
                    new FilePickerFileType(Loc.T("themes.imageFiles"))
                    {
                        Patterns = ["*.jpg", "*.jpeg", "*.png", "*.bmp", "*.webp"],
                    },
                ],
            }
        );
        if (files.FirstOrDefault()?.TryGetLocalPath() is { } path)
        {
            vm.SetImage(path);
        }
    }
}
