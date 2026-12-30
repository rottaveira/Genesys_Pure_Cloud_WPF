using System.Text.Json.Nodes;

namespace GenesysWpf.Models;

public sealed record PlatformApiResponse(
    int StatusCode,
    string Body,
    JsonNode? Json,
    bool IsSuccess);
