namespace DoraIncidentNotification.Models.Dtos;

/// <summary>
/// Maps to schema $defs.Incident (root incident). Property order matches the oracle sample
/// (reference/DORA_IR_final_report_sample_v1.3.json) field-for-field: System.Text.Json
/// serializes object properties in declaration order, and the spec asks the generated JSON to
/// read the same as the reference file even though property order has no semantic meaning in
/// JSON itself.
/// </summary>
public sealed class IncidentDto
{
    public string? FinancialEntityCode { get; set; }

    public string? DetectionDateTime { get; set; }

    public string? ClassificationDateTime { get; set; }

    public string? IncidentOccurrenceDateTime { get; set; }

    public string? IncidentDuration { get; set; }

    public string? IncidentDescription { get; set; }

    public string? IncidentDiscovery { get; set; }

    public bool? IsBusinessContinuityActivated { get; set; }

    public string? OriginatesFromThirdPartyProvider { get; set; }

    public string? CompetentAuthorityCode { get; set; }

    public IncidentTypeDto? IncidentType { get; set; }

    public List<ClassificationTypeDto>? ClassificationTypes { get; set; }

    public List<string>? RootCauseHLClassification { get; set; }

    public List<string>? RootCausesDetailedClassification { get; set; }

    public List<string>? RootCausesAdditionalClassification { get; set; }

    public string? RootCausesOther { get; set; }

    public string? RootCausesInformation { get; set; }

    public string? RootCauseAddressingDateTime { get; set; }

    public string? IncidentResolutionSummary { get; set; }

    public string? IncidentResolutionDateTime { get; set; }

    public string? IncidentResolutionVsPlannedImplementation { get; set; }

    public string? AssessmentOfRiskToCriticalFunctions { get; set; }

    public string? InformationRelevantToResolutionAuthorities { get; set; }

    public double? GrossAmountIndirectDirectCosts { get; set; }

    public double? FinancialRecoveriesAmount { get; set; }

    public string? RecurringNonMajorIncidentsDescription { get; set; }

    public string? RecurringIncidentDate { get; set; }

    /// <summary>
    /// Field 2.10. Per spec section 11 this is the one field whose intentionally-empty value
    /// is the literal empty string rather than an omitted property: JsonExportService must
    /// assign "" here (never leave it null) when the user has not filled it in.
    /// </summary>
    public string? OtherInformation { get; set; }
}
