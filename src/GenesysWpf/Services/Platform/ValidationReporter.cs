using GenesysWpf.ViewModels;

namespace GenesysWpf.Services.Platform;

public interface IValidationReporter
{
    void Show(string message);
}

public sealed class ValidationReporter : IValidationReporter
{
    private readonly DiagnosticsViewModel _diagnostics;
    private readonly IDialogService _dialogs;

    public ValidationReporter(DiagnosticsViewModel diagnostics, IDialogService dialogs)
    {
        _diagnostics = diagnostics;
        _dialogs = dialogs;
    }

    public void Show(string message)
    {
        _diagnostics.AppendLog($"Validation: {message}");
        _dialogs.ShowWarning(message);
    }
}
