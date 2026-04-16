namespace LockIn.Views;

using System.Windows;
using LockIn.Models;

public partial class QuizQuestionDialog : Window
{
    public QuizQuestionDialog()
    {
        InitializeComponent();
    }

    public QuizQuestion? Result { get; private set; }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        var question = QuestionBox.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(question))
        {
            ShowError("Question text is required.");
            return;
        }

        var options = new[]
        {
            Option0.Text?.Trim() ?? string.Empty,
            Option1.Text?.Trim() ?? string.Empty,
            Option2.Text?.Trim() ?? string.Empty,
            Option3.Text?.Trim() ?? string.Empty,
        };

        for (var i = 0; i < options.Length; i++)
        {
            if (string.IsNullOrEmpty(options[i]))
            {
                ShowError($"Option {i + 1} is empty. All four options are required.");
                return;
            }
        }

        var correctIndex = Correct0.IsChecked == true ? 0
            : Correct1.IsChecked == true ? 1
            : Correct2.IsChecked == true ? 2
            : Correct3.IsChecked == true ? 3
            : -1;

        if (correctIndex < 0)
        {
            ShowError("Mark the correct option.");
            return;
        }

        Result = new QuizQuestion
        {
            Question = question,
            Options = new List<string>(options),
            CorrectIndex = correctIndex,
        };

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
