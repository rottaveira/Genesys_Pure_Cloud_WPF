using System.Collections.ObjectModel;
using GenesysWpf.Infrastructure;
using GenesysWpf.Models;
using GenesysWpf.Services.Framework;
using GenesysWpf.Services.Platform;
using GenesysWpf.Services.PlatformApi;
using GenesysWpf.ViewModels.Actions;

namespace GenesysWpf.ViewModels.PlatformApi;

/// <summary>
/// Conversation participant operations: wrap-up, DTMF, recording state and
/// participant attributes.
/// </summary>
public sealed class ApiConversationViewModel : ObservableObject
{
    private readonly IConversationApiService _api;
    private readonly ApiSessionStationViewModel _session;
    private readonly DialInteractionViewModel _dial;
    private readonly IJsonInputParser _json;
    private readonly IValidationReporter _validation;

    private string _conversationId = string.Empty;
    private ApiListItem? _selectedParticipant;
    private string _participantText = string.Empty;
    private ApiListItem? _selectedWrapupCode;
    private string _wrapupCodeText = string.Empty;
    private string _wrapupNotes = string.Empty;
    private string _dtmfDigits = string.Empty;
    private string _recordingState = "paused";
    private string _participantAttributesJson = "{\"PT_SearchValue\":\"WPF API POC\"}";

    public ApiConversationViewModel(
        IConversationApiService api,
        ApiSessionStationViewModel session,
        DialInteractionViewModel dial,
        IJsonInputParser json,
        IValidationReporter validation)
    {
        _api = api;
        _session = session;
        _dial = dial;
        _json = json;
        _validation = validation;

        UseCurrentInteractionCommand = new RelayCommand(UseCurrentInteraction);
        LoadParticipantsCommand = new AsyncRelayCommand(LoadParticipantsAsync);
        LoadWrapupCodesCommand = new AsyncRelayCommand(LoadWrapupCodesAsync);
        ApplyWrapupCommand = new AsyncRelayCommand(ApplyWrapupAsync);
        GetWrapupCommand = new AsyncRelayCommand(GetWrapupAsync);
        SendDtmfCommand = new AsyncRelayCommand(SendDtmfAsync);
        ApplyRecordingStateCommand = new AsyncRelayCommand(ApplyRecordingStateAsync);
        ApplyParticipantAttributesCommand =
            new AsyncRelayCommand(ApplyParticipantAttributesAsync);
    }

    public IReadOnlyList<string> RecordingStates { get; } = ["active", "paused"];

    public RelayCommand UseCurrentInteractionCommand { get; }
    public AsyncRelayCommand LoadParticipantsCommand { get; }
    public AsyncRelayCommand LoadWrapupCodesCommand { get; }
    public AsyncRelayCommand ApplyWrapupCommand { get; }
    public AsyncRelayCommand GetWrapupCommand { get; }
    public AsyncRelayCommand SendDtmfCommand { get; }
    public AsyncRelayCommand ApplyRecordingStateCommand { get; }
    public AsyncRelayCommand ApplyParticipantAttributesCommand { get; }

    public ObservableCollection<ApiListItem> Participants { get; } = [];
    public ObservableCollection<ApiListItem> WrapupCodes { get; } = [];

    public string ConversationId
    {
        get => _conversationId;
        set => SetProperty(ref _conversationId, value);
    }
    public ApiListItem? SelectedParticipant
    {
        get => _selectedParticipant;
        set => SetProperty(ref _selectedParticipant, value);
    }
    public string ParticipantText
    {
        get => _participantText;
        set => SetProperty(ref _participantText, value);
    }
    public ApiListItem? SelectedWrapupCode
    {
        get => _selectedWrapupCode;
        set => SetProperty(ref _selectedWrapupCode, value);
    }
    public string WrapupCodeText
    {
        get => _wrapupCodeText;
        set => SetProperty(ref _wrapupCodeText, value);
    }
    public string WrapupNotes
    {
        get => _wrapupNotes;
        set => SetProperty(ref _wrapupNotes, value);
    }
    public string DtmfDigits
    {
        get => _dtmfDigits;
        set => SetProperty(ref _dtmfDigits, value);
    }
    public string RecordingState
    {
        get => _recordingState;
        set => SetProperty(ref _recordingState, value);
    }
    public string ParticipantAttributesJson
    {
        get => _participantAttributesJson;
        set => SetProperty(ref _participantAttributesJson, value);
    }

    private void UseCurrentInteraction() =>
        ConversationId = _dial.InteractionId.Trim();

    private async Task LoadParticipantsAsync()
    {
        var conversationId = ConversationId.Trim();
        if (string.IsNullOrWhiteSpace(conversationId))
        {
            conversationId = _dial.InteractionId.Trim();
            ConversationId = conversationId;
        }

        if (string.IsNullOrWhiteSpace(conversationId))
        {
            _validation.Show("Enter a conversation ID or wait for an Interaction event.");
            return;
        }

        var result = await _api.LoadParticipantsAsync(
            conversationId,
            string.IsNullOrWhiteSpace(_session.UserId) ? null : _session.UserId);
        if (result is null)
        {
            return;
        }

        ReplaceItems(Participants, result.Items);
        SelectedParticipant = result.SelectedItem;
    }

    private async Task LoadWrapupCodesAsync()
    {
        if (!TryGetConversationAndParticipant(out var conversationId, out var participantId))
        {
            return;
        }

        var codes = await _api.LoadWrapupCodesAsync(conversationId, participantId);
        ReplaceItems(WrapupCodes, codes);
        SelectedWrapupCode = WrapupCodes.FirstOrDefault();
    }

    private async Task ApplyWrapupAsync()
    {
        if (!TryGetConversationAndParticipant(out var conversationId, out var participantId))
        {
            return;
        }

        var code = SelectedWrapupCode?.Id ?? WrapupCodeText.Trim();
        if (string.IsNullOrWhiteSpace(code))
        {
            _validation.Show("Select or enter a wrap-up code.");
            return;
        }

        await _api.ApplyWrapupAsync(conversationId, participantId, code, WrapupNotes);
    }

    private async Task GetWrapupAsync()
    {
        if (TryGetConversationAndParticipant(out var conversationId, out var participantId))
        {
            await _api.GetWrapupAsync(conversationId, participantId);
        }
    }

    private async Task SendDtmfAsync()
    {
        if (!TryGetConversationAndParticipant(out var conversationId, out var participantId))
        {
            return;
        }

        var digits = DtmfDigits.Trim();
        if (string.IsNullOrWhiteSpace(digits))
        {
            _validation.Show("Enter DTMF digits.");
            return;
        }

        await _api.SendDtmfAsync(conversationId, participantId, digits);
    }

    private async Task ApplyRecordingStateAsync()
    {
        var conversationId = ConversationId.Trim();
        if (string.IsNullOrWhiteSpace(conversationId))
        {
            _validation.Show("Enter a conversation ID first.");
            return;
        }

        await _api.SetRecordingStateAsync(conversationId, RecordingState);
    }

    private async Task ApplyParticipantAttributesAsync()
    {
        if (!TryGetConversationAndParticipant(out var conversationId, out var participantId))
        {
            return;
        }

        if (!_json.TryParseObject(
                ParticipantAttributesJson,
                "participant attributes",
                out var attributes,
                out var error) ||
            attributes is null)
        {
            _validation.Show(error ?? "Invalid participant attributes JSON.");
            return;
        }

        await _api.UpdateParticipantAttributesAsync(
            conversationId,
            participantId,
            attributes);
    }

    private bool TryGetConversationAndParticipant(
        out string conversationId,
        out string participantId)
    {
        conversationId = ConversationId.Trim();
        participantId = SelectedParticipant?.Id ?? ParticipantText.Trim();
        if (!string.IsNullOrWhiteSpace(conversationId) &&
            !string.IsNullOrWhiteSpace(participantId))
        {
            return true;
        }

        _validation.Show("Load the conversation and select a participant first.");
        return false;
    }

    private static void ReplaceItems(
        ObservableCollection<ApiListItem> target,
        IEnumerable<ApiListItem> items)
    {
        target.Clear();
        foreach (var item in items)
        {
            target.Add(item);
        }
    }
}
