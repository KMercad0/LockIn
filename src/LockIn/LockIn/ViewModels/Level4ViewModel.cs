namespace LockIn.ViewModels;

using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LockIn.Helpers;

public partial class Level4ViewModel : ObservableObject
{
    public const int PromptCount = 4;
    public const string Password = "unlockmylockin";
    public const string FinalPhrase = "im not locked in";
    public const string Base64Url = "https://www.base64encode.org/";
    public const string Md5Url = "https://www.md5hashgenerator.com/";

    [ObservableProperty]
    private int _promptIndex;

    [ObservableProperty]
    private string _userInput = string.Empty;

    [ObservableProperty]
    private bool _attemptError;

    public event EventHandler? LevelCompleted;

    public string PromptText => PromptIndex switch
    {
        0 => $"Type the password: {Password}",
        1 => "Encode the password in Base64 and paste the result.",
        2 => "Hash the password with MD5 and paste the result.",
        3 => $"Type: {FinalPhrase}",
        _ => string.Empty,
    };

    public bool ShowBase64Link => PromptIndex == 1;

    public bool ShowMd5Link => PromptIndex == 2;

    [RelayCommand]
    private void Submit()
    {
        if (IsCorrect(UserInput, PromptIndex))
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

    public static bool IsCorrect(string input, int promptIndex)
    {
        ArgumentNullException.ThrowIfNull(input);
        var trimmed = input.Trim();
        return promptIndex switch
        {
            0 => string.Equals(trimmed, Password, StringComparison.Ordinal),
            1 => string.Equals(trimmed, HashHelper.ToBase64(Password), StringComparison.Ordinal),
            2 => string.Equals(trimmed, HashHelper.ToMd5Hex(Password), StringComparison.OrdinalIgnoreCase),
            3 => string.Equals(trimmed, FinalPhrase, StringComparison.Ordinal),
            _ => false,
        };
    }

    partial void OnPromptIndexChanged(int value)
    {
        OnPropertyChanged(nameof(PromptText));
        OnPropertyChanged(nameof(ShowBase64Link));
        OnPropertyChanged(nameof(ShowMd5Link));
    }

    partial void OnUserInputChanged(string value)
    {
        if (AttemptError && !string.IsNullOrEmpty(value))
        {
            AttemptError = false;
        }
    }
}
