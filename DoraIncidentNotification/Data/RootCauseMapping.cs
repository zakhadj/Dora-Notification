namespace DoraIncidentNotification.Data;

/// <summary>
/// Maps field 4.2 (rootCausesDetailedClassification) trigger values to the field 4.3
/// (rootCausesAdditionalClassification) options they unlock, per spec section 8. Only four of
/// the 28 detailed causes are triggers; the union of all trigger groups below covers all 18
/// values of the 4.3 catalog (cross-checked against Models/Enums.cs EnumKey.RootCausesAdditionalClassification).
/// </summary>
public static class RootCauseMapping
{
    public static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> TriggerToAllowed =
        new Dictionary<string, IReadOnlyList<string>>
        {
            ["process_failure_insufficient_monitoring_or_failure_of_monitoring_and_control"] =
            [
                "monitoring_of_policy_adherence",
                "monitoring_of_third-party_service_providers",
                "monitoring_and_verification_of_remediation_of_vulnerabilities",
                "identity_and_access_management",
                "encryption_and_cryptography",
                "logging",
            ],

            ["process_failure_ICT_risk_management_process_failure"] =
            [
                "failure_in_specifying_accurate_risk_tolerance_levels",
                "insufficient_vulnerability_and_threat_assessments",
                "inadequate_risk_treatment_measures",
                "poor_management_of_residual_ict_risks",
            ],

            ["process_failure_insufficient_or_failure_of_ict_operations_and_ict_security_operations"] =
            [
                "vulnerability_and_patch_management",
                "change_management",
                "capacity_and_performance_management",
                "ict_asset_management_and_information_classification",
                "backup_and_restore",
                "error_handling",
            ],

            ["process_failure_inadequate_ict_systems_acquisition_development_and_maintenance"] =
            [
                "inadequate_ict_systems_acquisition_development_and_maintenance",
                "insufficient_or_failure_of_software_testing",
            ],
        };

    /// <summary>The 4.2 values that, when selected, make 4.3 required/visible and filter its options.</summary>
    public static IEnumerable<string> Triggers => TriggerToAllowed.Keys;

    /// <summary>True if any currently selected 4.2 value is a 4.3 trigger.</summary>
    public static bool AnyTriggerSelected(IEnumerable<string> selectedDetailedCauses) =>
        selectedDetailedCauses.Any(TriggerToAllowed.ContainsKey);

    /// <summary>Union of allowed 4.3 options for whichever trigger values are currently selected in 4.2.</summary>
    public static IReadOnlyList<string> AllowedOptionsFor(IEnumerable<string> selectedDetailedCauses)
    {
        var result = new List<string>();
        foreach (var trigger in selectedDetailedCauses)
        {
            if (!TriggerToAllowed.TryGetValue(trigger, out var allowed))
            {
                continue;
            }

            foreach (var option in allowed)
            {
                if (!result.Contains(option))
                {
                    result.Add(option);
                }
            }
        }

        return result;
    }
}
