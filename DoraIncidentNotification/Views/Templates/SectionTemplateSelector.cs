using System.Windows;
using System.Windows.Controls;
using DoraIncidentNotification.ViewModels;

namespace DoraIncidentNotification.Views.Templates;

/// <summary>
/// Picks between the regular field-list card template and the dedicated multi-entity card
/// template for "g-affected" (which has no fixed Fields list - it renders MainViewModel's
/// AffectedEntities collection instead, see spec section 7).
/// </summary>
public sealed class SectionTemplateSelector : DataTemplateSelector
{
    public override DataTemplate? SelectTemplate(object? item, DependencyObject container)
    {
        if (item is not SectionViewModel section || container is not FrameworkElement element)
        {
            return base.SelectTemplate(item, container);
        }

        var key = section.Definition.Id == "g-affected" ? "AffectedEntitySectionTemplate" : "RegularSectionTemplate";
        return (DataTemplate)element.FindResource(key);
    }
}
