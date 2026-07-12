namespace DoraIncidentNotification.Models.Dtos;

/// <summary>
/// Maps to schema $defs.ImpactAssessment (root impactAssessment). Property order matches the
/// oracle sample (see IncidentDto for why property order is kept aligned at all).
/// </summary>
public sealed class ImpactAssessmentDto
{
    public bool? HasImpactOnRelevantClients { get; set; }

    public string? CriticalServicesAffected { get; set; }

    public string? AffectedFunctionalAreas { get; set; }

    public string? IsAffectedInfrastructureComponents { get; set; }

    public string? AffectedInfrastructureComponents { get; set; }

    public string? IsImpactOnFinancialInterest { get; set; }

    public ServiceImpactDto? ServiceImpact { get; set; }

    public AffectedAssetsDto? AffectedAssets { get; set; }
}
