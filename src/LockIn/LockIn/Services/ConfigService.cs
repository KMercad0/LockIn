namespace LockIn.Services;

using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using LockIn.Helpers;
using LockIn.Models;

public class ConfigService
{
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true,
    };

    private readonly string _configPath;
    private readonly string _configDirectory;

    public ConfigService() : this(GetDefaultConfigPath()) { }

    public ConfigService(string configPath)
    {
        _configPath = configPath;
        _configDirectory = Path.GetDirectoryName(configPath) ?? string.Empty;
    }

    public string ConfigPath => _configPath;

    public AppConfig Load()
    {
        AppConfig config;
        if (!File.Exists(_configPath))
        {
            Debug.WriteLine($"[ConfigService] No config at '{_configPath}', returning defaults.");
            config = new AppConfig();
        }
        else
        {
            try
            {
                var json = File.ReadAllText(_configPath);
                config = JsonSerializer.Deserialize<AppConfig>(json) ?? new AppConfig();
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine($"[ConfigService] Failed to load '{_configPath}': {ex.Message}. Returning defaults.");
                config = new AppConfig();
            }
        }

        if (config.QuizQuestions.Count == 0)
        {
            config.QuizQuestions = QuizSeed.Default.ToList();
            try
            {
                Save(config);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine($"[ConfigService] Failed to persist seeded quiz pool: {ex.Message}.");
            }
        }

        return config;
    }

    public void Save(AppConfig config)
    {
        if (!string.IsNullOrEmpty(_configDirectory))
        {
            Directory.CreateDirectory(_configDirectory);
        }

        var tempPath = _configPath + ".tmp";
        var json = JsonSerializer.Serialize(config, _jsonOptions);
        File.WriteAllText(tempPath, json);

        if (File.Exists(_configPath))
        {
            File.Replace(tempPath, _configPath, destinationBackupFileName: null, ignoreMetadataErrors: true);
        }
        else
        {
            File.Move(tempPath, _configPath);
        }
    }

    private static string GetDefaultConfigPath()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return Path.Combine(appData, "LockIn", "config.json");
    }
}
