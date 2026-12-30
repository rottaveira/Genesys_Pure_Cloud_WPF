using System.Text.Json;
using GenesysWpf.Models;
using GenesysWpf.Services.Platform;
using GenesysWpf.ViewModels;

namespace GenesysWpf.Services.PlatformApi;

public interface IPlatformApiExecutor
{
    Task<PlatformApiResponse?> ExecuteAsync(
        string method,
        string path,
        object? body = null,
        bool showResult = true);
}

/// <summary>
/// Presentation boundary for Platform API calls: formats the result pane,
/// logs failures and converts transport exceptions into a dialog.
/// </summary>
public sealed class PlatformApiExecutor : IPlatformApiExecutor
{
    private readonly IGenesysPlatformApiClient _client;
    private readonly DiagnosticsViewModel _diagnostics;
    private readonly IDialogService _dialogs;

    public PlatformApiExecutor(
        IGenesysPlatformApiClient client,
        DiagnosticsViewModel diagnostics,
        IDialogService dialogs)
    {
        _client = client;
        _diagnostics = diagnostics;
        _dialogs = dialogs;
    }

    public async Task<PlatformApiResponse?> ExecuteAsync(
        string method,
        string path,
        object? body = null,
        bool showResult = true)
    {
        try
        {
            var response = await _client.SendAsync(method, path, body);
            if (showResult)
            {
                _diagnostics.SetResult(FormatResult(method, path, response));
            }

            if (!response.IsSuccess)
            {
                _diagnostics.AppendLog($"Platform API error {response.StatusCode}: {path}");
            }

            return response;
        }
        catch (Exception ex)
        {
            _diagnostics.AppendLog($"Platform API failed: {ex}");
            _diagnostics.SetResult(ex.ToString());
            _dialogs.ShowWarning(ex.Message, "Genesys Platform API");
            return null;
        }
    }

    private static string FormatResult(
        string method,
        string path,
        PlatformApiResponse response) =>
        $"HTTP {response.StatusCode} {method} {path}{Environment.NewLine}{Environment.NewLine}" +
        (response.Json is null
            ? response.Body
            : response.Json.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
}
