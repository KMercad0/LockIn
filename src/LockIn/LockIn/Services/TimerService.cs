namespace LockIn.Services;

using System;
using System.Windows.Threading;

public sealed class TimerService : IDisposable
{
    private readonly LockManagerService _lockManager;
    private readonly DispatcherTimer _timer;
    private bool _disposed;

    public TimerService(LockManagerService lockManager)
    {
        ArgumentNullException.ThrowIfNull(lockManager);
        _lockManager = lockManager;
        _timer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(1),
        };
        _timer.Tick += OnTick;
    }

    public event EventHandler? Tick;

    public bool IsRunning => _timer.IsEnabled;

    public void Start() => _timer.Start();

    public void Stop() => _timer.Stop();

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _timer.Stop();
        _timer.Tick -= OnTick;
    }

    private void OnTick(object? sender, EventArgs e)
    {
        var now = DateTime.UtcNow;
        foreach (var app in _lockManager.GetAll())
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
                _lockManager.Unlock(app.Id);
            }
            else
            {
                app.NotifyCountdown();
            }
        }

        Tick?.Invoke(this, EventArgs.Empty);
    }
}
