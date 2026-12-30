namespace GenesysWpf.Models;

public sealed record ApiListItem(string Id, string Display, bool? Joined = null)
{
    public override string ToString() => Display;
}
