using System.Windows;
using GenesysWpf.ViewModels;

namespace GenesysWpf.Views;

/// <summary>
/// View only: binds the popup ViewModel and closes when it requests closure.
/// </summary>
public partial class PopupWindow : Window
{
    public PopupWindow(PopupWindowViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        viewModel.RequestClose += Close;
    }
}
