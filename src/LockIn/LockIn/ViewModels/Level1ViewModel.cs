namespace LockIn.ViewModels;

using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

public partial class Level1ViewModel : ObservableObject
{
    public const int PromptCount = 3;

    private readonly string _appName;

    [ObservableProperty]
    private int _promptIndex;

    public Level1ViewModel(string appName)
    {
        ArgumentNullException.ThrowIfNull(appName);
        _appName = appName;
    }

    public event EventHandler? LevelCompleted;

    public event EventHandler? AbortRequested;

    public string PromptText => PromptIndex switch
    {
        0 => $"Do you want to unlock '{_appName}'?",
        1 => $"Do you REALLY want to unlock '{_appName}'?",
        2 => $"Do you REALLY REALLY REALLY want to unlock '{_appName}'?",
        _ => string.Empty,
    };

    [RelayCommand]
    private void Yes()
    {
        if (PromptIndex >= PromptCount - 1)
        {
            LevelCompleted?.Invoke(this, EventArgs.Empty);
            return;
        }

        PromptIndex++;
    }

    [RelayCommand]
    private void No() => AbortRequested?.Invoke(this, EventArgs.Empty);

    partial void OnPromptIndexChanged(int value) => OnPropertyChanged(nameof(PromptText));
}
