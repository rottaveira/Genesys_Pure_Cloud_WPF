using System.IO;
using System.Windows;
using GenesysWpf.Services.Framework;
using GenesysWpf.ViewModels;
using GenesysWpf.Views;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace GenesysWpf.Services.WebView;

public interface ISoftphoneHostService
{
    Window? Owner { get; set; }
    Task InitializeAsync(WebView2 webView);
    void NavigateHost();
    void OpenDevTools();
}

/// <summary>
/// Owns the main WebView2 lifecycle: shared environment, host navigation,
/// framework-message sender and dedicated-login popup windows.
/// </summary>
public sealed class SoftphoneHostService : ISoftphoneHostService
{
    private readonly GenesysOptions _options;
    private readonly RegionSelectionService _region;
    private readonly IFrameworkBridge _bridge;
    private readonly IWebView2Configurator _configurator;
    private readonly DiagnosticsViewModel _diagnostics;

    private WebView2? _webView;
    private CoreWebView2Environment? _environment;
    private bool _initialized;

    public SoftphoneHostService(
        GenesysOptions options,
        RegionSelectionService region,
        IFrameworkBridge bridge,
        IWebView2Configurator configurator,
        DiagnosticsViewModel diagnostics)
    {
        _options = options;
        _region = region;
        _bridge = bridge;
        _configurator = configurator;
        _diagnostics = diagnostics;
    }

    public Window? Owner { get; set; }

    public async Task InitializeAsync(WebView2 webView)
    {
        if (_initialized)
        {
            NavigateHost();
            return;
        }

        _webView = webView;
        _environment = await CreateEnvironmentAsync();
        await webView.EnsureCoreWebView2Async(_environment);

        _configurator.Configure(
            webView,
            _environment,
            _diagnostics.AppendLog,
            OpenPopupAsync,
            _bridge.RaiseMessageReceived);

        webView.CoreWebView2.NavigationCompleted += (_, e) =>
            _diagnostics.SetStatus(e.IsSuccess
                ? $"Loaded {webView.CoreWebView2.Source}"
                : $"Navigation failed: {e.WebErrorStatus}");

        _bridge.AttachSender(SendWebMessage);
        _initialized = true;
        NavigateHost();
    }

    public void NavigateHost()
    {
        if (!_initialized || _webView?.CoreWebView2 is null)
        {
            return;
        }

        var region = _region.RegionValue;
        _diagnostics.SetStatus($"Loading Genesys Cloud ({region})...");
        _webView.CoreWebView2.Navigate(BuildHostUrl(region));
    }

    public void OpenDevTools() => _webView?.CoreWebView2?.OpenDevToolsWindow();

    private string BuildHostUrl(string region)
    {
        var mode = Uri.EscapeDataString(_options.DeploymentMode);
        var integration = Uri.EscapeDataString(_options.PrivateIntegrationName);
        return $"https://{WebView2Configurator.VirtualHost}/host.html" +
               $"?region={Uri.EscapeDataString(region)}&mode={mode}&integration={integration}";
    }

    private bool SendWebMessage(string json)
    {
        if (_webView?.CoreWebView2 is null)
        {
            return false;
        }

        _webView.CoreWebView2.PostWebMessageAsJson(json);
        return true;
    }

    private static async Task<CoreWebView2Environment> CreateEnvironmentAsync()
    {
        var userDataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GenesysWpf",
            "WebView2");

        Directory.CreateDirectory(userDataFolder);

        var environmentOptions = new CoreWebView2EnvironmentOptions
        {
            AdditionalBrowserArguments = "--autoplay-policy=no-user-gesture-required"
        };

        return await CoreWebView2Environment.CreateAsync(
            browserExecutableFolder: null,
            userDataFolder: userDataFolder,
            options: environmentOptions);
    }

    private async Task OpenPopupAsync(CoreWebView2NewWindowRequestedEventArgs args)
    {
        if (_environment is null)
        {
            return;
        }

        var deferral = args.GetDeferral();
        try
        {
            var viewModel = new PopupWindowViewModel(
                _configurator,
                _diagnostics,
                OpenPopupAsync);
            var popup = new PopupWindow(viewModel)
            {
                Owner = Owner
            };

            // WPF WebView2 initialization needs the popup window/control to be
            // in the visual tree first; otherwise EnsureCoreWebView2Async can hang
            // and the dedicated Genesys login window never appears.
            popup.Show();
            await viewModel.InitializeAsync(_environment);
            args.NewWindow = viewModel.CoreWebView2;
            args.Handled = true;
            _diagnostics.AppendLog($"Opened popup window: {args.Uri}");
        }
        finally
        {
            deferral.Complete();
        }
    }
}
