using System.Text.Json.Nodes;
using GenesysWpf.Models;

namespace GenesysWpf.Services.PlatformApi;

public interface IConversationApiService
{
    Task<ConversationParticipants?> LoadParticipantsAsync(
        string conversationId,
        string? currentUserId);
    Task<IReadOnlyList<ApiListItem>> LoadWrapupCodesAsync(
        string conversationId,
        string participantId);
    Task ApplyWrapupAsync(
        string conversationId,
        string participantId,
        string code,
        string notes);
    Task GetWrapupAsync(string conversationId, string participantId);
    Task SendDtmfAsync(string conversationId, string participantId, string digits);
    Task SetRecordingStateAsync(string conversationId, string recordingState);
    Task UpdateParticipantAttributesAsync(
        string conversationId,
        string participantId,
        JsonNode attributes);
}

public sealed class ConversationApiService : IConversationApiService
{
    private readonly IPlatformApiExecutor _api;

    public ConversationApiService(IPlatformApiExecutor api)
    {
        _api = api;
    }

    public async Task<ConversationParticipants?> LoadParticipantsAsync(
        string conversationId,
        string? currentUserId)
    {
        var response = await _api.ExecuteAsync(
            "GET",
            $"/api/v2/conversations/{Escape(conversationId)}");
        if (response?.Json is not JsonObject conversation ||
            conversation["participants"] is not JsonArray participants)
        {
            return null;
        }

        var participantObjects = participants.OfType<JsonObject>().ToList();
        var items = participantObjects
            .Select(ToParticipantItem)
            .Where(item => !string.IsNullOrWhiteSpace(item.Id))
            .ToList();
        var selected = SelectCurrentParticipant(participantObjects, items, currentUserId);
        return new ConversationParticipants(items, selected);
    }

    public async Task<IReadOnlyList<ApiListItem>> LoadWrapupCodesAsync(
        string conversationId,
        string participantId)
    {
        var response = await _api.ExecuteAsync(
            "GET",
            ParticipantPath(conversationId, participantId, "wrapupcodes"));
        return JsonNodeReader.ReadEntities(response?.Json)
            .Select(ToWrapupCodeItem)
            .Where(item => !string.IsNullOrWhiteSpace(item.Id))
            .ToList();
    }

    public async Task ApplyWrapupAsync(
        string conversationId,
        string participantId,
        string code,
        string notes)
    {
        await _api.ExecuteAsync(
            "PATCH",
            ParticipantPath(conversationId, participantId),
            new Dictionary<string, object?>
            {
                ["wrapup"] = new Dictionary<string, object?>
                {
                    ["code"] = code,
                    ["notes"] = notes,
                    ["provisional"] = false
                }
            });
    }

    public async Task GetWrapupAsync(string conversationId, string participantId)
    {
        await _api.ExecuteAsync(
            "GET",
            ParticipantPath(conversationId, participantId, "wrapup"));
    }

    public async Task SendDtmfAsync(
        string conversationId,
        string participantId,
        string digits)
    {
        await _api.ExecuteAsync(
            "POST",
            ParticipantPath(conversationId, participantId, "digits"),
            new Dictionary<string, object?> { ["digits"] = digits });
    }

    public async Task SetRecordingStateAsync(
        string conversationId,
        string recordingState)
    {
        await _api.ExecuteAsync(
            "PATCH",
            $"/api/v2/conversations/calls/{Escape(conversationId)}",
            new Dictionary<string, object?> { ["recordingState"] = recordingState });
    }

    public async Task UpdateParticipantAttributesAsync(
        string conversationId,
        string participantId,
        JsonNode attributes)
    {
        await _api.ExecuteAsync(
            "PATCH",
            ParticipantPath(conversationId, participantId, "attributes"),
            new Dictionary<string, object?> { ["attributes"] = attributes });
    }

    private static ApiListItem? SelectCurrentParticipant(
        IReadOnlyList<JsonObject> participants,
        IReadOnlyList<ApiListItem> items,
        string? currentUserId)
    {
        var mine = participants.FirstOrDefault(participant =>
            JsonNodeReader.GetString(participant, "userId") == currentUserId ||
            JsonNodeReader.GetString(participant, "purpose") is "agent" or "user");
        return mine is null
            ? items.FirstOrDefault()
            : items.FirstOrDefault(item => item.Id == JsonNodeReader.GetString(mine, "id"));
    }

    private static ApiListItem ToParticipantItem(JsonObject participant) =>
        new(
            JsonNodeReader.GetString(participant, "id") ?? string.Empty,
            $"{JsonNodeReader.GetString(participant, "purpose") ?? "-"} | " +
            $"{JsonNodeReader.GetString(participant, "name") ?? "-"} | " +
            $"{JsonNodeReader.GetString(participant, "state") ?? "-"}");

    private static ApiListItem ToWrapupCodeItem(JsonObject code) =>
        new(
            JsonNodeReader.GetString(code, "id") ??
            JsonNodeReader.GetString(code, "name") ??
            string.Empty,
            JsonNodeReader.GetString(code, "name") ??
            JsonNodeReader.GetString(code, "id") ??
            "(unnamed)");

    private static string ParticipantPath(
        string conversationId,
        string participantId,
        string? suffix = null) =>
        $"/api/v2/conversations/{Escape(conversationId)}/participants/{Escape(participantId)}" +
        (suffix is null ? string.Empty : $"/{suffix}");

    private static string Escape(string value) => Uri.EscapeDataString(value);
}
