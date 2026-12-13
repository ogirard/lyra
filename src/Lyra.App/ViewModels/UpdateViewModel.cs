using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Lyra.App.Services;
using Lyra.Core.Updates;

namespace Lyra.App.ViewModels;

/// <summary>The quiet banner that offers a new version.</summary>
public sealed partial class UpdateViewModel(UpdateService service) : ObservableObject
{
    [ObservableProperty]
    public partial UpdateOffer? Offer { get; private set; }

    [ObservableProperty]
    public partial bool IsVisible { get; private set; }

    [ObservableProperty]
    public partial bool IsBusy { get; private set; }

    [ObservableProperty]
    public partial double Progress { get; private set; }

    [ObservableProperty]
    public partial string Message { get; private set; } = "";

    [ObservableProperty]
    public partial string Notes { get; private set; } = "";

    public bool HasNotes => Notes.Length > 0;

    partial void OnNotesChanged(string value) => OnPropertyChanged(nameof(HasNotes));

    public void ShowOffer(UpdateOffer offer)
    {
        Offer = offer;
        Message = Loc.F("update.ready", offer.Version, offer.Current);
        Notes = offer.NotesFor(Loc.Instance.Language);
        IsVisible = true;
    }

    public void ShowError(string error)
    {
        Message = Loc.F("update.lastError", error);
        Notes = "";
        Offer = null;
        IsVisible = true;
    }

    /// <summary>The result of the last manual check, for the help topic "about".</summary>
    [ObservableProperty]
    public partial string CheckResult { get; private set; } = "";

    [RelayCommand]
    private void Later() => IsVisible = false;

    [RelayCommand]
    private async Task Check()
    {
        if (UpdateService.IsDevBuild)
        {
            CheckResult = Loc.T("update.devBuild");
            return;
        }
        CheckResult = Loc.T("update.checking");
        var offer = await service.CheckAsync(manual: true);
        if (offer is null)
        {
            CheckResult = Loc.T("update.none");
            return;
        }
        ShowOffer(offer);
        CheckResult = Loc.F("update.found", offer.Version);
    }

    [RelayCommand]
    private async Task UpdateNow()
    {
        if (Offer is null || IsBusy)
        {
            return;
        }
        IsBusy = true;
        Message = Loc.T("update.downloading");
        try
        {
            await service.InstallAsync(Offer, new Progress<double>(p => Progress = p));
        }
        catch (Exception ex)
        {
            IsBusy = false;
            Message = Loc.F("update.failed", ex.Message);
        }
    }
}
