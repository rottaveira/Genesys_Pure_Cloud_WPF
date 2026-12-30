namespace GenesysWpf.Services.Framework;

public static class FrameworkPayload
{
    public static Dictionary<string, object?> Create() => new();

    public static Dictionary<string, object?> AddIfNotEmpty(
        this Dictionary<string, object?> data,
        string key,
        string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            data[key] = value.Trim();
        }

        return data;
    }
}
