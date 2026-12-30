using System.IO;
using System.Text.Json;

namespace GenesysWpf.Services.WebView;

public sealed class GenesysOptions
{
    public string Region { get; init; } = "mypurecloud.ie";

    /// <summary>
    /// LocalSecure uses crm=framework-local-secure and serves Assets/framework.js
    /// through WebView2. Private uses the integration name configured in
    /// Genesys Cloud after framework.js has been uploaded there.
    /// </summary>
    public string DeploymentMode { get; init; } = "LocalSecure";

    public string PrivateIntegrationName { get; init; } = string.Empty;

    /// <summary>
    /// OAuth client ID injected into framework.js at runtime. Keep the real
    /// value only in the ignored appsettings.local.json file (or in the
    /// GENESYS_CLIENT_ID environment variable), never in a committed file.
    /// </summary>
    public string ClientId { get; init; } = string.Empty;
}

public static class GenesysOptionsLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static GenesysOptions Load()
    {
        var options = LoadFile("appsettings.json") ?? new GenesysOptions();
        var local = LoadFile("appsettings.local.json");

        return new GenesysOptions
        {
            Region = Pick(local?.Region, options.Region),
            DeploymentMode = Pick(local?.DeploymentMode, options.DeploymentMode),
            PrivateIntegrationName = Pick(
                local?.PrivateIntegrationName,
                options.PrivateIntegrationName),
            ClientId = Pick(
                Environment.GetEnvironmentVariable("GENESYS_CLIENT_ID"),
                Pick(local?.ClientId, options.ClientId))
        };
    }

    private static GenesysOptions? LoadFile(string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, fileName);
        if (!File.Exists(path))
        {
            return null;
        }

        return JsonSerializer.Deserialize<GenesysOptions>(
            File.ReadAllText(path),
            JsonOptions);
    }

    private static string Pick(string? preferred, string fallback) =>
        string.IsNullOrWhiteSpace(preferred) ? fallback : preferred;
}
