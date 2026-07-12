using CommunityToolkit.Mvvm.ComponentModel;
using DoraIncidentNotification.Data;
using DoraIncidentNotification.Models;
using DoraIncidentNotification.Services;

namespace DoraIncidentNotification.ViewModels;

/// <summary>
/// One affected entity row (spec section 7). The schema allows several (affectedEntity is an
/// array, minItems 1), so MainViewModel owns a collection of these with "Ajouter une entité
/// touchée" / remove. Each row gets its own 1.4/1.5/1.6 FieldViewModels: they share a
/// FieldDefinition (from FieldRegistry) but are deliberately not registered in MainViewModel's
/// Ref-keyed lookup, since no RequiredWhen rule ever reads 1.4/1.5/1.6 by ref.
/// </summary>
public sealed partial class AffectedEntityViewModel : ObservableObject
{
    public FieldViewModel TypeField { get; }

    public FieldViewModel NameField { get; }

    public FieldViewModel LeiField { get; }

    public GleifSearchViewModel GleifSearch { get; }

    public AffectedEntityViewModel()
    {
        TypeField = new FieldViewModel(FieldRegistry.Get("1.4"));
        NameField = new FieldViewModel(FieldRegistry.Get("1.5"));
        LeiField = new FieldViewModel(FieldRegistry.Get("1.6"));

        GleifSearch = new GleifSearchViewModel();
        GleifSearch.ResultSelected += r =>
        {
            NameField.TextValue = r.LegalName;
            LeiField.TextValue = r.Lei;
        };
    }

    public void Revalidate(ValidationService validation, IFieldValueLookup lookup)
    {
        ApplyResult(TypeField, validation.ValidateField(TypeField, lookup));
        ApplyResult(NameField, validation.ValidateField(NameField, lookup));
        ApplyResult(LeiField, validation.ValidateField(LeiField, lookup));
    }

    private static void ApplyResult(FieldViewModel field, FieldValidationResult result)
    {
        field.IsRequired = result.IsRequired;
        field.IsError = result.IsError;
        field.ErrorMessage = result.ErrorMessage;
    }
}
