using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DoraIncidentNotification.Services;

namespace DoraIncidentNotification.ViewModels;

/// <summary>
/// Top-level navigation state: start screen vs. the main workspace (spec section 10.2). Kept
/// separate from MainViewModel so the form's own state stays focused on the incident report
/// itself, not app-shell navigation.
/// </summary>
public sealed partial class AppShellViewModel : ObservableObject
{
    [ObservableProperty]
    private bool _isWorkspaceActive;

    [ObservableProperty]
    private string? _loadError;

    public MainViewModel Main { get; } = new();

    [RelayCommand]
    private void StartNew() => IsWorkspaceActive = true;

    public bool TryLoadFile(string path)
    {
        try
        {
            var json = File.ReadAllText(path);
            LoadJson(json);
            return true;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException and not StackOverflowException)
        {
            LoadError = $"Impossible de charger le fichier : {ex.Message}";
            return false;
        }
    }

    private void LoadJson(string json)
    {
        var importer = new JsonImportService();
        var dto = importer.Deserialize(json);
        var imported = importer.Import(dto);
        Main.LoadFromImportResult(imported);
        LoadError = null;
        IsWorkspaceActive = true;
    }
}
