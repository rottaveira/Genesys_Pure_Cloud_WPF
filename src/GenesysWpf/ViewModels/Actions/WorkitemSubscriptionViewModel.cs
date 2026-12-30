using GenesysWpf.Infrastructure;
using GenesysWpf.Services.Framework;
using GenesysWpf.Services.Platform;

namespace GenesysWpf.ViewModels.Actions;

/// <summary>
/// Workitem.updateState and subscribe Actions.
/// </summary>
public sealed class WorkitemSubscriptionViewModel : ObservableObject
{
    private readonly IFrameworkBridge _bridge;
    private readonly IValidationReporter _validation;

    private string _workitemId = string.Empty;
    private string _transferTarget = string.Empty;
    private string _transferTargetType = "queueId";
    private bool _subscribeInteraction = true;
    private bool _subscribeUserAction = true;
    private bool _subscribeNotification = true;
    private bool _subscribeWorkitem = true;
    private string _categories = string.Empty;

    public WorkitemSubscriptionViewModel(
        IFrameworkBridge bridge,
        IValidationReporter validation)
    {
        _bridge = bridge;
        _validation = validation;

        WorkitemStateCommand = new RelayCommand(parameter =>
            UpdateWorkitemState(parameter as string));
        BlindTransferCommand = new RelayCommand(BlindTransfer);
        SubscribeCommand = new RelayCommand(Subscribe);
    }

    public IReadOnlyList<string> TransferTargetTypes { get; } = ["userId", "queueId"];

    public RelayCommand WorkitemStateCommand { get; }
    public RelayCommand BlindTransferCommand { get; }
    public RelayCommand SubscribeCommand { get; }

    public string WorkitemId
    {
        get => _workitemId;
        set => SetProperty(ref _workitemId, value);
    }
    public string TransferTarget
    {
        get => _transferTarget;
        set => SetProperty(ref _transferTarget, value);
    }
    public string TransferTargetType
    {
        get => _transferTargetType;
        set => SetProperty(ref _transferTargetType, value);
    }
    public bool SubscribeInteraction
    {
        get => _subscribeInteraction;
        set => SetProperty(ref _subscribeInteraction, value);
    }
    public bool SubscribeUserAction
    {
        get => _subscribeUserAction;
        set => SetProperty(ref _subscribeUserAction, value);
    }
    public bool SubscribeNotification
    {
        get => _subscribeNotification;
        set => SetProperty(ref _subscribeNotification, value);
    }
    public bool SubscribeWorkitem
    {
        get => _subscribeWorkitem;
        set => SetProperty(ref _subscribeWorkitem, value);
    }
    public string Categories
    {
        get => _categories;
        set => SetProperty(ref _categories, value);
    }

    private void UpdateWorkitemState(string? action)
    {
        if (string.IsNullOrWhiteSpace(action) || !TryGetWorkitemId(out var workitemId))
        {
            return;
        }

        _bridge.Send("workitemUpdateState", new Dictionary<string, object?>
        {
            ["action"] = action,
            ["id"] = workitemId
        });
    }

    private void BlindTransfer()
    {
        if (!TryGetWorkitemId(out var workitemId))
        {
            return;
        }

        var target = TransferTarget.Trim();
        if (string.IsNullOrWhiteSpace(target))
        {
            _validation.Show("Enter the workitem transfer target ID.");
            return;
        }

        _bridge.Send("workitemUpdateState", new Dictionary<string, object?>
        {
            ["action"] = "blindTransfer",
            ["id"] = workitemId,
            ["participantContext"] = new Dictionary<string, object?>
            {
                ["transferTarget"] = target,
                ["transferTargetType"] = TransferTargetType
            }
        });
    }

    private void Subscribe()
    {
        var categories = Categories.Split(
            ',',
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var subscriptions = new List<Dictionary<string, object?>>();
        AddSubscription(subscriptions, "Interaction", SubscribeInteraction, categories);
        AddSubscription(subscriptions, "UserAction", SubscribeUserAction, categories);
        AddSubscription(subscriptions, "Notification", SubscribeNotification, categories);
        AddSubscription(subscriptions, "Workitem", SubscribeWorkitem, categories);

        if (subscriptions.Count == 0)
        {
            _validation.Show("Select at least one subscription type.");
            return;
        }

        _bridge.Send("subscribe", new Dictionary<string, object?>
        {
            ["subscriptions"] = subscriptions
        });
    }

    private static void AddSubscription(
        List<Dictionary<string, object?>> subscriptions,
        string type,
        bool selected,
        string[] categories)
    {
        if (!selected)
        {
            return;
        }

        var subscription = new Dictionary<string, object?> { ["type"] = type };
        if (categories.Length > 0)
        {
            subscription["categories"] = categories;
        }
        subscriptions.Add(subscription);
    }

    private bool TryGetWorkitemId(out string workitemId)
    {
        workitemId = WorkitemId.Trim();
        if (!string.IsNullOrWhiteSpace(workitemId))
        {
            return true;
        }

        _validation.Show(
            "Enter a workitem ID, or wait for a Workitem subscription event to fill it.");
        return false;
    }
}
