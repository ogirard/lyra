using System.Collections.ObjectModel;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lyra.App.Presentation;
using Lyra.App.Services;
using Lyra.Core.Diagnostics;
using Lyra.Core.Model;

namespace Lyra.App.ViewModels;

/// <summary>
/// The list of themes and the editor of the selected theme. "Edit" opens the fields. The preview
/// follows each change. "Save" writes the theme, "Cancel" drops the changes.
/// </summary>
public sealed partial class ThemesViewModel : ObservableObject
{
    private readonly AppHost _host;
    private readonly Action<string, Action?> _toast;
    private bool _loading;

    public ThemesViewModel(AppHost host, Action<string, Action?> toast)
    {
        _host = host;
        _toast = toast;
        Dark = new ModeFields(ColorMode.Dark, Changed);
        Light = new ModeFields(ColorMode.Light, Changed);
        // The fonts of the EXE come first. They are there on each PC.
        Fonts = SongLayoutEngine
            .EmbeddedFonts.Concat(FontManager.Current.SystemFonts.Select(f => f.Name).Order())
            .Distinct()
            .ToList();
        host.StoreReplaced += (_, _) => Reload();
        Loc.Instance.LanguageChanged += (_, _) => PreviewSong = SampleSong();
        PreviewSong = SampleSong();
        Reload();
    }

    public ObservableCollection<Theme> Themes { get; } = [];
    public ModeFields Dark { get; }
    public ModeFields Light { get; }
    public IReadOnlyList<string> Fonts { get; }
    public IReadOnlyList<TitleMode> TitleModes { get; } = Enum.GetValues<TitleMode>();
    public IReadOnlyList<RefrainStyle> RefrainStyles { get; } = Enum.GetValues<RefrainStyle>();

    [ObservableProperty]
    public partial Theme? Selected { get; set; }

    [ObservableProperty]
    public partial bool IsEditing { get; private set; }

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
    public partial Theme? PreviewTheme { get; private set; }

    [ObservableProperty]
    public partial Song? PreviewSong { get; private set; }

    public bool IsDefault => Selected?.Id == _host.Store.DefaultThemeId;
    public bool CanDelete =>
        !IsEditing && Selected is { } t && !IsDefault && !BuiltInThemes.Contains(t.Id);
    public bool IsViewing => !IsEditing;

    /// <summary>A built-in theme that differs from the theme as Lyra ships it.</summary>
    public bool CanReset =>
        !IsEditing && Selected is { } t && BuiltInThemes.Original(t.Id) is { } o && o != t;

    /// <summary>A song with a title, a refrain and an aside, so the preview shows each style.</summary>
    private static Song SampleSong() =>
        Song.Create(1, Loc.T("themes.sample.title"), Loc.T("themes.sample.text"));

    public void Reload()
    {
        var id = Selected?.Id;
        IsEditing = false;
        Themes.Clear();
        foreach (var theme in _host.Store.Themes)
        {
            Themes.Add(theme);
        }
        Selected = Themes.FirstOrDefault(t => t.Id == id)
            ?? Themes.FirstOrDefault(t => t.Id == _host.Store.DefaultThemeId)
            ?? Themes.FirstOrDefault();
    }

    partial void OnSelectedChanged(Theme? value)
    {
        if (value is not null)
        {
            Load(value);
        }
        OnPropertyChanged(nameof(IsDefault));
        OnPropertyChanged(nameof(CanDelete));
        OnPropertyChanged(nameof(CanReset));
    }

    partial void OnIsEditingChanged(bool value)
    {
        OnPropertyChanged(nameof(IsViewing));
        OnPropertyChanged(nameof(CanDelete));
        OnPropertyChanged(nameof(CanReset));
    }

    private void Load(Theme value)
    {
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
        Dark.Fill(value.Dark);
        Light.Fill(value.Light);
        _loading = false;
        PreviewTheme = value;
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
            Light = Light.Read(t.Light),
            Dark = Dark.Read(t.Dark),
        };
    }

    private void Changed()
    {
        if (!_loading)
        {
            PreviewTheme = Current();
        }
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

    [RelayCommand]
    private void Edit()
    {
        if (Selected is not null)
        {
            IsEditing = true;
        }
    }

    [RelayCommand]
    private void Cancel()
    {
        IsEditing = false;
        if (Selected is { } theme)
        {
            Load(theme);
        }
    }

    [RelayCommand]
    private void Save()
    {
        if (Current() is not { } theme)
        {
            return;
        }
        _host.Store.SaveTheme(theme);
        ActionTrail.Add("Themes: save");
        IsEditing = false;
        var index = Themes.IndexOf(Themes.First(t => t.Id == theme.Id));
        Themes[index] = theme;
        Selected = theme;
        _host.Presentation.Refresh();
    }

    /// <summary>Gives a built-in theme the look that Lyra ships. The toast can undo it.</summary>
    [RelayCommand]
    private void Reset()
    {
        if (!CanReset || Selected is not { } old || BuiltInThemes.Original(old.Id) is not { } fresh)
        {
            return;
        }
        Replace(fresh);
        ActionTrail.Add("Themes: reset");
        _toast(Loc.F("themes.wasReset", fresh.Name), () => Replace(old));
    }

    private void Replace(Theme theme)
    {
        _host.Store.SaveTheme(theme);
        Reload();
        Selected = Themes.FirstOrDefault(t => t.Id == theme.Id);
        _host.Presentation.Refresh();
    }

    [RelayCommand]
    private void New() =>
        Add(BuiltInThemes.Night with { Id = Guid.NewGuid(), Name = Loc.T("themes.newName") });

    [RelayCommand]
    private void Duplicate()
    {
        if (Selected is { } theme)
        {
            Add(theme with { Id = Guid.NewGuid(), Name = Loc.F("themes.copyName", theme.Name) });
        }
    }

    /// <summary>Saves a new theme, selects it and opens the fields.</summary>
    private void Add(Theme theme)
    {
        _host.Store.SaveTheme(theme);
        ActionTrail.Add("Themes: new");
        Reload();
        Selected = Themes.First(t => t.Id == theme.Id);
        IsEditing = true;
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
        if (Selected is { } theme && !IsEditing)
        {
            _host.Store.SetDefaultTheme(theme.Id);
            OnPropertyChanged(nameof(IsDefault));
            OnPropertyChanged(nameof(CanDelete));
            _host.Presentation.Refresh();
        }
    }

    /// <summary>Copies a picture into the data folder and sets it as the background of one mode.</summary>
    public void SetImage(ModeFields mode, string sourcePath)
    {
        try
        {
            mode.BackgroundImage = _host.Store.ImportImage(sourcePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _toast(Loc.F("image.error", ex.Message), null);
        }
    }
}
