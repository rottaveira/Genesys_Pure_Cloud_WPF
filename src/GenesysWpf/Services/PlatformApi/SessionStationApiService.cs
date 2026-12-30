using System.Text.Json.Nodes;
using GenesysWpf.Models;

namespace GenesysWpf.Services.PlatformApi;

public interface ISessionStationApiService
{
    Task<ApiSessionInfo?> RefreshSessionAsync(bool showResult);
    Task<IReadOnlyList<ApiListItem>> LoadStationsAsync();
    Task AssociateStationAsync(string userId, string stationId);
    Task SetDefaultStationAsync(string userId, string stationId);
    Task DisassociateStationAsync(string userId);
}

public sealed class SessionStationApiService : ISessionStationApiService
{
    private readonly IPlatformApiExecutor _api;

    public SessionStationApiService(IPlatformApiExecutor api)
    {
        _api = api;
    }

    public async Task<ApiSessionInfo?> RefreshSessionAsync(bool showResult)
    {
        var response = await _api.ExecuteAsync(
            "GET",
            "/api/v2/users/me?expand=presence,routingStatus",
            showResult: showResult);
        if (response?.Json is not JsonObject user)
        {
            return null;
        }

        var userId = JsonNodeReader.GetString(user, "id");
        var userStatus = BuildUserStatus(user);
        var stationStatus = string.IsNullOrWhiteSpace(userId)
            ? "Station not loaded."
            : await LoadStationStatusAsync(userId);

        return new ApiSessionInfo(userId, userStatus, stationStatus);
    }

    public async Task<IReadOnlyList<ApiListItem>> LoadStationsAsync()
    {
        var response = await _api.ExecuteAsync("GET", "/api/v2/stations?pageSize=100");
        return JsonNodeReader.ReadEntities(response?.Json)
            .Select(ToStationItem)
            .Where(item => !string.IsNullOrWhiteSpace(item.Id))
            .ToList();
    }

    public Task AssociateStationAsync(string userId, string stationId) =>
        ChangeStationAsync(userId, "associatedstation", stationId);

    public Task SetDefaultStationAsync(string userId, string stationId) =>
        ChangeStationAsync(userId, "defaultstation", stationId);

    public async Task DisassociateStationAsync(string userId)
    {
        await _api.ExecuteAsync(
            "DELETE",
            $"/api/v2/users/{Uri.EscapeDataString(userId)}/station/associatedstation");
    }

    private async Task<string> LoadStationStatusAsync(string userId)
    {
        var response = await _api.ExecuteAsync(
            "GET",
            $"/api/v2/users/{Uri.EscapeDataString(userId)}/station",
            showResult: false);

        if (response is { IsSuccess: true, Json: JsonObject stationInfo })
        {
            return BuildStationStatus(stationInfo);
        }

        return response is null
            ? "Station not loaded."
            : $"Station lookup returned HTTP {response.StatusCode}; see the event log/result pane after a raw API request.";
    }

    private async Task ChangeStationAsync(string userId, string stationKind, string stationId)
    {
        await _api.ExecuteAsync(
            "PUT",
            $"/api/v2/users/{Uri.EscapeDataString(userId)}/station/{stationKind}/{Uri.EscapeDataString(stationId)}");
    }

    private static string BuildUserStatus(JsonObject user) =>
        $"{JsonNodeReader.GetString(user, "name")} | " +
        $"presence: {JsonNodeReader.GetNestedString(user, "presence", "presenceDefinition", "systemPresence") ?? "-"} | " +
        $"routing: {JsonNodeReader.GetNestedString(user, "routingStatus", "status") ?? "-"}";

    private static string BuildStationStatus(JsonObject stationInfo)
    {
        var associated = JsonNodeReader.GetNestedString(stationInfo, "associatedStation", "name")
            ?? JsonNodeReader.GetNestedString(stationInfo, "associatedStation", "id")
            ?? "none";
        var defaultStation = JsonNodeReader.GetNestedString(stationInfo, "defaultStation", "name")
            ?? JsonNodeReader.GetNestedString(stationInfo, "defaultStation", "id")
            ?? "none";
        return $"Associated: {associated} | Default: {defaultStation}";
    }

    private static ApiListItem ToStationItem(JsonObject station) =>
        new(
            JsonNodeReader.GetString(station, "id") ?? string.Empty,
            $"{JsonNodeReader.GetString(station, "name") ?? "(unnamed)"} | " +
            $"{JsonNodeReader.GetString(station, "type") ?? "-"} | " +
            $"{JsonNodeReader.GetString(station, "status") ?? "-"}");
}
