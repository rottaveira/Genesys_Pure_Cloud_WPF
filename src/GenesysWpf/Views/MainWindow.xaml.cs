using System.Windows;
using GenesysWpf.ViewModels;

namespace GenesysWpf.Views;

/// <summary>
/// View only. All state and behavior live in MainWindowViewModel and its
/// child ViewModels; the WebView2 control is handed over through a behavior.
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
