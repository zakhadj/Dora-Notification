namespace DoraIncidentNotification.Models.Dtos;

/// <summary>Maps to the IR-1.3.0 schema root object. The full tree produced by JsonExportService.</summary>
public sealed class IncidentReportDto
{
    public string? IncidentSubmission { get; set; }

    public string? ReportCurrency { get; set; }

    public EntityDto? SubmittingEntity { get; set; }

    public List<EntityDto>? AffectedEntity { get; set; }

    public EntityDto? UltimateParentUndertaking { get; set; }

    public ContactDto? PrimaryContact { get; set; }

    public ContactDto? SecondaryContact { get; set; }

    public IncidentDto? Incident { get; set; }

    public ImpactAssessmentDto? ImpactAssessment { get; set; }

    public List<string>? ReportingToOtherAuthorities { get; set; }

    public string? ReportingToOtherAuthoritiesOther { get; set; }

    public string? InformationDurationServiceDowntimeActualOrEstimate { get; set; }
}
