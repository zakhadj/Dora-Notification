namespace DoraIncidentNotification.Data;

/// <summary>One of the group's pre-registered entities, per spec section 7.</summary>
public sealed record ProBtpEntity(string Name, string Lei);

/// <summary>
/// The six group entities offered by the 1.6 entity selector, with their LEIs. Selecting one
/// auto-fills 1.5 (affected entity name), 1.6 (LEI), and 1.13/1.14 (ultimate parent name/LEI).
/// </summary>
public static class ProBtpEntities
{
    public static readonly IReadOnlyList<ProBtpEntity> All =
    [
        new("BTP Prévoyance", "969500FVIB819A1ZWJ75"),
        new("Prodigeo", "969500BYMM9MB6RU8Z36"),
        new("RegardBTP", "969500JL6HGAW5RUOF45"),
        new("PRO BTP Finance", "969500NV1KESDG5G9V85"),
        new("SAF BTP Vie", "969500K86Y6G26I44279"),
        new("SAF BTP IARD", "9695002KWO0NKA88EN81"),
    ];

    /// <summary>
    /// The ultimate parent undertaking of the group is always an insurance entity (BTP Prévoyance),
    /// confirmed business rule. 1.13/1.14 default to this when an entity is selected in 1.6, but
    /// 1.14 (LEI) stays editable since the parent can differ in general.
    /// </summary>
    public static readonly ProBtpEntity UltimateParentDefault = All[0];
}
