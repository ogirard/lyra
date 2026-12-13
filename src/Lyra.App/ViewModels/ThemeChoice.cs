using Lyra.Core.Model;

namespace Lyra.App.ViewModels;

/// <summary>An entry of a theme combo box. Id null means "the default theme".</summary>
public sealed record ThemeChoice(Guid? Id, string Name)
{
    public override string ToString() => Name;
}
