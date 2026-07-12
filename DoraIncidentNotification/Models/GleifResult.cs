namespace DoraIncidentNotification.Models;

public sealed record GleifResult(string Lei, string LegalName, IReadOnlyList<string> OtherNames)
{
    public string OtherNamesDisplay =>
        OtherNames.Count > 0 ? string.Join(" · ", OtherNames) : string.Empty;
}
