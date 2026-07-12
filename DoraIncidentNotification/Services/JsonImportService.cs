using System.Globalization;
using System.Text.Json;
using DoraIncidentNotification.Models;
using DoraIncidentNotification.Models.Dtos;

namespace DoraIncidentNotification.Services;

/// <summary>Result of importing a JSON file: the flat field store plus the raw affected-entity list.</summary>
public sealed record ImportResult(FieldValueStore Values, List<EntityDto> AffectedEntities);

/// <summary>
/// Deserializes an IR-1.3.0 JSON file and projects it into a <see cref="FieldValueStore"/>, the
/// inverse of <see cref="JsonExportService.BuildDto"/>. Tolerant of partial/legacy files per
/// spec section 13: unknown properties are ignored (System.Text.Json's default) and absent
/// fields simply leave the corresponding store entry unset.
/// </summary>
public sealed class JsonImportService
{
    public IncidentReportDto Deserialize(string json) =>
        JsonSerializer.Deserialize<IncidentReportDto>(json, JsonExportService.Options)
        ?? throw new JsonException("Empty or invalid IR-1.3.0 document.");

    public ImportResult Import(IncidentReportDto dto)
    {
        var store = new FieldValueStore
        {
            CurrentSubmissionType = SubmissionTypeExtensions.ParseSubmissionType(dto.IncidentSubmission),
        };

        store.SetString("1.1", dto.IncidentSubmission);
        store.SetString("1.15", dto.ReportCurrency);

        store.SetString("1.2", dto.SubmittingEntity?.Name);
        store.SetString("1.3a", dto.SubmittingEntity?.Lei);
        store.SetString("1.3b", dto.SubmittingEntity?.Code);

        store.SetString("1.13", dto.UltimateParentUndertaking?.Name);
        store.SetString("1.14", dto.UltimateParentUndertaking?.Lei);

        store.SetString("1.7", dto.PrimaryContact?.Name);
        store.SetString("1.8", dto.PrimaryContact?.Email);
        store.SetString("1.9", dto.PrimaryContact?.Phone);
        store.SetString("1.10", dto.SecondaryContact?.Name);
        store.SetString("1.11", dto.SecondaryContact?.Email);
        store.SetString("1.12", dto.SecondaryContact?.Phone);

        var incident = dto.Incident;
        store.SetString("2.1", incident?.FinancialEntityCode);
        store.SetString("2.2", incident?.DetectionDateTime);
        store.SetString("2.3", incident?.ClassificationDateTime);
        store.SetString("2.4", incident?.IncidentDescription);
        store.SetString("2.7", incident?.IncidentDiscovery);
        store.SetString("2.8", incident?.OriginatesFromThirdPartyProvider);
        store.SetBool("2.9", incident?.IsBusinessContinuityActivated);
        store.SetString("2.10", incident?.OtherInformation);

        store.SetString("3.1", incident?.CompetentAuthorityCode);
        store.SetString("3.2", incident?.IncidentOccurrenceDateTime);
        store.SetString("3.15", incident?.IncidentDuration);

        var classificationTypes = incident?.ClassificationTypes;
        store.SetList("2.5", classificationTypes?.Select(c => c.ClassificationCriterion ?? string.Empty) ?? []);

        var geo = FindCriterion(classificationTypes, "geographical_spread");
        store.SetList("2.6", geo?.CountryCodeMaterialityThresholds ?? []);
        store.SetList("3.18", geo?.MemberStatesImpactType ?? []);
        store.SetString("3.19", geo?.MemberStatesImpactTypeDescription);

        var dataLosses = FindCriterion(classificationTypes, "data_losses");
        store.SetList("3.20", dataLosses?.DataLosseMaterialityThresholds ?? []);
        store.SetString("3.21", dataLosses?.DataLossesDescription);

        var reputational = FindCriterion(classificationTypes, "reputational_impact");
        store.SetList("3.13", reputational?.ReputationalImpactType ?? []);
        store.SetString("3.14", reputational?.ReputationalImpactDescription);

        var economic = FindCriterion(classificationTypes, "economic_impact");
        store.SetString("4.12", economic?.EconomicImpactMaterialityThreshold);

        var incidentType = incident?.IncidentType;
        store.SetList("3.23", incidentType?.IncidentClassification ?? []);
        store.SetString("3.24", incidentType?.OtherIncidentClassification);
        store.SetList("3.25", incidentType?.ThreatTechniques ?? []);
        store.SetString("3.26", incidentType?.OtherThreatTechniques);
        store.SetString("3.35", incidentType?.IndicatorsOfCompromise);

        store.SetList("4.1", incident?.RootCauseHLClassification ?? []);
        store.SetList("4.2", incident?.RootCausesDetailedClassification ?? []);
        store.SetList("4.3", incident?.RootCausesAdditionalClassification ?? []);
        store.SetString("4.4", incident?.RootCausesOther);
        store.SetString("4.5", incident?.RootCausesInformation);
        store.SetString("4.6", incident?.IncidentResolutionSummary);
        store.SetString("4.7", incident?.RootCauseAddressingDateTime);
        store.SetString("4.8", incident?.IncidentResolutionDateTime);
        store.SetString("4.9", incident?.IncidentResolutionVsPlannedImplementation);
        store.SetString("4.10", incident?.AssessmentOfRiskToCriticalFunctions);
        store.SetString("4.11", incident?.InformationRelevantToResolutionAuthorities);
        store.SetString("4.13", FormatNumber(incident?.GrossAmountIndirectDirectCosts));
        store.SetString("4.14", FormatNumber(incident?.FinancialRecoveriesAmount));
        store.SetString("4.15", incident?.RecurringNonMajorIncidentsDescription);
        store.SetString("4.16", incident?.RecurringIncidentDate);

        var impact = dto.ImpactAssessment;
        store.SetBool("3.8", impact?.HasImpactOnRelevantClients);
        store.SetString("3.22", impact?.CriticalServicesAffected);
        store.SetString("3.27", impact?.AffectedFunctionalAreas);
        store.SetString("3.28", impact?.IsAffectedInfrastructureComponents);
        store.SetString("3.29", impact?.AffectedInfrastructureComponents);
        store.SetString("3.30", impact?.IsImpactOnFinancialInterest);

        var serviceImpact = impact?.ServiceImpact;
        store.SetString("3.3", serviceImpact?.ServiceRestorationDateTime);
        store.SetString("3.16", serviceImpact?.ServiceDowntime);
        store.SetBool("3.33", serviceImpact?.IsTemporaryActionsMeasuresForRecovery);
        store.SetString("3.34", serviceImpact?.DescriptionOfTemporaryActionsMeasuresForRecovery);

        var assets = impact?.AffectedAssets;
        store.SetString("3.4", FormatNumber(assets?.AffectedClients?.Number));
        store.SetString("3.5", FormatNumber(assets?.AffectedClients?.Percentage));
        store.SetString("3.6", FormatNumber(assets?.AffectedFinancialCounterparts?.Number));
        store.SetString("3.7", FormatNumber(assets?.AffectedFinancialCounterparts?.Percentage));
        store.SetString("3.9", FormatNumber(assets?.AffectedTransactions?.Number));
        store.SetString("3.10", FormatNumber(assets?.AffectedTransactions?.Percentage));
        store.SetString("3.11", FormatNumber(assets?.ValueOfAffectedTransactions));
        store.SetList("3.12", assets?.NumbersActualEstimate ?? []);

        store.SetList("3.31", dto.ReportingToOtherAuthorities ?? []);
        store.SetString("3.32", dto.ReportingToOtherAuthoritiesOther);
        store.SetString("3.17", dto.InformationDurationServiceDowntimeActualOrEstimate);

        return new ImportResult(store, dto.AffectedEntity ?? []);
    }

    private static ClassificationTypeDto? FindCriterion(List<ClassificationTypeDto>? types, string criterion) =>
        types?.FirstOrDefault(t => t.ClassificationCriterion == criterion);

    private static string? FormatNumber(double? value) => value?.ToString(CultureInfo.InvariantCulture);

    private static string? FormatNumber(int? value) => value?.ToString(CultureInfo.InvariantCulture);
}
