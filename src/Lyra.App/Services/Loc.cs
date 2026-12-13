using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Text.Json;

namespace Lyra.App.Services;

/// <summary>
/// UI strings from Lang/de.json and Lang/en.json. Views bind to the indexer, so a language change
/// updates all open views at once.
/// </summary>
public sealed class Loc : INotifyPropertyChanged
{
    // Languages comes first: static fields start in the order of the file.
    public static readonly string[] Languages = ["de", "en"];

    public static Loc Instance { get; } = new();

    private readonly Dictionary<string, Dictionary<string, string>> _all = new();
    private Dictionary<string, string> _current;

    private Loc()
    {
        foreach (var lang in Languages)
        {
            _all[lang] = Read(lang);
        }
        _current = _all["de"];
        Language = "de";
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public event EventHandler? LanguageChanged;

    public string Language { get; private set; }

    public CultureInfo Culture => CultureInfo.GetCultureInfo(Language == "de" ? "de-CH" : "en-GB");

    public string this[string key] =>
        _current.TryGetValue(key, out var v) ? v : _all["en"].GetValueOrDefault(key, key);

    /// <summary>Sets "de" or "en". An empty value selects the language of Windows.</summary>
    public void SetLanguage(string? language)
    {
        var lang = string.IsNullOrWhiteSpace(language)
            ? (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "de" ? "de" : "en")
            : (language == "de" ? "de" : "en");
        Language = lang;
        _current = _all[lang];
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Language)));
        LanguageChanged?.Invoke(this, EventArgs.Empty);
    }

    public static string T(string key) => Instance[key];

    public static string F(string key, params object?[] args) =>
        string.Format(Instance.Culture, Instance[key], args);

    public IReadOnlyCollection<string> Keys(string language) => _all[language].Keys;

    private static Dictionary<string, string> Read(string lang)
    {
        using var stream = Assembly
            .GetExecutingAssembly()
            .GetManifestResourceStream($"Lyra.Lang.{lang}.json")
            ?? throw new InvalidOperationException($"Missing language file {lang}.json.");
        return JsonSerializer.Deserialize<Dictionary<string, string>>(stream) ?? [];
    }
}
