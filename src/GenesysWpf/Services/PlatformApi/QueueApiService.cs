using System.Text.Json.Nodes;
using GenesysWpf.Models;

namespace GenesysWpf.Services.PlatformApi;

public interface IQueueApiService
{
    Task<IReadOnlyList<ApiListItem>> LoadMyQueuesAsync();
    Task SetJoinedAsync(string userId, string queueId, bool joined);
}

public sealed class QueueApiService : IQueueApiService
{
    private readonly IPlatformApiExecutor _api;

    public QueueApiService(IPlatformApiExecutor api)
    {
        _api = api;
    }

    public async Task<IReadOnlyList<ApiListItem>> LoadMyQueuesAsync()
    {
        var response = await _api.ExecuteAsync(
            "GET",
            "/api/v2/routing/queues/me?pageSize=100");
        return JsonNodeReader.ReadEntities(response?.Json)
            .Select(ToQueueItem)
            .Where(item => !string.IsNullOrWhiteSpace(item.Id))
            .ToList();
    }

    public async Task SetJoinedAsync(string userId, string queueId, bool joined)
    {
        await _api.ExecuteAsync(
            "PATCH",
            $"/api/v2/users/{Uri.EscapeDataString(userId)}/queues/{Uri.EscapeDataString(queueId)}",
            new Dictionary<string, object?> { ["joined"] = joined });
    }

    private static ApiListItem ToQueueItem(JsonObject queue)
    {
        var joined = JsonNodeReader.GetBool(queue, "joined");
        return new ApiListItem(
            JsonNodeReader.GetString(queue, "id") ?? string.Empty,
            $"{JsonNodeReader.GetString(queue, "name") ?? "(unnamed)"} | joined: {(joined?.ToString() ?? "?")}",
            joined);
    }
}
