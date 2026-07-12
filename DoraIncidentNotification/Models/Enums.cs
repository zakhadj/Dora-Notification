namespace DoraIncidentNotification.Models;

/// <summary>
/// Keys into <see cref="EnumCatalog"/>. Names are plain C# identifiers; the underlying
/// JSON values are not (several contain hyphens, e.g. "cybersecurity-related"), which is
/// why values are looked up as strings rather than represented as C# enum members.
/// </summary>
public enum EnumKey
{
    IncidentSubmission,
    ReportCurrency,
    AffectedEntityType,
    IncidentDiscovery,
    ClassificationCriterion,
    CountryCode,
    MemberStatesImpactType,
    DataLosseMaterialityThresholds,
    ReputationalImpactType,
    IncidentClassification,
    ThreatTechniques,
    YesNoUnknown,
    ReportingToOtherAuthorities,
    NumbersActualEstimate,
    InformationDurationServiceDowntimeActualOrEstimate,
    RootCauseHLClassification,
    RootCausesDetailedClassification,
    RootCausesAdditionalClassification,
}

/// <summary>
/// All controlled vocabularies from the IR-1.3.0 schema. Values are taken verbatim from
/// the embedded schema (not from the prompt's prose annexes, which contain at least one
/// stale count) so the UI can never offer a value the schema would reject. Option labels
/// in the UI show these raw values as-is (per the mockup), not French paraphrases.
/// </summary>
public static class EnumCatalog
{
    private static readonly Dictionary<EnumKey, IReadOnlyList<string>> Values = new()
    {
        [EnumKey.IncidentSubmission] =
        [
            "initial_notification", "intermediate_report", "final_report",
            "major_incident_reclassified_as_non-major",
        ],

        [EnumKey.ReportCurrency] =
        [
            "EUR", "BGN", "CZK", "DKK", "HUF", "PLN", "RON", "ISK", "CHF", "NOK", "SEK",
        ],

        [EnumKey.AffectedEntityType] =
        [
            "credit_institution", "payment_institution", "exempted_payment_institution",
            "account_information_service_provider", "electronic_money_institution",
            "exempted_electronic_money_institution", "investment_firm",
            "crypto-asset_service_provider", "issuer_of_asset-referenced_tokens",
            "central_securities_depository", "central_counterparty", "trading_venue",
            "trade_repository", "manager_of_alternative_investment_fund", "management_company",
            "data_reporting_service_provider", "insurance_and_reinsurance_undertaking",
            "insurance_intermediary_reinsurance_intermediary_and_ancillary_insurance_intermediary",
            "institution_for_occupational_retirement_provision", "credit_rating_agency",
            "administrator_of_critical_benchmarks", "crowdfunding_service_provider",
            "securitisation_repository",
        ],

        [EnumKey.IncidentDiscovery] =
        [
            "it_security", "staff", "internal_audit", "external_audit", "clients",
            "financial_counterparts", "third-party_provider", "attacker", "monitoring_systems",
            "authority_agency_law_enforcement_body", "other",
        ],

        [EnumKey.ClassificationCriterion] =
        [
            "clients_financial_counterparts_and_transactions_affected", "geographical_spread",
            "data_losses", "critical_services_affected", "economic_impact",
            "reputational_impact", "duration_and_service_downtime",
        ],

        [EnumKey.CountryCode] =
        [
            "AT", "BE", "BG", "HR", "CY", "CZ", "DK", "EE", "ES", "FI", "FR", "DE", "GR", "HU",
            "IS", "IE", "IT", "LI", "LT", "LU", "LV", "MT", "NL", "NO", "PL", "PT", "RO", "SE",
            "SI", "SK",
        ],

        [EnumKey.MemberStatesImpactType] =
        [
            "clients", "financial_counterparts", "branch_of_the_financial_entity",
            "financial_entities_within_the_group_carrying_out_activities_in_the_respective_member_state",
            "financial_market_infrastructure",
            "third-party_providers_that_may_be_common_to_other_financial_entities",
        ],

        [EnumKey.DataLosseMaterialityThresholds] =
        [
            "availability", "authenticity", "integrity", "confidentiality",
        ],

        [EnumKey.ReputationalImpactType] =
        [
            "the_major_ict-related_incident_has_been_reflected_in_the_media",
            "the_major_ict-related_incident_has_resulted_in_repetitive_complaints_from_different_clients_or_financial_counterparts_on_client-facing_services_or_critical_business_relationships",
            "the_financial_entity_will_not_be_able_to_or_is_likely_not_to_be_able_to_meet_regulatory_requirements_as_a_result_of_the_major_ict-related_incident",
            "the_financial_entity_will_or_is_likely_to_lose_clients_or_financial_counterparts_with_a_material_impact_on_its_business_as_a_result_of_the_major_ict-related_incident",
        ],

        [EnumKey.IncidentClassification] =
        [
            "cybersecurity-related", "process_failure", "system_failure", "external_event",
            "payment-related", "other",
        ],

        [EnumKey.ThreatTechniques] =
        [
            "social_engineering_including_phishing", "ddos", "identity_theft",
            "data_encryption_for_impact_including_ransomware", "resource_hijacking",
            "data_exfiltration_and_manipulation_including_identity_theft", "data_destruction",
            "defacement", "supply-chain_attack", "other",
        ],

        [EnumKey.YesNoUnknown] =
        [
            "yes", "no", "information_not_available",
        ],

        [EnumKey.ReportingToOtherAuthorities] =
        [
            "police_law_enforcement", "csirt", "data_protection_authority",
            "national_cybersecurity_agency", "none", "other",
        ],

        [EnumKey.NumbersActualEstimate] =
        [
            "actual_figures_for_clients_affected", "actual_figures_for_financial_counterparts_affected",
            "actual_figures_for_transactions_affected", "estimates_for_clients_affected",
            "estimates_for_financial_counterparts_affected", "estimates_for_transactions_affected",
            "no_impact_on_clients", "no_impact_on_financial_counterparts", "no_impact_on_transactions",
        ],

        [EnumKey.InformationDurationServiceDowntimeActualOrEstimate] =
        [
            "actual_figures", "estimates", "actual_figures_and_estimates", "no_information_available",
        ],

        [EnumKey.RootCauseHLClassification] =
        [
            "malicious_actions", "process_failure", "system_failure_malfunction", "human_error",
            "external_event",
        ],

        // 28 values per the embedded schema (the prompt's own prose annex miscounts this as 27).
        [EnumKey.RootCausesDetailedClassification] =
        [
            "malicious_actions_deliberate_internal_actions",
            "malicious_actions_deliberate_physical_damage_manipulation_theft",
            "malicious_actions_fraudulent_actions",
            "process_failure_insufficient_monitoring_or_failure_of_monitoring_and_control",
            "process_failure_insufficient_unclear_roles_and_responsibilities",
            "process_failure_ICT_risk_management_process_failure",
            "process_failure_insufficient_or_failure_of_ict_operations_and_ict_security_operations",
            "process_failure_insufficient_or_failure_of_ict_project_management",
            "process_failure_inadequacy_of_internal_policies_procedures_and_documentation",
            "process_failure_inadequate_ict_systems_acquisition_development_and_maintenance",
            "process_failure_other",
            "system_failure_hardware_capacity_and_performance",
            "system_failure_hardware_maintenance",
            "system_failure_hardware_obsolescence_ageing",
            "system_failure_software_compatibility_configuration",
            "system_failure_software_performance",
            "system_failure_network_configuration",
            "system_failure_physical_damage",
            "system_failure_other",
            "human_error_omission",
            "human_error_mistake",
            "human_error_skills_knowledge",
            "human_error_inadequate_human_resources",
            "human_error_miscommunication",
            "human_error_other",
            "external_event_natural_disasters_force_majeure",
            "external_event_third-party_failures",
            "external_event_other",
        ],

        // 18 values, all referenced from Data/RootCauseMapping.cs which filters this set per field 4.2.
        [EnumKey.RootCausesAdditionalClassification] =
        [
            "monitoring_of_policy_adherence", "monitoring_of_third-party_service_providers",
            "monitoring_and_verification_of_remediation_of_vulnerabilities",
            "identity_and_access_management", "encryption_and_cryptography", "logging",
            "failure_in_specifying_accurate_risk_tolerance_levels",
            "insufficient_vulnerability_and_threat_assessments", "inadequate_risk_treatment_measures",
            "poor_management_of_residual_ict_risks", "vulnerability_and_patch_management",
            "change_management", "capacity_and_performance_management",
            "ict_asset_management_and_information_classification", "backup_and_restore",
            "error_handling", "inadequate_ict_systems_acquisition_development_and_maintenance",
            "insufficient_or_failure_of_software_testing",
        ],
    };

    public static IReadOnlyList<string> Options(EnumKey key) => Values[key];
}

/// <summary>
/// The three fixed per-category option sets backing field 3.12 (<see cref="FieldType.ActualEstimateTriple"/>).
/// Each is a subset of <see cref="EnumKey.NumbersActualEstimate"/>.
/// </summary>
public static class ActualEstimateGroups
{
    public static readonly IReadOnlyList<string> Clients =
        ["actual_figures_for_clients_affected", "estimates_for_clients_affected", "no_impact_on_clients"];

    public static readonly IReadOnlyList<string> Transactions =
        ["actual_figures_for_transactions_affected", "estimates_for_transactions_affected", "no_impact_on_transactions"];

    public static readonly IReadOnlyList<string> FinancialCounterparts =
        ["actual_figures_for_financial_counterparts_affected", "estimates_for_financial_counterparts_affected", "no_impact_on_financial_counterparts"];
}
