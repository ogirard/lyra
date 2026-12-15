using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lyra.App.Services;
using Lyra.Core.Model;

namespace Lyra.App.ViewModels;

/// <summary>The fields of a theme for one mode: the colours and the background picture.</summary>
public sealed partial class ModeFields(ColorMode mode, Action changed) : ObservableObject
{
    private bool _loading;

    public ColorMode Mode { get; } = mode;
    public string Title =>
        Loc.T(Mode == ColorMode.Dark ? "themes.colorsDark" : "themes.colorsLight");
    public ObservableCollection<ColorField> Colors { get; } = [];

    [ObservableProperty]
    public partial string BackgroundImage { get; set; } = "";

    [ObservableProperty]
    public partial double ImageOpacity { get; set; } = 1;

    public bool HasImage => BackgroundImage.Length > 0;

    public void Fill(ThemeColors colors)
    {
        _loading = true;
        Colors.Clear();
        Colors.Add(new ColorField("text", colors.Text, Changed));
        Colors.Add(new ColorField("background", colors.Background, Changed));
        Colors.Add(new ColorField("backgroundEnd", colors.BackgroundEnd, Changed, optional: true));
        Colors.Add(new ColorField("aside", colors.Aside, Changed));
        Colors.Add(new ColorField("accent", colors.Accent, Changed));
        Colors.Add(new ColorField("titleText", colors.TitleText, Changed));
        Colors.Add(new ColorField("titleBackground", colors.TitleBackground, Changed));
        BackgroundImage = colors.BackgroundImage;
        ImageOpacity = colors.BackgroundImageOpacity;
        _loading = false;
    }

    /// <summary>The edited values. A field that is not a valid colour keeps its old value.</summary>
    public ThemeColors Read(ThemeColors old)
    {
        string V(string key, string value) =>
            Colors.FirstOrDefault(f => f.Key == key) is { IsValid: true } f
                ? f.Hex.ToUpperInvariant()
                : value;
        return new ThemeColors
        {
            Text = V("text", old.Text),
            Background = V("background", old.Background),
            BackgroundEnd = V("backgroundEnd", old.BackgroundEnd),
            Aside = V("aside", old.Aside),
            Accent = V("accent", old.Accent),
            TitleText = V("titleText", old.TitleText),
            TitleBackground = V("titleBackground", old.TitleBackground),
            BackgroundImage = BackgroundImage,
            BackgroundImageOpacity = Math.Clamp(ImageOpacity, 0, 1),
        };
    }

    private void Changed()
    {
        if (!_loading)
        {
            changed();
        }
    }

    partial void OnImageOpacityChanged(double value) => Changed();

    partial void OnBackgroundImageChanged(string value)
    {
        OnPropertyChanged(nameof(HasImage));
        Changed();
    }

    [RelayCommand]
    private void RemoveImage() => BackgroundImage = "";
}
