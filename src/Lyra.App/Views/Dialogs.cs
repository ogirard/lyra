using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Lyra.App.Services;

namespace Lyra.App.Views;

/// <summary>Small modal dialogs in the style of the app.</summary>
public static class Dialogs
{
    public static async Task<bool> Confirm(Visual from, string title, string text, string okText)
    {
        if (TopLevel.GetTopLevel(from) is not Window owner)
        {
            return false;
        }
        var result = false;
        var dialog = new Window
        {
            Title = title,
            Width = 460,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
        };
        var ok = new Button
        {
            Content = okText,
            Classes = { "primary" },
            IsDefault = true,
        };
        var cancel = new Button
        {
            Content = Loc.T("dialog.cancel"),
            Classes = { "subtle" },
            IsCancel = true,
        };
        ok.Click += (_, _) =>
        {
            result = true;
            dialog.Close();
        };
        cancel.Click += (_, _) => dialog.Close();
        dialog.Content = new StackPanel
        {
            Margin = new Thickness(24),
            Spacing = 14,
            Children =
            {
                new TextBlock { Text = title, Classes = { "h3" } },
                new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap },
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Spacing = 8,
                    Children = { cancel, ok },
                },
            },
        };
        await dialog.ShowDialog(owner);
        return result;
    }
}
