namespace GenesysWpf.Models;

public sealed record RegionOption(string Label, string Value);

public static class GenesysRegions
{
    public static IReadOnlyList<RegionOption> All { get; } =
    [
        new("Ireland - mypurecloud.ie", "mypurecloud.ie"),
        new("US East - mypurecloud.com", "mypurecloud.com"),
        new("US West - usw2.pure.cloud", "usw2.pure.cloud"),
        new("Canada - cac1.pure.cloud", "cac1.pure.cloud"),
        new("Sao Paulo - sae1.pure.cloud", "sae1.pure.cloud"),
        new("Mexico - mxc1.pure.cloud", "mxc1.pure.cloud"),
        new("Frankfurt - mypurecloud.de", "mypurecloud.de"),
        new("London - euw2.pure.cloud", "euw2.pure.cloud"),
        new("Zurich - euc2.pure.cloud", "euc2.pure.cloud"),
        new("UAE - mec1.pure.cloud", "mec1.pure.cloud"),
        new("Mumbai - aps1.pure.cloud", "aps1.pure.cloud"),
        new("Tokyo - mypurecloud.jp", "mypurecloud.jp"),
        new("Seoul - apne2.pure.cloud", "apne2.pure.cloud"),
        new("Osaka - apne3.pure.cloud", "apne3.pure.cloud"),
        new("Singapore - apse1.pure.cloud", "apse1.pure.cloud"),
        new("Sydney - mypurecloud.com.au", "mypurecloud.com.au")
    ];

    public static RegionOption FindOrDefault(string? value) =>
        All.FirstOrDefault(region => region.Value == value) ?? All[0];
}
