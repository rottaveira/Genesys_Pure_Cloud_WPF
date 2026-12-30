using System.Windows;

namespace GenesysWpf.Services.Platform;

public interface IUiDispatcher
{
    void Invoke(Action action);
}

public sealed class UiDispatcher : IUiDispatcher
{
    public void Invoke(Action action)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            action();
            return;
        }

        dispatcher.Invoke(action);
    }
}
