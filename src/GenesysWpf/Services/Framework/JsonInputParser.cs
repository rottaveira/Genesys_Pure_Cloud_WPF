using System.Text.Json;
using System.Text.Json.Nodes;

namespace GenesysWpf.Services.Framework;

public interface IJsonInputParser
{
    bool TryParse(string text, string fieldName, out JsonNode? node, out string? error);
    bool TryParseObject(string text, string fieldName, out JsonNode? node, out string? error);
}

public sealed class JsonInputParser : IJsonInputParser
{
    public bool TryParse(string text, string fieldName, out JsonNode? node, out string? error)
    {
        try
        {
            node = JsonNode.Parse(string.IsNullOrWhiteSpace(text) ? "{}" : text);
            error = null;
            return true;
        }
        catch (JsonException ex)
        {
            node = null;
            error = $"Invalid JSON in {fieldName}: {ex.Message}";
            return false;
        }
    }

    public bool TryParseObject(
        string text,
        string fieldName,
        out JsonNode? node,
        out string? error)
    {
        if (!TryParse(text, fieldName, out node, out error))
        {
            return false;
        }

        if (node is JsonObject)
        {
            return true;
        }

        node = null;
        error = $"{fieldName} must be a JSON object, for example {{\"PT_SearchValue\":\"1234\"}}.";
        return false;
    }
}
