using System.Windows;
using GenesysWpf.Services;
using Microsoft.Web.WebView2.Core;

namespace GenesysWpf.Windows;

public partial class PopupWindow : Window
{
    private readonly CoreWebView2Environment _environment;
    private readonly Action<string> _log;
    private readonly Func<CoreWebView2NewWindowRequestedEventArgs, Task> _openPopupAsync;

    public PopupWindow(
        CoreWebView2Environment environment,
        Action<string> log,
        Func<CoreWebView2NewWindowRequestedEventArgs, Task> openPopupAsync)
    {
        InitializeComponent();
        _environment = environment;
        _log = log;
        _openPopupAsync = openPopupAsync;
    }

    public async Task InitializeAsync()
    {
        await Browser.EnsureCoreWebView2Async(_environment);

        WebView2Configurator.Configure(
            Browser,
            _environment,
            _log,
            _openPopupAsync);

        Browser.CoreWebView2.DocumentTitleChanged += (_, _) =>
        {
            if (!string.IsNullOrWhiteSpace(Browser.CoreWebView2.DocumentTitle))
            {
                Title = Browser.CoreWebView2.DocumentTitle;
            }
        };

        Browser.CoreWebView2.WindowCloseRequested += (_, _) => Close();
    }
}
