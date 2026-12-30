using System.Collections.ObjectModel;
using GenesysWpf.Infrastructure;
using GenesysWpf.Models;
using GenesysWpf.Services.Platform;
using GenesysWpf.Services.PlatformApi;

namespace GenesysWpf.ViewModels.PlatformApi;

/// <summary>
/// Callback creation form and script selection.
/// </summary>
public sealed class ApiCallbackScriptsViewModel : ObservableObject
{
    private readonly ICallbackScriptApiService _api;
    private readonly IValidationReporter _validation;

    private string _queueId = string.Empty;
    private string _callbackNumber = string.Empty;
    private string _callbackUserName = string.Empty;
    private string _scheduledTime = string.Empty;
    private string _scriptId = string.Empty;
    private string _callerId = string.Empty;
    private string _callerIdName = string.Empty;
    private ApiListItem? _selectedScript;

    public ApiCallbackScriptsViewModel(
        ICallbackScriptApiService api,
        IValidationReporter validation)
    {
        _api = api;
        _validation = validation;
        CreateCallbackCommand = new AsyncRelayCommand(CreateCallbackAsync);
        LoadScriptsCommand = new AsyncRelayCommand(LoadScriptsAsync);
    }

    public AsyncRelayCommand CreateCallbackCommand { get; }
    public AsyncRelayCommand LoadScriptsCommand { get; }

    public ObservableCollection<ApiListItem> Scripts { get; } = [];

    public string QueueId { get => _queueId; set => SetProperty(ref _queueId, value); }
    public string CallbackNumber
    {
        get => _callbackNumber;
        set => SetProperty(ref _callbackNumber, value);
    }
    public string CallbackUserName
    {
        get => _callbackUserName;
        set => SetProperty(ref _callbackUserName, value);
    }
    public string ScheduledTime
    {
        get => _scheduledTime;
        set => SetProperty(ref _scheduledTime, value);
    }
    public string ScriptId { get => _scriptId; set => SetProperty(ref _scriptId, value); }
    public string CallerId { get => _callerId; set => SetProperty(ref _callerId, value); }
    public string CallerIdName
    {
        get => _callerIdName;
        set => SetProperty(ref _callerIdName, value);
    }
    public ApiListItem? SelectedScript
    {
        get => _selectedScript;
        set
        {
            if (SetProperty(ref _selectedScript, value) && value is not null)
            {
                ScriptId = value.Id;
            }
        }
    }

    private async Task CreateCallbackAsync()
    {
        var queueId = QueueId.Trim();
        var number = CallbackNumber.Trim();
        if (string.IsNullOrWhiteSpace(queueId) || string.IsNullOrWhiteSpace(number))
        {
            _validation.Show("Enter callback queue ID and callback number.");
            return;
        }

        await _api.CreateCallbackAsync(new CreateCallbackRequest(
            queueId,
            number,
            CallbackUserName,
            ScheduledTime,
            ScriptId,
            CallerId,
            CallerIdName));
    }

    private async Task LoadScriptsAsync()
    {
        var scripts = await _api.LoadScriptsAsync();
        Scripts.Clear();
        foreach (var script in scripts)
        {
            Scripts.Add(script);
        }
    }
}
