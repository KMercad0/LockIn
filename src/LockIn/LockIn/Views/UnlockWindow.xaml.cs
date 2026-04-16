namespace LockIn.Views;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Navigation;
using LockIn.Models;
using LockIn.ViewModels;

public partial class UnlockWindow : Window
{
    public UnlockWindow(LockedApp app, IReadOnlyList<QuizQuestion> quizQuestions)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(quizQuestions);
        InitializeComponent();

        ViewModel = new UnlockViewModel(app, quizQuestions);
        ViewModel.UnlockCompleted += OnUnlockCompleted;
        ViewModel.AbortRequested += OnAbortRequested;
        DataContext = ViewModel;
    }

    public UnlockViewModel ViewModel { get; }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
            e.Handled = true;
            return;
        }

        base.OnKeyDown(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        ViewModel.UnlockCompleted -= OnUnlockCompleted;
        ViewModel.AbortRequested -= OnAbortRequested;
        base.OnClosed(e);
    }

    private void OnCancelClick(object sender, RoutedEventArgs e) => Close();

    private void OnUnlockCompleted(object? sender, EventArgs e) => Close();

    private void OnAbortRequested(object? sender, EventArgs e) => Close();

    private void OnHyperlinkNavigate(object sender, RequestNavigateEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[UnlockWindow] Failed to open '{e.Uri}': {ex.Message}");
        }

        e.Handled = true;
    }
}
