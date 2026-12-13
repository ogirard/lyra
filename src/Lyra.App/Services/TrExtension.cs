using Avalonia.Data;
using Avalonia.Markup.Xaml;

namespace Lyra.App.Services;

/// <summary>{l:Tr key} binds to a UI string and follows a language change.</summary>
public sealed class TrExtension(string key) : MarkupExtension
{
    public string Key { get; } = key;

    public override object ProvideValue(IServiceProvider serviceProvider) =>
        new ReflectionBinding($"[{Key}]") { Source = Loc.Instance, Mode = BindingMode.OneWay };
}
