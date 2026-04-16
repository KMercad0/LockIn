namespace LockIn.Tests;

using LockIn.Models;
using LockIn.Services;

public class AppServicesTests : IDisposable
{
    private const string _skipReason = "Win32_ProcessStartTrace requires admin; run an elevated shell to exercise the auto-start path.";

    private readonly string _tempDir;
    private readonly string _configPath;

    public AppServicesTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "LockIn.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        _configPath = Path.Combine(_tempDir, "config.json");
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }
        catch
        {
            // best-effort cleanup
        }
    }

    [Fact]
    public void Constructor_ExposesAllThreeServices_Wired()
    {
        var config = new ConfigService(_configPath);
        var monitor = new ProcessMonitorService();

        using var services = new AppServices(config, monitor, autoStartMonitor: false);

        Assert.Same(config, services.ConfigService);
        Assert.Same(monitor, services.ProcessMonitorService);
        Assert.NotNull(services.LockManagerService);
        Assert.Empty(services.LockManagerService.GetAll());
    }

    [Fact]
    public void Dispose_SavesConfigToDisk_AndIsIdempotent()
    {
        var config = new ConfigService(_configPath);
        var monitor = new ProcessMonitorService();
        var services = new AppServices(config, monitor, autoStartMonitor: false);

        services.LockManagerService.AddLockedApp(new LockedApp
        {
            Id = Guid.NewGuid(),
            Name = "notepad",
            ProcessName = "notepad",
            ExecutablePath = "C:\\Windows\\System32\\notepad.exe",
            IsLocked = true,
            LockMode = "manual",
            AddedAt = DateTime.UtcNow,
        });

        services.Dispose();
        services.Dispose(); // idempotent

        Assert.True(File.Exists(_configPath));
        var reloaded = new ConfigService(_configPath).Load();
        Assert.Single(reloaded.LockedApps);
        Assert.Equal("notepad", reloaded.LockedApps[0].ProcessName);
    }

    [Fact]
    public void Dispose_WithoutAutoStart_DoesNotThrow()
    {
        var services = new AppServices(
            new ConfigService(_configPath),
            new ProcessMonitorService(),
            autoStartMonitor: false);

        services.Dispose();
    }

    [SkippableFact]
    public void Constructor_AutoStartsMonitor_WhenElevated()
    {
        Skip.IfNot(TestEnvironment.IsElevated, _skipReason);

        var config = new ConfigService(_configPath);
        var monitor = new ProcessMonitorService();

        using var services = new AppServices(config, monitor, autoStartMonitor: true);

        Assert.True(services.ProcessMonitorService.IsRunning);
    }
}
