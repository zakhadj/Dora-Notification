using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using DoraIncidentNotification.Models;
using DoraIncidentNotification.Models.Dtos;

namespace DoraIncidentNotification.Services;

/// <summary>
/// Builds the IR-1.3.0 DTO tree from live field values and serializes it. Only renders
/// properties that have a real value (schema has additionalProperties: false everywhere, and
/// section 11 requires omitting blank/unset fields rather than writing null or ""), with the
/// single deliberate exception of field 2.8 (see <see cref="IncidentDto.OriginatesFromThirdPartyProvider"/>).
/// </summary>
public sealed class JsonExportService
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        // System.Text.Json's default encoder is HTML-safe and writes the plus sign as a
        // 6-character unicode escape, even though this file is never embedded in HTML/JS - it
        // just needs the phone numbers (1.9/1.12) to read as plain text. UnsafeRelaxedJsonEscaping
        // still escapes what JSON syntax actually requires (quotes, backslash, control characters).
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>Builds the full DTO tree. <paramref name="lookup"/> supplies every field's current value.</summary>
    public IncidentReportDto BuildDto(IFieldValueLookup lookup, IReadOnlyList<EntityDto> affectedEntities)
    {
        var dto = new IncidentReportDto
        {
            IncidentSubmission = NullIfEmpty(lookup.GetString("1.1")),
            ReportCurrency = NullIfEmpty(lookup.GetString("1.15")),
            SubmittingEntity = BuildSubmittingEntity(lookup),
            AffectedEntity = affectedEntities.Count > 0 ? affectedEntities.ToList() : null,
            UltimateParentUndertaking = BuildUltimateParent(lookup),
            PrimaryContact = BuildContact(lookup, "1.7", "1.8", "1.9"),
            SecondaryContact = BuildContact(lookup, "1.10", "1.11", "1.12"),
            Incident = BuildIncident(lookup),
            ImpactAssessment = BuildImpactAssessment(lookup),
            ReportingToOtherAuthorities = NullIfEmpty(lookup.GetList("3.31")),
            ReportingToOtherAuthoritiesOther = NullIfEmpty(lookup.GetString("3.32")),
            InformationDurationServiceDowntimeActualOrEstimate = NullIfEmpty(lookup.GetString("3.17")),
        };

        return dto;
    }

    public string Serialize(IncidentReportDto dto) => JsonSerializer.Serialize(dto, Options);

    private static EntityDto BuildSubmittingEntity(IFieldValueLookup lookup) => new()
    {
        EntityType = "SUBMITTING_ENTITY",
        Name = NullIfEmpty(lookup.GetString("1.2")),
        Lei = NullIfEmpty(lookup.GetString("1.3a")),
        Code = NullIfEmpty(lookup.GetString("1.3b")),
    };

    private static EntityDto? BuildUltimateParent(IFieldValueLookup lookup)
    {
        var name = NullIfEmpty(lookup.GetString("1.13"));
        var lei = NullIfEmpty(lookup.GetString("1.14"));
        if (name is null && lei is null)
        {
            return null;
        }

        return new EntityDto
        {
            EntityType = "ULTIMATE_PARENT_UNDERTAKING_ENTITY",
            Name = name,
            Lei = lei,
        };
    }

    private static ContactDto? BuildContact(IFieldValueLookup lookup, string nameRef, string emailRef, string phoneRef)
    {
        var name = NullIfEmpty(lookup.GetString(nameRef));
        var email = NullIfEmpty(lookup.GetString(emailRef));
        var phone = NullIfEmpty(lookup.GetString(phoneRef));
        if (name is null && email is null && phone is null)
        {
            return null;
        }

        return new ContactDto { Name = name, Email = email, Phone = phone };
    }

    private static IncidentDto BuildIncident(IFieldValueLookup lookup)
    {
        var incidentType = BuildIncidentType(lookup);
        var rootCauseHl = NullIfEmpty(lookup.GetList("4.1"));
        var rootCauseDetailed = NullIfEmpty(lookup.GetList("4.2"));
        var rootCauseAdditional = NullIfEmpty(lookup.GetList("4.3"));

        return new IncidentDto
        {
            FinancialEntityCode = NullIfEmpty(lookup.GetString("2.1")),
            DetectionDateTime = NullIfEmpty(lookup.GetString("2.2")),
            ClassificationDateTime = NullIfEmpty(lookup.GetString("2.3")),
            IncidentDescription = NullIfEmpty(lookup.GetString("2.4")),
            // Field 2.8 is the one deliberate exception to "omit when blank" (spec section 11):
            // its intentional empty value is the literal empty string, never an omitted property.
            OriginatesFromThirdPartyProvider = lookup.GetString("2.8") ?? string.Empty,
            ClassificationTypes = BuildClassificationTypes(lookup),
            IsBusinessContinuityActivated = lookup.GetBool("2.9"),
            IncidentOccurrenceDateTime = NullIfEmpty(lookup.GetString("3.2")),
            IncidentDuration = NullIfEmpty(lookup.GetString("3.15")),
            IncidentDiscovery = NullIfEmpty(lookup.GetString("2.7")),
            CompetentAuthorityCode = NullIfEmpty(lookup.GetString("3.1")),
            IncidentType = incidentType,
            RootCauseHLClassification = rootCauseHl,
            RootCausesDetailedClassification = rootCauseDetailed,
            RootCausesAdditionalClassification = rootCauseAdditional,
            RootCausesOther = NullIfEmpty(lookup.GetString("4.4")),
            RootCausesInformation = NullIfEmpty(lookup.GetString("4.5")),
            RootCauseAddressingDateTime = NullIfEmpty(lookup.GetString("4.7")),
            IncidentResolutionSummary = NullIfEmpty(lookup.GetString("4.6")),
            IncidentResolutionDateTime = NullIfEmpty(lookup.GetString("4.8")),
            IncidentResolutionVsPlannedImplementation = NullIfEmpty(lookup.GetString("4.9")),
            AssessmentOfRiskToCriticalFunctions = NullIfEmpty(lookup.GetString("4.10")),
            InformationRelevantToResolutionAuthorities = NullIfEmpty(lookup.GetString("4.11")),
            GrossAmountIndirectDirectCosts = ParseDouble(lookup.GetString("4.13")),
            FinancialRecoveriesAmount = ParseDouble(lookup.GetString("4.14")),
            RecurringNonMajorIncidentsDescription = NullIfEmpty(lookup.GetString("4.15")),
            RecurringIncidentDate = NullIfEmpty(lookup.GetString("4.16")),
            OtherInformation = NullIfEmpty(lookup.GetString("2.10")),
        };
    }

    private static IncidentTypeDto? BuildIncidentType(IFieldValueLookup lookup)
    {
        var classification = NullIfEmpty(lookup.GetList("3.23"));
        var otherClassification = NullIfEmpty(lookup.GetString("3.24"));
        var threats = NullIfEmpty(lookup.GetList("3.25"));
        var otherThreats = NullIfEmpty(lookup.GetString("3.26"));
        var ioc = NullIfEmpty(lookup.GetString("3.35"));

        if (classification is null && otherClassification is null && threats is null && otherThreats is null && ioc is null)
        {
            return null;
        }

        return new IncidentTypeDto
        {
            IncidentClassification = classification,
            OtherIncidentClassification = otherClassification,
            ThreatTechniques = threats,
            OtherThreatTechniques = otherThreats,
            IndicatorsOfCompromise = ioc,
        };
    }

    /// <summary>
    /// One ClassificationType object per criterion checked in 2.5, carrying only the
    /// sub-fields that belong to that criterion (spec section 11).
    /// </summary>
    private static List<ClassificationTypeDto>? BuildClassificationTypes(IFieldValueLookup lookup)
    {
        var criteria = lookup.GetList("2.5");
        if (criteria.Count == 0)
        {
            return null;
        }

        var result = new List<ClassificationTypeDto>();
        foreach (var criterion in criteria)
        {
            var entry = new ClassificationTypeDto { ClassificationCriterion = criterion };
            switch (criterion)
            {
                case "geographical_spread":
                    entry.CountryCodeMaterialityThresholds = NullIfEmpty(lookup.GetList("2.6"));
                    entry.MemberStatesImpactType = NullIfEmpty(lookup.GetList("3.18"));
                    entry.MemberStatesImpactTypeDescription = NullIfEmpty(lookup.GetString("3.19"));
                    break;
                case "data_losses":
                    entry.DataLosseMaterialityThresholds = NullIfEmpty(lookup.GetList("3.20"));
                    entry.DataLossesDescription = NullIfEmpty(lookup.GetString("3.21"));
                    break;
                case "reputational_impact":
                    entry.ReputationalImpactType = NullIfEmpty(lookup.GetList("3.13"));
                    entry.ReputationalImpactDescription = NullIfEmpty(lookup.GetString("3.14"));
                    break;
                case "economic_impact":
                    entry.EconomicImpactMaterialityThreshold = NullIfEmpty(lookup.GetString("4.12"));
                    break;
            }

            result.Add(entry);
        }

        return result;
    }

    private static ImpactAssessmentDto? BuildImpactAssessment(IFieldValueLookup lookup)
    {
        var serviceImpact = BuildServiceImpact(lookup);
        var affectedAssets = BuildAffectedAssets(lookup);
        var criticalServices = NullIfEmpty(lookup.GetString("3.22"));
        var functionalAreas = NullIfEmpty(lookup.GetString("3.27"));
        var isAffectedInfra = NullIfEmpty(lookup.GetString("3.28"));
        var affectedInfra = NullIfEmpty(lookup.GetString("3.29"));
        var isFinancialInterest = NullIfEmpty(lookup.GetString("3.30"));
        var hasImpact = lookup.GetBool("3.8");

        if (serviceImpact is null && affectedAssets is null && criticalServices is null && functionalAreas is null
            && isAffectedInfra is null && affectedInfra is null && isFinancialInterest is null && hasImpact is null)
        {
            return null;
        }

        return new ImpactAssessmentDto
        {
            HasImpactOnRelevantClients = hasImpact,
            ServiceImpact = serviceImpact,
            CriticalServicesAffected = criticalServices,
            AffectedAssets = affectedAssets,
            AffectedFunctionalAreas = functionalAreas,
            IsAffectedInfrastructureComponents = isAffectedInfra,
            AffectedInfrastructureComponents = affectedInfra,
            IsImpactOnFinancialInterest = isFinancialInterest,
        };
    }

    private static ServiceImpactDto? BuildServiceImpact(IFieldValueLookup lookup)
    {
        var restoration = NullIfEmpty(lookup.GetString("3.3"));
        var downtime = NullIfEmpty(lookup.GetString("3.16"));
        var isTemporary = lookup.GetBool("3.33");
        var description = NullIfEmpty(lookup.GetString("3.34"));

        if (restoration is null && downtime is null && isTemporary is null && description is null)
        {
            return null;
        }

        return new ServiceImpactDto
        {
            ServiceRestorationDateTime = restoration,
            ServiceDowntime = downtime,
            IsTemporaryActionsMeasuresForRecovery = isTemporary,
            DescriptionOfTemporaryActionsMeasuresForRecovery = description,
        };
    }

    private static AffectedAssetsDto? BuildAffectedAssets(IFieldValueLookup lookup)
    {
        var clients = BuildNumberPercentage(lookup, "3.4", "3.5");
        var counterparts = BuildNumberPercentage(lookup, "3.6", "3.7");
        var transactions = BuildNumberPercentage(lookup, "3.9", "3.10");
        var value = ParseDouble(lookup.GetString("3.11"));
        var actualEstimate = NullIfEmpty(lookup.GetList("3.12"));

        if (clients is null && counterparts is null && transactions is null && value is null && actualEstimate is null)
        {
            return null;
        }

        return new AffectedAssetsDto
        {
            AffectedClients = clients,
            AffectedFinancialCounterparts = counterparts,
            AffectedTransactions = transactions,
            ValueOfAffectedTransactions = value,
            NumbersActualEstimate = actualEstimate,
        };
    }

    private static NumberPercentageDto? BuildNumberPercentage(IFieldValueLookup lookup, string numberRef, string percentageRef)
    {
        var number = ParseInt(lookup.GetString(numberRef));
        var percentage = ParseDouble(lookup.GetString(percentageRef));
        if (number is null && percentage is null)
        {
            return null;
        }

        return new NumberPercentageDto { Number = number, Percentage = percentage };
    }

    private static string? NullIfEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;

    private static List<string>? NullIfEmpty(IReadOnlyList<string> values) => values.Count == 0 ? null : values.ToList();

    private static double? ParseDouble(string? value) =>
        NullIfEmpty(value) is { } v ? double.Parse(v, CultureInfo.InvariantCulture) : null;

    private static int? ParseInt(string? value) =>
        NullIfEmpty(value) is { } v ? int.Parse(v, CultureInfo.InvariantCulture) : null;
}
