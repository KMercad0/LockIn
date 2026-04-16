namespace LockIn.Services;

using System;
using System.Diagnostics;
using Microsoft.Win32;

public sealed class StartupService
{
    private const string _defaultRunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string _defaultValueName = "LockIn";

    private readonly string _runKeyPath;
    private readonly string _valueName;
    private readonly Func<string> _executablePathProvider;

    public StartupService()
        : this(_defaultRunKey, _defaultValueName, DefaultExecutablePath)
    {
    }

    public StartupService(string runKeyPath, string valueName, Func<string> executablePathProvider)
    {
        ArgumentException.ThrowIfNullOrEmpty(runKeyPath);
        ArgumentException.ThrowIfNullOrEmpty(valueName);
        ArgumentNullException.ThrowIfNull(executablePathProvider);

        _runKeyPath = runKeyPath;
        _valueName = valueName;
        _executablePathProvider = executablePathProvider;
    }

    public bool IsAutoStartEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(_runKeyPath, writable: false);
        if (key == null)
        {
            return false;
        }

        return key.GetValue(_valueName) is string s && !string.IsNullOrEmpty(s);
    }

    public void SetAutoStart(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(_runKeyPath, writable: true)
            ?? throw new InvalidOperationException($"Unable to open or create '{_runKeyPath}'.");

        if (enabled)
        {
            var exePath = _executablePathProvider();
            if (string.IsNullOrWhiteSpace(exePath))
            {
                Debug.WriteLine("[StartupService] Empty executable path; not writing registry value.");
                return;
            }

            var quoted = $"\"{exePath}\"";
            key.SetValue(_valueName, quoted, RegistryValueKind.String);
        }
        else if (key.GetValue(_valueName) != null)
        {
            key.DeleteValue(_valueName, throwOnMissingValue: false);
        }
    }

    private static string DefaultExecutablePath()
    {
        var main = Environment.ProcessPath;
        if (!string.IsNullOrWhiteSpace(main))
        {
            return main;
        }

        return Process.GetCurrentProcess().MainModule?.FileName ?? string.Empty;
    }
}
