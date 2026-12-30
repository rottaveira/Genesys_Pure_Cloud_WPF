using GenesysWpf.Infrastructure;
using GenesysWpf.Services.Framework;
using GenesysWpf.Services.Platform;

namespace GenesysWpf.ViewModels.Actions;

/// <summary>
/// clickToDial plus Interaction.* Actions. Form state and command validation
/// live here; transport is delegated to the framework bridge.
/// </summary>
public sealed class DialInteractionViewModel : ObservableObject
{
    private readonly IFrameworkBridge _bridge;
    private readonly IJsonInputParser _json;
    private readonly IValidationReporter _validation;
    private readonly DiagnosticsViewModel _diagnostics;

    private string _dialType = "call";
    private string _destination = "3172222222";
    private string _queueId = string.Empty;
    private string _utilizationLabelId = string.Empty;
    private string _callerId = string.Empty;
    private string _callerIdName = string.Empty;
    private string _dialAttributesJson = "{\"PT_SearchValue\":\"WPF POC\"}";
    private bool _autoPlace = true;
    private string _interactionId = string.Empty;
    private string _transferTarget = string.Empty;
    private string _transferTargetType = "queueId";
    private string _secureSessionUserData = string.Empty;
    private bool _secureSessionDisconnect;
    private string _customAttributesJson = "{\"PT_SearchValue\":\"WPF POC\"}";

    public DialInteractionViewModel(
        IFrameworkBridge bridge,
        IJsonInputParser json,
        IValidationReporter validation,
        DiagnosticsViewModel diagnostics)
    {
        _bridge = bridge;
        _json = json;
        _validation = validation;
        _diagnostics = diagnostics;

        ClickToDialCommand = new RelayCommand(ClickToDial);
        InteractionStateCommand = new RelayCommand(parameter =>
            UpdateInteractionState(parameter as string));
        InteractionTransferCommand = new RelayCommand(parameter =>
            TransferInteraction(parameter as string));
        SecureSessionCommand = new RelayCommand(StartSecureSession);
        AddCustomAttributesCommand = new RelayCommand(AddCustomAttributes);
        ChatTranscriptCommand = new RelayCommand(() =>
            RequestTranscript("interactionChatGetTranscript"));
        MessageTranscriptCommand = new RelayCommand(() =>
            RequestTranscript("interactionMessageGetTranscript"));
    }

    public IReadOnlyList<string> DialTypes { get; } = ["call", "sms", "email"];
    public IReadOnlyList<string> TransferTargetTypes { get; } =
        ["userId", "queueId", "address"];

    public RelayCommand ClickToDialCommand { get; }
    public RelayCommand InteractionStateCommand { get; }
    public RelayCommand InteractionTransferCommand { get; }
    public RelayCommand SecureSessionCommand { get; }
    public RelayCommand AddCustomAttributesCommand { get; }
    public RelayCommand ChatTranscriptCommand { get; }
    public RelayCommand MessageTranscriptCommand { get; }

    public string DialType { get => _dialType; set => SetProperty(ref _dialType, value); }
    public string Destination { get => _destination; set => SetProperty(ref _destination, value); }
    public string QueueId { get => _queueId; set => SetProperty(ref _queueId, value); }
    public string UtilizationLabelId
    {
        get => _utilizationLabelId;
        set => SetProperty(ref _utilizationLabelId, value);
    }
    public string CallerId { get => _callerId; set => SetProperty(ref _callerId, value); }
    public string CallerIdName
    {
        get => _callerIdName;
        set => SetProperty(ref _callerIdName, value);
    }
    public string DialAttributesJson
    {
        get => _dialAttributesJson;
        set => SetProperty(ref _dialAttributesJson, value);
    }
    public bool AutoPlace { get => _autoPlace; set => SetProperty(ref _autoPlace, value); }
    public string InteractionId
    {
        get => _interactionId;
        set => SetProperty(ref _interactionId, value);
    }
    public string TransferTarget
    {
        get => _transferTarget;
        set => SetProperty(ref _transferTarget, value);
    }
    public string TransferTargetType
    {
        get => _transferTargetType;
        set => SetProperty(ref _transferTargetType, value);
    }
    public string SecureSessionUserData
    {
        get => _secureSessionUserData;
        set => SetProperty(ref _secureSessionUserData, value);
    }
    public bool SecureSessionDisconnect
    {
        get => _secureSessionDisconnect;
        set => SetProperty(ref _secureSessionDisconnect, value);
    }
    public string CustomAttributesJson
    {
        get => _customAttributesJson;
        set => SetProperty(ref _customAttributesJson, value);
    }

    private void ClickToDial()
    {
        if (!TryParseObject(DialAttributesJson, "clickToDial attributes", out var attributes))
        {
            return;
        }

        var destination = Destination.Trim();
        if (string.IsNullOrWhiteSpace(destination))
        {
            _validation.Show("Enter a phone number or email address for clickToDial.");
            return;
        }

        var data = new Dictionary<string, object?>
        {
            ["type"] = DialType,
            ["autoPlace"] = AutoPlace,
            ["attributes"] = attributes
        };

        // Genesys documents number and address as mutually exclusive.
        data[DialType == "email" ? "address" : "number"] = destination;
        data.AddIfNotEmpty("queueId", QueueId)
            .AddIfNotEmpty("callerId", CallerId)
            .AddIfNotEmpty("callerIdName", CallerIdName)
            .AddIfNotEmpty("utilizationLabelId", UtilizationLabelId);

        _bridge.Send("clickToDial", data);
    }

    private void UpdateInteractionState(string? action)
    {
        if (string.IsNullOrWhiteSpace(action) || !TryGetInteractionId(out var interactionId))
        {
            return;
        }

        _bridge.Send("interactionUpdateState", new Dictionary<string, object?>
        {
            ["action"] = action,
            ["id"] = interactionId
        });
    }

    private void TransferInteraction(string? action)
    {
        if (string.IsNullOrWhiteSpace(action) || !TryGetInteractionId(out var interactionId))
        {
            return;
        }

        var target = TransferTarget.Trim();
        if (string.IsNullOrWhiteSpace(target))
        {
            _validation.Show("Enter the transfer target ID, flow, or external address.");
            return;
        }

        _bridge.Send("interactionUpdateState", new Dictionary<string, object?>
        {
            ["action"] = action,
            ["id"] = interactionId,
            ["participantContext"] = new Dictionary<string, object?>
            {
                ["transferTarget"] = target,
                ["transferTargetType"] = TransferTargetType
            }
        });
    }

    private void StartSecureSession()
    {
        if (!TryGetInteractionId(out var interactionId))
        {
            return;
        }

        var userData = SecureSessionUserData.Trim();
        if (string.IsNullOrWhiteSpace(userData))
        {
            _validation.Show(
                "Enter secureSessionContext.userData. Do not put PCI or other secure data in this field.");
            return;
        }

        _bridge.Send("interactionUpdateState", new Dictionary<string, object?>
        {
            ["action"] = "secureSession",
            ["id"] = interactionId,
            ["secureSessionContext"] = new Dictionary<string, object?>
            {
                ["userData"] = userData,
                ["disconnect"] = SecureSessionDisconnect
            }
        });
    }

    private void AddCustomAttributes()
    {
        if (!TryGetInteractionId(out var interactionId) ||
            !TryParseObject(CustomAttributesJson, "custom attributes", out var attributes))
        {
            return;
        }

        _bridge.Send("interactionAddCustomAttributes", new Dictionary<string, object?>
        {
            ["interactionId"] = interactionId,
            ["attributes"] = attributes
        });
    }

    private void RequestTranscript(string method)
    {
        if (!TryGetInteractionId(out var interactionId))
        {
            return;
        }

        _diagnostics.SetResult("Waiting for transcript callback...");
        _bridge.Send(method, new Dictionary<string, object?>
        {
            ["interactionId"] = interactionId
        });
    }

    private bool TryGetInteractionId(out string interactionId)
    {
        interactionId = InteractionId.Trim();
        if (!string.IsNullOrWhiteSpace(interactionId))
        {
            return true;
        }

        _validation.Show(
            "Enter an interaction ID, or wait for an Interaction subscription event to fill it.");
        return false;
    }

    private bool TryParseObject(
        string text,
        string fieldName,
        out System.Text.Json.Nodes.JsonNode? node)
    {
        if (_json.TryParseObject(text, fieldName, out node, out var error))
        {
            return true;
        }

        _validation.Show(error ?? $"Invalid JSON in {fieldName}.");
        return false;
    }
}
