using System.Text.Json;
using GenesysWpf.ViewModels;
using GenesysWpf.ViewModels.Actions;

namespace GenesysWpf.Services.Framework;

/// <summary>
/// Routes Embeddable Framework messages to the ViewModel that owns the
/// affected state. Token payloads are redacted from the event log.
/// </summary>
public sealed class FrameworkEventProcessor
{
    private readonly DiagnosticsViewModel _diagnostics;
    private readonly AuthTokenService _authToken;
    private readonly DialInteractionViewModel _dial;
    private readonly AssociationViewModel _association;
    private readonly WorkitemSubscriptionViewModel _workitem;

    public FrameworkEventProcessor(
        IFrameworkBridge bridge,
        DiagnosticsViewModel diagnostics,
        AuthTokenService authToken,
        DialInteractionViewModel dial,
        AssociationViewModel association,
        WorkitemSubscriptionViewModel workitem)
    {
        _diagnostics = diagnostics;
        _authToken = authToken;
        _dial = dial;
        _association = association;
        _workitem = workitem;
        bridge.MessageReceived += HandleMessage;
    }

    private void HandleMessage(string message)
    {
        try
        {
            using var document = JsonDocument.Parse(message);
            var root = document.RootElement;
            var type = GetString(root, "type") ?? "unknown";
            var requestId = GetString(root, "requestId");

            if (type == "authTokenResult")
            {
                HandleAuthTokenResult(root, requestId);
                return;
            }

            _diagnostics.AppendLog($"Framework event: {message}");
            if (root.TryGetProperty("data", out var data))
            {
                HandleDataEvent(type, data);
            }
        }
        catch (JsonException)
        {
            _diagnostics.AppendLog($"Framework event: {message}");
        }
    }

    private void HandleAuthTokenResult(JsonElement root, string? requestId)
    {
        var token = root.TryGetProperty("data", out var authData)
            ? GetString(authData, "token")
            : null;
        _authToken.AcceptToken(token);
        _diagnostics.AppendLog(
            $"Framework event [{requestId}]: User.getAuthToken callback received (token redacted).");
    }

    private void HandleDataEvent(string type, JsonElement data)
    {
        switch (type)
        {
            case "frameworkReady":
                _diagnostics.SetStatus(
                    "Embeddable Framework ready; WPF controls are active.");
                break;
            case "actionResult":
                HandleActionResult(data);
                break;
            case "actionError":
                _diagnostics.SetResult(PrettyJson(data));
                break;
            case "subscriptionEvent":
                CaptureSubscriptionIds(data);
                break;
            case "screenPop":
                CaptureInteractionId(data);
                break;
            case "contactSearch":
                _association.PendingContactSearch =
                    GetString(data, "searchString") ?? string.Empty;
                break;
        }
    }

    private void HandleActionResult(JsonElement data)
    {
        _diagnostics.SetResult(data.TryGetProperty("result", out var result)
            ? PrettyJson(result)
            : data.GetRawText());
    }

    private void CaptureSubscriptionIds(JsonElement data)
    {
        var subscriptionType = GetString(data, "subscriptionType");
        var category = GetString(data, "category");
        if (!data.TryGetProperty("data", out var payload))
        {
            return;
        }

        if (IsWorkitemEvent(subscriptionType, category))
        {
            CaptureWorkitemId(payload);
        }

        if (IsInteractionEvent(subscriptionType, category))
        {
            CaptureInteractionId(payload);
        }
    }

    private static bool IsWorkitemEvent(string? subscriptionType, string? category) =>
        subscriptionType == "Workitem" ||
        category?.Contains("workitem", StringComparison.OrdinalIgnoreCase) == true;

    private static bool IsInteractionEvent(string? subscriptionType, string? category) =>
        subscriptionType == "Interaction" ||
        category?.Contains("interaction", StringComparison.OrdinalIgnoreCase) == true;

    private void CaptureWorkitemId(JsonElement payload)
    {
        var workitemId = FindId(payload, "workitemId", "id");
        if (!string.IsNullOrWhiteSpace(workitemId))
        {
            _workitem.WorkitemId = workitemId;
        }
    }

    private void CaptureInteractionId(JsonElement data)
    {
        var interactionId = FindInteractionId(data);
        if (string.IsNullOrWhiteSpace(interactionId))
        {
            return;
        }

        _dial.InteractionId = interactionId;
        _association.CaptureInteractionId(interactionId);
    }

    private static string? FindInteractionId(JsonElement data)
    {
        var interactionId = FindId(data, "interactionId", "conversationId", "id");
        if (!string.IsNullOrWhiteSpace(interactionId) ||
            !data.TryGetProperty("interaction", out var interaction))
        {
            return interactionId;
        }

        return interaction.ValueKind == JsonValueKind.String
            ? interaction.GetString()
            : FindId(interaction, "interactionId", "conversationId", "id");
    }

    private static string? FindId(JsonElement element, params string[] propertyNames)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        foreach (var propertyName in propertyNames)
        {
            var value = GetString(element, propertyName);
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        foreach (var property in element.EnumerateObject())
        {
            if (property.Value.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            var nested = FindId(property.Value, propertyNames);
            if (!string.IsNullOrWhiteSpace(nested))
            {
                return nested;
            }
        }

        return null;
    }

    private static string? GetString(JsonElement element, string propertyName) =>
        element.ValueKind == JsonValueKind.Object &&
        element.TryGetProperty(propertyName, out var property) &&
        property.ValueKind == JsonValueKind.String
            ? property.GetString()
            : null;

    private static string PrettyJson(JsonElement element) =>
        JsonSerializer.Serialize(
            element,
            new JsonSerializerOptions { WriteIndented = true });
}
