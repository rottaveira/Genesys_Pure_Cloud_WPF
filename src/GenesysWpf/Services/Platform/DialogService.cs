using System.Windows;

namespace GenesysWpf.Services.Platform;

public interface IDialogService
{
    void ShowWarning(string message, string title = "Genesys WPF POC");
    void ShowError(string message, string title = "Genesys WPF POC");
}

public sealed class DialogService : IDialogService
{
    public void ShowWarning(string message, string title = "Genesys WPF POC") =>
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Warning);

    public void ShowError(string message, string title = "Genesys WPF POC") =>
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);
}
