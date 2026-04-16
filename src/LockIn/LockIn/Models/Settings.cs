namespace LockIn.Models;

using System.Text.Json.Serialization;

public class Settings
{
    [JsonPropertyName("autoStartOnBoot")]
    public bool AutoStartOnBoot { get; set; }

    [JsonPropertyName("minimizeToTray")]
    public bool MinimizeToTray { get; set; } = true;

    [JsonPropertyName("startMinimized")]
    public bool StartMinimized { get; set; }
}
