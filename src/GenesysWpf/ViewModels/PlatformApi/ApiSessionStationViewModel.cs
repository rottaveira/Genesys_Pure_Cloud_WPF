using System.Collections.ObjectModel;
using GenesysWpf.Infrastructure;
using GenesysWpf.Models;
using GenesysWpf.Services.Platform;
using GenesysWpf.Services.PlatformApi;

namespace GenesysWpf.ViewModels.PlatformApi;

/// <summary>
/// Platform API session identity plus station selection state.
/// </summary>
public sealed class ApiSessionStationViewModel : ObservableObject
{
    private readonly ISessionStationApiService _api;
    private readonly IValidationReporter _validation;
    private string _userId = string.Empty;
    private string _userStatus = "Session not loaded.";
    private string _stationStatus = "Station not loaded.";
    private ApiListItem? _selectedStation;

    public ApiSessionStationViewModel(
        ISessionStationApiService api,
        IValidationReporter validation)
    {
        _api = api;
        _validation = validation;

        RefreshSessionCommand = new AsyncRelayCommand(() => RefreshSessionAsync(true));
        LoadStationsCommand = new AsyncRelayCommand(LoadStationsAsync);
        AssociateStationCommand = new AsyncRelayCommand(AssociateStationAsync);
        SetDefaultStationCommand = new AsyncRelayCommand(SetDefaultStationAsync);
        DisassociateStationCommand = new AsyncRelayCommand(DisassociateStationAsync);
    }

    public AsyncRelayCommand RefreshSessionCommand { get; }
    public AsyncRelayCommand LoadStationsCommand { get; }
    public AsyncRelayCommand AssociateStationCommand { get; }
    public AsyncRelayCommand SetDefaultStationCommand { get; }
    public AsyncRelayCommand DisassociateStationCommand { get; }

    public ObservableCollection<ApiListItem> Stations { get; } = [];

    public string UserId
    {
        get => _userId;
        private set => SetProperty(ref _userId, value);
    }

    public string UserStatus
    {
        get => _userStatus;
        private set => SetProperty(ref _userStatus, value);
    }

    public string StationStatus
    {
        get => _stationStatus;
        private set => SetProperty(ref _stationStatus, value);
    }

    public ApiListItem? SelectedStation
    {
        get => _selectedStation;
        set => SetProperty(ref _selectedStation, value);
    }

    public async Task<string?> EnsureCurrentUserIdAsync()
    {
        if (!string.IsNullOrWhiteSpace(UserId))
        {
            return UserId;
        }

        await RefreshSessionAsync(showResult: false);
        return string.IsNullOrWhiteSpace(UserId) ? null : UserId;
    }

    public void ResetForRegionChange()
    {
        UserId = string.Empty;
        UserStatus = "Session not loaded.";
        StationStatus = "Station not loaded.";
        Stations.Clear();
        SelectedStation = null;
    }

    private async Task RefreshSessionAsync(bool showResult)
    {
        var session = await _api.RefreshSessionAsync(showResult);
        if (session is null)
        {
            return;
        }

        UserId = session.UserId ?? string.Empty;
        UserStatus = session.UserStatus;
        StationStatus = session.StationStatus;
    }

    private async Task LoadStationsAsync()
    {
        ReplaceItems(Stations, await _api.LoadStationsAsync());
    }

    private Task AssociateStationAsync() =>
        ChangeStationAsync(_api.AssociateStationAsync);

    private Task SetDefaultStationAsync() =>
        ChangeStationAsync(_api.SetDefaultStationAsync);

    private async Task ChangeStationAsync(Func<string, string, Task> changeStation)
    {
        var userId = await EnsureCurrentUserIdAsync();
        if (string.IsNullOrWhiteSpace(userId) || SelectedStation is null)
        {
            _validation.Show("Load the session and select a station first.");
            return;
        }

        await changeStation(userId, SelectedStation.Id);
        await RefreshSessionAsync(showResult: false);
    }

    private async Task DisassociateStationAsync()
    {
        var userId = await EnsureCurrentUserIdAsync();
        if (string.IsNullOrWhiteSpace(userId))
        {
            _validation.Show("Load the Platform API session first.");
            return;
        }

        await _api.DisassociateStationAsync(userId);
        await RefreshSessionAsync(showResult: false);
    }

    private static void ReplaceItems(
        ObservableCollection<ApiListItem> target,
        IEnumerable<ApiListItem> items)
    {
        target.Clear();
        foreach (var item in items)
        {
            target.Add(item);
        }
    }
}
