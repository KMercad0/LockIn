namespace LockIn.Tests;

using System;
using LockIn.Services;
using Microsoft.Win32;

public class StartupServiceTests : IDisposable
{
    private readonly string _testKeyPath;
    private readonly string _valueName;

    public StartupServiceTests()
    {
        _testKeyPath = $@"Software\LockIn.Tests\{Guid.NewGuid():N}";
        _valueName = "LockInTestEntry";
    }

    public void Dispose()
    {
        try
        {
            Registry.CurrentUser.DeleteSubKeyTree(_testKeyPath, throwOnMissingSubKey: false);
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\LockIn.Tests", throwOnMissingSubKey: false);
        }
        catch
        {
            // best-effort cleanup
        }
    }

    private StartupService NewService(string exePath = @"C:\App\LockIn.exe") =>
        new(_testKeyPath, _valueName, () => exePath);

    [Fact]
    public void IsAutoStartEnabled_WhenKeyMissing_ReturnsFalse()
    {
        var svc = NewService();
        Assert.False(svc.IsAutoStartEnabled());
    }

    [Fact]
    public void SetAutoStart_True_WritesQuotedExePath_IsEnabledReturnsTrue()
    {
        var svc = NewService(@"C:\My Programs\LockIn.exe");

        svc.SetAutoStart(true);

        using var key = Registry.CurrentUser.OpenSubKey(_testKeyPath);
        Assert.NotNull(key);
        var value = key!.GetValue(_valueName) as string;
        Assert.Equal("\"C:\\My Programs\\LockIn.exe\"", value);
        Assert.True(svc.IsAutoStartEnabled());
    }

    [Fact]
    public void SetAutoStart_False_RemovesValue_IsEnabledReturnsFalse()
    {
        var svc = NewService();

        svc.SetAutoStart(true);
        Assert.True(svc.IsAutoStartEnabled());

        svc.SetAutoStart(false);
        Assert.False(svc.IsAutoStartEnabled());

        using var key = Registry.CurrentUser.OpenSubKey(_testKeyPath);
        Assert.NotNull(key);
        Assert.Null(key!.GetValue(_valueName));
    }

    [Fact]
    public void SetAutoStart_IsIdempotent()
    {
        var svc = NewService();

        svc.SetAutoStart(true);
        svc.SetAutoStart(true);
        Assert.True(svc.IsAutoStartEnabled());

        svc.SetAutoStart(false);
        svc.SetAutoStart(false);
        Assert.False(svc.IsAutoStartEnabled());
    }
}
