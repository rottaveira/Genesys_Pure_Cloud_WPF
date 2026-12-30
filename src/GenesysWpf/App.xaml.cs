using System.Windows;
using GenesysWpf.Infrastructure;

namespace GenesysWpf;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        CompositionRoot.CreateMainWindow().Show();
    }
}
