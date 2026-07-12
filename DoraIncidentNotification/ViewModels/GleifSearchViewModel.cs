using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DoraIncidentNotification.Models;
using DoraIncidentNotification.Services;

namespace DoraIncidentNotification.ViewModels;

public sealed partial class GleifSearchViewModel : ObservableObject
{
    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private bool _hasResults;
    [ObservableProperty] private IReadOnlyList<GleifResult> _results = [];
    [ObservableProperty] private GleifResult? _selectedResult;
    [ObservableProperty] private bool _isResultSelected;

    // Flat display properties — avoids chained binding (.SelectedResult.LegalName) which is
    // unreliable in WPF DataTemplates when the intermediate object is not INotifyPropertyChanged.
    [ObservableProperty] private string _selectedLegalName = string.Empty;
    [ObservableProperty] private string _selectedLei = string.Empty;
    [ObservableProperty] private string _selectedOtherNames = string.Empty;

    private CancellationTokenSource? _cts;
    private bool _suppressSearch;

    /// <summary>Fires when the user picks a result from the dropdown.</summary>
    public event Action<GleifResult>? ResultSelected;

    partial void OnSearchTextChanged(string value)
    {
        if (!_suppressSearch)
            _ = PerformSearchAsync(value);
    }

    partial void OnSelectedResultChanged(GleifResult? value)
    {
        if (value is null) return;

        HasResults = false;
        Results = [];
        _cts?.Cancel();

        IsResultSelected = true;
        SelectedLegalName = value.LegalName;
        SelectedLei = value.Lei;
        SelectedOtherNames = value.OtherNamesDisplay;

        _suppressSearch = true;
        SearchText = value.LegalName;
        _suppressSearch = false;

        ResultSelected?.Invoke(value);
    }

    [RelayCommand]
    public void ClearSearch()
    {
        _cts?.Cancel();
        IsLoading = false;
        HasResults = false;
        Results = [];
        IsResultSelected = false;
        SelectedResult = null;
        SelectedLegalName = string.Empty;
        SelectedLei = string.Empty;
        SelectedOtherNames = string.Empty;

        _suppressSearch = true;
        SearchText = string.Empty;
        _suppressSearch = false;
    }

    private async Task PerformSearchAsync(string query)
    {
        _cts?.Cancel();
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;

        try
        {
            await Task.Delay(350, ct);

            if (string.IsNullOrWhiteSpace(query) || query.Length < 2)
            {
                Results = [];
                HasResults = false;
                return;
            }

            IsLoading = true;
            var results = await GleifService.SearchByNameAsync(query, ct);

            if (!ct.IsCancellationRequested)
            {
                Results = results;
                HasResults = results.Count > 0;
            }
        }
        catch (OperationCanceledException) { }
        catch
        {
            Results = [];
            HasResults = false;
        }
        finally
        {
            if (!ct.IsCancellationRequested)
                IsLoading = false;
        }
    }
}
