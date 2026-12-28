using System.IO;
using System.Text.Json;

namespace GenesysWpf.Services;

public sealed class GenesysOptions
{
    public string Region { get; init; } = "mypurecloud.ie";

    /// <summary>
    /// LocalSecure uses crm=framework-local-secure and serves Assets/framework.js
    /// through WebView2 request interception. Private uses the integration name
    /// configured in Genesys Cloud after framework.js has been uploaded there.
    /// </summary>
    public string DeploymentMode { get; init; } = "LocalSecure";

    public string PrivateIntegrationName { get; init; } = string.Empty;

    public static GenesysOptions Load()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (!File.Exists(path))
        {
            return new GenesysOptions();
        }

        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<GenesysOptions>(json,
                   new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
               ?? new GenesysOptions();
    }
}
