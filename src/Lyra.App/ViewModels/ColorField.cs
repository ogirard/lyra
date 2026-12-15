using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using Lyra.App.Services;

namespace Lyra.App.ViewModels;

/// <summary>One colour of a theme, edited as "#RRGGBB" or with the colour picker.</summary>
public sealed partial class ColorField : ObservableObject
{
    private readonly Action _changed;

    public ColorField(string key, string value, Action changed, bool optional = false)
    {
        Key = key;
        Optional = optional;
        _changed = changed;
        Hex = value;
    }

    public string Key { get; }

    /// <summary>An optional colour can be empty: the theme then does not use it.</summary>
    public bool Optional { get; }
    public string Label => Loc.T("themes.color." + Key);

    [ObservableProperty]
    public partial string Hex { get; set; }

    public bool IsValid =>
        (Optional && Hex.Length == 0)
        || (Color.TryParse(Hex, out _) && Hex.StartsWith('#') && Hex.Length == 7);

    /// <summary>The colour of the hex value, or black. The colour picker starts with it.</summary>
    public Color Value => Color.TryParse(Hex, out var c) ? c : Colors.Black;

    public IBrush Swatch =>
        Color.TryParse(Hex, out var c) ? new SolidColorBrush(c) : Brushes.Transparent;

    /// <summary>Sets the hex value from the colour picker.</summary>
    public void Pick(Color color) => Hex = $"#{color.R:X2}{color.G:X2}{color.B:X2}";

    partial void OnHexChanged(string value)
    {
        OnPropertyChanged(nameof(Swatch));
        OnPropertyChanged(nameof(Value));
        OnPropertyChanged(nameof(IsValid));
        if (_changed is not null && IsValid)
        {
            _changed();
        }
    }
}
