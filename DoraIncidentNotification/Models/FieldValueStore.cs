namespace DoraIncidentNotification.Models;

/// <summary>
/// Mutable backing store for every field's current value, keyed by registry Ref. Implements
/// <see cref="IFieldValueLookup"/> so it can be evaluated directly by FieldDefinition.RequiredWhen
/// predicates. Used by JsonImportService/JsonExportService and owned by MainViewModel in the
/// running app (one store per open incident report).
/// </summary>
public sealed class FieldValueStore : IFieldValueLookup
{
    private readonly Dictionary<string, string?> _strings = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> _lists = new(StringComparer.Ordinal);
    private readonly Dictionary<string, bool?> _bools = new(StringComparer.Ordinal);

    public SubmissionType CurrentSubmissionType { get; set; } = SubmissionType.Initial;

    public string? GetString(string fieldRef) => _strings.GetValueOrDefault(fieldRef);

    public IReadOnlyList<string> GetList(string fieldRef) =>
        _lists.TryGetValue(fieldRef, out var values) ? values : [];

    public bool? GetBool(string fieldRef) => _bools.GetValueOrDefault(fieldRef);

    public void SetString(string fieldRef, string? value) => _strings[fieldRef] = value;

    public void SetList(string fieldRef, IEnumerable<string> values) => _lists[fieldRef] = values.ToList();

    public void SetBool(string fieldRef, bool? value) => _bools[fieldRef] = value;
}
