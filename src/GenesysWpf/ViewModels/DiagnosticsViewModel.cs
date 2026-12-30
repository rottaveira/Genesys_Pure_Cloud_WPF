using GenesysWpf.Infrastructure;
using GenesysWpf.Services.Platform;

namespace GenesysWpf.ViewModels;

/// <summary>
/// Owns only presentation diagnostics: event log, callback/API result and
/// the status line shown under the softphone panel.
/// </summary>
public sealed class DiagnosticsViewModel : ObservableObject
{
    private readonly IUiDispatcher _dispatcher;
    private string _eventLog = string.Empty;
    private string _result = string.Empty;
    private string _status = "Starting...";

    public DiagnosticsViewModel(IUiDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
        ClearLogCommand = new RelayCommand(Clear);
    }

    public RelayCommand ClearLogCommand { get; }

    public string EventLog
    {
        get => _eventLog;
        set => SetProperty(ref _eventLog, value);
    }

    public string Result
    {
        get => _result;
        set => SetProperty(ref _result, value);
    }

    public string Status
    {
        get => _status;
        private set => SetProperty(ref _status, value);
    }

    public void AppendLog(string message)
    {
        _dispatcher.Invoke(() =>
            EventLog += $"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
    }

    public void SetStatus(string status)
    {
        _dispatcher.Invoke(() => Status = status);
        AppendLog(status);
    }

    public void SetResult(string result)
    {
        _dispatcher.Invoke(() => Result = result);
    }

    private void Clear()
    {
        EventLog = string.Empty;
        Result = string.Empty;
    }
}
