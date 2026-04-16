namespace LockIn.ViewModels;

using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LockIn.Models;
using LockIn.Services;
using LockIn.Views;

public partial class MainViewModel : ObservableObject
{
    private readonly LockManagerService _lockManager;

    [ObservableProperty]
    private bool _hasApps;

    public MainViewModel(LockManagerService lockManager)
    {
        ArgumentNullException.ThrowIfNull(lockManager);
        _lockManager = lockManager;
        LockedApps = new ObservableCollection<LockedApp>();
        _lockManager.StateChanged += OnStateChanged;
        Reload();
    }

    public ObservableCollection<LockedApp> LockedApps { get; }

    public void Reload()
    {
        var current = _lockManager.GetAll();
        LockedApps.Clear();
        foreach (var app in current)
        {
            LockedApps.Add(app);
        }

        HasApps = LockedApps.Count > 0;
    }

    [RelayCommand]
    private void AddApp()
    {
        var dialog = new AddAppDialog { Owner = Application.Current?.MainWindow };
        if (dialog.ShowDialog() == true && dialog.Result is { } app)
        {
            _lockManager.AddLockedApp(app);
            Reload();
        }
    }

    [RelayCommand]
    private void LockApp(LockedApp? app)
    {
        if (app == null || app.IsLocked)
        {
            return;
        }

        var choice = MessageBox.Show(
            $"How do you want to lock '{app.Name}'?\n\nYes = Timed (auto-unlock after a duration)\nNo = Manual (requires the full unlock gauntlet)",
            "Lock mode",
            MessageBoxButton.YesNoCancel,
            MessageBoxImage.Question);

        if (choice == MessageBoxResult.Cancel)
        {
            return;
        }

        if (choice == MessageBoxResult.Yes)
        {
            var dialog = new TimerDialog { Owner = Application.Current?.MainWindow };
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            _lockManager.LockApp(app.Id, "timed", dialog.Result);
        }
        else
        {
            _lockManager.LockApp(app.Id, "manual", null);
        }
    }

    [RelayCommand]
    private void UnlockApp(LockedApp? app)
    {
        if (app == null)
        {
            return;
        }

        App.ShowUnlockWindowFor(app);
    }

    [RelayCommand]
    private void RemoveApp(LockedApp? app)
    {
        if (app == null)
        {
            return;
        }

        var result = MessageBox.Show(
            $"Remove '{app.Name}' from locked apps?\n\nThis stops LockIn from tracking it. Locked-app state is not changed.",
            "Remove app",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes)
        {
            return;
        }

        _lockManager.RemoveLockedApp(app.Id);
        Reload();
    }

    [RelayCommand]
    private void LockAll()
    {
        foreach (var app in _lockManager.GetAll().Where(a => !a.IsLocked).ToList())
        {
            _lockManager.LockApp(app.Id, "manual", null);
        }
    }

    [RelayCommand]
    private void UnlockAll()
    {
        foreach (var app in _lockManager.GetAll().Where(a => a.IsLocked).ToList())
        {
            App.ShowUnlockWindowFor(app);
        }
    }

    [RelayCommand]
    private void OpenSettings()
    {
        var owner = Application.Current?.MainWindow;
        var existing = Application.Current?.Windows.OfType<SettingsWindow>().FirstOrDefault();
        if (existing != null)
        {
            existing.Activate();
            return;
        }

        var window = new SettingsWindow { Owner = owner };
        window.Show();
    }

    private void OnStateChanged(object? sender, EventArgs e)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher != null && !dispatcher.CheckAccess())
        {
            dispatcher.Invoke(() => HasApps = _lockManager.GetAll().Count > 0);
            return;
        }

        HasApps = _lockManager.GetAll().Count > 0;
    }
}
