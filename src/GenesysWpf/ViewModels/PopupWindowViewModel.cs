using GenesysWpf.Infrastructure;
using GenesysWpf.Services.WebView;
using GenesysWpf.ViewModels;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace GenesysWpf.ViewModels;

/// <summary>
/// Dedicated-login popup state. The view only registers its WebView2 control
/// and closes itself when this ViewModel requests it.
/// </summary>
public sealed class PopupWindowViewModel : ObservableObject
{
    private readonly IWebView2Configurator _configurator;
    private readonly DiagnosticsViewModel _diagnostics;
    private readonly Func<CoreWebView2NewWindowRequestedEventArgs, Task> _openPopupAsync;
    private WebView2? _browser;
    private string _title = "Genesys Cloud";

    public PopupWindowViewModel(
        IWebView2Configurator configurator,
        DiagnosticsViewModel diagnostics,
        Func<CoreWebView2NewWindowRequestedEventArgs, Task> openPopupAsync)
    {
        _configurator = configurator;
        _diagnostics = diagnostics;
        _openPopupAsync = openPopupAsync;
        RegisterBrowserCommand = new RelayCommand(parameter =>
            _browser = parameter as WebView2);
    }

    public event Action? RequestClose;

    public RelayCommand RegisterBrowserCommand { get; }

    public string Title
    {
        get => _title;
        private set => SetProperty(ref _title, value);
    }

    public CoreWebView2? CoreWebView2 => _browser?.CoreWebView2;

    public async Task InitializeAsync(CoreWebView2Environment environment)
    {
        if (_browser is null)
        {
            throw new InvalidOperationException("Popup WebView2 was not registered.");
        }

        await _browser.EnsureCoreWebView2Async(environment);

        _configurator.Configure(
            _browser,
            environment,
            _diagnostics.AppendLog,
            _openPopupAsync);

        _browser.CoreWebView2.DocumentTitleChanged += (_, _) =>
        {
            if (!string.IsNullOrWhiteSpace(_browser.CoreWebView2.DocumentTitle))
            {
                Title = _browser.CoreWebView2.DocumentTitle;
            }
        };

        _browser.CoreWebView2.WindowCloseRequested += (_, _) => RequestClose?.Invoke();
    }
}
