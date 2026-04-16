namespace LockIn.Views;

using System.IO;
using System.Windows;
using Microsoft.Win32;
using LockIn.Models;
using LockIn.ViewModels;

public partial class AddAppDialog : Window
{
    private readonly AddAppDialogViewModel _viewModel;

    public AddAppDialog()
    {
        InitializeComponent();
        _viewModel = new AddAppDialogViewModel();
        DataContext = _viewModel;
    }

    public LockedApp? Result { get; private set; }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Select application executable",
            Filter = "Executable files (*.exe)|*.exe|All files (*.*)|*.*",
            CheckFileExists = true,
        };

        if (dialog.ShowDialog(this) == true)
        {
            _viewModel.BrowsedExePath = dialog.FileName;
            if (string.IsNullOrWhiteSpace(_viewModel.BrowsedName))
            {
                _viewModel.BrowsedName = Path.GetFileNameWithoutExtension(dialog.FileName);
            }
        }
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        var built = _viewModel.BuildResult();
        if (built == null)
        {
            return;
        }

        Result = built;
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
