using GenesysWpf.Infrastructure;
using GenesysWpf.Services.Framework;
using GenesysWpf.Services.Platform;
using GenesysWpf.Services.PlatformApi;

namespace GenesysWpf.ViewModels.PlatformApi;

/// <summary>
/// Raw Platform API explorer for endpoints without a dedicated control.
/// </summary>
public sealed class RawPlatformApiViewModel : ObservableObject
{
    private readonly IPlatformApiExecutor _api;
    private readonly IJsonInputParser _json;
    private readonly IValidationReporter _validation;
    private string _method = "GET";
    private string _path = "/api/v2/users/me";
    private string _bodyJson = string.Empty;

    public RawPlatformApiViewModel(
        IPlatformApiExecutor api,
        IJsonInputParser json,
        IValidationReporter validation)
    {
        _api = api;
        _json = json;
        _validation = validation;
        SendCommand = new AsyncRelayCommand(SendAsync);
    }

    public IReadOnlyList<string> Methods { get; } =
        ["GET", "POST", "PATCH", "PUT", "DELETE"];

    public AsyncRelayCommand SendCommand { get; }

    public string Method { get => _method; set => SetProperty(ref _method, value); }
    public string Path { get => _path; set => SetProperty(ref _path, value); }
    public string BodyJson { get => _bodyJson; set => SetProperty(ref _bodyJson, value); }

    private async Task SendAsync()
    {
        object? body = null;
        if (!string.IsNullOrWhiteSpace(BodyJson))
        {
            if (!_json.TryParse(
                    BodyJson,
                    "raw Platform API body",
                    out var parsed,
                    out var error))
            {
                _validation.Show(error ?? "Invalid raw Platform API body JSON.");
                return;
            }

            body = parsed;
        }

        await _api.ExecuteAsync(Method, Path.Trim(), body);
    }
}
