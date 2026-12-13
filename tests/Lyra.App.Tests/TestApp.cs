using Avalonia;
using Avalonia.Headless;
using Lyra.App.Tests;

[assembly: AvaloniaTestApplication(typeof(TestApp))]

namespace Lyra.App.Tests;

public static class TestApp
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder
            .Configure<App>()
            .UseSkia()
            .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}
