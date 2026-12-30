using System.Text.Json;
using GenesysWpf.ViewModels;

namespace GenesysWpf.Services.Framework;

public interface IFrameworkBridge
{
    event Action<string>? MessageReceived;
    void AttachSender(Func<string, bool> sender);
    void Send(string type, object? data);
    void RaiseMessageReceived(string message);
}

/// <summary>
/// Serializes WPF commands for the Embeddable Framework host page and raises
/// raw framework messages. It knows nothing about WebView2 controls.
/// </summary>
public sealed class FrameworkBridge : IFrameworkBridge
{
    private readonly DiagnosticsViewModel _diagnostics;
    private Func<string, bool>? _sender;

    public FrameworkBridge(DiagnosticsViewModel diagnostics)
    {
        _diagnostics = diagnostics;
    }

    public event Action<string>? MessageReceived;

    public void AttachSender(Func<string, bool> sender) => _sender = sender;

    public void Send(string type, object? data)
    {
        if (_sender is null)
        {
            _diagnostics.AppendLog("WebView2 is not initialized yet.");
            return;
        }

        var requestId = Guid.NewGuid().ToString("N");
        var json = JsonSerializer.Serialize(new { type, requestId, data });

        if (_sender(json))
        {
            _diagnostics.AppendLog($"Sent to framework [{requestId}]: {json}");
        }
        else
        {
            _diagnostics.AppendLog("WebView2 is not initialized yet.");
        }
    }

    public void RaiseMessageReceived(string message) => MessageReceived?.Invoke(message);
}
