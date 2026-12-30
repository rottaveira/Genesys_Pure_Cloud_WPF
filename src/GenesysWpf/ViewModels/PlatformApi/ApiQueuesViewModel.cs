using System.Collections.ObjectModel;
using GenesysWpf.Infrastructure;
using GenesysWpf.Models;
using GenesysWpf.Services.Platform;
using GenesysWpf.Services.PlatformApi;

namespace GenesysWpf.ViewModels.PlatformApi;

/// <summary>
/// Queues the signed-in agent belongs to and join/unjoin state.
/// </summary>
public sealed class ApiQueuesViewModel : ObservableObject
{
    private readonly IQueueApiService _api;
    private readonly ApiSessionStationViewModel _session;
    private readonly IValidationReporter _validation;
    private ApiListItem? _selectedQueue;

    public ApiQueuesViewModel(
        IQueueApiService api,
        ApiSessionStationViewModel session,
        IValidationReporter validation)
    {
        _api = api;
        _session = session;
        _validation = validation;

        LoadQueuesCommand = new AsyncRelayCommand(LoadQueuesAsync);
        JoinQueueCommand = new AsyncRelayCommand(() => ChangeJoinedAsync(true));
        UnjoinQueueCommand = new AsyncRelayCommand(() => ChangeJoinedAsync(false));
    }

    public event Action<ApiListItem>? QueueSelected;

    public AsyncRelayCommand LoadQueuesCommand { get; }
    public AsyncRelayCommand JoinQueueCommand { get; }
    public AsyncRelayCommand UnjoinQueueCommand { get; }

    public ObservableCollection<ApiListItem> Queues { get; } = [];

    public ApiListItem? SelectedQueue
    {
        get => _selectedQueue;
        set
        {
            if (SetProperty(ref _selectedQueue, value) && value is not null)
            {
                QueueSelected?.Invoke(value);
            }
        }
    }

    private async Task LoadQueuesAsync()
    {
        var queues = await _api.LoadMyQueuesAsync();
        Queues.Clear();
        foreach (var queue in queues)
        {
            Queues.Add(queue);
        }
    }

    private async Task ChangeJoinedAsync(bool joined)
    {
        var userId = await _session.EnsureCurrentUserIdAsync();
        if (string.IsNullOrWhiteSpace(userId) || SelectedQueue is null)
        {
            _validation.Show("Load the session and select a queue first.");
            return;
        }

        await _api.SetJoinedAsync(userId, SelectedQueue.Id, joined);
        await LoadQueuesAsync();
    }
}
