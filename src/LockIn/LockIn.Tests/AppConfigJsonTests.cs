namespace LockIn.Tests;

using System.Text.Json;
using LockIn.Models;

public class AppConfigJsonTests
{
    [Fact]
    public void RoundTrip_PopulatedConfig_PreservesAllFields()
    {
        var original = new AppConfig
        {
            Settings = new Settings
            {
                AutoStartOnBoot = true,
                MinimizeToTray = true,
                StartMinimized = false,
            },
            LockedApps =
            {
                new LockedApp
                {
                    Id = Guid.Parse("11111111-2222-3333-4444-555555555555"),
                    Name = "Steam",
                    ExecutablePath = @"C:\Program Files\Steam\steam.exe",
                    ProcessName = "steam",
                    IsLocked = true,
                    LockMode = "timed",
                    LockUntil = new DateTime(2026, 4, 14, 18, 0, 0, DateTimeKind.Utc),
                    AddedAt = new DateTime(2026, 4, 14, 14, 0, 0, DateTimeKind.Utc),
                },
            },
            QuizQuestions =
            {
                new QuizQuestion
                {
                    Question = "What's 9 + 10?",
                    Options = new() { "sbeve", "steve", "21", "69 - 68 + 1" },
                    CorrectIndex = 2,
                },
            },
            UnlockPassword = "unlockmylockin",
        };

        var json = JsonSerializer.Serialize(original);
        var rt = JsonSerializer.Deserialize<AppConfig>(json);

        Assert.NotNull(rt);

        Assert.Equal(original.Settings.AutoStartOnBoot, rt!.Settings.AutoStartOnBoot);
        Assert.Equal(original.Settings.MinimizeToTray, rt.Settings.MinimizeToTray);
        Assert.Equal(original.Settings.StartMinimized, rt.Settings.StartMinimized);

        var origApp = Assert.Single(original.LockedApps);
        var rtApp = Assert.Single(rt.LockedApps);
        Assert.Equal(origApp.Id, rtApp.Id);
        Assert.Equal(origApp.Name, rtApp.Name);
        Assert.Equal(origApp.ExecutablePath, rtApp.ExecutablePath);
        Assert.Equal(origApp.ProcessName, rtApp.ProcessName);
        Assert.Equal(origApp.IsLocked, rtApp.IsLocked);
        Assert.Equal(origApp.LockMode, rtApp.LockMode);
        Assert.Equal(origApp.LockUntil, rtApp.LockUntil);
        Assert.Equal(origApp.AddedAt, rtApp.AddedAt);

        var origQ = Assert.Single(original.QuizQuestions);
        var rtQ = Assert.Single(rt.QuizQuestions);
        Assert.Equal(origQ.Question, rtQ.Question);
        Assert.Equal(origQ.Options, rtQ.Options);
        Assert.Equal(origQ.CorrectIndex, rtQ.CorrectIndex);

        Assert.Equal(original.UnlockPassword, rt.UnlockPassword);
    }

    [Fact]
    public void Serialize_EmitsCamelCaseJsonKeys()
    {
        var config = new AppConfig
        {
            LockedApps =
            {
                new LockedApp { Name = "X", ExecutablePath = "x.exe", ProcessName = "x" },
            },
            QuizQuestions =
            {
                new QuizQuestion { Question = "?", Options = new() { "a", "b", "c", "d" } },
            },
        };

        var json = JsonSerializer.Serialize(config);

        Assert.Contains("\"settings\"", json);
        Assert.Contains("\"autoStartOnBoot\"", json);
        Assert.Contains("\"minimizeToTray\"", json);
        Assert.Contains("\"startMinimized\"", json);
        Assert.Contains("\"lockedApps\"", json);
        Assert.Contains("\"executablePath\"", json);
        Assert.Contains("\"processName\"", json);
        Assert.Contains("\"isLocked\"", json);
        Assert.Contains("\"lockMode\"", json);
        Assert.Contains("\"lockUntil\"", json);
        Assert.Contains("\"addedAt\"", json);
        Assert.Contains("\"quizQuestions\"", json);
        Assert.Contains("\"correctIndex\"", json);
        Assert.Contains("\"unlockPassword\"", json);
    }
}
