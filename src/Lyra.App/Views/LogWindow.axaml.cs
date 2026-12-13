using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Lyra.App.Services;
using Lyra.Core;

namespace Lyra.App.Views;

/// <summary>Shows the log files of Lyra, newest first, with copy and Explorer.</summary>
public partial class LogWindow : Window
{
    private const int MaxLines = 3000;

    public LogWindow()
    {
        InitializeComponent();
        FileBox.SelectionChanged += (_, _) => ShowSelected();
        Opened += (_, _) => LoadFiles();
    }

    private void LoadFiles()
    {
        var files = Directory.Exists(LyraPaths.LogsDir)
            ? new DirectoryInfo(LyraPaths.LogsDir)
                .GetFiles("*.log")
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .Select(f => f.Name)
                .ToList()
            : [];
        FileBox.ItemsSource = files;
        FileBox.IsVisible = files.Count > 1;
        if (files.Count == 0)
        {
            LogText.Text = Loc.T("log.empty");
            return;
        }
        FileBox.SelectedIndex = 0;
        ShowSelected();
    }

    private void ShowSelected()
    {
        if (FileBox.SelectedItem is not string name)
        {
            return;
        }
        LogText.Text = Read(Path.Combine(LyraPaths.LogsDir, name));
        Dispatcher.UIThread.Post(
            () => LogText.CaretIndex = LogText.Text?.Length ?? 0,
            DispatcherPriority.Background
        );
    }

    /// <summary>Reads the end of a log file. The app may write to it at the same time.</summary>
    private static string Read(string path)
    {
        try
        {
            using var stream = new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete
            );
            using var reader = new StreamReader(stream);
            var lines = reader.ReadToEnd().Split('\n');
            var start = Math.Max(0, lines.Length - MaxLines);
            return string.Join('\n', lines[start..]).TrimEnd();
        }
        catch (IOException ex)
        {
            return ex.Message;
        }
    }

    private async void OnCopy(object? sender, RoutedEventArgs e)
    {
        if (Clipboard is { } clipboard && LogText.Text is { } text)
        {
            await clipboard.SetTextAsync(text);
        }
    }

    private void OnOpenFolder(object? sender, RoutedEventArgs e) =>
        SettingsView.OpenFolder(LyraPaths.LogsDir);

    private void OnRefresh(object? sender, RoutedEventArgs e) => LoadFiles();

    private void OnClose(object? sender, RoutedEventArgs e) => Close();
}
