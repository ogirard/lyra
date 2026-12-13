using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Lyra.App.Presentation;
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

    /// <summary>Shows a picture of the data folder, as large as the screen allows.</summary>
    public static async Task ShowPicture(Visual from, string key)
    {
        if (TopLevel.GetTopLevel(from) is not Window owner)
        {
            return;
        }
        var bitmap = Pictures.Get(key);
        var close = new Button
        {
            Content = Loc.T("dialog.close"),
            Classes = { "subtle" },
            IsCancel = true,
            IsDefault = true,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        var dialog = new Window
        {
            Title = Loc.T("image.preview"),
            SizeToContent = SizeToContent.WidthAndHeight,
            CanResize = false,
            ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = new StackPanel
            {
                Margin = new Thickness(24),
                Spacing = 14,
                Children =
                {
                    bitmap is null
                        ? new TextBlock { Text = Loc.T("image.missing") }
                        : new Image
                        {
                            Source = bitmap,
                            MaxWidth = 960,
                            MaxHeight = 640,
                        },
                    new TextBlock
                    {
                        Text = bitmap is null
                            ? key
                            : $"{key} · {bitmap.PixelSize.Width} × {bitmap.PixelSize.Height}",
                        Classes = { "quiet" },
                    },
                    close,
                },
            },
        };
        close.Click += (_, _) => dialog.Close();
        await dialog.ShowDialog(owner);
    }
}
