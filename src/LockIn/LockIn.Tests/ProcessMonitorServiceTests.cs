namespace LockIn.Tests;

using System.Diagnostics;
using LockIn.Services;

public class ProcessMonitorServiceTests
{
    private const string _skipReason = "Win32_ProcessStartTrace requires admin; run an elevated shell to exercise WMI tests.";

    [SkippableFact]
    public void StartStop_IsIdempotent_DoesNotThrow()
    {
        Skip.IfNot(TestEnvironment.IsElevated, _skipReason);

        using var service = new ProcessMonitorService();

        service.Start();
        service.Start();
        Assert.True(service.IsRunning);

        service.Stop();
        service.Stop();
        Assert.False(service.IsRunning);
    }

    [Fact]
    public void Dispose_WithoutStart_DoesNotThrow()
    {
        var service = new ProcessMonitorService();
        service.Dispose();

        Assert.Throws<ObjectDisposedException>(() => service.Start());
    }

    [SkippableFact]
    public void Dispose_AfterStart_StopsWatcher()
    {
        Skip.IfNot(TestEnvironment.IsElevated, _skipReason);

        var service = new ProcessMonitorService();
        service.Start();
        service.Dispose();

        Assert.False(service.IsRunning);
    }

    [SkippableFact]
    public void Start_SpawnedProcess_RaisesProcessStartedEvent()
    {
        Skip.IfNot(TestEnvironment.IsElevated, _skipReason);

        using var service = new ProcessMonitorService();
        using var signal = new ManualResetEventSlim(false);
        ProcessStartedEventArgs? captured = null;
        var expectedPid = -1;

        service.ProcessStarted += (_, args) =>
        {
            if (args.Pid == expectedPid)
            {
                captured = args;
                signal.Set();
            }
        };

        service.Start();

        // Give WMI a beat to register the subscription before we spawn.
        Thread.Sleep(500);

        var startInfo = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = "/c ping -n 30 127.0.0.1 > nul",
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        using var child = Process.Start(startInfo);
        Assert.NotNull(child);
        expectedPid = child.Id;

        try
        {
            var fired = signal.Wait(TimeSpan.FromSeconds(5));
            Assert.True(fired, "ProcessStarted did not fire within 5 seconds for the spawned child.");
            Assert.NotNull(captured);
            Assert.Equal(expectedPid, captured!.Pid);
            Assert.Equal("cmd", captured.ProcessName, ignoreCase: true);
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
