namespace LockIn.Models;

using System.Text.Json.Serialization;

public class AppConfig
{
    [JsonPropertyName("settings")]
    public Settings Settings { get; set; } = new();

    [JsonPropertyName("lockedApps")]
    public List<LockedApp> LockedApps { get; set; } = new();

    [JsonPropertyName("quizQuestions")]
    public List<QuizQuestion> QuizQuestions { get; set; } = new();

    [JsonPropertyName("unlockPassword")]
    public string UnlockPassword { get; set; } = "unlockmylockin";
}
