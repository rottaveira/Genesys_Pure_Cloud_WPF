using GenesysWpf.Infrastructure;
using GenesysWpf.Services.Framework;
using GenesysWpf.Services.Platform;

namespace GenesysWpf.ViewModels.Actions;

/// <summary>
/// addAssociation, addTransferContext and the contactSearch callback response.
/// </summary>
public sealed class AssociationViewModel : ObservableObject
{
    private readonly IFrameworkBridge _bridge;
    private readonly IJsonInputParser _json;
    private readonly IValidationReporter _validation;
    private readonly DialInteractionViewModel _dial;

    private string _associationType = "contact";
    private string _associationId = "1234";
    private string _associationText = "John Smith";
    private string _associationInteractionId = string.Empty;
    private bool _associationSelect = true;
    private string _transferContextName = "Case: 1234 - Broken Phone";
    private string _transferContextAttributesJson = "{\"PT_TransferContext\":\"1234\"}";
    private string _pendingContactSearch = string.Empty;
    private string _contactSearchResultsJson = "[]";

    public AssociationViewModel(
        IFrameworkBridge bridge,
        IJsonInputParser json,
        IValidationReporter validation,
        DialInteractionViewModel dial)
    {
        _bridge = bridge;
        _json = json;
        _validation = validation;
        _dial = dial;

        AddAssociationCommand = new RelayCommand(AddAssociation);
        AddTransferContextCommand = new RelayCommand(AddTransferContext);
        SendContactSearchCommand = new RelayCommand(SendContactSearch);
    }

    public IReadOnlyList<string> AssociationTypes { get; } = ["contact", "relation"];

    public RelayCommand AddAssociationCommand { get; }
    public RelayCommand AddTransferContextCommand { get; }
    public RelayCommand SendContactSearchCommand { get; }

    public string AssociationType
    {
        get => _associationType;
        set => SetProperty(ref _associationType, value);
    }
    public string AssociationId
    {
        get => _associationId;
        set => SetProperty(ref _associationId, value);
    }
    public string AssociationText
    {
        get => _associationText;
        set => SetProperty(ref _associationText, value);
    }
    public string AssociationInteractionId
    {
        get => _associationInteractionId;
        set => SetProperty(ref _associationInteractionId, value);
    }
    public bool AssociationSelect
    {
        get => _associationSelect;
        set => SetProperty(ref _associationSelect, value);
    }
    public string TransferContextName
    {
        get => _transferContextName;
        set => SetProperty(ref _transferContextName, value);
    }
    public string TransferContextAttributesJson
    {
        get => _transferContextAttributesJson;
        set => SetProperty(ref _transferContextAttributesJson, value);
    }
    public string PendingContactSearch
    {
        get => _pendingContactSearch;
        set => SetProperty(ref _pendingContactSearch, value);
    }
    public string ContactSearchResultsJson
    {
        get => _contactSearchResultsJson;
        set => SetProperty(ref _contactSearchResultsJson, value);
    }

    public void CaptureInteractionId(string interactionId)
    {
        if (string.IsNullOrWhiteSpace(AssociationInteractionId))
        {
            AssociationInteractionId = interactionId;
        }
    }

    private void AddAssociation()
    {
        var id = AssociationId.Trim();
        var text = AssociationText.Trim();
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(text))
        {
            _validation.Show("Enter the association ID and display text.");
            return;
        }

        var data = new Dictionary<string, object?>
        {
            ["type"] = AssociationType,
            ["id"] = id,
            ["text"] = text,
            ["select"] = AssociationSelect
        };

        var interactionId = AssociationInteractionId.Trim();
        if (string.IsNullOrWhiteSpace(interactionId))
        {
            interactionId = _dial.InteractionId.Trim();
        }
        data.AddIfNotEmpty("interactionId", interactionId);

        _bridge.Send("addAssociation", data);
    }

    private void AddTransferContext()
    {
        if (!_json.TryParseObject(
                TransferContextAttributesJson,
                "transfer context attributes",
                out var attributes,
                out var error))
        {
            _validation.Show(error ?? "Invalid transfer context attributes JSON.");
            return;
        }

        var name = TransferContextName.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            _validation.Show("Enter the transfer workspace name.");
            return;
        }

        _bridge.Send("addTransferContext", new Dictionary<string, object?>
        {
            ["name"] = name,
            ["attributes"] = attributes
        });
    }

    private void SendContactSearch()
    {
        if (!_json.TryParse(
                ContactSearchResultsJson,
                "contact search results",
                out var results,
                out var error))
        {
            _validation.Show(error ?? "Invalid contact search results JSON.");
            return;
        }

        _bridge.Send("sendContactSearch", results);
    }
}
