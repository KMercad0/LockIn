namespace LockIn.Services;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using LockIn.Helpers;
using LockIn.Models;

public sealed class LockedAppBlockedEventArgs : EventArgs
{
    public LockedAppBlockedEventArgs(LockedApp app, int pid)
    {
        App = app;
        Pid = pid;
    }

    public LockedApp App { get; }

    public int Pid { get; }
}

public sealed class LockManagerService : IDisposable
{
    private readonly ConfigService _configService;
    private readonly ProcessMonitorService _monitorService;
    private readonly object _stateLock = new();

    private readonly AppConfig _config;
    private bool _disposed;

    public LockManagerService(ConfigService configService, ProcessMonitorService monitorService)
    {
        ArgumentNullException.ThrowIfNull(configService);
        ArgumentNullException.ThrowIfNull(monitorService);

        _configService = configService;
        _monitorService = monitorService;
        _config = _configService.Load();

        if (RehydrateExpiredLocks(_config))
        {
            _configService.Save(_config);
        }

        _monitorService.ProcessStarted += OnProcessStarted;
    }

    private static bool RehydrateExpiredLocks(AppConfig config)
    {
        var now = DateTime.UtcNow;
        var changed = false;
        foreach (var app in config.LockedApps)
        {
            if (!app.IsLocked)
            {
                continue;
            }

            if (!string.Equals(app.LockMode, "timed", StringComparison.OrdinalIgnoreCase) || !app.LockUntil.HasValue)
            {
                continue;
            }

            if (app.LockUntil.Value <= now)
            {
                app.IsLocked = false;
                app.LockUntil = null;
                changed = true;
            }
        }

        return changed;
    }

    public event EventHandler<LockedAppBlockedEventArgs>? LockedAppBlocked;

    public event EventHandler? StateChanged;

    public IReadOnlyList<LockedApp> GetAll()
    {
        lock (_stateLock)
        {
            return _config.LockedApps.ToList();
        }
    }

    public IReadOnlyList<QuizQuestion> QuizQuestions
    {
        get
        {
            lock (_stateLock)
            {
                return _config.QuizQuestions.ToList();
            }
        }
    }

    public Settings Settings
    {
        get
        {
            lock (_stateLock)
            {
                return _config.Settings;
            }
        }
    }

    public void AddLockedApp(LockedApp app)
    {
        ArgumentNullException.ThrowIfNull(app);

        lock (_stateLock)
        {
            _config.LockedApps.Add(app);
            _configService.Save(_config);
        }

        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public bool RemoveLockedApp(Guid id)
    {
        lock (_stateLock)
        {
            var removed = _config.LockedApps.RemoveAll(a => a.Id == id);
            if (removed == 0)
            {
                return false;
            }

            _configService.Save(_config);
        }

        StateChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public bool LockApp(Guid id, string mode, TimeSpan? duration)
    {
        ArgumentException.ThrowIfNullOrEmpty(mode);

        lock (_stateLock)
        {
            var app = _config.LockedApps.FirstOrDefault(a => a.Id == id);
            if (app == null)
            {
                return false;
            }

            app.IsLocked = true;
            app.LockMode = mode;
            app.LockUntil = duration.HasValue ? DateTime.UtcNow.Add(duration.Value) : null;
            _configService.Save(_config);
        }

        StateChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public bool Unlock(Guid id)
    {
        lock (_stateLock)
        {
            var app = _config.LockedApps.FirstOrDefault(a => a.Id == id);
            if (app == null)
            {
                return false;
            }

            app.IsLocked = false;
            app.LockUntil = null;
            _configService.Save(_config);
        }

        StateChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public void SaveNow()
    {
        lock (_stateLock)
        {
            _configService.Save(_config);
        }
    }

    public void SaveSettings()
    {
        lock (_stateLock)
        {
            _configService.Save(_config);
        }

        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    public void AddQuizQuestion(QuizQuestion question)
    {
        ArgumentNullException.ThrowIfNull(question);

        lock (_stateLock)
        {
            _config.QuizQuestions.Add(question);
            _configService.Save(_config);
        }
    }

    public bool RemoveQuizQuestion(QuizQuestion question)
    {
        ArgumentNullException.ThrowIfNull(question);

        lock (_stateLock)
        {
            if (!_config.QuizQuestions.Remove(question))
            {
                return false;
            }

            _configService.Save(_config);
            return true;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _monitorService.ProcessStarted -= OnProcessStarted;
    }

    private void OnProcessStarted(object? sender, ProcessStartedEventArgs e)
    {
        LockedApp? matched;
        lock (_stateLock)
        {
            matched = _config.LockedApps.FirstOrDefault(a =>
                IsCurrentlyLocked(a) &&
                string.Equals(a.ProcessName, e.ProcessName, StringComparison.OrdinalIgnoreCase));
        }

        if (matched == null)
        {
            return;
        }

        var killed = ProcessHelper.TryKill(e.Pid);
        Debug.WriteLine($"[LockManagerService] Blocked '{matched.ProcessName}' pid={e.Pid} killed={killed}");

        LockedAppBlocked?.Invoke(this, new LockedAppBlockedEventArgs(matched, e.Pid));
    }

    private static bool IsCurrentlyLocked(LockedApp app)
    {
        if (!app.IsLocked)
        {
            return false;
        }

        if (string.Equals(app.LockMode, "timed", StringComparison.OrdinalIgnoreCase) && app.LockUntil.HasValue)
        {
            return app.LockUntil.Value > DateTime.UtcNow;
        }

        return true;
    }
}
