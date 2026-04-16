namespace LockIn.Views;

using System.ComponentModel;
using System.Reflection;
using System.Windows;
using LockIn.ViewModels;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel(App.Services.LockManagerService);

        var version = Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion ?? "dev";
        Title = $"LockIn v{version}";

        if (App.Services.LockManagerService.Settings.StartMinimized)
        {
            Loaded += (_, _) => Hide();
        }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!App.IsExiting && App.Services.LockManagerService.Settings.MinimizeToTray)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        base.OnClosing(e);

        if (!App.IsExiting)
        {
            App.BeginExit();
        }
    }
}
