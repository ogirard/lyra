using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Lyra.App.Presentation;
using Lyra.App.Services;
using Lyra.App.ViewModels;
using Lyra.App.Views;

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

    [AvaloniaTheory]
    [InlineData(1000, 620)]
    [InlineData(1366, 728)]
    [InlineData(1440, 900)]
    public void TheButtonsOfTheLiveZoneHaveOneHeightAndStayInView(int width, int height)
    {
        var host = AppHost.Start("0.0.0-test");
        var (window, vm, _) = App.CreateMainWindow(host);
        window.Width = width;
        window.Height = height;
        window.Show();
        vm.Query = "10";
        vm.PresentFirstCommand.Execute(null);
        for (var i = 0; i < 5; i++)
        {
            Dispatcher.UIThread.RunJobs();
            window.UpdateLayout();
        }

        var pane = window.GetVisualDescendants().OfType<LivePane>().Single();
        var controls = pane.GetVisualDescendants()
            .OfType<Control>()
            .Where(c => c.Classes.Contains("even") && c.IsEffectivelyVisible)
            .ToList();
        Assert.Equal(5, controls.Count);
        Assert.All(controls, c => Assert.Equal(36, c.Bounds.Height));
        Assert.All(controls, c =>
            Assert.InRange(
                c.TranslatePoint(new Point(0, c.Bounds.Height), pane)!.Value.Y,
                0,
                pane.Bounds.Height
            )
        );
        window.Close();
    }

    [AvaloniaFact]
    public void TheButtonsOfTheLiveZoneKeepTheirPlaceWithUpToThreeAnchors()
    {
        var host = AppHost.Start("0.0.0-test");
        var (window, vm, _) = App.CreateMainWindow(host);
        window.Width = 1440;
        window.Height = 900;
        window.Show();
        var pane = window.GetVisualDescendants().OfType<LivePane>().Single();
        var box = pane.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "JumpBox");
        var heights = new Dictionary<int, double>();
        foreach (var song in host.Store.Songs)
        {
            host.Presentation.Show(song, new PresentationSource("", [song]));
            for (var i = 0; i < 5; i++)
            {
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
            }
            if (!vm.Live.HasSlides)
            {
                heights[vm.Live.Anchors.Count] = box.Bounds.Height;
            }
        }

        Assert.Contains(3, heights.Keys);
        Assert.Contains(heights.Keys, n => n < 3);
        Assert.All(heights.Where(h => h.Key <= 3), h => Assert.Equal(112, h.Value));

        // Song 10 has three slides. Only the first one has anchors.
        var slides = host.Store.Songs.Single(s => s.Number == 10);
        host.Presentation.Show(slides, new PresentationSource("", [slides]));
        var perSlide = new List<double>();
        for (var slide = 0; slide < 3; slide++)
        {
            host.Presentation.ShowSlide(slide);
            for (var i = 0; i < 5; i++)
            {
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();
            }
            perSlide.Add(box.Bounds.Height);
        }
        Assert.Single(perSlide.Distinct());
        window.Close();
    }

    [AvaloniaFact]
    public void TheControlBarAloneNamesTheSongInFullScreen()
    {
        var host = AppHost.Start("0.0.0-test");
        var (window, vm, _) = App.CreateMainWindow(host);
        window.Show();
        vm.Query = "4";
        vm.PresentFirstCommand.Execute(null);
        var controls = new PresentationControls { DataContext = vm.Live };
        var here = new PresentationWindow(host.Presentation) { Width = 1280, Height = 720 };
        here.AddControls(controls);
        here.Show();
        Dispatcher.UIThread.RunJobs();

        var title = host.Presentation.Song!.Title;
        var named = Assert.Single(here.GetVisualDescendants().OfType<TextBlock>(), t =>
            t.Text?.Contains(title) == true
        );
        Assert.Equal(title, named.Text);
        Assert.Contains(named, controls.GetVisualDescendants());
        Assert.Contains(controls.GetVisualDescendants().OfType<TextBlock>(), t =>
            t.Classes.Contains("number") && t.Text == "4"
        );
        here.Close();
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
