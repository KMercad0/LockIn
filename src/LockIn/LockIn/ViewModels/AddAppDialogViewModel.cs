namespace LockIn.ViewModels;

using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using LockIn.Helpers;
using LockIn.Models;

public partial class AddAppDialogViewModel : ObservableObject
{
    [ObservableProperty]
    private ProcessInfo? _selectedProcess;

    [ObservableProperty]
    private string _browsedExePath = string.Empty;

    [ObservableProperty]
    private string _browsedName = string.Empty;

    [ObservableProperty]
    private int _selectedTabIndex;

    [ObservableProperty]
    private bool _canConfirm;

    public AddAppDialogViewModel()
    {
        var distinct = ProcessHelper.EnumerateRunningProcesses()
            .GroupBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase);

        RunningProcesses = new ObservableCollection<ProcessInfo>(distinct);
    }

    public ObservableCollection<ProcessInfo> RunningProcesses { get; }

    public LockedApp? BuildResult()
    {
        if (SelectedTabIndex == 0 && SelectedProcess is { } proc)
        {
            return new LockedApp
            {
                Id = Guid.NewGuid(),
                Name = proc.Name,
                ProcessName = proc.Name,
                ExecutablePath = proc.MainModulePath,
                IsLocked = false,
                LockMode = "manual",
                AddedAt = DateTime.UtcNow,
            };
        }

        if (SelectedTabIndex == 1 && !string.IsNullOrWhiteSpace(BrowsedExePath))
        {
            var processName = Path.GetFileNameWithoutExtension(BrowsedExePath);
            var displayName = string.IsNullOrWhiteSpace(BrowsedName) ? processName : BrowsedName.Trim();
            return new LockedApp
            {
                Id = Guid.NewGuid(),
                Name = displayName,
                ProcessName = processName,
                ExecutablePath = BrowsedExePath,
                IsLocked = false,
                LockMode = "manual",
                AddedAt = DateTime.UtcNow,
            };
        }

        return null;
    }

    partial void OnSelectedProcessChanged(ProcessInfo? value) => RecomputeCanConfirm();

    partial void OnBrowsedExePathChanged(string value) => RecomputeCanConfirm();

    partial void OnSelectedTabIndexChanged(int value) => RecomputeCanConfirm();

    private void RecomputeCanConfirm()
    {
        CanConfirm = SelectedTabIndex == 0
            ? SelectedProcess != null
            : !string.IsNullOrWhiteSpace(BrowsedExePath);
    }
}
