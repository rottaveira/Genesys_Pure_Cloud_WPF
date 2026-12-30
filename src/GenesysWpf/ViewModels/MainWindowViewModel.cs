using System.ComponentModel;
using GenesysWpf.Infrastructure;
using GenesysWpf.Models;
using GenesysWpf.Services.Framework;
using GenesysWpf.Services.Platform;
using GenesysWpf.Services.WebView;
using GenesysWpf.ViewModels.Actions;
using GenesysWpf.ViewModels.PlatformApi;
using Microsoft.Web.WebView2.Wpf;

namespace GenesysWpf.ViewModels;

/// <summary>
/// Shell ViewModel: region selection, host commands and composition of the
/// feature ViewModels. Feature behavior lives in the child ViewModels.
/// </summary>
public sealed class MainWindowViewModel : ObservableObject
{
    private readonly RegionSelectionService _region;
    private readonly ISoftphoneHostService _host;
    private readonly AuthTokenService _authToken;
    private readonly IDialogService _dialogs;
    private bool _regionInitialized;

    public MainWindowViewModel(
        RegionSelectionService region,
        ISoftphoneHostService host,
        AuthTokenService authToken,
        IDialogService dialogs,
        DiagnosticsViewModel diagnostics,
        DialInteractionViewModel dial,
        UserViewModel user,
        AssociationViewModel association,
        WorkitemSubscriptionViewModel workitem,
        PlatformApiViewModel platformApi,
        RawBridgeViewModel rawBridge)
    {
        _region = region;
        _host = host;
        _authToken = authToken;
        _dialogs = dialogs;
        Diagnostics = diagnostics;
        Dial = dial;
        User = user;
        Association = association;
        Workitem = workitem;
        PlatformApi = platformApi;
        RawBridge = rawBridge;

        InitializeWebViewCommand = new AsyncRelayCommand(InitializeWebViewAsync);
        ReloadCommand = new RelayCommand(_host.NavigateHost);
        OpenDevToolsCommand = new RelayCommand(_host.OpenDevTools);

        PlatformApi.Queues.QueueSelected += OnQueueSelected;
        _region.PropertyChanged += OnRegionPropertyChanged;
        _regionInitialized = true;
    }

    public AsyncRelayCommand InitializeWebViewCommand { get; }
    public RelayCommand ReloadCommand { get; }
    public RelayCommand OpenDevToolsCommand { get; }

    public DiagnosticsViewModel Diagnostics { get; }
    public DialInteractionViewModel Dial { get; }
    public UserViewModel User { get; }
    public AssociationViewModel Association { get; }
    public WorkitemSubscriptionViewModel Workitem { get; }
    public PlatformApiViewModel PlatformApi { get; }
    public RawBridgeViewModel RawBridge { get; }

    public IReadOnlyList<RegionOption> Regions => _region.Regions;

    public RegionOption SelectedRegion
    {
        get => _region.SelectedRegion;
        set => _region.SelectedRegion = value;
    }

    private async Task InitializeWebViewAsync(object? parameter)
    {
        if (parameter is not WebView2 webView)
        {
            return;
        }

        try
        {
            await _host.InitializeAsync(webView);
        }
        catch (Exception ex)
        {
            Diagnostics.SetStatus($"Initialization failed: {ex.Message}");
            Diagnostics.AppendLog(ex.ToString());
            _dialogs.ShowError(ex.Message, "Genesys WPF initialization failed");
        }
    }

    private void OnQueueSelected(ApiListItem queue)
    {
        PlatformApi.CallbackScripts.QueueId = queue.Id;
        Dial.QueueId = queue.Id;
    }

    private void OnRegionPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(RegionSelectionService.SelectedRegion))
        {
            return;
        }

        OnPropertyChanged(nameof(SelectedRegion));
        if (!_regionInitialized)
        {
            return;
        }

        _authToken.ResetForRegionChange();
        PlatformApi.SessionStation.ResetForRegionChange();
        _host.NavigateHost();
    }
}
