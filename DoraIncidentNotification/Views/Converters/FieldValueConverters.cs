using System.Collections;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using DoraIncidentNotification.Models;

namespace DoraIncidentNotification.Views.Converters;

/// <summary>
/// Translates field 3.12's raw schema enum values (e.g. "actual_figures_for_clients_affected")
/// to/from French display labels shared across all three category dropdowns ("Chiffres réels" /
/// "Estimation" / "Pas d'impact" / the "Choisir" placeholder for null). ConverterParameter says
/// which category ("clients" / "transactions" / "financialCounterparts") so ConvertBack can
/// reconstruct the correct raw value, since the French labels themselves are category-agnostic.
/// </summary>
public sealed class ActualEstimateAnswerConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        string s when s.StartsWith("actual_figures", StringComparison.Ordinal) => "Chiffres réels",
        string s when s.StartsWith("estimates", StringComparison.Ordinal) => "Estimation",
        string s when s.StartsWith("no_impact", StringComparison.Ordinal) => "Pas d'impact",
        _ => "Choisir",
    };

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var category = parameter as string;
        return (value as string, category) switch
        {
            ("Chiffres réels", "clients") => "actual_figures_for_clients_affected",
            ("Chiffres réels", "transactions") => "actual_figures_for_transactions_affected",
            ("Chiffres réels", "financialCounterparts") => "actual_figures_for_financial_counterparts_affected",
            ("Estimation", "clients") => "estimates_for_clients_affected",
            ("Estimation", "transactions") => "estimates_for_transactions_affected",
            ("Estimation", "financialCounterparts") => "estimates_for_financial_counterparts_affected",
            ("Pas d'impact", "clients") => "no_impact_on_clients",
            ("Pas d'impact", "transactions") => "no_impact_on_transactions",
            ("Pas d'impact", "financialCounterparts") => "no_impact_on_financial_counterparts",
            _ => null,
        };
    }
}

/// <summary>
/// Translates select raw schema enum values to French for display in chip/EnumMulti lists
/// (e.g. field 3.13's reputational-impact sentences). The exported JSON keeps the raw English
/// value; this only affects what the chip's own label reads. Falls back to the raw value
/// unchanged for anything not in the table, so this is safe to apply to every EnumMulti chip
/// rather than needing a field-specific template.
/// </summary>
public sealed class EnumDisplayLabelConverter : IValueConverter
{
    private static readonly Dictionary<string, string> Labels = new()
    {
        ["the_major_ict-related_incident_has_been_reflected_in_the_media"] =
            "L'incident a été relayé dans les médias",
        ["the_major_ict-related_incident_has_resulted_in_repetitive_complaints_from_different_clients_or_financial_counterparts_on_client-facing_services_or_critical_business_relationships"] =
            "L'incident a entraîné des plaintes répétées de clients ou de contreparties financières sur des services ou relations commerciales critiques",
        ["the_financial_entity_will_not_be_able_to_or_is_likely_not_to_be_able_to_meet_regulatory_requirements_as_a_result_of_the_major_ict-related_incident"] =
            "L'entité ne pourra probablement pas respecter ses obligations réglementaires en raison de l'incident",
        ["the_financial_entity_will_or_is_likely_to_lose_clients_or_financial_counterparts_with_a_material_impact_on_its_business_as_a_result_of_the_major_ict-related_incident"] =
            "L'entité risque de perdre des clients ou contreparties financières avec un impact significatif sur son activité",
    };

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string s && Labels.TryGetValue(s, out var label) ? label : value ?? string.Empty;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Visible only when the bound string equals ConverterParameter (used to show the majeur-incident card only under section "i-class").</summary>
public sealed class StringEqualsVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        string.Equals(value as string, parameter as string, StringComparison.Ordinal) ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Majeur-incident validator card colors (spec section 9 / Annex D ok vs warn tokens).</summary>
public sealed class MajeurBackgroundConverter : IValueConverter
{
    private static readonly Brush OkBg = new SolidColorBrush(Color.FromRgb(0xEA, 0xF4, 0xEE));
    private static readonly Brush WarnBg = new SolidColorBrush(Color.FromRgb(0xFB, 0xF2, 0xDF));

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is true ? OkBg : WarnBg;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}

public sealed class MajeurBorderConverter : IValueConverter
{
    private static readonly Brush OkLine = new SolidColorBrush(Color.FromRgb(0xCF, 0xE6, 0xD8));
    private static readonly Brush WarnLine = new SolidColorBrush(Color.FromRgb(0xEA, 0xD6, 0xA4));

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is true ? OkLine : WarnLine;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}

public sealed class MajeurTextConverter : IValueConverter
{
    private static readonly Brush OkText = new SolidColorBrush(Color.FromRgb(0x23, 0x5C, 0x3E));
    private static readonly Brush WarnText = new SolidColorBrush(Color.FromRgb(0x8A, 0x5E, 0x10));

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is true ? OkText : WarnText;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}

/// <summary>
/// Lifecycle stepper state (spec section 10.3): "done" / "on" / "upcoming" for step index
/// ConverterParameter (0=Initiale, 1=Intermédiaire, 2=Final), given the current SubmissionType.
/// Reclassified maps to step 0, matching the mockup's own ordering convention.
/// </summary>
public sealed class SubmissionStepStateConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var current = value is SubmissionType type ? StepIndex(type) : 0;
        var step = parameter is string p ? int.Parse(p, culture) : 0;
        return step < current ? "done" : step == current ? "on" : "upcoming";
    }

    private static int StepIndex(SubmissionType type) => type switch
    {
        SubmissionType.Intermediate => 1,
        SubmissionType.Final => 2,
        _ => 0,
    };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}

/// <summary>Lifecycle stepper dot background, reusing SubmissionStepStateConverter's done/on/upcoming classification.</summary>
public sealed class StepDotBackgroundConverter : IValueConverter
{
    private static readonly SubmissionStepStateConverter StateConverter = new();
    private static readonly Brush Done = new SolidColorBrush(Color.FromRgb(0x16, 0x34, 0x1F));
    private static readonly Brush On = new SolidColorBrush(Color.FromRgb(0x2D, 0x6C, 0xDF));
    private static readonly Brush Upcoming = new SolidColorBrush(Color.FromRgb(0x1A, 0x2B, 0x49));

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        (StateConverter.Convert(value, targetType, parameter, culture) as string) switch
        {
            "done" => Done,
            "on" => On,
            _ => Upcoming,
        };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}

/// <summary>Lifecycle stepper text/label color: light for done/on, muted for upcoming.</summary>
public sealed class StepTextBrushConverter : IValueConverter
{
    private static readonly SubmissionStepStateConverter StateConverter = new();
    private static readonly Brush Active = new SolidColorBrush(Color.FromRgb(0xFF, 0xFF, 0xFF));
    private static readonly Brush Done = new SolidColorBrush(Color.FromRgb(0x5F, 0xC7, 0x87));
    private static readonly Brush Upcoming = new SolidColorBrush(Color.FromRgb(0x7E, 0x93, 0xB6));

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        (StateConverter.Convert(value, targetType, parameter, culture) as string) switch
        {
            "done" => Done,
            "on" => Active,
            _ => Upcoming,
        };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}

/// <summary>Binds a RadioButton's IsChecked to a bool? value equaling its "True"/"False" ConverterParameter.</summary>
public sealed class BoolValueEqualsConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is bool b && parameter is string p && bool.TryParse(p, out var target) && b == target;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true && parameter is string p && bool.TryParse(p, out var target)
            ? target
            : Binding.DoNothing;
}

/// <summary>Binds a RadioButton's IsChecked to a string value equaling its ConverterParameter (TriState).</summary>
public sealed class StringEqualsConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        string.Equals(value as string, parameter as string, StringComparison.Ordinal);

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? parameter : Binding.DoNothing;
}

/// <summary>Multi-binds a chip ToggleButton's IsChecked to "is the second value present in the first (a list)".</summary>
public sealed class ChipMembershipConverter : IMultiValueConverter
{
    public object Convert(object?[] values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values is [IEnumerable list, string item])
        {
            foreach (var entry in list)
            {
                if (Equals(entry, item))
                {
                    return true;
                }
            }
        }

        return false;
    }

    public object[] ConvertBack(object? value, Type[] targetTypes, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException("Chip toggling is handled by ToggleSelectedValueCommand, not by writing back through this binding.");
}

/// <summary>
/// Multi-binds a 2.5 chip's IsChecked: most chips check membership in 2.5's own SelectedValues,
/// but "cybersecurity-related" (merged in from 3.23, see MainViewModel.ClassificationCriterionOptions)
/// checks membership in 3.23's SelectedValues instead.
/// </summary>
public sealed class ClassificationCriterionMembershipConverter : IMultiValueConverter
{
    public object Convert(object?[] values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values is [IEnumerable criteria, IEnumerable cyberTypes, string item])
        {
            var source = item == "cybersecurity-related" ? cyberTypes : criteria;
            foreach (var entry in source)
            {
                if (Equals(entry, item))
                {
                    return true;
                }
            }
        }

        return false;
    }

    public object[] ConvertBack(object? value, Type[] targetTypes, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException("Classification-criterion toggling is handled by ToggleClassificationCriterionCommand, not by writing back through this binding.");
}

/// <summary>Visible only when the bound value is non-null (e.g. SelectedHelpField before any "?" has been clicked).</summary>
public sealed class NotNullToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is not null ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}

public sealed class NullToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is null ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}

/// <summary>Dims a nav block to 0.4 opacity while its submission-type block is locked/inactive.</summary>
public sealed class LockOpacityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is true ? 1.0 : 0.4;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}

/// <summary>Binds a segmented RadioButton's IsChecked to a SubmissionType value equaling its ConverterParameter name.</summary>
public sealed class SubmissionTypeEqualsConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is SubmissionType current && parameter is string p && Enum.TryParse<SubmissionType>(p, out var target) && current == target;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true && parameter is string p && Enum.TryParse<SubmissionType>(p, out var target)
            ? target
            : Binding.DoNothing;
}

/// <summary>Visible only when the bound count is greater than zero (e.g. hide the "N champs à corriger" pill once N reaches 0).</summary>
public sealed class CountToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is int count && count > 0 ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
