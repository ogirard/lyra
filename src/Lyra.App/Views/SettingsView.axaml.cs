using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using Lyra.App.Presentation;
using Lyra.App.Services;
using Lyra.App.ViewModels;
using Lyra.Core;

namespace Lyra.App.Views;

public partial class SettingsView : UserControl
{
    private bool _loadingScreens;

    public SettingsView()
    {
        InitializeComponent();
        AttachedToVisualTree += (_, _) => LoadScreens();
        ScreenBox.SelectionChanged += (_, _) =>
        {
            if (_loadingScreens || ScreenBox.SelectedItem is not ScreenOption option)
            {
                return;
            }
            var id = option.Id == "" ? "" : option.Id;
            AppHost.Current.UpdateSettings(s => s with { PresentationScreen = id });
            Projector?.Reopen();
        };
    }

    private ProjectorService? Projector =>
        (this.FindAncestorOfType<Window>()?.DataContext as MainViewModel)?.Projector;

    private SettingsViewModel? Vm => DataContext as SettingsViewModel;

    private void LoadScreens()
    {
        if (Projector is not { } projector)
        {
            return;
        }
        _loadingScreens = true;
        var options = new List<ScreenOption> { new("", Loc.T("settings.screen.auto"), false) };
        options.AddRange(projector.Screens());
        ScreenBox.ItemsSource = options;
        ScreenBox.SelectedItem = options.FirstOrDefault(o =>
            o.Id == AppHost.Current.Settings.PresentationScreen
        ) ?? options[0];
        _loadingScreens = false;
    }

    private void OnRefreshScreens(object? sender, RoutedEventArgs e) => LoadScreens();

    /// <summary>Opens the folder in Windows Explorer.</summary>
    public static void OpenFolder(string path)
    {
        if (Directory.Exists(path))
        {
            Process.Start(
                new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    ArgumentList = { LyraPaths.Display(path) },
                    UseShellExecute = false,
                }
            );
        }
    }

    private void OnOpenDataFolder(object? sender, RoutedEventArgs e) =>
        OpenFolder(AppHost.Current.DataFolder);

    private void OnOpenBackupFolder(object? sender, RoutedEventArgs e)
    {
        if (Vm is { HasBackupFolder: true } vm)
        {
            OpenFolder(vm.BackupFolder);
        }
    }

    private async void OnShowLog(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is Window owner)
        {
            await new LogWindow().ShowDialog(owner);
        }
    }

    private async Task<string?> PickFolder(string title)
    {
        if (TopLevel.GetTopLevel(this) is not { } top)
        {
            return null;
        }
        var folders = await top.StorageProvider.OpenFolderPickerAsync(
            new FolderPickerOpenOptions { Title = title, AllowMultiple = false }
        );
        return folders.FirstOrDefault()?.TryGetLocalPath();
    }

    private async void OnChangeDataFolder(object? sender, RoutedEventArgs e)
    {
        if (await PickFolder(Loc.T("settings.changeFolder")) is { } path && Vm is { } vm)
        {
            var ok = await Dialogs.Confirm(
                this,
                Loc.T("settings.changeFolder.title"),
                Loc.F("settings.changeFolder.text", path),
                Loc.T("settings.changeFolder.ok")
            );
            if (ok)
            {
                vm.SetDataFolder(LyraPaths.Display(path));
            }
        }
    }

    private async void OnChooseBackupFolder(object? sender, RoutedEventArgs e)
    {
        if (await PickFolder(Loc.T("settings.chooseBackupFolder")) is { } path && Vm is { } vm)
        {
            vm.BackupFolder = LyraPaths.Display(path);
        }
    }

    private async void OnRestore(object? sender, RoutedEventArgs e)
    {
        if (Vm is { SelectedBackup: { } backup } vm)
        {
            await Restore(vm, backup.Info.FilePath, backup.DisplayName);
        }
    }

    private async void OnRestoreFile(object? sender, RoutedEventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is not { } top || Vm is not { } vm)
        {
            return;
        }
        var files = await top.StorageProvider.OpenFilePickerAsync(
            new FilePickerOpenOptions
            {
                Title = Loc.T("settings.restoreFile"),
                FileTypeFilter = [new FilePickerFileType("Lyra Backup") { Patterns = ["*.zip"] }],
            }
        );
        if (files.FirstOrDefault()?.TryGetLocalPath() is { } path)
        {
            await Restore(vm, path, Path.GetFileName(path));
        }
    }

    private async Task Restore(SettingsViewModel vm, string path, string name)
    {
        var ok = await Dialogs.Confirm(
            this,
            Loc.T("settings.restore.title"),
            Loc.F("settings.restore.text", name),
            Loc.T("settings.restore.ok")
        );
        if (ok)
        {
            vm.Restore(path);
        }
    }
}
