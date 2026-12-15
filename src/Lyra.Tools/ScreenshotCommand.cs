using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Lyra.App;
using Lyra.App.Presentation;
using Lyra.App.Services;
using Lyra.App.ViewModels;
using Lyra.App.Views;
using Lyra.Core.Markup;
using Lyra.Core.Model;
using Lyra.Core.Settings;

namespace Lyra.Tools;

/// <summary>
/// Renders the app with the sample songs in a headless window and writes PNG files. Light and
/// dark, German and English. The files go to docs/screenshots and to the web site.
/// </summary>
public static class ScreenshotCommand
{
    public static int Run(string[] args)
    {
        // A neutral folder, because the settings page shows the path in the screenshot.
        var home = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonDocuments),
            "Lyra Demo"
        );
        if (Directory.Exists(home))
        {
            Console.WriteLine($"The folder {home} exists. Remove it first.");
            return 1;
        }
        Directory.CreateDirectory(home);
        Environment.SetEnvironmentVariable("LYRA_HOME", home);

        var root = Repo.Root;
        var docs = Path.Combine(root, "docs", "screenshots");
        var web = Path.Combine(root, "src", "Lyra.Web", "wwwroot", "img", "screens");
        Directory.CreateDirectory(docs);
        Directory.CreateDirectory(web);

        AppBuilder
            .Configure<App.App>()
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
            .WithInterFont()
            .SetupWithoutStarting();

        var host = AppHost.Start("0.0.0-screenshot");
        AddPictureSlide(
            host,
            Path.Combine(root, "design", "logo", "lyra-logo-dark.png"),
            Path.Combine(root, "design", "backgrounds", "bg-dark.jpg")
        );
        var written = new List<string>();
        foreach (var lang in new[] { "de", "en" })
        {
            Loc.Instance.SetLanguage(lang);
            foreach (var variant in new[] { ThemeVariant.Light, ThemeVariant.Dark })
            {
                Application.Current!.RequestedThemeVariant = variant;
                var mode = variant == ThemeVariant.Dark ? "dark" : "light";
                var (window, vm, _) = App.App.CreateMainWindow(host);
                window.Width = 1440;
                window.Height = 900;
                window.Show();
                Pump();

                // 1. Library with a search and a song in the middle.
                host.Presentation.Clear();
                vm.Query = "lobe";
                vm.RunSearch();
                Pump();
                Save(window, $"library-{lang}-{mode}");

                // 2. Live: a song on the projector, at its second anchor.
                vm.Query = "";
                vm.RunSearch();
                var song = host.Store.Songs.First(s => s.Number == 10);
                vm.SelectedResult = vm.Results.First(r => r.Song.Id == song.Id);
                host.Presentation.Show(
                    song,
                    new PresentationSource(
                        Loc.T("source.all"),
                        host.Store.Songs.OrderBy(s => s.Number).ToList()
                    )
                );
                host.Presentation.JumpToAnchor(1);
                Wait(600);
                Pump();
                Save(window, $"live-{lang}-{mode}");

                // 2a. Live on the second slide, with a picture.
                host.Presentation.ShowSlide(1);
                Wait(600);
                Pump();
                Save(window, $"slide-{lang}-{mode}");
                host.Presentation.ShowSlide(0);
                host.Presentation.JumpToAnchor(1);
                Wait(600);
                Pump();

                // 2b. Live with the key caps (Alt held).
                KeyHints.AlwaysShow = true;
                Wait(300);
                Save(window, $"live-keys-{lang}-{mode}");
                KeyHints.AlwaysShow = false;

                // 2c. Full screen here, with the controls.
                var here = new PresentationWindow(host.Presentation) { Width = 1440, Height = 560 };
                var controls = new PresentationControls { DataContext = vm.Live };
                here.AddControls(controls);
                here.ShowOverlayNow();
                // The picture slide lies behind the glass bar, so the blur shows.
                host.Presentation.ShowSlide(1);
                // The mode changes while the window is open: the blur must follow it.
                var savedMode = host.Presentation.Mode;
                host.Presentation.Mode =
                    variant == ThemeVariant.Dark ? ColorMode.Light : ColorMode.Dark;
                here.Show();
                Wait(300);
                host.Presentation.Mode =
                    variant == ThemeVariant.Dark ? ColorMode.Dark : ColorMode.Light;
                Wait(600);
                Save(here, $"here-{lang}-{mode}");
                // Controls off: only the small button at the bottom centre.
                host.Presentation.ControlsOn = false;
                Wait(300);
                Save(here, $"here-off-{lang}-{mode}");
                host.Presentation.ControlsOn = true;
                here.Close();
                host.Presentation.Mode = savedMode;
                host.Presentation.ShowSlide(0);
                host.Presentation.JumpToAnchor(1);

                // 3. Editor.
                vm.EditSelectedCommand.Execute(null);
                Pump();
                Save(window, $"editor-{lang}-{mode}");
                vm.Editor?.CancelCommand.Execute(null);

                // 3a. Lists: a song list and a search list.
                vm.Section = Section.Lists;
                var songList = host.Store.Lists.First(l => !l.IsSearch);
                vm.Lists.Select(songList.Id);
                Pump();
                Save(window, $"lists-{lang}-{mode}");
                vm.Lists.Select(host.Store.Lists.First(l => l.IsSearch).Id);
                Pump();
                Save(window, $"lists-search-{lang}-{mode}");
                vm.Section = Section.Library;

                // 4. Themes, in the edit mode.
                vm.Section = Section.Themes;
                vm.Themes.EditCommand.Execute(null);
                Pump();
                Save(window, $"themes-{lang}-{mode}");
                vm.Themes.CancelCommand.Execute(null);
                Pump();
                Save(window, $"themes-view-{lang}-{mode}");

                // 4b. The phone remote: the flyout with the QR code in the live zone.
                vm.Remote.ShowDemo("192.168.1.20");
                var remoteButton = window
                    .GetVisualDescendants()
                    .OfType<Button>()
                    .First(b => b.Classes.Contains("remote"));
                remoteButton.Flyout!.ShowAt(remoteButton);
                Wait(300);
                Save(window, $"remote-{lang}-{mode}");
                remoteButton.Flyout.Hide();
                Pump();

                // 5. Settings.
                vm.Section = Section.Settings;
                Pump();
                Save(window, $"settings-{lang}-{mode}");

                // 6. Help, at the keyboard shortcuts and at "about".
                vm.ShowHelp("keys");
                Pump();
                Save(window, $"help-{lang}-{mode}");
                vm.Help.Show("about");
                Pump();
                Save(window, $"about-{lang}-{mode}");
                vm.Help.Show("start");

                vm.Section = Section.Library;
                host.Presentation.Clear();
                window.Close();
                Pump();
            }
        }

        // The projector view of each built-in theme in both modes.
        foreach (var theme in BuiltInThemes.All)
        {
            foreach (var mode in new[] { ColorMode.Dark, ColorMode.Light })
            {
                var song = host.Store.Songs.First(s => s.Number == 10);
                var canvas = new SongCanvas
                {
                    Song = song,
                    SongTheme = theme,
                    Mode = mode,
                };
                var window = new Window
                {
                    Width = 1280,
                    Height = 720,
                    Content = canvas,
                };
                window.Show();
                Pump();
                Save(
                    window,
                    $"projector-{theme.Name.ToLowerInvariant()}-{mode.ToString().ToLowerInvariant()}"
                );
                window.Close();
            }
        }

        foreach (var file in Directory.EnumerateFiles(docs, "*.png"))
        {
            File.Copy(file, Path.Combine(web, Path.GetFileName(file)), overwrite: true);
        }
        Console.WriteLine($"Wrote {written.Count} screenshots to {docs} and {web}.");
        try
        {
            Directory.Delete(home, true);
        }
        catch (IOException)
        {
            // A file can still be open. The temp folder is fine.
        }
        return 0;

        void Save(Window window, string name)
        {
            Pump();
            var frame = window.CaptureRenderedFrame();
            if (frame is null)
            {
                Console.WriteLine($"No frame for {name}.");
                return;
            }
            frame.Save(Path.Combine(docs, name + ".png"), new PngBitmapEncoderOptions());
            written.Add(name);
        }
    }

    // Runs the dispatcher loop, so that the timers of the scroll and fade animations tick.
    private static void Wait(int ms)
    {
        var frame = new DispatcherFrame();
        DispatcherTimer.RunOnce(() => frame.Continue = false, TimeSpan.FromMilliseconds(ms));
        Dispatcher.UIThread.PushFrame(frame);
        Pump();
    }

    private static void Pump()
    {
        for (var i = 0; i < 6; i++)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
        Thread.Sleep(30);
        Dispatcher.UIThread.RunJobs();
    }

    // The sample song 10 gets a second slide with the Lyra logo, to show slides and pictures.
    private static void AddPictureSlide(AppHost host, string picture, string background)
    {
        var song = host.Store.Songs.First(s => s.Number == 10);
        var tag = SongImage.Create(host.Store.ImportImage(picture)) with { Width = 35 };
        var ground = new SlideBackground(host.Store.ImportImage(background), 45);
        host.Store.SaveSong(
            song with
            {
                Text =
                    song.Text
                    + $"\n<slide name=\"Psalm 23\" />\n{ground.Tag}\n"
                    + "<quote>The Lord is my shepherd; I shall not want.\n"
                    + "He maketh me to lie down in green pastures:\n"
                    + "he leadeth me beside the still waters.</quote>\n"
                    + "<aside>Psalm 23, 1–2</aside>\n\n"
                    + "<note>Please stand for the next song.</note>"
                    + $"\n<slide name=\"Lyra\" />\n{tag.Tag}\n<aside>Lyra – github.com/ogirard/lyra</aside>",
            }
        );
    }
}
