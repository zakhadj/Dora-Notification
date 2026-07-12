using System.Windows;
using System.Windows.Controls;
using DoraIncidentNotification.Models;
using DoraIncidentNotification.ViewModels;

namespace DoraIncidentNotification.Views.Templates;

/// <summary>
/// Picks the editor-only DataTemplate (just the input control, not the ref/label/help header,
/// which FieldRowTemplate renders once for every field type) by FieldDefinition.Type. EntitySelector
/// has no entry here: 1.6 is rendered through its own dedicated affected-entity UI, not this
/// generic per-field path (see spec section 7 and AffectedEntityViewModel).
/// </summary>
public sealed class FieldEditorSelector : DataTemplateSelector
{
    public override DataTemplate? SelectTemplate(object? item, DependencyObject container)
    {
        if (item is not FieldViewModel field || container is not FrameworkElement element)
        {
            return base.SelectTemplate(item, container);
        }

        if (field.Definition.Ref == "2.5")
        {
            return (DataTemplate)element.FindResource("ClassificationCriterionEditorTemplate");
        }

        var key = field.Definition.Type switch
        {
            FieldType.Text => "TextEditorTemplate",
            FieldType.TextArea => "TextAreaEditorTemplate",
            FieldType.DateTimeUtc => "DateTimeUtcEditorTemplate",
            FieldType.Duration => "DurationEditorTemplate",
            FieldType.Integer => "IntegerEditorTemplate",
            FieldType.Decimal => "DecimalEditorTemplate",
            FieldType.Percentage => "PercentageEditorTemplate",
            FieldType.Lei => "LeiEditorTemplate",
            FieldType.InternalCode => "InternalCodeEditorTemplate",
            FieldType.EnumSingle => "EnumSingleEditorTemplate",
            FieldType.EnumMulti => "EnumMultiEditorTemplate",
            FieldType.CountryMulti => "EnumMultiEditorTemplate",
            FieldType.Bool => "BoolEditorTemplate",
            FieldType.TriState => "TriStateEditorTemplate",
            FieldType.ActualEstimateTriple => "ActualEstimateTripleEditorTemplate",
            FieldType.Phone => "PhoneEditorTemplate",
            _ => "TextEditorTemplate",
        };

        return (DataTemplate)element.FindResource(key);
    }
}
