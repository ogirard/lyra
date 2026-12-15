using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Primitives;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Threading;
using Lyra.App.Presentation;
using Lyra.App.Services;
using Lyra.App.ViewModels;
using Lyra.App.Views;
using Lyra.Core.Diagnostics;
using Lyra.Core.Settings;
using Lyra.Core.Storage;

namespace Lyra.App;

public partial class App : Application
{
    static App() =>
        // Grey edges for text and icons, in windows and popups. Coloured (ClearType) edges show on a
        // projector and on thin icon lines.
        TemplatedControl.TemplateAppliedEvent.AddClassHandler<TopLevel>(
            (top, _) => TextOptions.SetTextRenderingMode(top, TextRenderingMode.Antialias)
        );

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            CrashHandler.InstallUiThread();
            desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
            desktop.MainWindow = Start();
        }
        base.OnFrameworkInitializationCompleted();
    }

    private static Window Start()
    {
        AppHost host;
        try
        {
            host = AppHost.Start(Program.Version);
        }
        catch (Exception ex)
            when (ex
                    is DataTooNewException
                        or InvalidDataException
                        or IOException
                        or UnauthorizedAccessException
            )
        {
            Log.Error("Cannot open the data folder.", ex);
            Loc.Instance.SetLanguage(null);
            return StartupError(ex.Message);
        }

        Loc.Instance.SetLanguage(host.Settings.Language);
        ThemeSwitcher.Apply(host.Settings.AppTheme);

        var (window, vm, updates) = CreateMainWindow(host);
        vm.Remote.Apply();
        window.Closed += (_, _) => vm.Remote.DisposeAsync().AsTask().Wait(TimeSpan.FromSeconds(3));
        WindowPlacement.Restore(window, host.Settings.WindowPlacement);
        window.Closing += (_, _) =>
        {
            var placement = WindowPlacement.Capture(window);
            if (placement != host.Settings.WindowPlacement)
            {
                host.UpdateSettings(s => s with { WindowPlacement = placement });
            }
        };

        CrashHandler.Screens = () =>
            window
                .Screens.All.Select(s =>
                    $"{s.DisplayName} {s.Bounds} scale {s.Scaling} primary={s.IsPrimary}"
                )
                .ToList();
        CrashHandler.ShowDialog = (path, lastRun) => new CrashWindow(path, lastRun).Show(window);
        SingleInstance.ActivationRequested += (_, _) =>
            Dispatcher.UIThread.Post(() =>
            {
                if (window.WindowState == WindowState.Minimized)
                {
                    window.WindowState = WindowState.Normal;
                }
                window.Activate();
            });

        window.Opened += async (_, _) =>
        {
            if (CrashHandler.TakePending() is { } pending)
            {
                CrashHandler.ShowDialog?.Invoke(pending, true);
            }
            if (UpdateService.TakeLastError() is { } error)
            {
                vm.Update.ShowError(error);
            }
            try
            {
                if (await updates.CheckAsync() is { } offer)
                {
                    vm.Update.ShowOffer(offer);
                }
            }
            catch (Exception ex)
            {
                Log.Info("Update check failed: " + ex.Message);
            }
        };
        return window;
    }

    /// <summary>Makes the main window and its view model. The screenshot tool uses it too.</summary>
    public static (MainWindow Window, MainViewModel Vm, UpdateService Updates) CreateMainWindow(
        AppHost host
    )
    {
        var projector = new ProjectorService(host);
        var updates = new UpdateService(host);
        var vm = new MainViewModel(host, projector, updates);
        var window = new MainWindow { DataContext = vm };
        projector.Attach(window);
        return (window, vm, updates);
    }

    private static Window StartupError(string message)
    {
        var window = new Window
        {
            Title = "Lyra",
            Width = 520,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
        };
        var close = new Button
        {
            Content = Loc.T("dialog.close"),
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right,
        };
        close.Click += (_, _) => window.Close();
        window.Content = new StackPanel
        {
            Margin = new Thickness(28),
            Spacing = 14,
            Children =
            {
                new TextBlock { Text = Loc.T("startup.error.title"), Classes = { "h2" } },
                new TextBlock
                {
                    Text = Loc.T("startup.error.text"),
                    TextWrapping = Avalonia.Media.TextWrapping.Wrap,
                },
                new SelectableTextBlock
                {
                    Text = message,
                    TextWrapping = Avalonia.Media.TextWrapping.Wrap,
                    Classes = { "quiet" },
                },
                close,
            },
        };
        return window;
    }
}
