using System.Text.Json.Nodes;
using GenesysWpf.Models;
using GenesysWpf.Services.Framework;

namespace GenesysWpf.Services.PlatformApi;

public sealed record CreateCallbackRequest(
    string QueueId,
    string CallbackNumber,
    string? CallbackUserName,
    string? ScheduledTime,
    string? ScriptId,
    string? CallerId,
    string? CallerIdName);

public interface ICallbackScriptApiService
{
    Task CreateCallbackAsync(CreateCallbackRequest request);
    Task<IReadOnlyList<ApiListItem>> LoadScriptsAsync();
}

public sealed class CallbackScriptApiService : ICallbackScriptApiService
{
    private readonly IPlatformApiExecutor _api;

    public CallbackScriptApiService(IPlatformApiExecutor api)
    {
        _api = api;
    }

    public async Task CreateCallbackAsync(CreateCallbackRequest request)
    {
        await _api.ExecuteAsync(
            "POST",
            "/api/v2/conversations/callbacks",
            BuildCallbackBody(request));
    }

    public async Task<IReadOnlyList<ApiListItem>> LoadScriptsAsync()
    {
        var response = await _api.ExecuteAsync("GET", "/api/v2/scripts?pageSize=100");
        return JsonNodeReader.ReadEntities(response?.Json)
            .Select(ToScriptItem)
            .Where(item => !string.IsNullOrWhiteSpace(item.Id))
            .ToList();
    }

    private static Dictionary<string, object?> BuildCallbackBody(
        CreateCallbackRequest request)
    {
        var body = new Dictionary<string, object?>
        {
            ["queueId"] = request.QueueId,
            ["callbackNumbers"] = new[] { request.CallbackNumber }
        };

        return body
            .AddIfNotEmpty("callbackUserName", request.CallbackUserName)
            .AddIfNotEmpty("callbackScheduledTime", request.ScheduledTime)
            .AddIfNotEmpty("scriptId", request.ScriptId)
            .AddIfNotEmpty("callerId", request.CallerId)
            .AddIfNotEmpty("callerIdName", request.CallerIdName);
    }

    private static ApiListItem ToScriptItem(JsonObject script) =>
        new(
            JsonNodeReader.GetString(script, "id") ?? string.Empty,
            $"{JsonNodeReader.GetString(script, "name") ?? "(unnamed)"} | " +
            $"{JsonNodeReader.GetString(script, "id") ?? "-"}");
}
