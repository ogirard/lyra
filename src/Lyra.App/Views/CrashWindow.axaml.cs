using Avalonia.Controls;
using Avalonia.Interactivity;
using Lyra.App.Services;
using Lyra.Core.Diagnostics;

namespace Lyra.App.Views;

/// <summary>Shows a crash report and offers to send it by mail.</summary>
public partial class CrashWindow : Window
{
    private readonly string _report;

    public CrashWindow()
        : this("", false) { }

    public CrashWindow(string reportPath, bool fromLastRun)
    {
        InitializeComponent();
        _report = reportPath;
        FileText.Text = reportPath;
        if (fromLastRun)
        {
            Intro.Text = Loc.T("crash.introLastRun");
        }
        MailBox.Text = AppHost.Current?.Settings.CrashMailAddress ?? "";
        Closed += (_, _) => CrashHandler.DialogClosed();
    }

    private string CurrentFile()
    {
        if (WithData.IsChecked == true)
        {
            try
            {
                return CrashHandler.AddData(_report);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Log.Warn("Cannot add the data to the crash report: " + ex.Message);
            }
        }
        return _report;
    }

    private void OnShowFile(object? sender, RoutedEventArgs e) =>
        MailService.ShowInExplorer(CurrentFile());

    private void OnClose(object? sender, RoutedEventArgs e) => Close();

    private void OnMail(object? sender, RoutedEventArgs e)
    {
        var to = MailBox.Text?.Trim() ?? "";
        if (AppHost.Current is { } host && to != host.Settings.CrashMailAddress)
        {
            host.UpdateSettings(s => s with { CrashMailAddress = to });
        }
        var file = CurrentFile();
        var result = MailService.SendWithAttachment(
            to,
            Loc.F("crash.mailSubject", Program.Version),
            Loc.T("crash.mailBody"),
            file
        );
        if (result == MailService.Result.MailOpened)
        {
            Close();
            return;
        }
        Status.Text = Loc.T(
            result == MailService.Result.FallbackOpened ? "crash.fallback" : "crash.failed"
        );
        Status.IsVisible = true;
    }
}
