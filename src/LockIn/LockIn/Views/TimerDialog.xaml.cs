namespace LockIn.Views;

using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Input;

public partial class TimerDialog : Window
{
    private static readonly Regex _digitsOnly = new("^[0-9]+$");

    public TimerDialog()
    {
        InitializeComponent();
    }

    public TimeSpan Result { get; private set; }

    private void NumericOnly_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        e.Handled = !_digitsOnly.IsMatch(e.Text);
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(HoursBox.Text, out var hours) || hours < 0)
        {
            ShowError("Hours must be a non-negative whole number.");
            return;
        }

        if (!int.TryParse(MinutesBox.Text, out var minutes) || minutes < 0 || minutes > 59)
        {
            ShowError("Minutes must be between 0 and 59.");
            return;
        }

        var total = TimeSpan.FromHours(hours) + TimeSpan.FromMinutes(minutes);
        if (total <= TimeSpan.Zero)
        {
            ShowError("Duration must be at least one minute.");
            return;
        }

        Result = total;
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
    }
}
