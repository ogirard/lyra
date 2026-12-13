using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Lyra.App.ViewModels;

/// <summary>A short message at the bottom of the window, with an optional undo action.</summary>
public sealed partial class ToastViewModel : ObservableObject
{
    private Action? _undo;
    private DispatcherTimer? _timer;

    [ObservableProperty]
    public partial string Message { get; private set; } = "";

    [ObservableProperty]
    public partial bool IsVisible { get; private set; }

    [ObservableProperty]
    public partial bool CanUndo { get; private set; }

    [ObservableProperty]
    public partial bool IsError { get; private set; }

    public void Show(string message, Action? undo = null, bool error = false)
    {
        Message = message;
        _undo = undo;
        CanUndo = undo is not null;
        IsError = error;
        IsVisible = true;
        _timer?.Stop();
        _timer = new DispatcherTimer(
            TimeSpan.FromSeconds(undo is null ? 4 : 8),
            DispatcherPriority.Normal,
            (_, _) => Close()
        );
        _timer.Start();
    }

    [RelayCommand]
    private void Undo()
    {
        _undo?.Invoke();
        Close();
    }

    [RelayCommand]
    private void Close()
    {
        _timer?.Stop();
        IsVisible = false;
        _undo = null;
        CanUndo = false;
    }
}
