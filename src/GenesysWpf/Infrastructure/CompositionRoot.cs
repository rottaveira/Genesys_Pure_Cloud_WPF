using GenesysWpf.Services.Framework;
using GenesysWpf.Services.Platform;
using GenesysWpf.Services.PlatformApi;
using GenesysWpf.Services.WebView;
using GenesysWpf.ViewModels;
using GenesysWpf.ViewModels.Actions;
using GenesysWpf.ViewModels.PlatformApi;
using GenesysWpf.Views;

namespace GenesysWpf.Infrastructure;

/// <summary>
/// Manual composition root. Keeps construction/wiring out of views and
/// ViewModels without adding a DI container dependency to the POC.
/// </summary>
public static class CompositionRoot
{
    public static MainWindow CreateMainWindow()
    {
        var options = GenesysOptionsLoader.Load();
        var region = new RegionSelectionService(options.Region);
        var diagnostics = new DiagnosticsViewModel(new UiDispatcher());
        var dialogs = new DialogService();
        var validation = new ValidationReporter(diagnostics, dialogs);
        var json = new JsonInputParser();

        var bridge = new FrameworkBridge(diagnostics);
        var authToken = new AuthTokenService(bridge);
        var host = new SoftphoneHostService(
            options,
            region,
            bridge,
            new WebView2Configurator(options),
            diagnostics);

        var dial = new DialInteractionViewModel(bridge, json, validation, diagnostics);
        var user = new UserViewModel(
            bridge,
            authToken,
            new ClipboardService(),
            validation);
        var association = new AssociationViewModel(bridge, json, validation, dial);
        var workitem = new WorkitemSubscriptionViewModel(bridge, validation);
        var rawBridge = new RawBridgeViewModel(bridge, json, validation);

        // Subscribes to bridge messages and routes them to feature ViewModels.
        _ = new FrameworkEventProcessor(
            bridge,
            diagnostics,
            authToken,
            dial,
            association,
            workitem);

        var platformApi = CreatePlatformApiViewModel(
            region,
            authToken,
            diagnostics,
            dialogs,
            validation,
            json,
            dial);

        var mainViewModel = new MainWindowViewModel(
            region,
            host,
            authToken,
            dialogs,
            diagnostics,
            dial,
            user,
            association,
            workitem,
            platformApi,
            rawBridge);

        var window = new MainWindow(mainViewModel);
        host.Owner = window;
        return window;
    }

    private static PlatformApiViewModel CreatePlatformApiViewModel(
        RegionSelectionService region,
        AuthTokenService authToken,
        DiagnosticsViewModel diagnostics,
        IDialogService dialogs,
        IValidationReporter validation,
        IJsonInputParser json,
        DialInteractionViewModel dial)
    {
        var client = new GenesysPlatformApiClient(
            authToken.EnsureTokenAsync,
            () => region.RegionValue,
            diagnostics);
        var executor = new PlatformApiExecutor(client, diagnostics, dialogs);

        var sessionStation = new ApiSessionStationViewModel(
            new SessionStationApiService(executor),
            validation);
        var queues = new ApiQueuesViewModel(
            new QueueApiService(executor),
            sessionStation,
            validation);
        var conversation = new ApiConversationViewModel(
            new ConversationApiService(executor),
            sessionStation,
            dial,
            json,
            validation);
        var callbackScripts = new ApiCallbackScriptsViewModel(
            new CallbackScriptApiService(executor),
            validation);
        var raw = new RawPlatformApiViewModel(executor, json, validation);

        return new PlatformApiViewModel(
            sessionStation,
            queues,
            conversation,
            callbackScripts,
            raw);
    }
}
