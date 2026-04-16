namespace LockIn.ViewModels;

using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

public partial class Level2ViewModel : ObservableObject
{
    public const int PromptCount = 3;

    private readonly string _appName;

    [ObservableProperty]
    private int _promptIndex;

    [ObservableProperty]
    private string _userInput = string.Empty;

    [ObservableProperty]
    private bool _attemptError;

    public Level2ViewModel(string appName)
    {
        ArgumentNullException.ThrowIfNull(appName);
        _appName = appName;
    }

    public event EventHandler? LevelCompleted;

    public string ExpectedText => PromptIndex switch
    {
        0 => $"I want to unlock {_appName}",
        1 => $"I want to unlock {_appName} pretty please",
        2 => $"I want to unlock {_appName} because I'm not locking in pretty pretty please uwu",
        _ => string.Empty,
    };

    [RelayCommand]
    private void Submit()
    {
        if (string.Equals(UserInput.Trim(), ExpectedText, StringComparison.Ordinal))
        {
            AttemptError = false;
            UserInput = string.Empty;
            if (PromptIndex >= PromptCount - 1)
            {
                LevelCompleted?.Invoke(this, EventArgs.Empty);
                return;
            }

            PromptIndex++;
            return;
        }

        UserInput = string.Empty;
        AttemptError = true;
    }

    partial void OnPromptIndexChanged(int value) => OnPropertyChanged(nameof(ExpectedText));

    partial void OnUserInputChanged(string value)
    {
        if (AttemptError && !string.IsNullOrEmpty(value))
        {
            AttemptError = false;
        }
    }
}
