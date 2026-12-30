using System.Text.Json.Nodes;

namespace GenesysWpf.Services.PlatformApi;

public static class JsonNodeReader
{
    public static IEnumerable<JsonObject> ReadEntities(JsonNode? node) =>
        node switch
        {
            JsonArray array => array.OfType<JsonObject>(),
            JsonObject obj when obj["entities"] is JsonArray entities =>
                entities.OfType<JsonObject>(),
            JsonObject obj => [obj],
            _ => []
        };

    public static string? GetString(JsonObject obj, string propertyName) =>
        obj.TryGetPropertyValue(propertyName, out var value)
            ? AsString(value)
            : null;

    public static bool? GetBool(JsonObject obj, string propertyName) =>
        obj.TryGetPropertyValue(propertyName, out var value) &&
        value is JsonValue jsonValue &&
        jsonValue.TryGetValue<bool>(out var flag)
            ? flag
            : null;

    public static string? GetNestedString(JsonObject obj, params string[] path)
    {
        JsonNode? current = obj;
        foreach (var segment in path)
        {
            if (current is not JsonObject currentObject ||
                !currentObject.TryGetPropertyValue(segment, out current))
            {
                return null;
            }
        }

        return AsString(current);
    }

    private static string? AsString(JsonNode? node) =>
        node is JsonValue jsonValue && jsonValue.TryGetValue<string>(out var text)
            ? text
            : null;
}
