using GenesysWpf.Infrastructure;
using GenesysWpf.Models;
using GenesysWpf.Services.Framework;
using GenesysWpf.Services.Platform;

namespace GenesysWpf.ViewModels.Actions;

/// <summary>
/// Advanced raw Embeddable Framework command sender.
/// </summary>
public sealed class RawBridgeViewModel : ObservableObject
{
    private readonly IFrameworkBridge _bridge;
    private readonly IJsonInputParser _json;
    private readonly IValidationReporter _validation;
    private RawFrameworkMethod _selectedMethod;
    private string _dataJson =
        "{\"type\":\"call\",\"number\":\"3172222222\",\"autoPlace\":false}";

    public RawBridgeViewModel(
        IFrameworkBridge bridge,
        IJsonInputParser json,
        IValidationReporter validation)
    {
        _bridge = bridge;
        _json = json;
        _validation = validation;
        _selectedMethod = Methods[2];
        SendCommand = new RelayCommand(Send);
    }

    public IReadOnlyList<RawFrameworkMethod> Methods { get; } =
    [
        new("addAssociation", "addAssociation"),
        new("addTransferContext", "addTransferContext"),
        new("clickToDial", "clickToDial"),
        new("subscribe", "subscribe"),
        new("Interaction.addCustomAttributes", "interactionAddCustomAttributes"),
        new("Interaction.updateState", "interactionUpdateState"),
        new("Interaction.Chat.getTranscript", "interactionChatGetTranscript"),
        new("Interaction.Message.getTranscript", "interactionMessageGetTranscript"),
        new("Workitem.updateState", "workitemUpdateState"),
        new("User.getAuthToken", "userGetAuthToken"),
        new("User.setView", "userSetView"),
        new("User.updateStatus", "userUpdateStatus"),
        new("User.Notification.notifyUser", "userNotificationNotifyUser"),
        new(
            "User.Notification.setAudioConfiguration",
            "userNotificationSetAudioConfiguration")
    ];

    public RelayCommand SendCommand { get; }

    public RawFrameworkMethod SelectedMethod
    {
        get => _selectedMethod;
        set => SetProperty(ref _selectedMethod, value);
    }

    public string DataJson
    {
        get => _dataJson;
        set => SetProperty(ref _dataJson, value);
    }

    private void Send()
    {
        if (!_json.TryParse(DataJson, "raw command data", out var data, out var error))
        {
            _validation.Show(error ?? "Invalid raw command data JSON.");
            return;
        }

        _bridge.Send(SelectedMethod.Value, data);
    }
}
