namespace DoraIncidentNotification.Models;

/// <summary>Editor widget kind for a field, per spec section 5. Drives DataTemplateSelector.</summary>
public enum FieldType
{
    Text,
    TextArea,
    DateTimeUtc,
    Duration,
    Integer,
    Decimal,
    Percentage,
    Bool,
    TriState,
    EnumSingle,
    EnumMulti,
    CountryMulti,
    EntitySelector,
    Lei,
    InternalCode,
    ActualEstimateTriple,
    Phone,
}

/// <summary>Cumulative block a field belongs to, per spec section 4.</summary>
public enum FieldBlock
{
    General = 1,
    Initial = 2,
    Intermediate = 3,
    Final = 4,
}

/// <summary>
/// Submission types a field is unconditionally required in (the "RequiredIn" registry column).
/// Flags so the legend's O/F/I codes (spec section 6.1) map directly: O = Initial|Intermediate|Final,
/// F = Final, I = Intermediate|Final, conditional/optional fields use None here and rely on RequiredWhen.
/// </summary>
[Flags]
public enum SubmissionType
{
    None = 0,
    Initial = 1,
    Intermediate = 2,
    Final = 4,
    Reclassified = 8,
}

/// <summary>Conversion between the single active <see cref="SubmissionType"/> and field 1.1's JSON value.</summary>
public static class SubmissionTypeExtensions
{
    public static string ToJsonValue(this SubmissionType type) => type switch
    {
        SubmissionType.Initial => "initial_notification",
        SubmissionType.Intermediate => "intermediate_report",
        SubmissionType.Final => "final_report",
        SubmissionType.Reclassified => "major_incident_reclassified_as_non-major",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Not a single submission type."),
    };

    public static SubmissionType ParseSubmissionType(string? jsonValue) => jsonValue switch
    {
        "initial_notification" => SubmissionType.Initial,
        "intermediate_report" => SubmissionType.Intermediate,
        "final_report" => SubmissionType.Final,
        "major_incident_reclassified_as_non-major" => SubmissionType.Reclassified,
        _ => SubmissionType.Initial,
    };
}
