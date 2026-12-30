namespace GenesysWpf.Models;

public sealed record ApiSessionInfo(
    string? UserId,
    string UserStatus,
    string StationStatus);

public sealed record ConversationParticipants(
    IReadOnlyList<ApiListItem> Items,
    ApiListItem? SelectedItem);
