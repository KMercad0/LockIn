namespace LockIn;

using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using LockIn.Models;
using LockIn.Services;
using LockIn.Views;

public partial class App : Application
{
    private static readonly Dictionary<Guid, UnlockWindow> _unlockWindows = new();

    public static AppServices Services { get; private set; } = null!;

    public static TrayService? Tray { get; private set; }

    public static bool IsExiting { get; private set; }

    public static void BeginExit()
    {
        if (IsExiting)
        {
            return;
        }

        IsExiting = true;
        Current?.Shutdown();
    }

    public static void ShowUnlockWindowFor(LockedApp app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var dispatcher = Current?.Dispatcher;
        if (dispatcher == null)
        {
            return;
        }

        if (!dispatcher.CheckAccess())
        {
            dispatcher.Invoke(() => ShowUnlockWindowFor(app));
            return;
        }

        if (_unlockWindows.TryGetValue(app.Id, out var existing))
        {
            existing.Activate();
            return;
        }

        var quizQuestions = Services.LockManagerService.QuizQuestions;
        var window = new UnlockWindow(app, quizQuestions);
        window.ViewModel.UnlockCompleted += (_, _) => Services.LockManagerService.Unlock(app.Id);
        _unlockWindows[app.Id] = window;
        window.Closed += (_, _) => _unlockWindows.Remove(app.Id);
        window.Show();
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            Services = new AppServices();
            Services.LockManagerService.LockedAppBlocked += OnLockedAppBlocked;
            Services.TimerService.Start();
            SyncAutoStart(Services);
            Tray = new TrayService(Services.LockManagerService, Services.TimerService);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[App] Service initialization failed: {ex}");
            MessageBox.Show(
                $"LockIn failed to start: {ex.Message}\n\nThe app requires administrator privileges and the WMI service.",
                "LockIn",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Tray?.Dispose();
        Tray = null;

        if (Services != null)
        {
            Services.LockManagerService.LockedAppBlocked -= OnLockedAppBlocked;
            Services.Dispose();
        }

        base.OnExit(e);
    }

    private void OnLockedAppBlocked(object? sender, LockedAppBlockedEventArgs e) =>
        ShowUnlockWindowFor(e.App);

    private static void SyncAutoStart(AppServices services)
    {
        try
        {
            var desired = services.LockManagerService.Settings.AutoStartOnBoot;
            if (services.StartupService.IsAutoStartEnabled() != desired)
            {
                services.StartupService.SetAutoStart(desired);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[App] Auto-start sync failed: {ex.Message}");
        }
    }
}
