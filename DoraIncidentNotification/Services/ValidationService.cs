using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DoraIncidentNotification.Data;
using DoraIncidentNotification.Models;
using DoraIncidentNotification.ViewModels;
using NJsonSchema;

namespace DoraIncidentNotification.Services;

/// <summary>Outcome of validating a single field: whether it is currently required, and any error to show.</summary>
public sealed record FieldValidationResult(bool IsRequired, bool HasValue, string? ErrorMessage)
{
    public bool IsError => ErrorMessage is not null;
}

/// <summary>Outcome of the section 9 majeur-incident validator (voies A/B, UE 2025/302).</summary>
public sealed record MajeurResult(bool VoieA, bool VoieB, int OtherCriteriaCount, bool ThresholdsCrossed)
{
    public bool IsMajeur => VoieA || VoieB || ThresholdsCrossed;

    /// <summary>
    /// Confirmed (not just an indicator) when voie A applies (cybersecurity-related is a
    /// clear-cut, sufficient-alone criterion), or when an actual figure entered for 3.4, 3.5,
    /// 3.7, 3.10, 3.15 or 3.16 has crossed its own numeric activation threshold: real measured
    /// data settles the question regardless of whether the 2.5 checkbox or critical_services_affected
    /// were also ticked.
    /// </summary>
    public bool IsConfirmed => VoieA || ThresholdsCrossed;

    /// <summary>
    /// Voie B from checkboxes alone (critical_services_affected + 2 others), with none of the
    /// underlying numeric thresholds independently confirmed yet: treated as a strong indicator
    /// rather than a certainty, so the status reads "potentiel" instead of "confirmé".
    /// </summary>
    public bool IsPotential => VoieB && !IsConfirmed;

    public string StatusLabel => IsConfirmed
        ? "Caractère majeur confirmé"
        : VoieB
            ? "Incident majeur potentiel"
            : "Caractère majeur à confirmer";
}

/// <summary>
/// Field-level format/required validation, the majeur-incident validator, cross-field coherence
/// warnings (non-blocking), and the final JSON Schema gate (section 11) before saving.
/// </summary>
public sealed partial class ValidationService
{
    [GeneratedRegex(@"^[A-Z0-9]{18}[0-9]{2}$")]
    private static partial Regex LeiPattern();

    [GeneratedRegex(@"^\d{1,3}:(?:[01]\d|2[0-3]):[0-5]\d$")]
    private static partial Regex DurationPattern();

    [GeneratedRegex(@"^[A-Za-z0-9-]+$")]
    private static partial Regex InternalCodePattern();

    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}Z$")]
    private static partial Regex DateTimeUtcPattern();

    [GeneratedRegex(@"^\+?\d+$")]
    private static partial Regex PhonePattern();

    private static readonly JsonSchema Schema =
        JsonSchema.FromJsonAsync(InlineDefs(ReadEmbeddedSchemaJson())).GetAwaiter().GetResult();

    /// <summary>
    /// NJsonSchema (11.6.1) only fully resolves "$ref": "#/$defs/X" one hop from the document
    /// root: a $ref used directly on a root property resolves fine, but a $ref nested inside
    /// an array's "items" *within* an already-$ref'd $defs entry (e.g. root -> incident($ref
    /// Incident) -> classificationTypes.items($ref ClassificationType)) throws
    /// "schema reference path has not been resolved" at validation time. Confirmed by direct
    /// experiment: a root-level array-of-$ref resolves fine, the same pattern one level deeper
    /// does not, with or without the schema's "dependencies" keyword.
    ///
    /// Workaround: inline every "$defs" entry by substituting its content wherever it is
    /// referenced (recursively, since some $defs entries reference other $defs entries), so
    /// NJsonSchema never has to resolve a multi-hop $ref at all. This only affects the in-memory
    /// copy used for validation; it has no effect on the schema embedded/shipped or on any JSON
    /// the app produces (JSON data instances never contain $ref to begin with).
    /// </summary>
    private static string InlineDefs(string schemaJson)
    {
        var root = JsonNode.Parse(schemaJson) as JsonObject
            ?? throw new InvalidOperationException("Schema root is not a JSON object.");
        var defs = root["$defs"] as JsonObject
            ?? throw new InvalidOperationException("Schema has no $defs section.");

        var resolved = Resolve(root, defs, 0);
        return resolved!.ToJsonString();
    }

    /// <summary>
    /// Always returns a freshly-built, parent-less node tree (never reuses or reassigns a node
    /// that still belongs to its original container) so the result can be placed anywhere
    /// without JsonNode's "node already has a parent" guard tripping.
    /// </summary>
    private static JsonNode? Resolve(JsonNode? node, JsonObject defs, int depth)
    {
        if (node is null)
        {
            return null;
        }

        if (depth > 20)
        {
            throw new InvalidOperationException("Schema $ref inlining exceeded max depth (possible cycle in $defs).");
        }

        if (node is JsonObject obj)
        {
            if (obj.TryGetPropertyValue("$ref", out var refNode) && refNode is JsonValue refValue
                && refValue.TryGetValue(out string? refPath) && refPath is not null
                && refPath.StartsWith("#/$defs/", StringComparison.Ordinal))
            {
                var defName = refPath["#/$defs/".Length..];
                var target = defs[defName]
                    ?? throw new InvalidOperationException($"Unresolved $ref target: {refPath}");
                return Resolve(target.DeepClone(), defs, depth + 1);
            }

            var result = new JsonObject();
            foreach (var kvp in obj)
            {
                result[kvp.Key] = Resolve(kvp.Value?.DeepClone(), defs, depth + 1);
            }

            return result;
        }

        if (node is JsonArray arr)
        {
            var result = new JsonArray();
            foreach (var item in arr)
            {
                result.Add(Resolve(item?.DeepClone(), defs, depth + 1));
            }

            return result;
        }

        return node.DeepClone();
    }

    // ===================== Format validators =====================

    public static bool IsValidLei(string? value) => !string.IsNullOrEmpty(value) && LeiPattern().IsMatch(value);

    public static bool IsValidDuration(string? value) => !string.IsNullOrEmpty(value) && DurationPattern().IsMatch(value);

    /// <summary>Only the leading "+" and digits are allowed (no spaces, dots, dashes, parentheses).</summary>
    public static bool IsValidPhone(string? value) => !string.IsNullOrEmpty(value) && PhonePattern().IsMatch(value);

    public static bool IsValidInternalCode(string? value) => !string.IsNullOrEmpty(value) && InternalCodePattern().IsMatch(value);

    public static bool IsValidDateTimeUtc(string? value) => !string.IsNullOrEmpty(value) && DateTimeUtcPattern().IsMatch(value);

    public static bool IsValidPercentage(string? value) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) && d is >= 0 and <= 100;

    public static bool IsValidNonNegativeInteger(string? value) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i) && i >= 0;

    public static bool IsValidNonNegativeDecimal(string? value) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) && d >= 0;

    /// <summary>5 chiffres max dont 1 décimale, arrondi au supérieur (confirmed against the ACPR's own example: 150.45 -> 150.5).</summary>
    public static double RoundPercentageUp(double value) => Math.Ceiling(value * 10) / 10;

    /// <summary>True if the user wrote a bare yes/no instead of the required "name + identifier" content for field 2.8.</summary>
    public static bool LooksLikeBareYesNo(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        value.Trim().ToLowerInvariant() is "oui" or "yes" or "non" or "no";

    // ===================== Required-ness =====================

    public static bool IsRequired(FieldDefinition field, IFieldValueLookup lookup) =>
        (field.RequiredIn & lookup.CurrentSubmissionType) != 0 || (field.RequiredWhen?.Invoke(lookup) ?? false);

    /// <summary>
    /// Field-level validation: required-ness plus format, per the field's FieldType. Reads the
    /// current value straight off <paramref name="field"/> itself (not via lookup.Get*(field.Ref)),
    /// since per-entity fields (1.4/1.5/1.6) share one Ref across several FieldViewModel
    /// instances and would be ambiguous looked up by Ref alone. <paramref name="lookup"/> is
    /// used only to evaluate RequiredWhen against the *other*, globally-unique fields it depends on.
    /// </summary>
    public FieldValidationResult ValidateField(FieldViewModel field, IFieldValueLookup lookup)
    {
        var definition = field.Definition;
        var required = IsRequired(definition, lookup);

        if (definition.Type == FieldType.ActualEstimateTriple)
        {
            var selected = field.GetListValue();
            var hasValue = selected.Count > 0;
            if (required && !IsActualEstimateTripleComplete(selected))
            {
                return new FieldValidationResult(required, hasValue, "Les trois réponses (clients, transactions, contreparties) sont obligatoires.");
            }

            return new FieldValidationResult(required, hasValue, null);
        }

        if (IsMultiValueType(definition.Type))
        {
            // 2.5's chip list also offers "cybersecurity-related" merged in from 3.23 (voie A):
            // it is not a real classificationCriterion value, so it is never written into 2.5's
            // own SelectedValues, but selecting it does fully answer "what classifies this
            // incident" and must count as 2.5 being filled.
            var satisfiedByCyberVoieA = definition.Ref == "2.5" && lookup.GetList("3.23").Contains("cybersecurity-related");
            var hasValue = field.SelectedValues.Count > 0 || satisfiedByCyberVoieA;
            if (required && !hasValue)
            {
                return new FieldValidationResult(required, false, "Champ obligatoire.");
            }

            return new FieldValidationResult(required, hasValue, null);
        }

        if (definition.Type is FieldType.Bool or FieldType.TriState)
        {
            var hasValue = field.HasValue();
            if (required && !hasValue)
            {
                return new FieldValidationResult(required, false, "Champ obligatoire.");
            }

            return new FieldValidationResult(required, hasValue, null);
        }

        var text = field.TextValue;
        var isBlank = string.IsNullOrWhiteSpace(text);

        if (required && isBlank)
        {
            return new FieldValidationResult(required, false, "Champ obligatoire.");
        }

        if (!isBlank)
        {
            var formatError = ValidateFormat(definition, text!);
            if (formatError is not null)
            {
                return new FieldValidationResult(required, true, formatError);
            }

            if (definition.Type == FieldType.Phone)
            {
                var phoneError = ValidatePhoneLength(field);
                if (phoneError is not null)
                {
                    return new FieldValidationResult(required, true, phoneError);
                }
            }

            if (definition.Ref == "3.16" && IsServiceDowntimeExceedingIncidentDuration(text!, lookup.GetString("3.15")))
            {
                return new FieldValidationResult(required, true, "La durée de l'interruption de service est supérieure à la durée de l'incident.");
            }
        }

        return new FieldValidationResult(required, !isBlank, null);
    }

    /// <summary>3.16 (service downtime) must not exceed 3.15 (incident duration); both are "D:HH:MM" durations.</summary>
    private static bool IsServiceDowntimeExceedingIncidentDuration(string downtimeText, string? durationText)
    {
        if (string.IsNullOrWhiteSpace(durationText) || !IsValidDuration(downtimeText) || !IsValidDuration(durationText))
        {
            return false;
        }

        return ParseDurationMinutes(downtimeText) > ParseDurationMinutes(durationText);
    }

    private static string? ValidatePhoneLength(FieldViewModel field)
    {
        var local = field.PhoneLocalNumber;
        if (string.IsNullOrEmpty(local))
        {
            return null; // empty → covered by the required-ness check above
        }

        if (!local.All(char.IsDigit))
        {
            return "Le numéro local ne doit contenir que des chiffres.";
        }

        var country = field.SelectedPhoneCountry;
        if (local.Length < country.MinDigits || local.Length > country.MaxDigits)
        {
            return country.MinDigits == country.MaxDigits
                ? $"Longueur invalide pour {country.Name} (+{country.DialCode}) : {country.MinDigits} chiffres attendus ({local.Length} saisi)."
                : $"Longueur invalide pour {country.Name} (+{country.DialCode}) : {country.MinDigits}–{country.MaxDigits} chiffres attendus ({local.Length} saisi).";
        }

        return null;
    }

    private static int ParseDurationMinutes(string duration)
    {
        var parts = duration.Split(':');
        var days = int.Parse(parts[0], CultureInfo.InvariantCulture);
        var hours = int.Parse(parts[1], CultureInfo.InvariantCulture);
        var minutes = int.Parse(parts[2], CultureInfo.InvariantCulture);
        return ((days * 24) + hours) * 60 + minutes;
    }

    private static string? ValidateFormat(FieldDefinition field, string text)
    {
        if (field.Pattern is { } pattern && !Regex.IsMatch(text, pattern))
        {
            return $"Format invalide (attendu : {field.Pattern}).";
        }

        return field.Type switch
        {
            FieldType.Lei when !IsValidLei(text) => "LEI invalide : 20 caractères alphanumériques attendus, sans préfixe.",
            FieldType.Phone when !IsValidPhone(text) => "Format attendu +33123456789",
            FieldType.Duration when !IsValidDuration(text) => "Format attendu : Jours:Heures:Minutes (ex. 00:04:12).",
            FieldType.InternalCode when !IsValidInternalCode(text) => "Caractères autorisés : alphanumériques et tiret uniquement.",
            FieldType.DateTimeUtc when !IsValidDateTimeUtc(text) => "Format attendu : YYYY-MM-DDThh:mm:ssZ.",
            FieldType.Percentage when !IsValidPercentage(text) => "Pourcentage attendu entre 0 et 100, une décimale maximum.",
            FieldType.Integer when !IsValidNonNegativeInteger(text) => "Entier positif attendu, sans séparateur de milliers.",
            FieldType.Decimal when !IsValidNonNegativeDecimal(text) => "Nombre positif attendu, sans séparateur.",
            _ => null,
        };
    }

    private static bool IsMultiValueType(FieldType type) =>
        type is FieldType.EnumMulti or FieldType.CountryMulti;

    // ===================== Field 3.12 (ActualEstimateTriple) =====================

    public static bool IsActualEstimateTripleComplete(IReadOnlyList<string> selected) =>
        selected.Count(v => ActualEstimateGroups.Clients.Contains(v)) == 1 &&
        selected.Count(v => ActualEstimateGroups.Transactions.Contains(v)) == 1 &&
        selected.Count(v => ActualEstimateGroups.FinancialCounterparts.Contains(v)) == 1;

    // ===================== Majeur incident validator (section 9) =====================

    private const string ClientsCriterion = "clients_financial_counterparts_and_transactions_affected";
    private const string DurationCriterion = "duration_and_service_downtime";

    /// <summary>
    /// Voie B's "other criteria" count (UE 2025/302): for the two criteria with quantifiable
    /// activation thresholds, a criterion counts as retained if its 2.5 checkbox is ticked OR
    /// its own numeric threshold is crossed, whichever comes first - the checkbox alone isn't
    /// always ticked even when the underlying figures already justify it. The remaining four
    /// criteria (geographical_spread, data_losses, economic_impact, reputational_impact) have no
    /// numeric threshold specified here, so they stay purely checkbox-based.
    /// </summary>
    public static MajeurResult EvaluateMajeur(IFieldValueLookup lookup)
    {
        var voieA = lookup.GetList("3.23").Contains("cybersecurity-related");

        var criteria = lookup.GetList("2.5");
        var hasCriticalServices = criteria.Contains("critical_services_affected");

        var clientsThresholdCrossed =
            ParseDouble(lookup.GetString("3.4")) is > 100000 ||
            ParseDouble(lookup.GetString("3.5")) is > 10 ||
            ParseDouble(lookup.GetString("3.7")) is > 30 ||
            ParseDouble(lookup.GetString("3.10")) is > 10;
        var clientsCriterionRetained = criteria.Contains(ClientsCriterion) || clientsThresholdCrossed;

        var durationThresholdCrossed =
            TryParseDurationMinutes(lookup.GetString("3.15")) is { } incidentMinutes && incidentMinutes > 24 * 60 ||
            TryParseDurationMinutes(lookup.GetString("3.16")) is { } downtimeMinutes && downtimeMinutes > 2 * 60;
        var durationCriterionRetained = criteria.Contains(DurationCriterion) || durationThresholdCrossed;

        var retainedCriteria = criteria
            .Where(c => c is not ("critical_services_affected" or ClientsCriterion or DurationCriterion))
            .ToHashSet();
        if (clientsCriterionRetained)
        {
            retainedCriteria.Add(ClientsCriterion);
        }

        if (durationCriterionRetained)
        {
            retainedCriteria.Add(DurationCriterion);
        }

        var otherCriteriaCount = retainedCriteria.Count;
        var voieB = hasCriticalServices && otherCriteriaCount >= 2;
        var thresholdsCrossed = clientsThresholdCrossed || durationThresholdCrossed;

        return new MajeurResult(voieA, voieB, otherCriteriaCount, thresholdsCrossed);
    }

    private static double? ParseDouble(string? text) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : null;

    private static int? TryParseDurationMinutes(string? text) =>
        text is not null && IsValidDuration(text) ? ParseDurationMinutes(text) : null;

    // ===================== Cross-field coherence warnings (non-blocking) =====================

    private static readonly Dictionary<string, string> HighLevelToDetailedPrefix = new(StringComparer.Ordinal)
    {
        ["malicious_actions"] = "malicious_actions_",
        ["process_failure"] = "process_failure_",
        ["system_failure_malfunction"] = "system_failure_",
        ["human_error"] = "human_error_",
        ["external_event"] = "external_event_",
    };

    /// <summary>Warns about 4.2 values whose family was not selected in 4.1 (spec section 8 footer).</summary>
    public static IReadOnlyList<string> RootCauseCoherenceWarnings(IReadOnlyList<string> highLevel, IReadOnlyList<string> detailed)
    {
        var allowedPrefixes = highLevel
            .Select(h => HighLevelToDetailedPrefix.GetValueOrDefault(h))
            .Where(p => p is not null)
            .Cast<string>()
            .ToList();

        return detailed
            .Where(d => !allowedPrefixes.Any(p => d.StartsWith(p, StringComparison.Ordinal)))
            .Select(d => $"La cause détaillée « {d} » ne correspond à aucune famille sélectionnée en 4.1.")
            .ToList();
    }

    /// <summary>Non-blocking temporal coherence checks (spec section 6.4).</summary>
    public static IReadOnlyList<string> TemporalCoherenceWarnings(IFieldValueLookup lookup)
    {
        var warnings = new List<string>();

        var detection = ParseUtc(lookup.GetString("2.2"));
        var classification = ParseUtc(lookup.GetString("2.3"));
        var occurrence = ParseUtc(lookup.GetString("3.2"));
        var restoration = ParseUtc(lookup.GetString("3.3"));
        var duration = ParseDuration(lookup.GetString("3.15"));
        var downtime = ParseDuration(lookup.GetString("3.16"));

        if (occurrence is not null && detection is not null && occurrence > detection)
        {
            warnings.Add("La survenance (3.2) est postérieure à la détection (2.2).");
        }

        if (detection is not null && classification is not null && detection > classification)
        {
            warnings.Add("La détection (2.2) est postérieure à la classification majeur (2.3).");
        }

        if (occurrence is not null && restoration is not null && occurrence > restoration)
        {
            warnings.Add("La survenance (3.2) est postérieure à la reprise du service (3.3).");
        }

        if (occurrence is not null && restoration is not null && duration is not null)
        {
            var elapsed = restoration.Value - occurrence.Value;
            if ((elapsed - duration.Value).Duration() > TimeSpan.FromMinutes(1))
            {
                warnings.Add("La durée de l'incident (3.15) ne correspond pas à l'écart entre survenance (3.2) et reprise du service (3.3).");
            }
        }

        if (duration is not null && downtime is not null && downtime > duration)
        {
            warnings.Add("L'interruption de service (3.16) excède la durée totale de l'incident (3.15).");
        }

        return warnings;
    }

    private static DateTimeOffset? ParseUtc(string? value) =>
        DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var d) ? d : null;

    private static TimeSpan? ParseDuration(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return null;
        }

        var parts = value.Split(':');
        if (parts.Length != 3
            || !int.TryParse(parts[0], out var days)
            || !int.TryParse(parts[1], out var hours)
            || !int.TryParse(parts[2], out var minutes))
        {
            return null;
        }

        return new TimeSpan(days, hours, minutes, 0);
    }

    // ===================== JSON Schema gate (section 11) =====================

    public IReadOnlyList<string> ValidateAgainstSchema(string json) =>
        Schema.Validate(json).Select(e => e.ToString()).ToList();

    private static string ReadEmbeddedSchemaJson()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resourceName = assembly.GetManifestResourceNames()
            .First(n => n.EndsWith("IR-1.3.0.json", StringComparison.Ordinal));
        using var stream = assembly.GetManifestResourceStream(resourceName)!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
