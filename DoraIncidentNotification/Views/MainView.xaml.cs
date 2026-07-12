using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using DoraIncidentNotification.Services;
using DoraIncidentNotification.ViewModels;
using Microsoft.Win32;

namespace DoraIncidentNotification.Views;

public partial class MainView : UserControl
{
    private readonly SettingsService _settingsService = new();

    // Keeps the regulatory-deadline countdowns ("delai restant : Xh") ticking while the window
    // sits open without the user editing a field; RevalidateAll already refreshes them on edits.
    private readonly DispatcherTimer _complianceTimer = new() { Interval = TimeSpan.FromMinutes(1) };

    public MainView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        _complianceTimer.Tick += (_, _) => Vm.RefreshComplianceDeadlines();
    }

    private MainViewModel Vm => (MainViewModel)DataContext;

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var settings = _settingsService.Load();
        AsideColumn.Width = new GridLength(Math.Clamp(settings.AsideWidth, 280, 460));
        _complianceTimer.Start();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _complianceTimer.Stop();
        _settingsService.Save(new AppSettings { AsideWidth = AsideColumn.Width.Value });
    }

    private void OnNavItemClick(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: SectionViewModel section })
        {
            return;
        }

        ScrollToSection(section);
    }

    private void OnErrorPillClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        var firstError = Vm.Sections.SelectMany(s => s.Fields).FirstOrDefault(f => f.IsVisible && f.IsRequired && f.IsError);
        if (firstError is null)
        {
            return;
        }

        ScrollToSection(Vm.Sections.FirstOrDefault(s => s.Fields.Contains(firstError)));
    }

    private void OnMajeurPillClick(object sender, System.Windows.Input.MouseButtonEventArgs e) =>
        ScrollToSection(Vm.Sections.FirstOrDefault(s => s.Definition.Id == "i-class"));

    private void ScrollToSection(SectionViewModel? section)
    {
        if (section is null)
        {
            return;
        }

        if (SectionsItemsControl.ItemContainerGenerator.ContainerFromItem(section) is FrameworkElement container)
        {
            container.BringIntoView();
        }
    }

    private void OnGenerateJsonClick(object sender, RoutedEventArgs e)
    {
        var result = Vm.TryGenerateJson();
        if (!result.Success)
        {
            MessageBox.Show(
                Window.GetWindow(this),
                "Corrige les champs en erreur avant de générer le JSON :\n\n" + string.Join("\n", result.Errors),
                "Champs obligatoires manquants",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        var dialog = new SaveFileDialog
        {
            Filter = "Fichier JSON (*.json)|*.json",
            FileName = (Vm.FinancialEntityCode ?? "notification-dora") + ".json",
        };

        if (dialog.ShowDialog() == true)
        {
            File.WriteAllText(dialog.FileName, result.Json);
            Vm.HasUnexportedChanges = false;
            MessageBox.Show(Window.GetWindow(this), "Fichier JSON enregistré et validé contre le schéma IR-1.3.0.",
                "DORA Incident Notification", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void OnGenerateXlsxClick(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Filter = "Fichier Excel (*.xlsx)|*.xlsx",
            FileName = (Vm.FinancialEntityCode ?? "notification-dora-amf") + ".xlsx",
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            var exporter = new ExcelExportService();
            exporter.Export(Vm, dialog.FileName);
            MessageBox.Show(Window.GetWindow(this), "Fichier XLSX (template AMF v1.2) enregistré.",
                "DORA Incident Notification", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(Window.GetWindow(this), $"Erreur lors de la génération du XLSX :\n{ex.Message}",
                "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OnGeneratePdfClick(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Filter = "Document PDF (*.pdf)|*.pdf",
            FileName = (Vm.FinancialEntityCode ?? "notification-dora") + ".pdf",
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        var exporter = new PdfExportService();
        exporter.Export(Vm, dialog.FileName);
        MessageBox.Show(Window.GetWindow(this), "Document PDF récapitulatif généré.",
            "DORA Incident Notification", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
