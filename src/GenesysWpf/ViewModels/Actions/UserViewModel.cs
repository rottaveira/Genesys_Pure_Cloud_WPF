using System.ComponentModel;
using GenesysWpf.Infrastructure;
using GenesysWpf.Services.Framework;
using GenesysWpf.Services.Platform;

namespace GenesysWpf.ViewModels.Actions;

/// <summary>
/// User.* and User.Notification.* Actions, including token presentation.
/// Token storage itself belongs to AuthTokenService.
/// </summary>
public sealed class UserViewModel : ObservableObject
{
    private readonly IFrameworkBridge _bridge;
    private readonly AuthTokenService _authToken;
    private readonly IClipboardService _clipboard;
    private readonly IValidationReporter _validation;

    private string _statusId = "AVAILABLE";
    private string _viewType = "main";
    private string _viewName = "interactionList";
    private string _notificationMessage = "Message sent from WPF";
    private string _notificationType = "info";
    private string _notificationThemePrimary = string.Empty;
    private string _notificationThemeText = string.Empty;
    private bool _audioCall = true;
    private bool _audioCallback = true;
    private bool _audioChat = true;
    private bool _audioEmail = true;
    private bool _audioOutboundDialing = true;
    private bool _audioMessage = true;
    private bool _audioVoicemail = true;

    public UserViewModel(
        IFrameworkBridge bridge,
        AuthTokenService authToken,
        IClipboardService clipboard,
        IValidationReporter validation)
    {
        _bridge = bridge;
        _authToken = authToken;
        _clipboard = clipboard;
        _validation = validation;

        ApplyStatusCommand = new RelayCommand(ApplyStatus);
        SetViewCommand = new RelayCommand(SetView);
        GetAuthTokenCommand = new RelayCommand(_authToken.RequestToken);
        CopyAuthTokenCommand = new RelayCommand(CopyAuthToken, () => _authToken.HasToken);
        ClearAuthTokenCommand = new RelayCommand(_authToken.Clear);
        NotifyUserCommand = new RelayCommand(NotifyUser);
        SetAudioConfigurationCommand = new RelayCommand(SetAudioConfiguration);

        _authToken.PropertyChanged += OnAuthTokenPropertyChanged;
    }

    public IReadOnlyList<string> StatusOptions { get; } =
        ["AVAILABLE", "AWAY", "BUSY", "MEAL", "MEETING", "TRAINING", "ON_QUEUE", "OFFLINE"];
    public IReadOnlyList<string> ViewTypes { get; } = ["main"];
    public IReadOnlyList<string> ViewNames { get; } =
        ["interactionList", "callLog", "newInteraction", "callback", "settings"];
    public IReadOnlyList<string> NotificationTypes { get; } =
        ["success", "info", "warning", "error"];

    public RelayCommand ApplyStatusCommand { get; }
    public RelayCommand SetViewCommand { get; }
    public RelayCommand GetAuthTokenCommand { get; }
    public RelayCommand CopyAuthTokenCommand { get; }
    public RelayCommand ClearAuthTokenCommand { get; }
    public RelayCommand NotifyUserCommand { get; }
    public RelayCommand SetAudioConfigurationCommand { get; }

    public string AuthTokenStatus => _authToken.Status;

    public string StatusId { get => _statusId; set => SetProperty(ref _statusId, value); }
    public string ViewType { get => _viewType; set => SetProperty(ref _viewType, value); }
    public string ViewName { get => _viewName; set => SetProperty(ref _viewName, value); }
    public string NotificationMessage
    {
        get => _notificationMessage;
        set => SetProperty(ref _notificationMessage, value);
    }
    public string NotificationType
    {
        get => _notificationType;
        set => SetProperty(ref _notificationType, value);
    }
    public string NotificationThemePrimary
    {
        get => _notificationThemePrimary;
        set => SetProperty(ref _notificationThemePrimary, value);
    }
    public string NotificationThemeText
    {
        get => _notificationThemeText;
        set => SetProperty(ref _notificationThemeText, value);
    }
    public bool AudioCall { get => _audioCall; set => SetProperty(ref _audioCall, value); }
    public bool AudioCallback
    {
        get => _audioCallback;
        set => SetProperty(ref _audioCallback, value);
    }
    public bool AudioChat { get => _audioChat; set => SetProperty(ref _audioChat, value); }
    public bool AudioEmail { get => _audioEmail; set => SetProperty(ref _audioEmail, value); }
    public bool AudioOutboundDialing
    {
        get => _audioOutboundDialing;
        set => SetProperty(ref _audioOutboundDialing, value);
    }
    public bool AudioMessage
    {
        get => _audioMessage;
        set => SetProperty(ref _audioMessage, value);
    }
    public bool AudioVoicemail
    {
        get => _audioVoicemail;
        set => SetProperty(ref _audioVoicemail, value);
    }

    private void ApplyStatus()
    {
        var statusId = StatusId.Trim();
        if (string.IsNullOrWhiteSpace(statusId))
        {
            _validation.Show("Enter a status or presence definition ID.");
            return;
        }

        _bridge.Send("userUpdateStatus", new Dictionary<string, object?>
        {
            ["id"] = statusId
        });
    }

    private void SetView()
    {
        _bridge.Send("userSetView", new Dictionary<string, object?>
        {
            ["type"] = ViewType,
            ["view"] = new Dictionary<string, object?>
            {
                ["name"] = ViewName
            }
        });
    }

    private void CopyAuthToken()
    {
        if (string.IsNullOrEmpty(_authToken.Token))
        {
            return;
        }

        _clipboard.SetText(_authToken.Token);
        _authToken.MarkCopied();
    }

    private void NotifyUser()
    {
        var message = NotificationMessage.Trim();
        if (string.IsNullOrWhiteSpace(message))
        {
            _validation.Show("Enter the notification message.");
            return;
        }

        var data = new Dictionary<string, object?>
        {
            ["message"] = message,
            ["type"] = NotificationType
        };

        var primary = NotificationThemePrimary.Trim();
        var text = NotificationThemeText.Trim();
        if (!string.IsNullOrEmpty(primary) || !string.IsNullOrEmpty(text))
        {
            data["theme"] = new Dictionary<string, object?>
            {
                ["primary"] = primary,
                ["text"] = text
            };
        }

        _bridge.Send("userNotificationNotifyUser", data);
    }

    private void SetAudioConfiguration()
    {
        _bridge.Send("userNotificationSetAudioConfiguration", new Dictionary<string, object?>
        {
            ["call"] = AudioCall,
            ["callback"] = AudioCallback,
            ["chat"] = AudioChat,
            ["email"] = AudioEmail,
            // The Actions introduction renders this as "outbound dialing";
            // send both spellings so the POC is tolerant of client versions.
            ["outboundDialing"] = AudioOutboundDialing,
            ["outbound dialing"] = AudioOutboundDialing,
            ["message"] = AudioMessage,
            ["voicemail"] = AudioVoicemail
        });
    }

    private void OnAuthTokenPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(AuthTokenService.Status))
        {
            OnPropertyChanged(nameof(AuthTokenStatus));
        }

        if (e.PropertyName == nameof(AuthTokenService.HasToken))
        {
            CopyAuthTokenCommand.RaiseCanExecuteChanged();
        }
    }
}
