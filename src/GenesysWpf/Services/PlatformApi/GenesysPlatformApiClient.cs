using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using GenesysWpf.Models;
using GenesysWpf.ViewModels;

namespace GenesysWpf.Services.PlatformApi;

public interface IGenesysPlatformApiClient
{
    Task<PlatformApiResponse> SendAsync(
        string method,
        string path,
        object? body = null,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Low-level Genesys Cloud Platform API transport. Authentication comes from
/// the signed-in agent token supplied by User.getAuthToken, so calls run in
/// the agent's user context. The token is never logged.
/// </summary>
public sealed class GenesysPlatformApiClient : IGenesysPlatformApiClient
{
    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(30)
    };

    private readonly Func<Task<string?>> _tokenProvider;
    private readonly Func<string> _regionProvider;
    private readonly DiagnosticsViewModel _diagnostics;

    public GenesysPlatformApiClient(
        Func<Task<string?>> tokenProvider,
        Func<string> regionProvider,
        DiagnosticsViewModel diagnostics)
    {
        _tokenProvider = tokenProvider;
        _regionProvider = regionProvider;
        _diagnostics = diagnostics;
    }

    public async Task<PlatformApiResponse> SendAsync(
        string method,
        string path,
        object? body = null,
        CancellationToken cancellationToken = default)
    {
        ValidateRelativePath(path);
        var token = await GetRequiredTokenAsync();
        using var request = BuildRequest(method, path, body, token);

        _diagnostics.AppendLog($"Platform API -> {method} {path}");
        using var response = await HttpClient.SendAsync(request, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
        _diagnostics.AppendLog(
            $"Platform API <- {(int)response.StatusCode} {response.ReasonPhrase} {path}");

        return new PlatformApiResponse(
            (int)response.StatusCode,
            responseBody,
            TryParseJson(responseBody),
            response.IsSuccessStatusCode);
    }

    private static void ValidateRelativePath(string path)
    {
        if (!path.StartsWith("/", StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "Platform API path must be relative and start with '/', for example /api/v2/users/me.",
                nameof(path));
        }
    }

    private async Task<string> GetRequiredTokenAsync()
    {
        var token = await _tokenProvider();
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new InvalidOperationException(
                "No Genesys auth token is available. Sign in to the embedded softphone first.");
        }

        return token;
    }

    private HttpRequestMessage BuildRequest(
        string method,
        string path,
        object? body,
        string token)
    {
        var request = new HttpRequestMessage(
            new HttpMethod(method.ToUpperInvariant()),
            $"https://api.{_regionProvider()}{path}");

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.UserAgent.ParseAdd("GenesysWpf-POC/1.0");

        if (body is not null)
        {
            request.Content = new StringContent(
                SerializeBody(body),
                Encoding.UTF8,
                "application/json");
        }

        return request;
    }

    private static string SerializeBody(object body) =>
        body is JsonNode node
            ? node.ToJsonString()
            : JsonSerializer.Serialize(body);

    private static JsonNode? TryParseJson(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        try
        {
            return JsonNode.Parse(body);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
