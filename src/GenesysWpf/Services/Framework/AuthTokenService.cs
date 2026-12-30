using GenesysWpf.Infrastructure;

namespace GenesysWpf.Services.Framework;

/// <summary>
/// Owns the agent token lifecycle: request through User.getAuthToken,
/// in-memory storage, status text and clearing. The token is never logged.
/// </summary>
public sealed class AuthTokenService : ObservableObject
{
    private readonly IFrameworkBridge _bridge;
    private string? _token;
    private TaskCompletionSource<string?>? _pendingRequest;
    private string _status =
        "No token requested. The token is kept only in memory and is never written to the log.";

    public AuthTokenService(IFrameworkBridge bridge)
    {
        _bridge = bridge;
    }

    public string Status
    {
        get => _status;
        private set => SetProperty(ref _status, value);
    }

    public bool HasToken => !string.IsNullOrEmpty(_token);

    public string? Token => _token;

    public void RequestToken()
    {
        Status = "Waiting for User.getAuthToken callback...";
        _bridge.Send("userGetAuthToken", new Dictionary<string, object?>());
    }

    public async Task<string?> EnsureTokenAsync()
    {
        if (!string.IsNullOrWhiteSpace(_token))
        {
            return _token;
        }

        if (_pendingRequest is null)
        {
            _pendingRequest = new TaskCompletionSource<string?>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            Status = "Requesting token for Platform API...";
            _bridge.Send("userGetAuthToken", new Dictionary<string, object?>());
        }

        var request = _pendingRequest;
        var completed = await Task.WhenAny(
            request.Task,
            Task.Delay(TimeSpan.FromSeconds(15)));

        if (completed != request.Task)
        {
            if (ReferenceEquals(_pendingRequest, request))
            {
                _pendingRequest = null;
            }

            throw new TimeoutException(
                "Timed out waiting for User.getAuthToken. Sign in to the embedded softphone and try again.");
        }

        return await request.Task;
    }

    public void AcceptToken(string? token)
    {
        _token = token;
        Status = string.IsNullOrEmpty(token)
            ? "User.getAuthToken returned no token. Check clientIds/private deployment configuration."
            : $"Token received ({token.Length} characters). It is in memory only and was not logged.";
        OnPropertyChanged(nameof(HasToken));
        OnPropertyChanged(nameof(Token));

        _pendingRequest?.TrySetResult(token);
        _pendingRequest = null;
    }

    public void MarkCopied() =>
        Status = "Token copied to the clipboard. Clear it when you are done.";

    public void Clear()
    {
        _token = null;
        Status = "Token cleared from WPF memory.";
        OnPropertyChanged(nameof(HasToken));
        OnPropertyChanged(nameof(Token));
    }

    public void ResetForRegionChange()
    {
        _token = null;
        OnPropertyChanged(nameof(HasToken));
        OnPropertyChanged(nameof(Token));
    }
}
