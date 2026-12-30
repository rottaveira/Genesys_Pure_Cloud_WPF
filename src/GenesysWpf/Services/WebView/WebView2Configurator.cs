using System.IO;
using System.Text;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace GenesysWpf.Services.WebView;

public interface IWebView2Configurator
{
    void Configure(
        WebView2 webView,
        CoreWebView2Environment environment,
        Action<string> log,
        Func<CoreWebView2NewWindowRequestedEventArgs, Task> openPopupAsync,
        Action<string>? onWebMessage = null);
}

/// <summary>
/// Applies the shared WebView2 setup to the main softphone and to dedicated
/// login popups. Each private method owns one concern.
/// </summary>
public sealed class WebView2Configurator : IWebView2Configurator
{
    // Genesys framework-local-secure expects the parent page to be served from
    // localhost. Intercepting that host in WebView2 gives the WPF app the same
    // parent origin as the browser example without running a web server, and
    // lets the host inject the OAuth client ID into framework.js at runtime.
    // A virtual-host folder mapping must not be used here: it serves the file
    // directly and bypasses the interceptor, placeholder included.
    public const string VirtualHost = "localhost";

    private const string ClientIdPlaceholder = "\"__GENESYS_CLIENT_ID__\"";

    private readonly GenesysOptions _options;

    public WebView2Configurator(GenesysOptions options) => _options = options;

    public void Configure(
        WebView2 webView,
        CoreWebView2Environment environment,
        Action<string> log,
        Func<CoreWebView2NewWindowRequestedEventArgs, Task> openPopupAsync,
        Action<string>? onWebMessage = null)
    {
        var core = webView.CoreWebView2
            ?? throw new InvalidOperationException("WebView2 is not initialized.");

        ConfigureSettings(core);
        RegisterLocalAssetsInterceptor(core, environment, log);
        RegisterPermissionHandler(core, log);
        RegisterNewWindowHandler(core, log, openPopupAsync);
        RegisterDiagnostics(core, log);
        RegisterWebMessageHandler(core, onWebMessage);
    }

    private static void ConfigureSettings(CoreWebView2 core)
    {
        core.Settings.IsWebMessageEnabled = true;
        core.Settings.AreDefaultContextMenusEnabled = true;
        core.Settings.IsStatusBarEnabled = false;
    }

    private static string AssetsFolder => Path.Combine(AppContext.BaseDirectory, "Assets");

    private void RegisterLocalAssetsInterceptor(
        CoreWebView2 core,
        CoreWebView2Environment environment,
        Action<string> log)
    {
        // Serve https://localhost/host.html and /framework.js from the local
        // Assets folder. In framework-local-secure mode Genesys requests the
        // script from that origin; intercepting it lets the WPF app inject the
        // OAuth client ID without Node.js, mkcert, or a loopback server.
        core.AddWebResourceRequestedFilter(
            $"https://{VirtualHost}/*",
            CoreWebView2WebResourceContext.All,
            CoreWebView2WebResourceRequestSourceKinds.All);

        core.WebResourceRequested += (_, e) =>
        {
            if (!Uri.TryCreate(e.Request.Uri, UriKind.Absolute, out var uri)
                || !uri.Host.Equals(VirtualHost, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var origin = TryGetHeader(e.Request.Headers, "Origin")
                         ?? "https://apps.mypurecloud.ie";

            e.Response = uri.AbsolutePath.ToLowerInvariant() switch
            {
                "/framework.js" => CreateResponse(
                    environment,
                    BuildFrameworkScriptBytes(log),
                    BuildAssetHeaders(origin, "application/javascript; charset=utf-8")),
                "/host.html" => CreateResponse(
                    environment,
                    File.ReadAllBytes(Path.Combine(AssetsFolder, "host.html")),
                    BuildAssetHeaders(origin, "text/html; charset=utf-8")),
                _ => environment.CreateWebResourceResponse(
                    new MemoryStream(),
                    404,
                    "Not Found",
                    BuildAssetHeaders(origin, "text/plain; charset=utf-8"))
            };

            log($"Served local {uri.AbsolutePath} for {origin}.");
        };
    }

    private static CoreWebView2WebResourceResponse CreateResponse(
        CoreWebView2Environment environment,
        byte[] bytes,
        string headers) =>
        environment.CreateWebResourceResponse(
            new MemoryStream(bytes),
            200,
            "OK",
            headers);

    private byte[] BuildFrameworkScriptBytes(Action<string> log)
    {
        var script = File.ReadAllText(Path.Combine(AssetsFolder, "framework.js"));

        if (string.IsNullOrWhiteSpace(_options.ClientId))
        {
            log("WARNING: Genesys ClientId is not configured. Create " +
                "appsettings.local.json with { \"ClientId\": \"...\" } next to " +
                "appsettings.json (the file is git-ignored), or set the " +
                "GENESYS_CLIENT_ID environment variable.");
            return Encoding.UTF8.GetBytes(script);
        }

        // framework.js only contains the placeholder; the real client ID is
        // injected here, at runtime, so it never lands in a committed file.
        var injected = script.Replace(
            ClientIdPlaceholder,
            JsonSerializer.Serialize(_options.ClientId),
            StringComparison.Ordinal);

        return Encoding.UTF8.GetBytes(injected);
    }

    private static string BuildAssetHeaders(string origin, string contentType) =>
        string.Join("\r\n", new[]
        {
            $"Content-Type: {contentType}",
            $"Access-Control-Allow-Origin: {origin}",
            "Access-Control-Allow-Methods: GET, HEAD, OPTIONS",
            "Access-Control-Allow-Headers: Content-Type, Authorization",
            "Access-Control-Allow-Private-Network: true",
            "Cache-Control: no-store",
            "Vary: Origin"
        });

    private static void RegisterPermissionHandler(CoreWebView2 core, Action<string> log)
    {
        core.PermissionRequested += (_, e) =>
        {
            log($"Permission requested: {e.PermissionKind} ({e.Uri}), userInitiated={e.IsUserInitiated}.");
            if (e.PermissionKind is CoreWebView2PermissionKind.Camera
                or CoreWebView2PermissionKind.Microphone
                or CoreWebView2PermissionKind.Notifications)
            {
                e.State = CoreWebView2PermissionState.Allow;
                log($"Allowed WebView2 permission: {e.PermissionKind} ({e.Uri}).");
            }
        };
    }

    private static void RegisterNewWindowHandler(
        CoreWebView2 core,
        Action<string> log,
        Func<CoreWebView2NewWindowRequestedEventArgs, Task> openPopupAsync)
    {
        core.NewWindowRequested += async (_, e) =>
        {
            log($"New window requested: {e.Uri}, userInitiated={e.IsUserInitiated}.");
            try
            {
                await openPopupAsync(e);
            }
            catch (Exception ex)
            {
                log($"Failed to open popup window: {ex.Message}");
            }
        };
    }

    private static void RegisterDiagnostics(CoreWebView2 core, Action<string> log)
    {
        core.ProcessFailed += (_, e) =>
            log($"WebView2 process failed: {e.ProcessFailedKind} - {e.Reason}");

        core.FrameNavigationStarting += (_, e) =>
            log($"Frame navigation starting: {e.Uri}");

        core.FrameNavigationCompleted += (_, e) =>
            log($"Frame navigation completed: success={e.IsSuccess}, status={e.WebErrorStatus}.");

        core.WebResourceResponseReceived += (_, e) =>
        {
            if (!ShouldLogResponse(e))
            {
                return;
            }

            // Log only scheme/host/path: query strings can contain OAuth
            // codes/state and must not end up in the event log.
            var safeUri = Uri.TryCreate(e.Request.Uri, UriKind.Absolute, out var uri)
                ? uri.GetLeftPart(UriPartial.Path)
                : e.Request.Uri;
            log($"Response {e.Response.StatusCode} {e.Request.Method} {safeUri}");
        };
    }

    private static bool ShouldLogResponse(CoreWebView2WebResourceResponseReceivedEventArgs e)
    {
        var isGenesysError =
            e.Response.StatusCode >= 400
            && (e.Request.Uri.Contains("mypurecloud.", StringComparison.OrdinalIgnoreCase)
                || e.Request.Uri.Contains("pure.cloud", StringComparison.OrdinalIgnoreCase));

        return isGenesysError
               || e.Request.Uri.Contains("framework.js", StringComparison.OrdinalIgnoreCase)
               || e.Request.Uri.Contains("/crm/index.html", StringComparison.OrdinalIgnoreCase)
               || e.Request.Uri.Contains("/crm/authWindow.html", StringComparison.OrdinalIgnoreCase);
    }

    private static void RegisterWebMessageHandler(
        CoreWebView2 core,
        Action<string>? onWebMessage)
    {
        if (onWebMessage is null)
        {
            return;
        }

        core.WebMessageReceived += (_, e) =>
        {
            try
            {
                onWebMessage(e.TryGetWebMessageAsString());
            }
            catch
            {
                onWebMessage(e.WebMessageAsJson);
            }
        };
    }

    private static string? TryGetHeader(
        CoreWebView2HttpRequestHeaders headers,
        string name)
    {
        try
        {
            return headers.GetHeader(name);
        }
        catch
        {
            return null;
        }
    }
}
