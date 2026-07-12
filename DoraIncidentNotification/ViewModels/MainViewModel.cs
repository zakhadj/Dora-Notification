using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DoraIncidentNotification.Data;
using DoraIncidentNotification.Models;
using DoraIncidentNotification.Models.Dtos;
using DoraIncidentNotification.Services;

namespace DoraIncidentNotification.ViewModels;

/// <summary>
/// The whole form's live state: submission type, every field's current value, the affected
/// entities collection, the majeur-incident validator, navigation/progress state, and the
/// generate/import operations. Implements IFieldValueLookup directly so FieldDefinition's
/// RequiredWhen predicates and JsonExportService can read live values straight from it.
/// </summary>
public sealed partial class MainViewModel : ObservableObject, IFieldValueLookup
{
    /// <summary>
    /// Fields whose RequiredWhen gates required-ness only, not visibility: they should always be shown.
    /// 3.4–3.11: always visible in intermediate/final context so users can see the fields even when
    /// clients_financial_counterparts criterion is not yet checked; required-ness kicks in when it is.
    /// </summary>
    private static readonly HashSet<string> AlwaysVisibleRefs =
        ["1.3a", "1.3b", "2.10", "3.34", "3.4", "3.5", "3.6", "3.7", "3.8", "3.9", "3.10", "3.11"];

    private readonly ValidationService _validation = new();
    private readonly Dictionary<string, FieldViewModel> _fieldsByRef;
    private bool _isRevalidating;

    // ===================== Search =====================

    [ObservableProperty]
    private string? _searchText;

    partial void OnSearchTextChanged(string? value) => RevalidateAll();

    [RelayCommand]
    private void ClearSearch() => SearchText = null;


    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VisibleSections))]
    [NotifyPropertyChangedFor(nameof(IsInitialBlockActive))]
    [NotifyPropertyChangedFor(nameof(IsIntermediateBlockActive))]
    [NotifyPropertyChangedFor(nameof(IsFinalBlockActive))]
    [NotifyPropertyChangedFor(nameof(SubmissionTypeLabel))]
    private SubmissionType _currentSubmissionType = SubmissionType.Initial;

    public string SubmissionTypeLabel => CurrentSubmissionType switch
    {
        SubmissionType.Initial => "Notification initiale",
        SubmissionType.Intermediate => "Rapport intermédiaire",
        SubmissionType.Final => "Rapport final",
        SubmissionType.Reclassified => "Reclassé non-majeur",
        _ => string.Empty,
    };

    /// <summary>Shown as a subtitle under the rail brand header once the user has filled it in.</summary>
    public string? FinancialEntityCode => GetString("2.1");

    /// <summary>
    /// Field 3.23 (incidentType.incidentClassification). Voie A's actual trigger lives here, not
    /// on 2.5's own classificationCriterion enum (the schema does not allow "cybersecurity-related"
    /// to be a member of it) - exposed so 2.5's chip list can merge the two (see
    /// ClassificationCriterionOptions/ToggleClassificationCriterion below).
    /// </summary>
    public FieldViewModel IncidentClassificationField => _fieldsByRef["3.23"];

    /// <summary>
    /// 2.5's own 7 schema values plus "cybersecurity-related" pinned first: selecting it answers
    /// "what classifies this incident" just as well as any of the 7 (voie A is sufficient alone),
    /// so it belongs in the same chip grid as a matter of UX, even though under the hood it
    /// toggles 3.23 rather than 2.5 itself (see ToggleClassificationCriterion).
    /// </summary>
    public IReadOnlyList<string> ClassificationCriterionOptions { get; } =
        ["cybersecurity-related", .. EnumCatalog.Options(EnumKey.ClassificationCriterion)];

    [RelayCommand]
    private void ToggleClassificationCriterion(string value)
    {
        var target = value == "cybersecurity-related" ? IncidentClassificationField : _fieldsByRef["2.5"];
        target.ToggleSelectedValueCommand.Execute(value);
    }

    // ===================== Regulatory deadline compliance (live, not part of the JSON) =====================

    /// <summary>Set when this session successfully generates an initial_notification JSON (see RecordSubmissionTimestamp).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ComplianceDeadlines))]
    private DateTime? _initialNotificationSentAt;

    /// <summary>Set when this session successfully generates an intermediate_report JSON.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ComplianceDeadlines))]
    private DateTime? _intermediateReportSentAt;

    /// <summary>
    /// The five DORA reporting-chain deadlines (UE 2025/302 / RTS on time limits for incident
    /// reporting): 4h classification-to-initial-notification, 24h detection-to-initial-
    /// notification, 72h initial-to-intermediate, 1 month (30 days) intermediate-to-final.
    /// Detection-to-classification has no fixed regulatory limit (must happen "without undue
    /// delay"), so it is shown for information only. Recomputed on every field edit and on a
    /// periodic timer (see MainView.xaml.cs) so the "remaining"/"overdue" countdowns stay live
    /// even when the user isn't actively typing.
    /// </summary>
    public IReadOnlyList<DeadlineStatus> ComplianceDeadlines => BuildComplianceDeadlines();

    private IReadOnlyList<DeadlineStatus> BuildComplianceDeadlines()
    {
        var detection = ParseUtcField("2.2");
        var classification = ParseUtcField("2.3");
        var now = DateTime.UtcNow;

        return
        [
            DeadlineStatus.Informational(
                "Détection → Classification",
                detection,
                classification,
                "Aucun délai chiffré dans le règlement : à effectuer sans retard injustifié.",
                "En attente de la date de détection (2.2)."),
            DeadlineStatus.Bounded(
                "Détection → Notification initiale",
                detection,
                InitialNotificationSentAt,
                TimeSpan.FromHours(24),
                now,
                "En attente de la date de détection (2.2)."),
            DeadlineStatus.Bounded(
                "Classification → Notification initiale",
                classification,
                InitialNotificationSentAt,
                TimeSpan.FromHours(4),
                now,
                "En attente de la date de classification (2.3)."),
            DeadlineStatus.Bounded(
                "Notification initiale → Rapport intermédiaire",
                InitialNotificationSentAt,
                IntermediateReportSentAt,
                TimeSpan.FromHours(72),
                now,
                "Génère d'abord la notification initiale pour activer ce délai."),
            DeadlineStatus.Bounded(
                "Rapport intermédiaire → Rapport final",
                IntermediateReportSentAt,
                null,
                TimeSpan.FromDays(30),
                now,
                "Génère d'abord le rapport intermédiaire pour activer ce délai."),
        ];
    }

    /// <summary>Parses a DateTimeUtc field's raw "yyyy-MM-ddTHH:mm:ssZ" value into a UTC DateTime, or null if unset/invalid.</summary>
    private DateTime? ParseUtcField(string @ref)
    {
        var text = GetString(@ref);
        return DateTime.TryParseExact(text, "yyyy-MM-dd'T'HH:mm:ss'Z'", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var dt)
            ? DateTime.SpecifyKind(dt, DateTimeKind.Utc)
            : null;
    }

    /// <summary>Call periodically from the view (a UI timer) so "remaining"/"overdue" text keeps ticking without requiring a field edit.</summary>
    public void RefreshComplianceDeadlines() => OnPropertyChanged(nameof(ComplianceDeadlines));

    [ObservableProperty]
    private MajeurResult _majeur = new(false, false, 0, false);

    [ObservableProperty]
    private int _remainingRequiredCount;

    [ObservableProperty]
    private FieldViewModel? _selectedHelpField;

    public ObservableCollection<AffectedEntityViewModel> AffectedEntities { get; } = [];

    // ===================== GLEIF entity search (1.2 / 1.3a) =====================

    public GleifSearchViewModel GleifEntitySearch { get; } = new();

    // ===================== GLEIF parent search (1.13 / 1.14) =====================

    public GleifSearchViewModel GleifParentSearch { get; } = new();

    public IReadOnlyList<SectionViewModel> Sections { get; }

    public IEnumerable<SectionViewModel> VisibleSections =>
        Sections.Where(s => IsBlockActive(s.Definition.Block)
            || (CurrentSubmissionType == SubmissionType.Reclassified && s.Definition.Id == "i-cont"));

    public IEnumerable<SectionViewModel> GeneralSections => Sections.Where(s => s.Definition.Block == FieldBlock.General);

    public IEnumerable<SectionViewModel> InitialSections => Sections.Where(s => s.Definition.Block == FieldBlock.Initial);

    public IEnumerable<SectionViewModel> IntermediateSections => Sections.Where(s => s.Definition.Block == FieldBlock.Intermediate);

    public IEnumerable<SectionViewModel> FinalSections => Sections.Where(s => s.Definition.Block == FieldBlock.Final);

    public bool IsInitialBlockActive => IsBlockActive(FieldBlock.Initial);

    public bool IsIntermediateBlockActive => IsBlockActive(FieldBlock.Intermediate);

    public bool IsFinalBlockActive => IsBlockActive(FieldBlock.Final);

    public MainViewModel()
    {
        _fieldsByRef = FieldRegistry.All
            .Where(f => f.Ref is not ("1.4" or "1.5" or "1.6"))
            .ToDictionary(f => f.Ref, f => new FieldViewModel(f));

        foreach (var field in _fieldsByRef.Values)
        {
            field.ValueChanged += OnAnyFieldValueChanged;
        }

        Sections = SectionRegistry.All.Select(BuildSection).ToList();

        GleifEntitySearch.ResultSelected += r =>
        {
            _fieldsByRef["1.2"].TextValue = r.LegalName;
            _fieldsByRef["1.3a"].TextValue = r.Lei;
        };

        GleifParentSearch.ResultSelected += r =>
        {
            _fieldsByRef["1.13"].TextValue = r.LegalName;
            _fieldsByRef["1.14"].TextValue = r.Lei;
        };

        AddAffectedEntity();
        RevalidateAll();
        HasUnexportedChanges = false;
    }

    private SectionViewModel BuildSection(SectionDefinition definition)
    {
        if (definition.Id == "g-affected")
        {
            return new SectionViewModel(
                definition,
                [],
                hasErrorOverride: () => AffectedEntities.Any(EntityHasError),
                isCompleteOverride: () => AffectedEntities.Count > 0 && AffectedEntities.All(e => !EntityHasError(e) && EntityFilled(e)),
                hasContentOverride: () => AffectedEntities.Any(EntityFilled));
        }

        var fields = definition.FieldRefs.Select(r => _fieldsByRef[r]).ToList();
        return new SectionViewModel(definition, fields);
    }

    private static bool EntityHasError(AffectedEntityViewModel e) => e.TypeField.IsError || e.NameField.IsError || e.LeiField.IsError;

    private static bool EntityFilled(AffectedEntityViewModel e) => e.TypeField.HasValue() && e.NameField.HasValue() && e.LeiField.HasValue();

    /// <summary>True if anything has been filled in. Combined with <see cref="HasUnexportedChanges"/> to gate the close-confirmation prompt (spec section 10.1bis).</summary>
    public bool HasUnsavedWork() =>
        _fieldsByRef.Values.Any(f => f.HasValue()) || AffectedEntities.Any(EntityFilled);

    /// <summary>
    /// True once a field has been edited since the last successful JSON export (or since the
    /// form was loaded/started). The close-confirmation prompt only needs to fire when there is
    /// data AND it would actually be lost - if the user already exported and changed nothing
    /// since, closing is safe.
    /// </summary>
    [ObservableProperty]
    private bool _hasUnexportedChanges;

    public bool IsBlockActive(FieldBlock block) => CurrentSubmissionType switch
    {
        SubmissionType.Initial => block is FieldBlock.General or FieldBlock.Initial,
        SubmissionType.Intermediate => block is FieldBlock.General or FieldBlock.Initial or FieldBlock.Intermediate,
        SubmissionType.Final => true,
        SubmissionType.Reclassified => block == FieldBlock.General,
        _ => false,
    };

    partial void OnCurrentSubmissionTypeChanged(SubmissionType value) =>
        _fieldsByRef["1.1"].TextValue = value.ToJsonValue();

    private void OnAnyFieldValueChanged(FieldViewModel field)
    {
        HasUnexportedChanges = true;
        RevalidateAll();
    }

    public void RevalidateAll()
    {
        if (_isRevalidating)
        {
            return;
        }

        _isRevalidating = true;
        try
        {
            RecomputeRootCauseAdditionalOptions();
            OnPropertyChanged(nameof(ComplianceDeadlines));

            foreach (var field in _fieldsByRef.Values)
            {
                field.IsVisible = ComputeFieldVisibility(field.Definition);
                if (!field.IsVisible)
                {
                    field.IsRequired = false;
                    field.IsError = false;
                    field.ErrorMessage = null;
                    continue;
                }

                var result = _validation.ValidateField(field, this);
                field.IsRequired = result.IsRequired;
                field.IsError = result.IsError;
                field.ErrorMessage = result.ErrorMessage;
            }

            foreach (var entity in AffectedEntities)
            {
                entity.Revalidate(_validation, this);
            }

            Majeur = ValidationService.EvaluateMajeur(this);
            OnPropertyChanged(nameof(FinancialEntityCode));

            ApplySearchFilter();

            foreach (var section in Sections)
            {
                section.RaiseStatusChanged();
            }

            RecomputeProgress();
        }
        finally
        {
            _isRevalidating = false;
        }
    }

    private bool ComputeFieldVisibility(FieldDefinition definition)
    {
        var blockActive = IsBlockActive(definition.Block) || definition.Ref == "2.10";
        if (!blockActive)
        {
            return false;
        }

        if (definition.RequiredWhen is null || AlwaysVisibleRefs.Contains(definition.Ref))
        {
            return true;
        }

        return definition.RequiredWhen(this);
    }

    private void RecomputeRootCauseAdditionalOptions()
    {
        if (!_fieldsByRef.TryGetValue("4.3", out var field43) || !_fieldsByRef.TryGetValue("4.2", out var field42))
        {
            return;
        }

        var allowed = RootCauseMapping.AllowedOptionsFor(field42.SelectedValues);
        field43.DynamicOptions = allowed;

        foreach (var v in field43.SelectedValues.Where(v => !allowed.Contains(v)).ToList())
        {
            field43.SelectedValues.Remove(v);
        }
    }

    private void RecomputeProgress()
    {
        var fieldErrors = _fieldsByRef.Values.Count(f => f.IsVisible && f.IsRequired && f.IsError);
        var entityErrors = AffectedEntities.Sum(e => new[] { e.TypeField, e.NameField, e.LeiField }.Count(f => f.IsRequired && f.IsError));
        RemainingRequiredCount = fieldErrors + entityErrors;
    }

    private void ApplySearchFilter()
    {
        var query = SearchText?.Trim().ToLowerInvariant();

        foreach (var field in _fieldsByRef.Values)
        {
            field.IsSearchVisible = field.IsVisible && (query is null or "" || FieldMatchesSearch(field, query));
        }

        // g-affected has no fixed Fields — evaluate its search match against entity field values.
        var affectedSection = Sections.FirstOrDefault(s => s.Definition.Id == "g-affected");
        if (affectedSection != null)
        {
            if (string.IsNullOrEmpty(query))
            {
                affectedSection.IsSearchMatchOverride = true;
            }
            else
            {
                var titleMatch =
                    affectedSection.Definition.TitleFr.Contains(query, StringComparison.OrdinalIgnoreCase)
                    || "1.4".Contains(query) || "1.5".Contains(query) || "1.6".Contains(query);

                var entityMatch = AffectedEntities.Any(e =>
                    FieldMatchesSearch(e.TypeField, query) ||
                    FieldMatchesSearch(e.NameField, query) ||
                    FieldMatchesSearch(e.LeiField, query));

                affectedSection.IsSearchMatchOverride = titleMatch || entityMatch;
            }
        }
    }

    private static bool FieldMatchesSearch(FieldViewModel field, string query)
    {
        if (field.Definition.Ref.Contains(query, StringComparison.OrdinalIgnoreCase)) return true;
        if (field.Definition.LabelFr.Contains(query, StringComparison.OrdinalIgnoreCase)) return true;
        if (field.TextValue?.Contains(query, StringComparison.OrdinalIgnoreCase) == true) return true;
        if (field.SelectedValues.Any(v => v.Contains(query, StringComparison.OrdinalIgnoreCase))) return true;
        return false;
    }

    // ===================== Affected entities (section 7) =====================

    [RelayCommand]
    private void AddAffectedEntity()
    {
        var entity = new AffectedEntityViewModel();
        entity.TypeField.ValueChanged += OnAnyFieldValueChanged;
        entity.NameField.ValueChanged += OnAnyFieldValueChanged;
        entity.LeiField.ValueChanged += OnAnyFieldValueChanged;
        AffectedEntities.Add(entity);
        RevalidateAll();
    }

    [RelayCommand]
    private void RemoveAffectedEntity(AffectedEntityViewModel entity)
    {
        if (AffectedEntities.Count <= 1)
        {
            return;
        }

        entity.TypeField.ValueChanged -= OnAnyFieldValueChanged;
        entity.NameField.ValueChanged -= OnAnyFieldValueChanged;
        entity.LeiField.ValueChanged -= OnAnyFieldValueChanged;
        AffectedEntities.Remove(entity);
        RevalidateAll();
    }

    // ===================== Help panel =====================

    [RelayCommand]
    private void ShowHelp(FieldViewModel field)
    {
        if (SelectedHelpField is { } previous)
        {
            previous.IsHelpActive = false;
        }

        SelectedHelpField = field;
        field.IsHelpActive = true;
    }

    // ===================== IFieldValueLookup =====================

    public string? GetString(string fieldRef) => _fieldsByRef.TryGetValue(fieldRef, out var f) ? f.GetStringValue() : null;

    public IReadOnlyList<string> GetList(string fieldRef) => _fieldsByRef.TryGetValue(fieldRef, out var f) ? f.GetListValue() : [];

    public bool? GetBool(string fieldRef) => _fieldsByRef.TryGetValue(fieldRef, out var f) ? f.GetBoolValue() : null;

    // ===================== Generate JSON (section 11) =====================

    public GenerateJsonResult TryGenerateJson()
    {
        RevalidateAll();

        var errors = _fieldsByRef.Values
            .Where(f => f.IsVisible && f.IsRequired && f.IsError)
            .Select(f => $"{f.Definition.Ref} ({f.Definition.LabelFr}) : {f.ErrorMessage}")
            .ToList();

        for (var i = 0; i < AffectedEntities.Count; i++)
        {
            var entity = AffectedEntities[i];
            errors.AddRange(new[] { entity.TypeField, entity.NameField, entity.LeiField }
                .Where(f => f.IsRequired && f.IsError)
                .Select(f => $"Entité touchée {i + 1}, {f.Definition.Ref} : {f.ErrorMessage}"));
        }

        if (errors.Count > 0)
        {
            return new GenerateJsonResult(false, null, errors);
        }

        var exporter = new JsonExportService();
        var dto = exporter.BuildDto(this, BuildAffectedEntityDtos());
        var json = exporter.Serialize(dto);

        var schemaErrors = _validation.ValidateAgainstSchema(json);
        if (schemaErrors.Count > 0)
        {
            return new GenerateJsonResult(false, null, schemaErrors);
        }

        RecordSubmissionTimestamp();
        return new GenerateJsonResult(true, json, []);
    }

    /// <summary>
    /// Remembers when this session generated each report type, so the compliance panel can show
    /// real elapsed time for "initial -> intermediate" and "intermediate -> final" once both
    /// ends are known, instead of only a live countdown against now. Session-local only: the
    /// JSON schema itself has no "submitted at" field per report type to round-trip this from.
    /// </summary>
    private void RecordSubmissionTimestamp()
    {
        switch (CurrentSubmissionType)
        {
            case SubmissionType.Initial:
                InitialNotificationSentAt = DateTime.UtcNow;
                break;
            case SubmissionType.Intermediate:
                IntermediateReportSentAt = DateTime.UtcNow;
                break;
        }

        OnPropertyChanged(nameof(ComplianceDeadlines));
    }

    private List<EntityDto> BuildAffectedEntityDtos() => AffectedEntities.Select(e => new EntityDto
    {
        EntityType = "AFFECTED_ENTITY",
        Name = string.IsNullOrWhiteSpace(e.NameField.TextValue) ? null : e.NameField.TextValue,
        Lei = string.IsNullOrWhiteSpace(e.LeiField.TextValue) ? null : e.LeiField.TextValue,
        AffectedEntityType = e.TypeField.SelectedValues.Count > 0 ? e.TypeField.SelectedValues.ToList() : null,
    }).ToList();

    // ===================== Import (section 13) =====================

    public void LoadFromImportResult(ImportResult imported)
    {
        foreach (var entity in AffectedEntities.ToList())
        {
            entity.TypeField.ValueChanged -= OnAnyFieldValueChanged;
            entity.NameField.ValueChanged -= OnAnyFieldValueChanged;
            entity.LeiField.ValueChanged -= OnAnyFieldValueChanged;
        }

        AffectedEntities.Clear();

        foreach (var field in _fieldsByRef.Values)
        {
            field.Clear();
        }

        CurrentSubmissionType = imported.Values.CurrentSubmissionType;

        foreach (var (refValue, field) in _fieldsByRef)
        {
            if (field.Definition.Type == FieldType.ActualEstimateTriple)
            {
                continue;
            }

            field.TextValue = imported.Values.GetString(refValue);
            field.BoolValue = imported.Values.GetBool(refValue);
            foreach (var v in imported.Values.GetList(refValue))
            {
                field.SelectedValues.Add(v);
            }
        }

        DistributeActualEstimateTriple(imported.Values.GetList("3.12"));

        foreach (var entityDto in imported.AffectedEntities)
        {
            var entity = new AffectedEntityViewModel();
            foreach (var t in entityDto.AffectedEntityType ?? [])
            {
                entity.TypeField.SelectedValues.Add(t);
            }

            entity.NameField.TextValue = entityDto.Name;
            entity.LeiField.TextValue = entityDto.Lei;

            entity.TypeField.ValueChanged += OnAnyFieldValueChanged;
            entity.NameField.ValueChanged += OnAnyFieldValueChanged;
            entity.LeiField.ValueChanged += OnAnyFieldValueChanged;
            AffectedEntities.Add(entity);
        }

        if (AffectedEntities.Count == 0)
        {
            AddAffectedEntity();
        }

        RevalidateAll();
        // Loading a file isn't a local edit: the field assignments above each raised
        // ValueChanged and flagged HasUnexportedChanges, which must be cleared once loading settles.
        HasUnexportedChanges = false;
    }

    private void DistributeActualEstimateTriple(IReadOnlyList<string> values)
    {
        if (!_fieldsByRef.TryGetValue("3.12", out var field))
        {
            return;
        }

        foreach (var v in values)
        {
            if (ActualEstimateGroups.Clients.Contains(v))
            {
                field.ClientsAnswer = v;
            }
            else if (ActualEstimateGroups.Transactions.Contains(v))
            {
                field.TransactionsAnswer = v;
            }
            else if (ActualEstimateGroups.FinancialCounterparts.Contains(v))
            {
                field.FinancialCounterpartsAnswer = v;
            }
        }
    }
}

public sealed record GenerateJsonResult(bool Success, string? Json, IReadOnlyList<string> Errors);
