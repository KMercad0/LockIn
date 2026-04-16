namespace LockIn.Services;

using System;
using System.Drawing;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Hardcodet.Wpf.TaskbarNotification;
using Separator = System.Windows.Controls.Separator;

public sealed class TrayService : IDisposable
{
    private readonly LockManagerService _lockManager;
    private readonly TimerService _timerService;
    private readonly TaskbarIcon _taskbar;
    private readonly Icon _lockedIcon;
    private readonly Icon _unlockedIcon;
    private bool _disposed;

    public TrayService(LockManagerService lockManager, TimerService timerService)
    {
        ArgumentNullException.ThrowIfNull(lockManager);
        ArgumentNullException.ThrowIfNull(timerService);

        _lockManager = lockManager;
        _timerService = timerService;

        _lockedIcon = LoadResourceIcon("Resources/Icons/locked.ico");
        _unlockedIcon = LoadResourceIcon("Resources/Icons/unlocked.ico");

        _taskbar = new TaskbarIcon
        {
            ToolTipText = "LockIn",
            Visibility = Visibility.Visible,
        };
        _taskbar.ContextMenu = BuildContextMenu();
        _taskbar.TrayMouseDoubleClick += (_, _) => OpenMainWindow();

        _lockManager.StateChanged += OnStateChanged;
        _timerService.Tick += OnTick;

        Refresh();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        _lockManager.StateChanged -= OnStateChanged;
        _timerService.Tick -= OnTick;

        _taskbar.Visibility = Visibility.Collapsed;
        _taskbar.Dispose();
        _lockedIcon.Dispose();
        _unlockedIcon.Dispose();
    }

    private ContextMenu BuildContextMenu()
    {
        var menu = new ContextMenu();

        var open = new MenuItem { Header = "Open" };
        open.Click += (_, _) => OpenMainWindow();

        var lockAll = new MenuItem { Header = "Lock All" };
        lockAll.Click += (_, _) => LockAll();

        var unlockAll = new MenuItem { Header = "Unlock All" };
        unlockAll.Click += (_, _) => UnlockAll();

        var exit = new MenuItem { Header = "Exit" };
        exit.Click += (_, _) => ExitApp();

        var settings = new MenuItem { Header = "Settings..." };
        settings.Click += (_, _) => OpenSettings();

        menu.Items.Add(open);
        menu.Items.Add(new Separator());
        menu.Items.Add(lockAll);
        menu.Items.Add(unlockAll);
        menu.Items.Add(new Separator());
        menu.Items.Add(settings);
        menu.Items.Add(exit);

        return menu;
    }

    private static void OpenMainWindow()
    {
        var window = Application.Current?.MainWindow;
        if (window == null)
        {
            return;
        }

        if (!window.IsVisible)
        {
            window.Show();
        }

        if (window.WindowState == WindowState.Minimized)
        {
            window.WindowState = WindowState.Normal;
        }

        window.Activate();
    }

    private void LockAll()
    {
        foreach (var app in _lockManager.GetAll().Where(a => !a.IsLocked).ToList())
        {
            _lockManager.LockApp(app.Id, "manual", null);
        }
    }

    private void UnlockAll()
    {
        foreach (var app in _lockManager.GetAll().Where(a => a.IsLocked).ToList())
        {
            App.ShowUnlockWindowFor(app);
        }
    }

    private static void ExitApp()
    {
        App.BeginExit();
    }

    private static void OpenSettings()
    {
        OpenMainWindow();
        var owner = Application.Current?.MainWindow;
        var existing = Application.Current?.Windows.OfType<Views.SettingsWindow>().FirstOrDefault();
        if (existing != null)
        {
            existing.Activate();
            return;
        }

        var window = new Views.SettingsWindow { Owner = owner };
        window.Show();
    }

    private void OnStateChanged(object? sender, EventArgs e)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher != null && !dispatcher.CheckAccess())
        {
            dispatcher.Invoke(Refresh);
            return;
        }

        Refresh();
    }

    private void OnTick(object? sender, EventArgs e) => Refresh();

    private void Refresh()
    {
        var all = _lockManager.GetAll();
        var locked = all.Where(a => a.IsLocked).ToList();

        _taskbar.Icon = locked.Count > 0 ? _lockedIcon : _unlockedIcon;

        var tip = locked.Count == 1
            ? "1 app locked"
            : $"{locked.Count} apps locked";

        var active = locked
            .Where(a => a.IsTimed)
            .Select(a => a.LockUntil!.Value)
            .ToList();

        if (active.Count > 0)
        {
            var shortest = active.Min();
            var remaining = shortest - DateTime.UtcNow;
            if (remaining < TimeSpan.Zero)
            {
                remaining = TimeSpan.Zero;
            }

            tip += $" · next unlock in {FormatRemaining(remaining)}";
        }

        _taskbar.ToolTipText = tip;
    }

    private static string FormatRemaining(TimeSpan remaining)
    {
        if (remaining.TotalHours >= 1)
        {
            return $"{(int)remaining.TotalHours}:{remaining.Minutes:D2}:{remaining.Seconds:D2}";
        }

        return $"{remaining.Minutes:D2}:{remaining.Seconds:D2}";
    }

    private static Icon LoadResourceIcon(string resourcePath)
    {
        var uri = new Uri($"pack://application:,,,/{resourcePath}", UriKind.Absolute);
        var streamInfo = Application.GetResourceStream(uri);
        if (streamInfo == null)
        {
            return (Icon)SystemIcons.Application.Clone();
        }

        using var stream = streamInfo.Stream;
        return new Icon(stream);
    }
}
