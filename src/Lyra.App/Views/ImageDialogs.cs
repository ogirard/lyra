using Avalonia.Platform.Storage;
using Lyra.App.Services;

namespace Lyra.App.Views;

/// <summary>The file picker for a picture, for song and theme pictures.</summary>
public static class ImageDialogs
{
    public static FilePickerOpenOptions Open() =>
        new()
        {
            Title = Loc.T("image.choose"),
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType(Loc.T("image.files"))
                {
                    Patterns = ["*.jpg", "*.jpeg", "*.png", "*.bmp", "*.webp"],
                },
            ],
        };
}
