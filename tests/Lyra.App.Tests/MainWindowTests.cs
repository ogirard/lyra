using Avalonia;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Lyra.App.Services;
using Lyra.App.ViewModels;

namespace Lyra.App.Tests;

public sealed class MainWindowTests : IDisposable
{
    private readonly string _home = Path.Combine(
        Path.GetTempPath(),
        "lyra-app-tests-" + Guid.NewGuid().ToString("N")
    );

    public MainWindowTests()
    {
        Directory.CreateDirectory(_home);
        Environment.SetEnvironmentVariable("LYRA_HOME", _home);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_home, true);
        }
        catch (IOException)
        {
            // The headless app can still hold a file.
        }
    }

    [AvaloniaFact]
    public void ThePhoneRemoteSeesTheSongAndControlsIt()
    {
        var host = AppHost.Start("0.0.0-test");
        var (window, vm, _) = App.CreateMainWindow(host);
        window.Show();
        vm.Query = "4";
        vm.PresentFirstCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();

        Assert.Contains("\"live\":true", vm.Remote.Snapshot);
        Assert.Contains(host.Presentation.Song!.Title, vm.Remote.Snapshot);

        vm.Remote.Execute(new Lyra.Core.Remote.RemoteCommand("blank"));
        Dispatcher.UIThread.RunJobs();
        Assert.True(host.Presentation.IsBlank);
        Assert.Contains("\"blank\":true", vm.Remote.Snapshot);

        vm.Remote.Execute(new Lyra.Core.Remote.RemoteCommand("stop"));
        Dispatcher.UIThread.RunJobs();
        Assert.Null(host.Presentation.Song);
        window.Close();
    }

    [AvaloniaFact]
    public void NumberAndEnterShowsTheSong()
    {
        var host = AppHost.Start("0.0.0-test");
        var (window, vm, _) = App.CreateMainWindow(host);
        window.Show();

        vm.Query = "4";
        vm.PresentFirstCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(4, host.Presentation.Song?.Number);
        Assert.Contains(host.History.Songs, s => s.Number == 4);
        window.Close();
    }

    [AvaloniaFact]
    public void PageDownShowsTheNextSongAndDigitsJumpToAnchors()
    {
        var host = AppHost.Start("0.0.0-test");
        var (window, vm, _) = App.CreateMainWindow(host);
        window.Show();
        vm.Query = "";
        vm.RunSearch();
        var first = vm.Results.First(r => r.Number == 10);
        vm.SelectedResult = first;
        vm.PresentSelectedCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        window.Focus();

        window.KeyPressQwerty(PhysicalKey.Digit2, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(10, host.Presentation.Song?.Number);

        window.KeyPressQwerty(PhysicalKey.PageDown, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(11, host.Presentation.Song?.Number);
        window.Close();
    }

    [AvaloniaFact]
    public void LanguageSwitchChangesTheTexts()
    {
        Loc.Instance.SetLanguage("en");
        Assert.Equal("Songs", Loc.T("nav.library"));
        Loc.Instance.SetLanguage("de");
        Assert.Equal("Lieder", Loc.T("nav.library"));
    }

    [AvaloniaFact]
    public void EditorSavesANewSong()
    {
        var host = AppHost.Start("0.0.0-test");
        var (window, vm, _) = App.CreateMainWindow(host);
        window.Show();
        vm.NewSongCommand.Execute(null);
        Assert.NotNull(vm.Editor);
        vm.Editor!.Title = "Test";
        vm.Editor.Text = "<anchor name=\"A\" />Eins\nZwei";
        vm.Editor.SaveCommand.Execute(null);
        Assert.Null(vm.Editor);
        Assert.Contains(host.Store.Songs, s => s.Title == "Test" && s.Number == 13);
        window.Close();
    }

    [AvaloniaFact]
    public void OneClickOnBlankHidesTheTextAndOneMoreShowsIt()
    {
        var host = AppHost.Start("0.0.0-test");
        var (window, vm, _) = App.CreateMainWindow(host);
        window.Width = 1440;
        window.Height = 900;
        window.Show();
        vm.Query = "4";
        vm.PresentFirstCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        var blank = window
            .GetVisualDescendants()
            .OfType<Avalonia.Controls.Button>()
            .First(b => b.Command == vm.Live.ToggleBlankCommand);
        var center = blank
            .TranslatePoint(
                new Avalonia.Point(blank.Bounds.Width / 2, blank.Bounds.Height / 2),
                window
            )!
            .Value;

        window.MouseMove(center);
        window.MouseDown(center, MouseButton.Left);
        window.MouseUp(center, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        Assert.True(host.Presentation.IsBlank);

        window.MouseDown(center, MouseButton.Left);
        window.MouseUp(center, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        Assert.False(host.Presentation.IsBlank);
        window.Close();
    }
}
