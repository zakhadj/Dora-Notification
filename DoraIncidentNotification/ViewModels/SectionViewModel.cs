using CommunityToolkit.Mvvm.ComponentModel;
using DoraIncidentNotification.Data;

namespace DoraIncidentNotification.ViewModels;

/// <summary>
/// One card in the nav tree / center workspace, backed by a SectionDefinition. For most
/// sections, status (error/complete) is derived from its Fields; "g-affected" (the multi-entity
/// section) has no fixed Fields list and instead overrides status from MainViewModel's
/// AffectedEntities collection.
/// </summary>
public sealed class SectionViewModel : ObservableObject
{
    public SectionDefinition Definition { get; }

    public IReadOnlyList<FieldViewModel> Fields { get; }

    private readonly Func<bool>? _hasErrorOverride;
    private readonly Func<bool>? _isCompleteOverride;
    private readonly Func<bool>? _hasContentOverride;

    // Set by MainViewModel.ApplySearchFilter for zero-field sections (g-affected)
    // so they can also hide when a search is active and nothing in them matches.
    private bool _isSearchMatchOverride = true;
    internal bool IsSearchMatchOverride { set => _isSearchMatchOverride = value; }

    public SectionViewModel(
        SectionDefinition definition,
        IReadOnlyList<FieldViewModel> fields,
        Func<bool>? hasErrorOverride = null,
        Func<bool>? isCompleteOverride = null,
        Func<bool>? hasContentOverride = null)
    {
        Definition = definition;
        Fields = fields;
        _hasErrorOverride = hasErrorOverride;
        _isCompleteOverride = isCompleteOverride;
        _hasContentOverride = hasContentOverride;
    }

    public bool HasError => _hasErrorOverride?.Invoke() ?? Fields.Any(f => f.IsVisible && f.IsError);

    // Checked via !IsError rather than HasValue(): IsError already reflects whether a required
    // field is satisfactorily filled (including format validity, and field-specific exceptions
    // like 2.5 counting as answered when voie A's cybersecurity-related is set on 3.23 instead),
    // so re-deriving completeness from raw HasValue() here would just re-introduce those gaps.
    public bool IsComplete => _isCompleteOverride?.Invoke()
        ?? (!HasError && Fields.Where(f => f.IsVisible && f.IsRequired).All(f => !f.IsError));

    public bool HasContent => _hasContentOverride?.Invoke() ?? Fields.Any(f => f.IsVisible && f.HasValue());

    /// <summary>
    /// False once every field a section owns is currently hidden — either due to RequiredWhen
    /// visibility or because a search query filters them all out. Hides the whole card rather than
    /// showing an empty shell.
    /// </summary>
    public bool HasVisibleFields => Fields.Count == 0
        ? _isSearchMatchOverride
        : Fields.Any(f => f.IsSearchVisible);

    public void RaiseStatusChanged()
    {
        OnPropertyChanged(nameof(HasError));
        OnPropertyChanged(nameof(IsComplete));
        OnPropertyChanged(nameof(HasContent));
        OnPropertyChanged(nameof(HasVisibleFields));
    }
}
