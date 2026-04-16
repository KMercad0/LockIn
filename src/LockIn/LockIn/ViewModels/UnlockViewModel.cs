namespace LockIn.ViewModels;

using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using LockIn.Models;

public enum UnlockLevel
{
    Level1 = 1,
    Level2 = 2,
    Level3 = 3,
    Level4 = 4,
    Done = 5,
}

public partial class UnlockViewModel : ObservableObject
{
    private readonly LockedApp _app;

    [ObservableProperty]
    private UnlockLevel _currentLevel = UnlockLevel.Level1;

    [ObservableProperty]
    private string _currentLevelTitle = string.Empty;

    [ObservableProperty]
    private string _currentLevelSubtitle = string.Empty;

    public UnlockViewModel(LockedApp app, IReadOnlyList<QuizQuestion> quizQuestions)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(quizQuestions);
        _app = app;

        Level1 = new Level1ViewModel(_app.Name);
        Level2 = new Level2ViewModel(_app.Name);
        Level3 = new Level3ViewModel(quizQuestions);
        Level4 = new Level4ViewModel();

        Level1.LevelCompleted += OnLevelCompleted;
        Level1.AbortRequested += OnLevel1Aborted;
        Level2.LevelCompleted += OnLevelCompleted;
        Level3.LevelCompleted += OnLevelCompleted;
        Level4.LevelCompleted += OnLevelCompleted;

        UpdateLevelStrings();
    }

    public event EventHandler? UnlockCompleted;

    public event EventHandler? AbortRequested;

    public LockedApp App => _app;

    public string AppName => _app.Name;

    public string HeaderText => $"Unlock '{_app.Name}'";

    public Level1ViewModel Level1 { get; }

    public Level2ViewModel Level2 { get; }

    public Level3ViewModel Level3 { get; }

    public Level4ViewModel Level4 { get; }

    public bool IsLevel1Visible => CurrentLevel == UnlockLevel.Level1;

    public bool IsLevel2Visible => CurrentLevel == UnlockLevel.Level2;

    public bool IsLevel3Visible => CurrentLevel == UnlockLevel.Level3;

    public bool IsLevel4Visible => CurrentLevel == UnlockLevel.Level4;

    public bool IsDone => CurrentLevel == UnlockLevel.Done;

    public void AdvanceLevel()
    {
        if (CurrentLevel == UnlockLevel.Done)
        {
            return;
        }

        CurrentLevel = (UnlockLevel)((int)CurrentLevel + 1);
    }

    partial void OnCurrentLevelChanged(UnlockLevel value)
    {
        UpdateLevelStrings();
        OnPropertyChanged(nameof(IsLevel1Visible));
        OnPropertyChanged(nameof(IsLevel2Visible));
        OnPropertyChanged(nameof(IsLevel3Visible));
        OnPropertyChanged(nameof(IsLevel4Visible));
        OnPropertyChanged(nameof(IsDone));

        if (value == UnlockLevel.Done)
        {
            UnlockCompleted?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnLevelCompleted(object? sender, EventArgs e) => AdvanceLevel();

    private void OnLevel1Aborted(object? sender, EventArgs e) =>
        AbortRequested?.Invoke(this, EventArgs.Empty);

    private void UpdateLevelStrings()
    {
        (CurrentLevelTitle, CurrentLevelSubtitle) = CurrentLevel switch
        {
            UnlockLevel.Level1 => ("Level 1", "Confirmation prompts"),
            UnlockLevel.Level2 => ("Level 2", "Typing challenges"),
            UnlockLevel.Level3 => ("Level 3", "Meme logic quiz"),
            UnlockLevel.Level4 => ("Level 4", "Password gauntlet"),
            UnlockLevel.Done => ("Done", "Unlocked for this session"),
            _ => (string.Empty, string.Empty),
        };
    }
}
