namespace DoraIncidentNotification.Models;

/// <summary>
/// Read access to the current state of all fields by registry Ref, used by
/// <see cref="FieldDefinition.RequiredWhen"/> predicates. Implemented by the ViewModel layer
/// (Phase 3) so Data/FieldRegistry.cs stays free of any ViewModel dependency.
/// </summary>
public interface IFieldValueLookup
{
    string? GetString(string fieldRef);

    IReadOnlyList<string> GetList(string fieldRef);

    /// <summary>
    /// Null means the bool toggle has never been touched (omitted on export); true/false are
    /// both explicit answers and must both round-trip (the oracle sample has at least one
    /// explicit "false": impactAssessment.hasImpactOnRelevantClients).
    /// </summary>
    bool? GetBool(string fieldRef);

    /// <summary>The submission type currently selected in the UI (field 1.1).</summary>
    SubmissionType CurrentSubmissionType { get; }
}

/// <summary>Content shown in the right-hand contextual help panel for a field.</summary>
public sealed record FieldHelp(
    string Title,
    string Description,
    string? Format = null,
    string? Note = null,
    string? InfoNote = null);

/// <summary>
/// Metadata for a single field, per spec section 4. One static list of these
/// (Data/FieldRegistry.cs) drives the entire UI; nothing is hardcoded per-field in XAML.
/// </summary>
public sealed record FieldDefinition(
    string Ref,
    string LabelFr,
    string JsonPath,
    FieldType Type,
    FieldBlock Block,
    EnumKey? EnumKey,
    SubmissionType RequiredIn,
    Func<IFieldValueLookup, bool>? RequiredWhen,
    object? Default,
    FieldHelp Help,
    string? Pattern = null);
