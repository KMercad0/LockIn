namespace LockIn.ViewModels;

using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LockIn.Models;

public partial class Level3ViewModel : ObservableObject
{
    private readonly IReadOnlyList<QuizQuestion> _pool;
    private readonly Random _random;

    [ObservableProperty]
    private QuizQuestion _currentQuestion = null!;

    [ObservableProperty]
    private int? _selectedIndex;

    [ObservableProperty]
    private bool _attemptError;

    public Level3ViewModel(IReadOnlyList<QuizQuestion> pool, Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(pool);
        if (pool.Count == 0)
        {
            throw new ArgumentException("Quiz pool must contain at least one question.", nameof(pool));
        }

        _pool = pool;
        _random = random ?? new Random();
        _currentQuestion = _pool[_random.Next(_pool.Count)];
    }

    public event EventHandler? LevelCompleted;

    public bool IsOption0Selected
    {
        get => SelectedIndex == 0;
        set { if (value) { SelectedIndex = 0; } }
    }

    public bool IsOption1Selected
    {
        get => SelectedIndex == 1;
        set { if (value) { SelectedIndex = 1; } }
    }

    public bool IsOption2Selected
    {
        get => SelectedIndex == 2;
        set { if (value) { SelectedIndex = 2; } }
    }

    public bool IsOption3Selected
    {
        get => SelectedIndex == 3;
        set { if (value) { SelectedIndex = 3; } }
    }

    [RelayCommand]
    private void Submit()
    {
        if (SelectedIndex == null)
        {
            AttemptError = true;
            return;
        }

        if (SelectedIndex == CurrentQuestion.CorrectIndex)
        {
            AttemptError = false;
            LevelCompleted?.Invoke(this, EventArgs.Empty);
            return;
        }

        Reroll();
        AttemptError = true;
    }

    private void Reroll()
    {
        if (_pool.Count == 1)
        {
            SelectedIndex = null;
            return;
        }

        var candidates = _pool.Where(q => !ReferenceEquals(q, CurrentQuestion)).ToList();
        CurrentQuestion = candidates[_random.Next(candidates.Count)];
        SelectedIndex = null;
    }

    partial void OnSelectedIndexChanged(int? value)
    {
        OnPropertyChanged(nameof(IsOption0Selected));
        OnPropertyChanged(nameof(IsOption1Selected));
        OnPropertyChanged(nameof(IsOption2Selected));
        OnPropertyChanged(nameof(IsOption3Selected));

        if (AttemptError && value != null)
        {
            AttemptError = false;
        }
    }
}
