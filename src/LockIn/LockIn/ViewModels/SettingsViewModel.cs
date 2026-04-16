namespace LockIn.ViewModels;

using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LockIn.Models;
using LockIn.Services;
using LockIn.Views;

public partial class SettingsViewModel : ObservableObject
{
    private readonly LockManagerService _lockManager;
    private readonly StartupService _startupService;
    private readonly bool _initializing;

    [ObservableProperty]
    private bool _autoStartOnBoot;

    [ObservableProperty]
    private bool _minimizeToTray;

    [ObservableProperty]
    private bool _startMinimized;

    [ObservableProperty]
    private QuizQuestion? _selectedQuestion;

    public SettingsViewModel(LockManagerService lockManager, StartupService startupService)
    {
        ArgumentNullException.ThrowIfNull(lockManager);
        ArgumentNullException.ThrowIfNull(startupService);
        _lockManager = lockManager;
        _startupService = startupService;

        Questions = new ObservableCollection<QuizQuestion>(_lockManager.QuizQuestions);

        var settings = _lockManager.Settings;
        _initializing = true;
        AutoStartOnBoot = settings.AutoStartOnBoot;
        MinimizeToTray = settings.MinimizeToTray;
        StartMinimized = settings.StartMinimized;
        _initializing = false;
    }

    public ObservableCollection<QuizQuestion> Questions { get; }

    partial void OnAutoStartOnBootChanged(bool value)
    {
        if (_initializing)
        {
            return;
        }

        _lockManager.Settings.AutoStartOnBoot = value;
        _lockManager.SaveSettings();

        try
        {
            _startupService.SetAutoStart(value);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[SettingsViewModel] SetAutoStart failed: {ex.Message}");
        }
    }

    partial void OnMinimizeToTrayChanged(bool value)
    {
        if (_initializing)
        {
            return;
        }

        _lockManager.Settings.MinimizeToTray = value;
        _lockManager.SaveSettings();
    }

    partial void OnStartMinimizedChanged(bool value)
    {
        if (_initializing)
        {
            return;
        }

        _lockManager.Settings.StartMinimized = value;
        _lockManager.SaveSettings();
    }

    [RelayCommand]
    private void AddQuestion()
    {
        var dialog = new QuizQuestionDialog
        {
            Owner = Application.Current?.Windows.OfType<SettingsWindow>().FirstOrDefault(),
        };

        if (dialog.ShowDialog() == true && dialog.Result is { } q)
        {
            _lockManager.AddQuizQuestion(q);
            Questions.Add(q);
        }
    }

    [RelayCommand]
    private void RemoveQuestion(QuizQuestion? question)
    {
        if (question == null)
        {
            return;
        }

        var confirm = MessageBox.Show(
            $"Remove this quiz question?\n\n\"{question.Question}\"",
            "Remove question",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        if (_lockManager.RemoveQuizQuestion(question))
        {
            Questions.Remove(question);
        }
    }
}
