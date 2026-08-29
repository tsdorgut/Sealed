using System.Collections.Specialized;
using System.Windows;
using CleanDPI.ViewModels;

namespace CleanDPI.Views;

public partial class LogWindow : Wpf.Ui.Controls.FluentWindow
{
    private readonly MainViewModel _vm;

    public LogWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        _vm = viewModel;
        DataContext = _vm;

        // Auto-scroll to bottom
        if (_vm.LogLines is INotifyCollectionChanged ncc)
        {
            ncc.CollectionChanged += (_, _) =>
            {
                if (LogListBox.Items.Count > 0)
                    LogListBox.ScrollIntoView(LogListBox.Items[^1]);
            };
        }
    }

    private void ClearLogs_Click(object sender, RoutedEventArgs e) => _vm.ClearLogs();
}
