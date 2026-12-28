using System.IO;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace GenesysWpf.Services;

public static class WebView2Configurator
{
    // Genesys framework-local-secure expects the parent page to be served from
    // localhost. Mapping the Assets folder to that host gives the WPF app the
    // same parent origin as the browser example without running a web server.
    public const string VirtualHost = "localhost";

    public static void Configure(
        WebView2 webView,
        CoreWebView2Environment environment,
        Action<string> log,
        Func<CoreWebView2NewWindowRequestedEventArgs, Task> openPopupAsync,
        Action<string>? onWebMessage = null)
    {
        var core = webView.CoreWebView2
            ?? throw new InvalidOperationException("WebView2 is not initialized.");

        core.Settings.IsWebMessageEnabled = true;
        core.Settings.AreDefaultContextMenusEnabled = true;
        core.Settings.IsStatusBarEnabled = false;

        var assetsFolder = Path.Combine(AppContext.BaseDirectory, "Assets");
        core.SetVirtualHostNameToFolderMapping(
            VirtualHost,
            assetsFolder,
            CoreWebView2HostResourceAccessKind.Allow);

        // In framework-local-secure mode Genesys requests
        // https://localhost/framework.js. Intercepting that request lets the WPF
        // app serve the local file without Node.js, mkcert, or a loopback server.
        core.AddWebResourceRequestedFilter(
            "https://localhost/framework.js*",
            CoreWebView2WebResourceContext.All,
            CoreWebView2WebResourceRequestSourceKinds.All);

        core.WebResourceRequested += (_, e) =>
        {
            if (!e.Request.Uri.StartsWith(
                    "https://localhost/framework.js",
                    StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var frameworkPath = Path.Combine(assetsFolder, "framework.js");
            var bytes = File.ReadAllBytes(frameworkPath);
            var origin = TryGetHeader(e.Request.Headers, "Origin")
                         ?? "https://apps.mypurecloud.ie";

            var headers = string.Join("\r\n", new[]
            {
                "Content-Type: application/javascript; charset=utf-8",
                $"Access-Control-Allow-Origin: {origin}",
                "Access-Control-Allow-Methods: GET, HEAD, OPTIONS",
                "Access-Control-Allow-Headers: Content-Type, Authorization",
                "Access-Control-Allow-Private-Network: true",
                "Cache-Control: no-store",
                "Vary: Origin"
            });

            e.Response = environment.CreateWebResourceResponse(
                new MemoryStream(bytes),
                200,
                "OK",
                headers);

            log($"Served local framework.js for {origin}.");
        };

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

        core.ProcessFailed += (_, e) =>
            log($"WebView2 process failed: {e.ProcessFailedKind} - {e.Reason}");

        core.FrameNavigationStarting += (_, e) =>
            log($"Frame navigation starting: {e.Uri}");

        core.FrameNavigationCompleted += (_, e) =>
            log($"Frame navigation completed: success={e.IsSuccess}, status={e.WebErrorStatus}.");

        core.WebResourceResponseReceived += (_, e) =>
        {
            var isGenesysError =
                e.Response.StatusCode >= 400
                && (e.Request.Uri.Contains("mypurecloud.", StringComparison.OrdinalIgnoreCase)
                    || e.Request.Uri.Contains("pure.cloud", StringComparison.OrdinalIgnoreCase));

            if (isGenesysError
                || e.Request.Uri.Contains("framework.js", StringComparison.OrdinalIgnoreCase)
                || e.Request.Uri.Contains("/crm/index.html", StringComparison.OrdinalIgnoreCase)
                || e.Request.Uri.Contains("/crm/authWindow.html", StringComparison.OrdinalIgnoreCase))
            {
                // Log only scheme/host/path: query strings can contain OAuth
                // codes/state and must not end up in the event log.
                var safeUri = Uri.TryCreate(e.Request.Uri, UriKind.Absolute, out var uri)
                    ? uri.GetLeftPart(UriPartial.Path)
                    : e.Request.Uri;
                log($"Response {e.Response.StatusCode} {e.Request.Method} {safeUri}");
            }
        };

        if (onWebMessage is not null)
        {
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
