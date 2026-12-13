using System.Collections.ObjectModel;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lyra.App.Services;
using Lyra.Core.Diagnostics;
using Lyra.Core.Model;

namespace Lyra.App.ViewModels;

/// <summary>One colour of a theme, edited as "#RRGGBB".</summary>
public sealed partial class ColorField : ObservableObject
{
    private readonly Action _changed;

    public ColorField(string key, string value, Action changed)
    {
        Key = key;
        _changed = changed;
        Hex = value;
    }

    public string Key { get; }
    public string Label => Loc.T("themes.color." + Key);

    [ObservableProperty]
    public partial string Hex { get; set; }

    public bool IsValid => Color.TryParse(Hex, out _) && Hex.StartsWith('#') && Hex.Length == 7;

    public IBrush Swatch =>
        Color.TryParse(Hex, out var c) ? new SolidColorBrush(c) : Brushes.Transparent;

    partial void OnHexChanged(string value)
    {
        OnPropertyChanged(nameof(Swatch));
        OnPropertyChanged(nameof(IsValid));
        if (_changed is not null && IsValid)
        {
            _changed();
        }
    }
}

/// <summary>The list of themes and the editor of the selected theme. Each change saves after a short pause.</summary>
public sealed partial class ThemesViewModel : ObservableObject
{
    private readonly AppHost _host;
    private readonly Action<string, Action?> _toast;
    private readonly DispatcherTimer _saveTimer;
    private bool _loading;

    public ThemesViewModel(AppHost host, Action<string, Action?> toast)
    {
        _host = host;
        _toast = toast;
        _saveTimer = new DispatcherTimer(
            TimeSpan.FromMilliseconds(350),
            DispatcherPriority.Background,
            (_, _) =>
            {
                _saveTimer!.Stop();
                Save();
            }
        );
        Fonts = FontManager
            .Current.SystemFonts.Select(f => f.Name)
            .Prepend("Inter")
            .Distinct()
            .OrderBy(n => n)
            .ToList();
        host.StoreReplaced += (_, _) => Reload();
        Reload();
    }

    public ObservableCollection<Theme> Themes { get; } = [];
    public ObservableCollection<ColorField> LightColors { get; } = [];
    public ObservableCollection<ColorField> DarkColors { get; } = [];
    public IReadOnlyList<string> Fonts { get; }
    public IReadOnlyList<TitleMode> TitleModes { get; } = Enum.GetValues<TitleMode>();
    public IReadOnlyList<RefrainStyle> RefrainStyles { get; } = Enum.GetValues<RefrainStyle>();

    [ObservableProperty]
    public partial Theme? Selected { get; set; }

    [ObservableProperty]
    public partial string Name { get; set; } = "";

    [ObservableProperty]
    public partial string FontFamily { get; set; } = "";

    [ObservableProperty]
    public partial double FontSize { get; set; }

    [ObservableProperty]
    public partial double LineHeight { get; set; }

    [ObservableProperty]
    public partial bool CenterText { get; set; }

    [ObservableProperty]
    public partial TitleMode TitleMode { get; set; }

    [ObservableProperty]
    public partial double TitleFontSize { get; set; }

    [ObservableProperty]
    public partial RefrainStyle RefrainStyle { get; set; }

    [ObservableProperty]
    public partial double AsideScale { get; set; }

    [ObservableProperty]
    public partial double ImageOpacity { get; set; }

    [ObservableProperty]
    public partial string BackgroundImage { get; set; } = "";

    [ObservableProperty]
    public partial Theme? PreviewTheme { get; private set; }

    [ObservableProperty]
    public partial Song? PreviewSong { get; set; }

    public string? PreviewImagePath =>
        PreviewTheme is { } t ? _host.Store.ImagePath(t.BackgroundImage) : null;

    public bool IsDefault => Selected?.Id == _host.Store.DefaultThemeId;
    public bool CanDelete => Selected is not null && !IsDefault && Themes.Count > 1;
    public bool HasImage => BackgroundImage.Length > 0;

    public void Reload()
    {
        var id = Selected?.Id;
        Themes.Clear();
        foreach (var theme in _host.Store.Themes)
        {
            Themes.Add(theme);
        }
        Selected = Themes.FirstOrDefault(t => t.Id == id)
            ?? Themes.FirstOrDefault(t => t.Id == _host.Store.DefaultThemeId)
            ?? Themes.FirstOrDefault();
        PreviewSong ??= _host.Store.Songs.OrderBy(s => s.Number).Skip(1).FirstOrDefault()
            ?? _host.Store.Songs.FirstOrDefault();
    }

    partial void OnSelectedChanged(Theme? value)
    {
        if (value is null)
        {
            return;
        }
        _loading = true;
        Name = value.Name;
        FontFamily = string.IsNullOrWhiteSpace(value.FontFamily) ? "Inter" : value.FontFamily;
        FontSize = value.FontSize;
        LineHeight = value.LineHeight;
        CenterText = value.CenterText;
        TitleMode = value.TitleMode;
        TitleFontSize = value.TitleFontSize;
        RefrainStyle = value.RefrainStyle;
        AsideScale = value.AsideScale;
        ImageOpacity = value.BackgroundImageOpacity;
        BackgroundImage = value.BackgroundImage;
        Fill(LightColors, value.Light);
        Fill(DarkColors, value.Dark);
        _loading = false;
        PreviewTheme = value;
        OnPropertyChanged(nameof(IsDefault));
        OnPropertyChanged(nameof(CanDelete));
        OnPropertyChanged(nameof(PreviewImagePath));
    }

    private void Fill(ObservableCollection<ColorField> target, ThemeColors colors)
    {
        target.Clear();
        target.Add(new ColorField("text", colors.Text, Changed));
        target.Add(new ColorField("background", colors.Background, Changed));
        target.Add(new ColorField("aside", colors.Aside, Changed));
        target.Add(new ColorField("accent", colors.Accent, Changed));
        target.Add(new ColorField("titleText", colors.TitleText, Changed));
        target.Add(new ColorField("titleBackground", colors.TitleBackground, Changed));
    }

    private static ThemeColors Read(ObservableCollection<ColorField> fields, ThemeColors fallback)
    {
        string V(string key, string old) =>
            fields.FirstOrDefault(f => f.Key == key) is { IsValid: true } f
                ? f.Hex.ToUpperInvariant()
                : old;
        return new ThemeColors
        {
            Text = V("text", fallback.Text),
            Background = V("background", fallback.Background),
            Aside = V("aside", fallback.Aside),
            Accent = V("accent", fallback.Accent),
            TitleText = V("titleText", fallback.TitleText),
            TitleBackground = V("titleBackground", fallback.TitleBackground),
        };
    }

    private Theme? Current()
    {
        if (Selected is not { } t)
        {
            return null;
        }
        return t with
        {
            Name = string.IsNullOrWhiteSpace(Name) ? t.Name : Name.Trim(),
            FontFamily = FontFamily == "Inter" ? "" : FontFamily ?? "",
            FontSize = Math.Clamp(FontSize, 20, 160),
            LineHeight = Math.Clamp(LineHeight, 1.0, 2.0),
            CenterText = CenterText,
            TitleMode = TitleMode,
            TitleFontSize = Math.Clamp(TitleFontSize, 16, 120),
            RefrainStyle = RefrainStyle,
            AsideScale = Math.Clamp(AsideScale, 0.5, 1.0),
            BackgroundImage = BackgroundImage,
            BackgroundImageOpacity = Math.Clamp(ImageOpacity, 0, 1),
            Light = Read(LightColors, t.Light),
            Dark = Read(DarkColors, t.Dark),
        };
    }

    private void Changed()
    {
        if (_loading)
        {
            return;
        }
        PreviewTheme = Current();
        OnPropertyChanged(nameof(PreviewImagePath));
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    partial void OnNameChanged(string value) => Changed();

    partial void OnFontFamilyChanged(string value) => Changed();

    partial void OnFontSizeChanged(double value) => Changed();

    partial void OnLineHeightChanged(double value) => Changed();

    partial void OnCenterTextChanged(bool value) => Changed();

    partial void OnTitleModeChanged(TitleMode value) => Changed();

    partial void OnTitleFontSizeChanged(double value) => Changed();

    partial void OnRefrainStyleChanged(RefrainStyle value) => Changed();

    partial void OnAsideScaleChanged(double value) => Changed();

    partial void OnImageOpacityChanged(double value) => Changed();

    partial void OnBackgroundImageChanged(string value)
    {
        OnPropertyChanged(nameof(HasImage));
        Changed();
    }

    /// <summary>Writes pending changes at once, for example before the window closes.</summary>
    public void Flush()
    {
        if (_saveTimer.IsEnabled)
        {
            _saveTimer.Stop();
            Save();
        }
    }

    private void Save()
    {
        if (Current() is not { } theme)
        {
            return;
        }
        _host.Store.SaveTheme(theme);
        var index = Themes.IndexOf(Themes.First(t => t.Id == theme.Id));
        _loading = true;
        Themes[index] = theme;
        Selected = theme;
        _loading = false;
    }

    [RelayCommand]
    private void New()
    {
        Flush();
        var theme = BuiltInThemes.Night with
        {
            Id = Guid.NewGuid(),
            Name = Loc.T("themes.newName"),
        };
        _host.Store.SaveTheme(theme);
        ActionTrail.Add("Themes: new");
        Reload();
        Selected = Themes.First(t => t.Id == theme.Id);
    }

    [RelayCommand]
    private void Duplicate()
    {
        Flush();
        if (Current() is not { } theme)
        {
            return;
        }
        var copy = theme with { Id = Guid.NewGuid(), Name = Loc.F("themes.copyName", theme.Name) };
        _host.Store.SaveTheme(copy);
        Reload();
        Selected = Themes.First(t => t.Id == copy.Id);
    }

    [RelayCommand]
    private void Delete()
    {
        if (Selected is not { } theme || !CanDelete)
        {
            return;
        }
        if (_host.Store.DeleteTheme(theme.Id))
        {
            ActionTrail.Add("Themes: delete");
            _toast(Loc.F("themes.deleted", theme.Name), () =>
            {
                _host.Store.SaveTheme(theme);
                Reload();
            });
            Selected = null;
            Reload();
        }
    }

    [RelayCommand]
    private void MakeDefault()
    {
        if (Selected is { } theme)
        {
            Flush();
            _host.Store.SetDefaultTheme(theme.Id);
            OnPropertyChanged(nameof(IsDefault));
            OnPropertyChanged(nameof(CanDelete));
            _host.Presentation.Refresh();
        }
    }

    public void SetImage(string sourcePath)
    {
        try
        {
            BackgroundImage = _host.Store.ImportImage(sourcePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _toast(Loc.F("themes.imageError", ex.Message), null);
        }
    }

    [RelayCommand]
    private void RemoveImage() => BackgroundImage = "";
}
