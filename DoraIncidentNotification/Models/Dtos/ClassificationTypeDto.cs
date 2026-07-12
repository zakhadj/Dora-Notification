namespace DoraIncidentNotification.Models.Dtos;

/// <summary>
/// Maps to schema $defs.ClassificationType: one instance per criterion checked in field 2.5,
/// carrying only the sub-fields that belong to that specific criterion (section 11).
/// </summary>
public sealed class ClassificationTypeDto
{
    public string? ClassificationCriterion { get; set; }

    /// <summary>geographical_spread (2.6).</summary>
    public List<string>? CountryCodeMaterialityThresholds { get; set; }

    /// <summary>geographical_spread (3.18).</summary>
    public List<string>? MemberStatesImpactType { get; set; }

    /// <summary>geographical_spread (3.19).</summary>
    public string? MemberStatesImpactTypeDescription { get; set; }

    /// <summary>data_losses (3.20).</summary>
    public List<string>? DataLosseMaterialityThresholds { get; set; }

    /// <summary>data_losses (3.21).</summary>
    public string? DataLossesDescription { get; set; }

    /// <summary>reputational_impact (3.13).</summary>
    public List<string>? ReputationalImpactType { get; set; }

    /// <summary>reputational_impact (3.14).</summary>
    public string? ReputationalImpactDescription { get; set; }

    /// <summary>economic_impact (4.12).</summary>
    public string? EconomicImpactMaterialityThreshold { get; set; }
}
