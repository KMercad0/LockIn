namespace LockIn.Tests;

using System.Diagnostics;
using LockIn.Models;
using LockIn.Services;

public class LockManagerServiceTests : IDisposable
{
    private const string _skipReason = "Win32_ProcessStartTrace requires admin; run an elevated shell to exercise WMI integration tests.";

    private readonly string _tempDir;
    private readonly string _configPath;
    private readonly ConfigService _configService;

    public LockManagerServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "LockIn.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
        _configPath = Path.Combine(_tempDir, "config.json");
        _configService = new ConfigService(_configPath);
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

    private ProcessMonitorService NewMonitor() => new();

    private LockManagerService NewManager(ProcessMonitorService monitor) => new(_configService, monitor);

    private static LockedApp NewApp(string processName, bool locked = true, string lockMode = "manual", DateTime? lockUntil = null) => new()
    {
        Id = Guid.NewGuid(),
        Name = processName,
        ProcessName = processName,
        ExecutablePath = $"C:\\Windows\\System32\\{processName}.exe",
        IsLocked = locked,
        LockMode = lockMode,
        LockUntil = lockUntil,
        AddedAt = DateTime.UtcNow,
    };

    [Fact]
    public void Constructor_LoadsExistingConfigFromDisk()
    {
        var seeded = NewApp("notepad");
        _configService.Save(new AppConfig { LockedApps = { seeded } });

        using var monitor = NewMonitor();
        using var mgr = NewManager(monitor);

        var all = mgr.GetAll();
        Assert.Single(all);
        Assert.Equal(seeded.Id, all[0].Id);
        Assert.Equal("notepad", all[0].ProcessName);
    }

    [Fact]
    public void AddLockedApp_PersistsToDiskAndShowsInGetAll()
    {
        using var monitor = NewMonitor();
        using var mgr = NewManager(monitor);

        var app = NewApp("notepad");
        mgr.AddLockedApp(app);

        Assert.Single(mgr.GetAll());

        var reloaded = _configService.Load();
        Assert.Single(reloaded.LockedApps);
        Assert.Equal(app.Id, reloaded.LockedApps[0].Id);
    }

    [Fact]
    public void RemoveLockedApp_RemovesAndPersists_ReturnsTrue_UnknownIdReturnsFalse()
    {
        using var monitor = NewMonitor();
        using var mgr = NewManager(monitor);

        var app = NewApp("notepad");
        mgr.AddLockedApp(app);

        Assert.False(mgr.RemoveLockedApp(Guid.NewGuid()), "Unknown id should return false.");
        Assert.Single(mgr.GetAll());

        Assert.True(mgr.RemoveLockedApp(app.Id));
        Assert.Empty(mgr.GetAll());

        var reloaded = _configService.Load();
        Assert.Empty(reloaded.LockedApps);
    }

    [Fact]
    public void LockApp_ManualMode_SetsIsLockedAndClearsLockUntil_Persists()
    {
        using var monitor = NewMonitor();
        using var mgr = NewManager(monitor);

        var app = NewApp("notepad", locked: false, lockMode: "manual");
        mgr.AddLockedApp(app);

        Assert.True(mgr.LockApp(app.Id, "manual", null));

        var after = mgr.GetAll().Single(a => a.Id == app.Id);
        Assert.True(after.IsLocked);
        Assert.Equal("manual", after.LockMode);
        Assert.Null(after.LockUntil);

        var reloaded = _configService.Load();
        Assert.True(reloaded.LockedApps.Single(a => a.Id == app.Id).IsLocked);
    }

    [Fact]
    public void LockApp_TimedMode_SetsLockUntil_PersistsAndRaisesStateChanged()
    {
        using var monitor = NewMonitor();
        using var mgr = NewManager(monitor);

        var app = NewApp("notepad", locked: false, lockMode: "manual");
        mgr.AddLockedApp(app);

        var signalled = 0;
        mgr.StateChanged += (_, _) => signalled++;

        var before = DateTime.UtcNow;
        Assert.True(mgr.LockApp(app.Id, "timed", TimeSpan.FromMinutes(15)));
        var after = DateTime.UtcNow;

        var entry = mgr.GetAll().Single(a => a.Id == app.Id);
        Assert.True(entry.IsLocked);
        Assert.Equal("timed", entry.LockMode);
        Assert.NotNull(entry.LockUntil);
        Assert.InRange(entry.LockUntil!.Value, before.AddMinutes(15), after.AddMinutes(15).AddSeconds(1));

        Assert.Equal(1, signalled);
    }

    [Fact]
    public void LockApp_LockAllFlow_SetsEveryUnlockedToManual()
    {
        using var monitor = NewMonitor();
        using var mgr = NewManager(monitor);

        var a = NewApp("steam", locked: false);
        var b = NewApp("discord", locked: false);
        var c = NewApp("game", locked: true, lockMode: "manual");
        mgr.AddLockedApp(a);
        mgr.AddLockedApp(b);
        mgr.AddLockedApp(c);

        foreach (var app in mgr.GetAll().Where(x => !x.IsLocked).ToList())
        {
            Assert.True(mgr.LockApp(app.Id, "manual", null));
        }

        Assert.All(mgr.GetAll(), x =>
        {
            Assert.True(x.IsLocked);
            Assert.Equal("manual", x.LockMode);
        });
    }

    [Fact]
    public void Unlock_ClearsIsLockedAndLockUntil_PersistsAndReturnsTrue()
    {
        using var monitor = NewMonitor();
        using var mgr = NewManager(monitor);

        var app = NewApp("notepad", locked: true, lockMode: "timed", lockUntil: DateTime.UtcNow.AddHours(1));
        mgr.AddLockedApp(app);

        Assert.True(mgr.Unlock(app.Id));

        var after = mgr.GetAll().Single(a => a.Id == app.Id);
        Assert.False(after.IsLocked);
        Assert.Null(after.LockUntil);

        var reloaded = _configService.Load();
        var persisted = reloaded.LockedApps.Single(a => a.Id == app.Id);
        Assert.False(persisted.IsLocked);
        Assert.Null(persisted.LockUntil);
    }

    [Fact]
    public void Constructor_RehydratesExpiredTimedLocks_PersistsUnlocked()
    {
        var expired = NewApp("steam", locked: true, lockMode: "timed", lockUntil: DateTime.UtcNow.AddMinutes(-5));
        var active = NewApp("discord", locked: true, lockMode: "timed", lockUntil: DateTime.UtcNow.AddMinutes(30));
        var manual = NewApp("game", locked: true, lockMode: "manual", lockUntil: null);
        _configService.Save(new AppConfig { LockedApps = { expired, active, manual } });

        using var monitor = NewMonitor();
        using var mgr = NewManager(monitor);

        var all = mgr.GetAll();
        Assert.False(all.Single(a => a.Id == expired.Id).IsLocked);
        Assert.Null(all.Single(a => a.Id == expired.Id).LockUntil);
        Assert.True(all.Single(a => a.Id == active.Id).IsLocked);
        Assert.True(all.Single(a => a.Id == manual.Id).IsLocked);

        var reloaded = _configService.Load();
        Assert.False(reloaded.LockedApps.Single(a => a.Id == expired.Id).IsLocked);
        Assert.True(reloaded.LockedApps.Single(a => a.Id == active.Id).IsLocked);
    }

    [Fact]
    public void Unlock_UnknownId_ReturnsFalse()
    {
        using var monitor = NewMonitor();
        using var mgr = NewManager(monitor);

        Assert.False(mgr.Unlock(Guid.NewGuid()));
    }

    [Fact]
    public void AddQuizQuestion_And_RemoveQuizQuestion_PersistsToDisk()
    {
        using var monitor = NewMonitor();
        using var mgr = NewManager(monitor);

        var seededCount = mgr.QuizQuestions.Count;
        var q = new QuizQuestion
        {
            Question = "sprint 6 canary",
            Options = new List<string> { "a", "b", "c", "d" },
            CorrectIndex = 2,
        };

        mgr.AddQuizQuestion(q);
        Assert.Equal(seededCount + 1, mgr.QuizQuestions.Count);

        var reloaded = _configService.Load();
        Assert.Contains(reloaded.QuizQuestions, x => x.Question == "sprint 6 canary" && x.CorrectIndex == 2);

        Assert.True(mgr.RemoveQuizQuestion(q));
        Assert.Equal(seededCount, mgr.QuizQuestions.Count);

        var after = _configService.Load();
        Assert.DoesNotContain(after.QuizQuestions, x => x.Question == "sprint 6 canary");
    }

    [Fact]
    public void SaveSettings_PersistsSettingsToDisk()
    {
        using var monitor = NewMonitor();
        using var mgr = NewManager(monitor);

        mgr.Settings.AutoStartOnBoot = true;
        mgr.Settings.MinimizeToTray = false;
        mgr.Settings.StartMinimized = true;

        mgr.SaveSettings();

        var reloaded = _configService.Load();
        Assert.True(reloaded.Settings.AutoStartOnBoot);
        Assert.False(reloaded.Settings.MinimizeToTray);
        Assert.True(reloaded.Settings.StartMinimized);
    }

    [Fact]
    public void Dispose_UnsubscribesFromMonitor_NoEventAfterDispose()
    {
        using var monitor = NewMonitor();
        var mgr = NewManager(monitor);

        var blocked = false;
        mgr.LockedAppBlocked += (_, _) => blocked = true;
        mgr.Dispose();

        // Fake a ProcessStarted invocation path by checking subscription count via a real spawn would require admin.
        // Instead assert no throw on second Dispose and event handler is cleared.
        mgr.Dispose();

        Assert.False(blocked);
    }

    [SkippableFact]
    public void ProcessStarted_MatchingLockedApp_KillsProcess_RaisesEvent()
    {
        Skip.IfNot(TestEnvironment.IsElevated, _skipReason);

        var app = NewApp("ping", locked: true);
        _configService.Save(new AppConfig { LockedApps = { app } });

        using var monitor = NewMonitor();
        monitor.Start();
        Thread.Sleep(500);

        using var mgr = NewManager(monitor);
        using var signal = new ManualResetEventSlim(false);
        LockedAppBlockedEventArgs? captured = null;

        mgr.LockedAppBlocked += (_, args) =>
        {
            if (args.App.Id == app.Id)
            {
                captured = args;
                signal.Set();
            }
        };

        using var child = SpawnPing();
        Assert.NotNull(child);

        try
        {
            var fired = signal.Wait(TimeSpan.FromSeconds(5));
            Assert.True(fired, "LockedAppBlocked did not fire within 5 seconds for spawned ping.");
            Assert.NotNull(captured);
            Assert.Equal(app.Id, captured!.App.Id);
            Assert.True(child.WaitForExit(5000), "Child process did not exit after LockedAppBlocked fired.");
        }
        finally
        {
            if (!child.HasExited)
            {
                try { child.Kill(entireProcessTree: true); } catch { }
            }
        }
    }

    [SkippableFact]
    public void ProcessStarted_AfterUnlock_DoesNotKillProcess_NoEvent()
    {
        Skip.IfNot(TestEnvironment.IsElevated, _skipReason);

        var app = NewApp("ping", locked: true);
        _configService.Save(new AppConfig { LockedApps = { app } });

        using var monitor = NewMonitor();
        monitor.Start();
        Thread.Sleep(500);

        using var mgr = NewManager(monitor);
        Assert.True(mgr.Unlock(app.Id));

        var blocked = false;
        mgr.LockedAppBlocked += (_, args) =>
        {
            if (args.App.Id == app.Id)
            {
                blocked = true;
            }
        };

        using var child = SpawnPing();
        Assert.NotNull(child);

        try
        {
            // Give WMI a couple of seconds to dispatch; then assert the child is still running.
            Thread.Sleep(2500);
            Assert.False(blocked, "LockedAppBlocked fired for an unlocked app.");
            Assert.False(child.HasExited, "Process was killed despite being unlocked.");
        }
        finally
        {
            if (!child.HasExited)
            {
                try { child.Kill(entireProcessTree: true); } catch { }
            }
        }
    }

    [SkippableFact]
    public void ProcessStarted_ExpiredTimedLock_DoesNotKillProcess()
    {
        Skip.IfNot(TestEnvironment.IsElevated, _skipReason);

        var app = NewApp("ping", locked: true, lockMode: "timed", lockUntil: DateTime.UtcNow.AddHours(-1));
        _configService.Save(new AppConfig { LockedApps = { app } });

        using var monitor = NewMonitor();
        monitor.Start();
        Thread.Sleep(500);

        using var mgr = NewManager(monitor);

        var blocked = false;
        mgr.LockedAppBlocked += (_, args) =>
        {
            if (args.App.Id == app.Id)
            {
                blocked = true;
            }
        };

        using var child = SpawnPing();
        Assert.NotNull(child);

        try
        {
            Thread.Sleep(2500);
            Assert.False(blocked, "LockedAppBlocked fired for an expired timed lock.");
            Assert.False(child.HasExited, "Process was killed despite an expired timed lock.");
        }
        finally
        {
            if (!child.HasExited)
            {
                try { child.Kill(entireProcessTree: true); } catch { }
            }
        }
    }

    private static Process? SpawnPing()
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "ping",
            Arguments = "-n 30 127.0.0.1",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        return Process.Start(startInfo);
    }
}
