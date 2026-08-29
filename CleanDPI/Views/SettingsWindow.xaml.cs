using System.Diagnostics;
using System.Windows;
using CleanDPI.ViewModels;

namespace CleanDPI.Views;

public partial class SettingsWindow : Wpf.Ui.Controls.FluentWindow
{
    private readonly MainViewModel _vm;

    public SettingsWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        _vm = viewModel;
        DataContext = _vm;
    }

    private void OpenLogWindow_Click(object sender, RoutedEventArgs e)
    {
        var logWindow = new LogWindow(_vm);
        logWindow.Show();
    }

    private void ClearLogs_Click(object sender, RoutedEventArgs e)
    {
        _vm.ClearLogs();
    }

    private void Hyperlink_RequestNavigate(object sender, System.Windows.Navigation.RequestNavigateEventArgs e)
    {
        Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        e.Handled = true;
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        // Don't close, just hide to keep tray alive
        e.Cancel = true;
        Hide();
    }
}
