namespace LockIn.Tests;

using System.Diagnostics;
using LockIn.Helpers;

public class ProcessHelperTests
{
    [Fact]
    public void EnumerateRunningProcesses_ReturnsNonEmptyList()
    {
        var processes = ProcessHelper.EnumerateRunningProcesses();
        Assert.NotEmpty(processes);
    }

    [Fact]
    public void EnumerateRunningProcesses_IncludesCurrentTestProcess()
    {
        var currentPid = Environment.ProcessId;
        var processes = ProcessHelper.EnumerateRunningProcesses();
        Assert.Contains(processes, p => p.Pid == currentPid);
    }

    [Fact]
    public void EnumerateRunningProcesses_EntriesHaveValidFields()
    {
        var processes = ProcessHelper.EnumerateRunningProcesses();

        foreach (var p in processes)
        {
            Assert.True(p.Pid > 0, $"Expected pid > 0 but got {p.Pid}");
            Assert.False(string.IsNullOrEmpty(p.Name), "Process name should not be empty");
            Assert.False(string.IsNullOrEmpty(p.MainModulePath), "MainModulePath should not be empty");
        }
    }

    [Fact]
    public void EnumerateRunningProcesses_SkipsPid0And4()
    {
        var processes = ProcessHelper.EnumerateRunningProcesses();
        Assert.DoesNotContain(processes, p => p.Pid is 0 or 4);
    }

    [Fact]
    public void TryKill_InvalidPid_ReturnsFalse_DoesNotThrow()
    {
        Assert.False(ProcessHelper.TryKill(int.MaxValue));
    }

    [Fact]
    public void TryKill_SpawnedChild_KillsProcess_ReturnsTrue()
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = "/c ping -n 60 127.0.0.1 > nul",
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        using var child = Process.Start(startInfo);
        Assert.NotNull(child);

        try
        {
            Assert.False(child.HasExited, "Child process should still be running before TryKill.");

            var killed = ProcessHelper.TryKill(child.Id);

            Assert.True(killed, "TryKill should return true for a live, killable process.");
            Assert.True(child.WaitForExit(5000), "Child did not exit within 5 seconds of TryKill.");
            Assert.True(child.HasExited);
        }
        finally
        {
            if (!child.HasExited)
            {
                try
                {
                    child.Kill(entireProcessTree: true);
                }
                catch
                {
                    // best-effort cleanup
                }
            }
        }
    }
}
