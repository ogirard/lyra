using Avalonia;
using Avalonia.Styling;
using Lyra.Core.Settings;

namespace Lyra.App.Services;

/// <summary>Sets the app mode: light, dark, or auto (follows Windows, also while the app runs).</summary>
public static class ThemeSwitcher
{
    public static void Apply(AppThemeMode mode)
    {
        if (Application.Current is { } app)
        {
            app.RequestedThemeVariant = mode switch
            {
                AppThemeMode.Light => ThemeVariant.Light,
                AppThemeMode.Dark => ThemeVariant.Dark,
                _ => ThemeVariant.Default,
            };
        }
    }
}
