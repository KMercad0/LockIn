namespace LockIn.Models;

using System;
using System.Text.Json.Serialization;
using CommunityToolkit.Mvvm.ComponentModel;

public partial class LockedApp : ObservableObject
{
    [ObservableProperty]
    [property: JsonPropertyName("id")]
    private Guid _id;

    [ObservableProperty]
    [property: JsonPropertyName("name")]
    private string _name = string.Empty;

    [ObservableProperty]
    [property: JsonPropertyName("executablePath")]
    private string _executablePath = string.Empty;

    [ObservableProperty]
    [property: JsonPropertyName("processName")]
    private string _processName = string.Empty;

    [ObservableProperty]
    [property: JsonPropertyName("isLocked")]
    private bool _isLocked;

    [ObservableProperty]
    [property: JsonPropertyName("lockMode")]
    private string _lockMode = "manual";

    [ObservableProperty]
    [property: JsonPropertyName("lockUntil")]
    private DateTime? _lockUntil;

    [ObservableProperty]
    [property: JsonPropertyName("addedAt")]
    private DateTime _addedAt;

    [JsonIgnore]
    public bool IsTimed =>
        IsLocked
        && string.Equals(LockMode, "timed", StringComparison.OrdinalIgnoreCase)
        && LockUntil.HasValue;

    [JsonIgnore]
    public string CountdownText
    {
        get
        {
            if (!IsTimed)
            {
                return string.Empty;
            }

            var remaining = LockUntil!.Value - DateTime.UtcNow;
            if (remaining <= TimeSpan.Zero)
            {
                return "00:00";
            }

            if (remaining.TotalHours >= 1)
            {
                return $"{(int)remaining.TotalHours}:{remaining.Minutes:D2}:{remaining.Seconds:D2}";
            }

            return $"{remaining.Minutes:D2}:{remaining.Seconds:D2}";
        }
    }

    public void NotifyCountdown() => OnPropertyChanged(nameof(CountdownText));

    partial void OnIsLockedChanged(bool value)
    {
        OnPropertyChanged(nameof(IsTimed));
        OnPropertyChanged(nameof(CountdownText));
    }

    partial void OnLockModeChanged(string value)
    {
        OnPropertyChanged(nameof(IsTimed));
        OnPropertyChanged(nameof(CountdownText));
    }

    partial void OnLockUntilChanged(DateTime? value)
    {
        OnPropertyChanged(nameof(IsTimed));
        OnPropertyChanged(nameof(CountdownText));
    }
}
