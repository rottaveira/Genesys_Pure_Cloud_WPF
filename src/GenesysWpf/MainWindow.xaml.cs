using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using GenesysWpf.Services;
using GenesysWpf.Windows;
using Microsoft.Web.WebView2.Core;

namespace GenesysWpf;

public partial class MainWindow : Window
{
    private sealed record RegionOption(string Label, string Value);

    private static readonly RegionOption[] Regions =
    {
        new("Ireland - mypurecloud.ie", "mypurecloud.ie"),
        new("US East - mypurecloud.com", "mypurecloud.com"),
        new("US West - usw2.pure.cloud", "usw2.pure.cloud"),
        new("Canada - cac1.pure.cloud", "cac1.pure.cloud"),
        new("Sao Paulo - sae1.pure.cloud", "sae1.pure.cloud"),
        new("Mexico - mxc1.pure.cloud", "mxc1.pure.cloud"),
        new("Frankfurt - mypurecloud.de", "mypurecloud.de"),
        new("London - euw2.pure.cloud", "euw2.pure.cloud"),
        new("Zurich - euc2.pure.cloud", "euc2.pure.cloud"),
        new("UAE - mec1.pure.cloud", "mec1.pure.cloud"),
        new("Mumbai - aps1.pure.cloud", "aps1.pure.cloud"),
        new("Tokyo - mypurecloud.jp", "mypurecloud.jp"),
        new("Seoul - apne2.pure.cloud", "apne2.pure.cloud"),
        new("Osaka - apne3.pure.cloud", "apne3.pure.cloud"),
        new("Singapore - apse1.pure.cloud", "apse1.pure.cloud"),
        new("Sydney - mypurecloud.com.au", "mypurecloud.com.au")
    };

    private readonly GenesysOptions _options = GenesysOptions.Load();
    private CoreWebView2Environment? _environment;
    private bool _initialized;

    public MainWindow()
    {
        InitializeComponent();

        RegionComboBox.ItemsSource = Regions;
        RegionComboBox.SelectedValue = Regions.Any(r => r.Value == _options.Region)
            ? _options.Region
            : Regions[0].Value;

        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            await InitializeAsync();
        }
        catch (Exception ex)
        {
            SetStatus($"Initialization failed: {ex.Message}");
            Log(ex.ToString());
            MessageBox.Show(
                ex.Message,
                "Genesys WPF initialization failed",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private async Task InitializeAsync()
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

        _environment = await CoreWebView2Environment.CreateAsync(
            browserExecutableFolder: null,
            userDataFolder: userDataFolder,
            options: environmentOptions);

        await Softphone.EnsureCoreWebView2Async(_environment);

        WebView2Configurator.Configure(
            Softphone,
            _environment,
            Log,
            OpenPopupAsync,
            message => Log($"Framework event: {message}"));

        Softphone.CoreWebView2.NavigationCompleted += (_, e) =>
        {
            SetStatus(e.IsSuccess
                ? $"Loaded {Softphone.CoreWebView2.Source}"
                : $"Navigation failed: {e.WebErrorStatus}");
        };

        _initialized = true;
        NavigateHost();
    }

    private void NavigateHost()
    {
        if (!_initialized || Softphone.CoreWebView2 is null)
        {
            return;
        }

        var region = RegionComboBox.SelectedValue as string ?? _options.Region;
        var mode = Uri.EscapeDataString(_options.DeploymentMode);
        var integration = Uri.EscapeDataString(_options.PrivateIntegrationName);
        var url =
            $"https://{WebView2Configurator.VirtualHost}/host.html" +
            $"?region={Uri.EscapeDataString(region)}&mode={mode}&integration={integration}";

        SetStatus($"Loading Genesys Cloud ({region})...");
        Softphone.CoreWebView2.Navigate(url);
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
            var popup = new PopupWindow(_environment, Log, OpenPopupAsync)
            {
                Owner = this
            };

            // WPF WebView2 initialization needs the popup window/control to be
            // in the visual tree first; otherwise EnsureCoreWebView2Async can hang
            // and the dedicated Genesys login window never appears.
            popup.Show();
            await popup.InitializeAsync();
            args.NewWindow = popup.Browser.CoreWebView2;
            args.Handled = true;
            Log($"Opened popup window: {args.Uri}");
        }
        finally
        {
            deferral.Complete();
        }
    }

    private void RegionComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        NavigateHost();
    }

    private void ReloadButton_Click(object sender, RoutedEventArgs e)
    {
        NavigateHost();
    }

    private void DevToolsButton_Click(object sender, RoutedEventArgs e)
    {
        Softphone.CoreWebView2?.OpenDevToolsWindow();
    }

    private void ClearLogButton_Click(object sender, RoutedEventArgs e)
    {
        EventLogTextBox.Clear();
    }

    private void DialButton_Click(object sender, RoutedEventArgs e)
    {
        var number = PhoneNumberTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(number))
        {
            return;
        }

        PostFrameworkMessage(new
        {
            type = "clickToDial",
            data = new
            {
                number,
                autoPlace = true
            }
        });
    }

    private void ApplyStatusButton_Click(object sender, RoutedEventArgs e)
    {
        if (StatusComboBox.SelectedItem is not ComboBoxItem item)
        {
            return;
        }

        PostFrameworkMessage(new
        {
            type = "updateUserStatus",
            data = item.Content?.ToString()
        });
    }

    private void PostFrameworkMessage(object message)
    {
        if (Softphone.CoreWebView2 is null)
        {
            Log("WebView2 is not initialized yet.");
            return;
        }

        var json = JsonSerializer.Serialize(message);
        Softphone.CoreWebView2.PostWebMessageAsJson(json);
        Log($"Sent to framework: {json}");
    }

    private void Log(string message)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => Log(message));
            return;
        }

        EventLogTextBox.AppendText(
            $"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
        EventLogTextBox.ScrollToEnd();
    }

    private void SetStatus(string status)
    {
        StatusTextBlock.Text = status;
        Log(status);
    }
}
