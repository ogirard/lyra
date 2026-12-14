using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lyra.App.Services;
using Lyra.Core;
using Lyra.Core.Backup;
using Lyra.Core.Diagnostics;
using Lyra.Core.Model;
using Lyra.Core.Settings;
using Lyra.Core.Storage;

namespace Lyra.App.ViewModels;

public sealed record Choice<T>(T Value, string Label)
{
    public override string ToString() => Label;
}

/// <summary>The settings page. Each change saves at once.</summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly AppHost _host;
    private readonly Action<string, Action?> _toast;
    private bool _loading;

    public SettingsViewModel(AppHost host, Action<string, Action?> toast)
    {
        _host = host;
        _toast = toast;
        Loc.Instance.LanguageChanged += (_, _) => BuildChoices();
        BuildChoices();
        Load();
    }

    public ObservableCollection<Choice<string>> LanguageChoices { get; } = [];
    public ObservableCollection<Choice<AppThemeMode>> AppThemeChoices { get; } = [];
    public ObservableCollection<Choice<ColorMode>> PresentationModeChoices { get; } = [];
    public ObservableCollection<BackupEntry> Backups { get; } = [];

    /// <summary>The phone remote. Set by the main view model.</summary>
    public Remote.RemoteService? Remote { get; set; }

    [ObservableProperty]
    public partial Choice<string>? Language { get; set; }

    [ObservableProperty]
    public partial Choice<AppThemeMode>? AppTheme { get; set; }

    [ObservableProperty]
    public partial Choice<ColorMode>? PresentationMode { get; set; }

    [ObservableProperty]
    public partial bool ReversePageKeys { get; set; }

    [ObservableProperty]
    public partial bool ShowNumberSplash { get; set; }

    [ObservableProperty]
    public partial double NumberSplashSeconds { get; set; }

    [ObservableProperty]
    public partial bool CheckForUpdates { get; set; }

    [ObservableProperty]
    public partial string UpdateSource { get; set; } = "";

    [ObservableProperty]
    public partial string CrashMailAddress { get; set; } = "";

    [ObservableProperty]
    public partial string BackupFolder { get; set; } = "";

    [ObservableProperty]
    public partial BackupEntry? SelectedBackup { get; set; }

    public string DataFolder => LyraPaths.Display(_host.DataFolder);
    public string Version => _host.Version;
    public string SongCount =>
        Loc.F(
            "settings.counts",
            _host.Store.Songs.Count,
            _host.Store.Themes.Count,
            _host.Store.Lists.Count
        );
    public bool HasBackupFolder => BackupFolder.Length > 0;
    public string EffectiveUpdateSource =>
        Lyra.Core.Updates.UpdateClient.ResolveSource(UpdateSource, LyraPaths.SourceFile)
        ?? Loc.T("settings.update.noSource");

    private void BuildChoices()
    {
        _loading = true;
        var lang = Language?.Value;
        var theme = AppTheme?.Value;
        var mode = PresentationMode?.Value;
        LanguageChoices.Clear();
        LanguageChoices.Add(new("", Loc.T("settings.language.system")));
        LanguageChoices.Add(new("de", "Deutsch"));
        LanguageChoices.Add(new("en", "English"));
        AppThemeChoices.Clear();
        AppThemeChoices.Add(new(AppThemeMode.Auto, Loc.T("settings.theme.auto")));
        AppThemeChoices.Add(new(AppThemeMode.Light, Loc.T("settings.theme.light")));
        AppThemeChoices.Add(new(AppThemeMode.Dark, Loc.T("settings.theme.dark")));
        PresentationModeChoices.Clear();
        PresentationModeChoices.Add(new(ColorMode.Light, Loc.T("settings.theme.light")));
        PresentationModeChoices.Add(new(ColorMode.Dark, Loc.T("settings.theme.dark")));
        Language = LanguageChoices.FirstOrDefault(c => c.Value == lang) ?? Language;
        AppTheme = AppThemeChoices.FirstOrDefault(c => c.Value == theme) ?? AppTheme;
        PresentationMode = PresentationModeChoices.FirstOrDefault(c => c.Value == mode)
            ?? PresentationMode;
        _loading = false;
        OnPropertyChanged(nameof(SongCount));
        OnPropertyChanged(nameof(EffectiveUpdateSource));
    }

    public void Load()
    {
        _loading = true;
        var s = _host.Settings;
        Language = LanguageChoices.FirstOrDefault(c => c.Value == s.Language) ?? LanguageChoices[0];
        AppTheme = AppThemeChoices.First(c => c.Value == s.AppTheme);
        PresentationMode = PresentationModeChoices.First(c => c.Value == s.PresentationMode);
        ReversePageKeys = s.ReversePageKeys;
        ShowNumberSplash = s.ShowNumberSplash;
        NumberSplashSeconds = s.NumberSplashSeconds;
        CheckForUpdates = s.CheckForUpdates;
        UpdateSource = s.UpdateSource;
        CrashMailAddress = s.CrashMailAddress;
        BackupFolder = LyraPaths.Display(s.BackupFolder);
        _loading = false;
        RefreshBackups();
        OnPropertyChanged(nameof(SongCount));
    }

    private void Save()
    {
        if (_loading)
        {
            return;
        }
        _host.UpdateSettings(s =>
            s with
            {
                Language = Language?.Value ?? "",
                AppTheme = AppTheme?.Value ?? AppThemeMode.Auto,
                PresentationMode = PresentationMode?.Value ?? ColorMode.Dark,
                ReversePageKeys = ReversePageKeys,
                ShowNumberSplash = ShowNumberSplash,
                NumberSplashSeconds = Math.Clamp(NumberSplashSeconds, 0.5, 10),
                CheckForUpdates = CheckForUpdates,
                UpdateSource = UpdateSource.Trim(),
                CrashMailAddress = CrashMailAddress.Trim(),
                BackupFolder = BackupFolder.Trim(),
            }
        );
        OnPropertyChanged(nameof(EffectiveUpdateSource));
    }

    partial void OnLanguageChanged(Choice<string>? value)
    {
        if (!_loading && value is not null)
        {
            Save();
            Loc.Instance.SetLanguage(value.Value);
        }
    }

    partial void OnAppThemeChanged(Choice<AppThemeMode>? value)
    {
        if (!_loading && value is not null)
        {
            Save();
            ThemeSwitcher.Apply(value.Value);
        }
    }

    partial void OnPresentationModeChanged(Choice<ColorMode>? value) => Save();

    partial void OnReversePageKeysChanged(bool value) => Save();

    partial void OnShowNumberSplashChanged(bool value) => Save();

    partial void OnNumberSplashSecondsChanged(double value) => Save();

    partial void OnCheckForUpdatesChanged(bool value) => Save();

    partial void OnUpdateSourceChanged(string value) => Save();

    partial void OnCrashMailAddressChanged(string value) => Save();

    partial void OnBackupFolderChanged(string value)
    {
        Save();
        OnPropertyChanged(nameof(HasBackupFolder));
        RefreshBackups();
    }

    [RelayCommand]
    private void RefreshBackups()
    {
        Backups.Clear();
        if (BackupFolder.Length == 0)
        {
            return;
        }
        foreach (var backup in BackupService.List(BackupFolder))
        {
            Backups.Add(new BackupEntry(backup));
        }
        SelectedBackup = Backups.FirstOrDefault();
    }

    [RelayCommand]
    private void BackupNow()
    {
        if (BackupFolder.Length == 0)
        {
            return;
        }
        try
        {
            var path = BackupService.Create(_host.Store.Folder, BackupFolder, _host.Version);
            ActionTrail.Add("Settings: backup");
            RefreshBackups();
            _toast(Loc.F("settings.backup.done", Path.GetFileName(path)), null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _toast(Loc.F("settings.backup.error", ex.Message), null);
        }
    }

    /// <summary>Restores a backup. The caller asks the user before this.</summary>
    public void Restore(string zipPath)
    {
        try
        {
            ActionTrail.Add("Settings: restore");
            _host.Presentation.Clear();
            BackupService.Restore(zipPath, _host.Store.Folder, _host.Version);
            _host.Reload();
            Load();
            _toast(Loc.T("settings.restore.done"), null);
        }
        catch (BackupException ex)
        {
            _toast(Loc.F("settings.restore.error", ex.Message), null);
        }
        catch (DataTooNewException ex)
        {
            _toast(Loc.F("settings.restore.error", ex.Message), null);
        }
    }

    public void SetDataFolder(string folder)
    {
        _host.UpdateSettings(s => s with { DataFolder = folder });
        _host.Reload();
        OnPropertyChanged(nameof(DataFolder));
        OnPropertyChanged(nameof(SongCount));
    }
}
