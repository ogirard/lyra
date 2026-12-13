using System.Globalization;
using Avalonia;
using Avalonia.Controls;

namespace Lyra.App.Services;

/// <summary>Saves the position and size of the main window as "x;y;width;height;maximized".</summary>
public static class WindowPlacement
{
    public static string Capture(Window window)
    {
        var maximized = window.WindowState == WindowState.Maximized;
        var size = window.ClientSize;
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{window.Position.X};{window.Position.Y};{size.Width:0};{size.Height:0};{(maximized ? 1 : 0)}"
        );
    }

    public static void Restore(Window window, string value)
    {
        var parts = value.Split(';');
        if (
            parts.Length != 5
            || !parts
                .Take(4)
                .All(p =>
                    double.TryParse(p, NumberStyles.Float, CultureInfo.InvariantCulture, out _)
                )
        )
        {
            return;
        }
        var x = (int)double.Parse(parts[0], CultureInfo.InvariantCulture);
        var y = (int)double.Parse(parts[1], CultureInfo.InvariantCulture);
        var w = double.Parse(parts[2], CultureInfo.InvariantCulture);
        var h = double.Parse(parts[3], CultureInfo.InvariantCulture);
        var visible = window.Screens.All.Any(s =>
            s.WorkingArea.Contains(new PixelPoint(x + 40, y + 20))
        );
        if (!visible || w < window.MinWidth || h < window.MinHeight)
        {
            return;
        }
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Position = new PixelPoint(x, y);
        window.Width = w;
        window.Height = h;
        if (parts[4] == "1")
        {
            window.WindowState = WindowState.Maximized;
        }
    }
}
