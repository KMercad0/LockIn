namespace LockIn.Views;

using System.Windows;
using LockIn.ViewModels;

public partial class SettingsWindow : Window
{
    public SettingsWindow()
    {
        InitializeComponent();
        DataContext = new SettingsViewModel(
            App.Services.LockManagerService,
            App.Services.StartupService);
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
