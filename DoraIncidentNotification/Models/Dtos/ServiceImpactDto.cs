namespace DoraIncidentNotification.Models.Dtos;

/// <summary>Maps to schema $defs.ServiceImpact (impactAssessment.serviceImpact).</summary>
public sealed class ServiceImpactDto
{
    public string? ServiceRestorationDateTime { get; set; }

    public string? ServiceDowntime { get; set; }

    public bool? IsTemporaryActionsMeasuresForRecovery { get; set; }

    public string? DescriptionOfTemporaryActionsMeasuresForRecovery { get; set; }
}
