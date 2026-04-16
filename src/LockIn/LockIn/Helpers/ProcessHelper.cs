namespace LockIn.Helpers;

using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;

public sealed record ProcessInfo(int Pid, string Name, string MainModulePath);

public static class ProcessHelper
{
    public static IReadOnlyList<ProcessInfo> EnumerateRunningProcesses()
    {
        var results = new List<ProcessInfo>();

        foreach (var process in Process.GetProcesses())
        {
            try
            {
                if (process.Id is 0 or 4)
                {
                    continue;
                }

                string? mainModulePath;
                try
                {
                    mainModulePath = process.MainModule?.FileName;
                }
                catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
                {
                    continue;
                }

                if (string.IsNullOrEmpty(mainModulePath))
                {
                    continue;
                }

                results.Add(new ProcessInfo(process.Id, process.ProcessName, mainModulePath));
            }
            finally
            {
                process.Dispose();
            }
        }

        return results;
    }

    public static bool TryKill(int pid)
    {
        try
        {
            using var process = Process.GetProcessById(pid);
            process.Kill(entireProcessTree: true);
            process.WaitForExit(5000);
            return true;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception or NotSupportedException)
        {
            Debug.WriteLine($"[ProcessHelper] TryKill({pid}) failed: {ex.Message}");
            return false;
        }
    }
}
