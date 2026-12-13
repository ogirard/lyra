using System.Collections.ObjectModel;
using System.Reflection;
using CommunityToolkit.Mvvm.ComponentModel;
using Lyra.App.Services;
using Lyra.Core.Help;

namespace Lyra.App.ViewModels;

/// <summary>The help: topics of the current language, a filter and the open topic.</summary>
public sealed partial class HelpViewModel : ObservableObject
{
    private readonly Func<IReadOnlyDictionary<string, string>> _variables;
    private IReadOnlyList<HelpTopic> _all = [];

    public HelpViewModel(
        Func<IReadOnlyDictionary<string, string>> variables,
        UpdateViewModel update,
        string version
    )
    {
        _variables = variables;
        Update = update;
        Version = version;
        Loc.Instance.LanguageChanged += (_, _) =>
        {
            if (_all.Count > 0)
            {
                Show(Selected?.Id);
            }
        };
    }

    /// <summary>The topic "about" shows the version and a button for a manual update check.</summary>
    public UpdateViewModel Update { get; }

    public string Version { get; }

    public ObservableCollection<HelpTopic> Topics { get; } = [];

    [ObservableProperty]
    public partial string Filter { get; set; } = "";

    [ObservableProperty]
    public partial HelpTopic? Selected { get; set; }

    public bool HasNoTopics => Topics.Count == 0;

    /// <summary>Reads the help of the current language again and opens a topic.</summary>
    public void Show(string? id)
    {
        var keep = id ?? Selected?.Id ?? "start";
        _all = HelpDocument.Parse(Read(Loc.Instance.Language), _variables());
        Filter = "";
        Refill();
        Selected = _all.FirstOrDefault(t => t.Id == keep) ?? _all.FirstOrDefault();
    }

    /// <summary>Opens a topic by its id. A link in a topic uses this.</summary>
    public void Open(string id)
    {
        if (_all.FirstOrDefault(t => t.Id == id) is { } topic)
        {
            if (!Topics.Contains(topic))
            {
                Filter = "";
            }
            Selected = topic;
        }
    }

    partial void OnFilterChanged(string value) => Refill();

    private void Refill()
    {
        var keep = Selected;
        Topics.Clear();
        foreach (var topic in _all.Where(t => t.Matches(Filter.Trim())))
        {
            Topics.Add(topic);
        }
        Selected = keep is not null && Topics.Contains(keep) ? keep : Topics.FirstOrDefault();
        OnPropertyChanged(nameof(HasNoTopics));
    }

    private static string Read(string language)
    {
        using var stream = Assembly
            .GetExecutingAssembly()
            .GetManifestResourceStream($"Lyra.Help.{language}.md")
            ?? throw new InvalidOperationException($"Missing help file {language}.md.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
