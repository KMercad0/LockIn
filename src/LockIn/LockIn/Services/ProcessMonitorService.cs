namespace LockIn.Services;

using System;
using System.Diagnostics;
using System.Management;
using System.Runtime.InteropServices;

public sealed class ProcessStartedEventArgs : EventArgs
{
    public ProcessStartedEventArgs(int pid, string processName)
    {
        Pid = pid;
        ProcessName = processName;
    }

    public int Pid { get; }

    public string ProcessName { get; }
}

public sealed class ProcessMonitorService : IDisposable
{
    private const string _wmiQuery = "SELECT * FROM Win32_ProcessStartTrace";

    private ManagementEventWatcher? _watcher;
    private bool _disposed;

    public event EventHandler<ProcessStartedEventArgs>? ProcessStarted;

    public bool IsRunning => _watcher != null;

    public void Start()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (_watcher != null)
        {
            return;
        }

        var query = new WqlEventQuery(_wmiQuery);
        var watcher = new ManagementEventWatcher(query);
        watcher.EventArrived += OnEventArrived;

        try
        {
            watcher.Start();
        }
        catch
        {
            watcher.EventArrived -= OnEventArrived;
            watcher.Dispose();
            throw;
        }

        _watcher = watcher;
    }

    public void Stop()
    {
        var watcher = _watcher;
        if (watcher == null)
        {
            return;
        }

        _watcher = null;
        watcher.EventArrived -= OnEventArrived;

        try
        {
            watcher.Stop();
        }
        catch (ManagementException ex)
        {
            Debug.WriteLine($"[ProcessMonitorService] Stop() ManagementException: {ex.Message}");
        }
        catch (COMException ex)
        {
            Debug.WriteLine($"[ProcessMonitorService] Stop() COMException: {ex.Message}");
        }
        finally
        {
            watcher.Dispose();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Stop();
    }

    private void OnEventArrived(object sender, EventArrivedEventArgs e)
    {
        try
        {
            var rawName = e.NewEvent["ProcessName"]?.ToString();
            var rawPid = e.NewEvent["ProcessID"];

            if (string.IsNullOrEmpty(rawName) || rawPid == null)
            {
                return;
            }

            var processName = rawName;
            if (processName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                processName = processName[..^4];
            }

            int pid;
            try
            {
                pid = Convert.ToInt32(rawPid);
            }
            catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException)
            {
                Debug.WriteLine($"[ProcessMonitorService] Bad PID value '{rawPid}': {ex.Message}");
                return;
            }

            ProcessStarted?.Invoke(this, new ProcessStartedEventArgs(pid, processName));
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[ProcessMonitorService] Event handler error: {ex.Message}");
        }
    }
}
