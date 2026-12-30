using GenesysWpf.Infrastructure;
using GenesysWpf.Models;

namespace GenesysWpf.Services.Framework;

/// <summary>
/// Single source of truth for the selected Genesys region, shared by the
/// WebView host, the Platform API client and the main ViewModel.
/// </summary>
public sealed class RegionSelectionService : ObservableObject
{
    private RegionOption _selectedRegion;

    public RegionSelectionService(string? initialRegion)
    {
        _selectedRegion = GenesysRegions.FindOrDefault(initialRegion);
    }

    public IReadOnlyList<RegionOption> Regions => GenesysRegions.All;

    public RegionOption SelectedRegion
    {
        get => _selectedRegion;
        set => SetProperty(ref _selectedRegion, value);
    }

    public string RegionValue => SelectedRegion.Value;
}
