namespace LockIn.Services;

using System;
using System.Diagnostics;

public sealed class AppServices : IDisposable
{
    private bool _disposed;

    public AppServices()
        : this(new ConfigService(), new ProcessMonitorService(), autoStartMonitor: true)
    {
    }

    public AppServices(ConfigService configService, ProcessMonitorService processMonitorService, bool autoStartMonitor)
    {
        ArgumentNullException.ThrowIfNull(configService);
        ArgumentNullException.ThrowIfNull(processMonitorService);

        ConfigService = configService;
        ProcessMonitorService = processMonitorService;

        if (autoStartMonitor)
        {
            ProcessMonitorService.Start();
        }

        LockManagerService = new LockManagerService(ConfigService, ProcessMonitorService);
        TimerService = new TimerService(LockManagerService);
        StartupService = new StartupService();
    }

    public ConfigService ConfigService { get; }

    public ProcessMonitorService ProcessMonitorService { get; }

    public LockManagerService LockManagerService { get; }

    public TimerService TimerService { get; }

    public StartupService StartupService { get; }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        try
        {
            LockManagerService.SaveNow();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[AppServices] SaveNow on dispose failed: {ex.Message}");
        }

        TimerService.Dispose();
        LockManagerService.Dispose();
        ProcessMonitorService.Dispose();
    }
}
