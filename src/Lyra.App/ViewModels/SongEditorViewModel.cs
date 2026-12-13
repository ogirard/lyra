using System.Collections.ObjectModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lyra.App.Services;
using Lyra.Core.Markup;
using Lyra.Core.Model;
using Lyra.Core.Storage;

namespace Lyra.App.ViewModels;

/// <summary>Edits one song. Save writes it at once. The preview follows the text.</summary>
public sealed partial class SongEditorViewModel : ObservableObject
{
    private readonly AppHost _host;
    private readonly Song _original;
    private readonly DispatcherTimer _previewTimer;

    public SongEditorViewModel(AppHost host, Song song, bool isNew)
    {
        _host = host;
        _original = song;
        IsNew = isNew;
        Number = song.Number.ToString();
        Title = song.Title;
        Text = song.Text;
        Remark = song.Remark;
        ThemeChoices = new ObservableCollection<ThemeChoice>([
            new ThemeChoice(null, Loc.T("editor.theme.default")),
            .. host.Store.Themes.Select(t => new ThemeChoice(t.Id, t.Name)),
        ]);
        SelectedTheme = ThemeChoices.FirstOrDefault(c => c.Id == song.ThemeId) ?? ThemeChoices[0];
        _previewTimer = new DispatcherTimer(
            TimeSpan.FromMilliseconds(250),
            DispatcherPriority.Background,
            (_, _) =>
            {
                _previewTimer!.Stop();
                UpdatePreview();
            }
        );
        UpdatePreview();
    }

    public bool IsNew { get; }

    /// <summary>Copies a picture into the data folder and returns its tag, or null after an error.</summary>
    public string? ImportImage(string path)
    {
        try
        {
            return SongImage.Create(_host.Store.ImportImage(path)).Tag;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Error = Loc.F("image.error", ex.Message);
            return null;
        }
    }

    public event EventHandler<Song?>? Closed;

    public ObservableCollection<ThemeChoice> ThemeChoices { get; }

    [ObservableProperty]
    public partial string Number { get; set; }

    [ObservableProperty]
    public partial string Title { get; set; }

    [ObservableProperty]
    public partial string Text { get; set; }

    [ObservableProperty]
    public partial string Remark { get; set; }

    [ObservableProperty]
    public partial ThemeChoice? SelectedTheme { get; set; }

    [ObservableProperty]
    public partial string Error { get; private set; } = "";

    [ObservableProperty]
    public partial Song? PreviewSong { get; private set; }

    [ObservableProperty]
    public partial Theme? PreviewTheme { get; private set; }

    [ObservableProperty]
    public partial ColorMode PreviewMode { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<string> Anchors { get; private set; } = [];

    public bool HasError => Error.Length > 0;

    partial void OnErrorChanged(string value) => OnPropertyChanged(nameof(HasError));

    partial void OnTextChanged(string value) => RestartPreview();

    partial void OnTitleChanged(string value) => RestartPreview();

    partial void OnNumberChanged(string value) => RestartPreview();

    partial void OnSelectedThemeChanged(ThemeChoice? value) => RestartPreview();

    private void RestartPreview()
    {
        if (_previewTimer is null)
        {
            return;
        }
        _previewTimer.Stop();
        _previewTimer.Start();
    }

    private void UpdatePreview()
    {
        var song = Build(int.TryParse(Number, out var n) ? n : 0) with
        {
            Modified = DateTimeOffset.Now,
        };
        PreviewSong = song;
        PreviewTheme = _host.Store.ThemeFor(song);
        PreviewMode = _host.Settings.PresentationMode;
        Anchors = SongDocument.Parse(Text).Anchors.Select(a => a.Name).ToList();
    }

    private Song Build(int number) =>
        _original with
        {
            Number = number,
            Title = Title.Trim(),
            Text = Text.Replace("\r\n", "\n"),
            Remark = Remark.Trim(),
            ThemeId = SelectedTheme?.Id,
        };

    [RelayCommand]
    private void Save()
    {
        if (!int.TryParse(Number.Trim(), out var number) || number <= 0)
        {
            Error = Loc.T("editor.error.number");
            return;
        }
        if (string.IsNullOrWhiteSpace(Title))
        {
            Error = Loc.T("editor.error.title");
            return;
        }
        try
        {
            var song = Build(number) with
            {
                Text = MarkupWriter.Normalize(Text.Replace("\r\n", "\n")),
            };
            var saved = _host.Store.SaveSong(song);
            Error = "";
            Closed?.Invoke(this, saved);
        }
        catch (SongNumberTakenException ex)
        {
            Error = Loc.F("editor.error.taken", ex.Number, ex.Title);
        }
    }

    [RelayCommand]
    private void Cancel() => Closed?.Invoke(this, null);

    [RelayCommand]
    private void Present()
    {
        if (PreviewSong is { } song)
        {
            _host.Presentation.Show(song);
        }
    }
}
