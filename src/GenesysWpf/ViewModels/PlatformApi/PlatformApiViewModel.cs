namespace GenesysWpf.ViewModels.PlatformApi;

/// <summary>
/// Aggregate for the Platform API tab. Each child ViewModel owns one context.
/// </summary>
public sealed class PlatformApiViewModel
{
    public PlatformApiViewModel(
        ApiSessionStationViewModel sessionStation,
        ApiQueuesViewModel queues,
        ApiConversationViewModel conversation,
        ApiCallbackScriptsViewModel callbackScripts,
        RawPlatformApiViewModel raw)
    {
        SessionStation = sessionStation;
        Queues = queues;
        Conversation = conversation;
        CallbackScripts = callbackScripts;
        Raw = raw;
    }

    public ApiSessionStationViewModel SessionStation { get; }
    public ApiQueuesViewModel Queues { get; }
    public ApiConversationViewModel Conversation { get; }
    public ApiCallbackScriptsViewModel CallbackScripts { get; }
    public RawPlatformApiViewModel Raw { get; }
}
