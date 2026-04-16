namespace LockIn.Tests;

using System.IO;
using LockIn.Models;
using LockIn.Services;

public class ConfigServiceTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _configPath;

    public ConfigServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "LockIn.Tests", Guid.NewGuid().ToString("N"));
        _configPath = Path.Combine(_tempDir, "config.json");
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }

        GC.SuppressFinalize(this);
    }

    [Fact]
    public void Load_MissingFile_ReturnsDefaults_SeedsQuizPool_PersistsToDisk()
    {
        var service = new ConfigService(_configPath);

        var config = service.Load();

        Assert.NotNull(config);
        Assert.NotNull(config.Settings);
        Assert.Empty(config.LockedApps);
        Assert.NotEmpty(config.QuizQuestions);
        Assert.Equal("unlockmylockin", config.UnlockPassword);
        Assert.True(File.Exists(_configPath));
    }

    [Fact]
    public void SaveThenLoad_RoundTripsAllFields()
    {
        var service = new ConfigService(_configPath);
        var original = new AppConfig
        {
            Settings = new Settings
            {
                AutoStartOnBoot = true,
                MinimizeToTray = false,
                StartMinimized = true,
            },
            LockedApps =
            {
                new LockedApp
                {
                    Id = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"),
                    Name = "Notepad",
                    ExecutablePath = @"C:\Windows\notepad.exe",
                    ProcessName = "notepad",
                    IsLocked = true,
                    LockMode = "manual",
                    AddedAt = new DateTime(2026, 4, 14, 12, 0, 0, DateTimeKind.Utc),
                },
            },
            QuizQuestions =
            {
                new QuizQuestion
                {
                    Question = "test?",
                    Options = new() { "a", "b", "c", "d" },
                    CorrectIndex = 1,
                },
            },
            UnlockPassword = "unlockmylockin",
        };

        service.Save(original);
        Assert.True(File.Exists(_configPath));

        var loaded = service.Load();

        Assert.Equal(original.Settings.AutoStartOnBoot, loaded.Settings.AutoStartOnBoot);
        Assert.Equal(original.Settings.MinimizeToTray, loaded.Settings.MinimizeToTray);
        Assert.Equal(original.Settings.StartMinimized, loaded.Settings.StartMinimized);

        var origApp = Assert.Single(original.LockedApps);
        var loadedApp = Assert.Single(loaded.LockedApps);
        Assert.Equal(origApp.Id, loadedApp.Id);
        Assert.Equal(origApp.Name, loadedApp.Name);
        Assert.Equal(origApp.ExecutablePath, loadedApp.ExecutablePath);
        Assert.Equal(origApp.ProcessName, loadedApp.ProcessName);
        Assert.Equal(origApp.IsLocked, loadedApp.IsLocked);
        Assert.Equal(origApp.LockMode, loadedApp.LockMode);
        Assert.Equal(origApp.AddedAt, loadedApp.AddedAt);

        var origQ = Assert.Single(original.QuizQuestions);
        var loadedQ = Assert.Single(loaded.QuizQuestions);
        Assert.Equal(origQ.Question, loadedQ.Question);
        Assert.Equal(origQ.Options, loadedQ.Options);
        Assert.Equal(origQ.CorrectIndex, loadedQ.CorrectIndex);

        Assert.Equal(original.UnlockPassword, loaded.UnlockPassword);
    }

    [Fact]
    public void Save_CreatesParentDirectoryIfMissing()
    {
        var nestedPath = Path.Combine(_tempDir, "nested", "deeper", "config.json");
        var service = new ConfigService(nestedPath);

        service.Save(new AppConfig());

        Assert.True(File.Exists(nestedPath));
    }

    [Fact]
    public void Save_Overwrites_AndCleansUpTempFile()
    {
        var service = new ConfigService(_configPath);

        service.Save(new AppConfig { UnlockPassword = "first" });
        service.Save(new AppConfig { UnlockPassword = "second" });

        var loaded = service.Load();
        Assert.Equal("second", loaded.UnlockPassword);
        Assert.False(File.Exists(_configPath + ".tmp"));
    }

    [Fact]
    public void Load_CorruptFile_ReturnsDefaults_DoesNotThrow()
    {
        Directory.CreateDirectory(_tempDir);
        File.WriteAllText(_configPath, "{ this is not valid json ,,, ");

        var service = new ConfigService(_configPath);
        var config = service.Load();

        Assert.NotNull(config);
        Assert.Equal("unlockmylockin", config.UnlockPassword);
        Assert.Empty(config.LockedApps);
    }
}
