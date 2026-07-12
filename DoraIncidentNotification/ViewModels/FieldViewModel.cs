using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DoraIncidentNotification.Data;
using DoraIncidentNotification.Models;

namespace DoraIncidentNotification.ViewModels;

/// <summary>
/// Live state for one field: its current value(s), validation state, and help payload. One
/// instance per FieldDefinition (plus three extra instances per added affected entity, for
/// 1.4/1.5/1.6 - see AffectedEntityViewModel). The view selects an editor via
/// Definition.Type through a DataTemplateSelector; nothing here is type-specific to a control.
/// </summary>
public sealed partial class FieldViewModel : ObservableObject
{
    public FieldDefinition Definition { get; }

    /// <summary>Backs Text, TextArea, DateTimeUtc, Duration, Integer, Decimal, Percentage, Lei, InternalCode, EnumSingle, TriState.</summary>
    [ObservableProperty]
    private string? _textValue;

    /// <summary>Backs Bool. Null = never touched (omitted on export); true/false are both explicit answers.</summary>
    [ObservableProperty]
    private bool? _boolValue;

    [ObservableProperty]
    private bool _isRequired;

    [ObservableProperty]
    private bool _isError;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private bool _isVisible = true;

    /// <summary>
    /// Combines IsVisible with the current search filter: false when the field is hidden by its
    /// RequiredWhen predicate (IsVisible=false), or when a search query is active and this field
    /// does not match. Drives the field row Visibility binding (not IsVisible directly) so that
    /// search filtering never interferes with required-ness or validation state.
    /// </summary>
    [ObservableProperty]
    private bool _isSearchVisible = true;

    [ObservableProperty]
    private bool _isHelpActive;

    /// <summary>Overrides EnumOptions when set; used by field 4.3 to show only the options its 4.2 selection unlocks.</summary>
    [ObservableProperty]
    private IReadOnlyList<string>? _dynamicOptions;

    /// <summary>Backs EnumMulti, CountryMulti.</summary>
    public ObservableCollection<string> SelectedValues { get; } = [];

    /// <summary>Backs ActualEstimateTriple (field 3.12): one answer per category.</summary>
    [ObservableProperty]
    private string? _clientsAnswer;

    [ObservableProperty]
    private string? _transactionsAnswer;

    [ObservableProperty]
    private string? _financialCounterpartsAnswer;

    public IReadOnlyList<string> EnumOptions => Definition.EnumKey is { } key ? EnumCatalog.Options(key) : [];

    public IReadOnlyList<string> DisplayOptions => DynamicOptions ?? EnumOptions;

    /// <summary>
    /// 4.13-only, non-blocking: a low gross cost figure doesn't invalidate the field, just
    /// prompts re-checking the majeur qualification against the other criteria. Distinct from
    /// ErrorMessage/IsError so it never counts toward the required-field error total.
    /// </summary>
    public string? WarningMessage =>
        Definition.Ref == "4.13" && double.TryParse(TextValue, NumberStyles.Float, CultureInfo.InvariantCulture, out var amount) && amount < 100000
            ? "Incident potentiellement à reclassifier en non majeur, à confirmer vis à vis des autres critères."
            : null;

    /// <summary>
    /// Shared French display list for the three ActualEstimateTriple (field 3.12) dropdowns:
    /// "Choisir" acts as the empty placeholder (maps back to null), the other three are
    /// category-agnostic since each ComboBox's own label already says which category it is.
    /// See ActualEstimateAnswerConverter for the raw-enum-value mapping per category.
    /// </summary>
    public static IReadOnlyList<string> ActualEstimateDisplayOptions { get; } = ["Choisir", "Chiffres réels", "Estimation", "Pas d'impact"];

    // ===================== DateTimeUtc picker (date + hour/minute/second selection) =====================

    // The trailing 'Z' must be quote-escaped: an unescaped Z is treated by .NET as a "this is
    // UTC" marker and silently converts to/from the machine's local time zone on parse/format
    // (confirmed by a failing unit test: parsing "...T14:07:42Z" came back as hour 15 on a
    // UTC+1 machine). Escaping it keeps the literal digits untouched, which is what every
    // other format/regex in this app already assumes for this field.
    private const string IsoUtcFormat = "yyyy-MM-ddTHH:mm:ss'Z'";

    public static IReadOnlyList<int> HourOptions { get; } = Enumerable.Range(0, 24).ToList();

    public static IReadOnlyList<int> MinuteSecondOptions { get; } = Enumerable.Range(0, 60).ToList();

    /// <summary>Calendar date part of a DateTimeUtc field; null while unset. Drives a DatePicker, not free text.</summary>
    public DateTime? DateValue
    {
        get => TryParseUtc(out var date, out _, out _, out _) ? date : null;
        set
        {
            TryParseUtc(out _, out var h, out var m, out var s);
            TextValue = value is { } d ? FormatUtc(d, h, m, s) : null;
            RaiseDateTimePartsChanged();
        }
    }

    public int? HourValue
    {
        get => TryParseUtc(out var date, out var h, out _, out _) ? h : null;
        set => SetTimePart(hour: value);
    }

    public int? MinuteValue
    {
        get => TryParseUtc(out var date, out _, out var m, out _) ? m : null;
        set => SetTimePart(minute: value);
    }

    public int? SecondValue
    {
        get => TryParseUtc(out var date, out _, out _, out var s) ? s : null;
        set => SetTimePart(second: value);
    }

    private void SetTimePart(int? hour = null, int? minute = null, int? second = null)
    {
        var hasDate = TryParseUtc(out var date, out var h, out var m, out var s);
        var resolvedDate = hasDate ? date : DateTime.Today;
        TextValue = FormatUtc(resolvedDate, hour ?? h, minute ?? m, second ?? s);
        RaiseDateTimePartsChanged();
    }

    private void RaiseDateTimePartsChanged()
    {
        OnPropertyChanged(nameof(DateValue));
        OnPropertyChanged(nameof(HourValue));
        OnPropertyChanged(nameof(MinuteValue));
        OnPropertyChanged(nameof(SecondValue));
    }

    private bool TryParseUtc(out DateTime date, out int hour, out int minute, out int second)
    {
        if (DateTime.TryParseExact(TextValue, IsoUtcFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
        {
            date = dt.Date;
            hour = dt.Hour;
            minute = dt.Minute;
            second = dt.Second;
            return true;
        }

        date = default;
        hour = 0;
        minute = 0;
        second = 0;
        return false;
    }

    private static string FormatUtc(DateTime date, int hour, int minute, int second) =>
        new DateTime(date.Year, date.Month, date.Day, hour, minute, second).ToString(IsoUtcFormat, CultureInfo.InvariantCulture);

    // ===================== Duration picker (days/hours/minutes selection, "D:HH:MM") =====================

    public static IReadOnlyList<int> DurationDayOptions { get; } = Enumerable.Range(0, 366).ToList();

    public int? DurationDays
    {
        get => TryParseDuration(out var d, out _, out _) ? d : null;
        set => SetDurationPart(days: value);
    }

    public int? DurationHours
    {
        get => TryParseDuration(out _, out var h, out _) ? h : null;
        set => SetDurationPart(hours: value);
    }

    public int? DurationMinutes
    {
        get => TryParseDuration(out _, out _, out var m) ? m : null;
        set => SetDurationPart(minutes: value);
    }

    private void SetDurationPart(int? days = null, int? hours = null, int? minutes = null)
    {
        TryParseDuration(out var d, out var h, out var m);
        TextValue = $"{days ?? d}:{(hours ?? h):D2}:{(minutes ?? m):D2}";
        OnPropertyChanged(nameof(DurationDays));
        OnPropertyChanged(nameof(DurationHours));
        OnPropertyChanged(nameof(DurationMinutes));
    }

    private bool TryParseDuration(out int days, out int hours, out int minutes)
    {
        var parts = TextValue?.Split(':');
        if (parts is { Length: 3 }
            && int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out days)
            && int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out hours)
            && int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out minutes))
        {
            return true;
        }

        days = 0;
        hours = 0;
        minutes = 0;
        return false;
    }

    // ===================== Phone picker (country code + local number) =====================

    // Flag prevents TextValue → ParsePhone → TextValue feedback cycle when reassigning from outside.
    private bool _suppressPhoneSync;

    private string _phoneDialCode = "33"; // France default
    private string _phoneLocalNumber = string.Empty;

    /// <summary>
    /// The EU country currently selected for fields 1.9 and 1.12. Setting this updates TextValue.
    /// Only meaningful when Definition.Type == Phone.
    /// </summary>
    public PhoneCountry SelectedPhoneCountry
    {
        get => PhoneCountryCatalog.FindByDialCode(_phoneDialCode) ?? PhoneCountryCatalog.France;
        set
        {
            if (value.DialCode == _phoneDialCode)
            {
                return;
            }

            _phoneDialCode = value.DialCode;
            _suppressPhoneSync = true;
            TextValue = string.IsNullOrEmpty(_phoneLocalNumber) ? null : $"+{_phoneDialCode}{_phoneLocalNumber}";
            _suppressPhoneSync = false;
            OnPropertyChanged();
            OnPropertyChanged(nameof(PhoneExpectedLengthHint));
        }
    }

    /// <summary>
    /// Local subscriber digits for fields 1.9/1.12, without the country prefix.
    /// Setting this updates TextValue. Only meaningful when Definition.Type == Phone.
    /// </summary>
    public string PhoneLocalNumber
    {
        get => _phoneLocalNumber;
        set
        {
            _phoneLocalNumber = value ?? string.Empty;
            _suppressPhoneSync = true;
            TextValue = string.IsNullOrEmpty(_phoneLocalNumber) ? null : $"+{_phoneDialCode}{_phoneLocalNumber}";
            _suppressPhoneSync = false;
            OnPropertyChanged();
        }
    }

    /// <summary>Shown as a hint label next to the phone local-number field.</summary>
    public string PhoneExpectedLengthHint
    {
        get
        {
            var c = SelectedPhoneCountry;
            return c.MinDigits == c.MaxDigits
                ? $"{c.MinDigits} chiffres"
                : $"{c.MinDigits}–{c.MaxDigits} chiffres";
        }
    }

    private void ParsePhoneFromTextValue(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            _phoneLocalNumber = string.Empty;
            OnPropertyChanged(nameof(PhoneLocalNumber));
            return;
        }

        var parsed = PhoneCountryCatalog.Parse(value);
        if (parsed is { } p)
        {
            _phoneDialCode = p.Country.DialCode;
            _phoneLocalNumber = p.LocalNumber;
        }
        else
        {
            _phoneLocalNumber = value.TrimStart('+');
        }

        OnPropertyChanged(nameof(SelectedPhoneCountry));
        OnPropertyChanged(nameof(PhoneLocalNumber));
        OnPropertyChanged(nameof(PhoneExpectedLengthHint));
    }

    /// <summary>Raised whenever any bindable value changes, so the owner can re-run validation/cascades.</summary>
    public event Action<FieldViewModel>? ValueChanged;

    public FieldViewModel(FieldDefinition definition)
    {
        Definition = definition;

        switch (definition.Default)
        {
            case string s:
                _textValue = s;
                break;
            case string[] arr:
                foreach (var v in arr)
                {
                    SelectedValues.Add(v);
                }

                break;
        }

        SelectedValues.CollectionChanged += OnSelectedValuesChanged;
    }

    private void OnSelectedValuesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // SelectedValues is a get-only ObservableCollection: its *reference* never changes, so
        // bindings to the SelectedValues path won't refresh on Add/Remove unless we explicitly
        // raise PropertyChanged for it here (chip checked-state bindings rely on this).
        OnPropertyChanged(nameof(SelectedValues));
        ValueChanged?.Invoke(this);
    }

    [RelayCommand]
    private void ToggleSelectedValue(string value)
    {
        if (!SelectedValues.Remove(value))
        {
            SelectedValues.Add(value);
        }
    }

    partial void OnTextValueChanged(string? value)
    {
        RaiseDateTimePartsChanged();
        OnPropertyChanged(nameof(DurationDays));
        OnPropertyChanged(nameof(DurationHours));
        OnPropertyChanged(nameof(DurationMinutes));
        OnPropertyChanged(nameof(WarningMessage));
        if (!_suppressPhoneSync && Definition.Type == FieldType.Phone)
        {
            ParsePhoneFromTextValue(value);
        }

        ValueChanged?.Invoke(this);
    }

    partial void OnBoolValueChanged(bool? value) => ValueChanged?.Invoke(this);

    partial void OnClientsAnswerChanged(string? value) => ValueChanged?.Invoke(this);

    partial void OnTransactionsAnswerChanged(string? value) => ValueChanged?.Invoke(this);

    partial void OnFinancialCounterpartsAnswerChanged(string? value) => ValueChanged?.Invoke(this);

    public string? GetStringValue() => Definition.Type == FieldType.ActualEstimateTriple ? null : TextValue;

    public IReadOnlyList<string> GetListValue()
    {
        if (Definition.Type == FieldType.ActualEstimateTriple)
        {
            return new[] { ClientsAnswer, TransactionsAnswer, FinancialCounterpartsAnswer }
                .Where(v => v is not null)
                .Cast<string>()
                .ToList();
        }

        return SelectedValues.ToList();
    }

    public bool? GetBoolValue() => BoolValue;

    /// <summary>True if the field currently holds any value at all (used for nav/progress pastilles).</summary>
    public bool HasValue() => Definition.Type switch
    {
        FieldType.ActualEstimateTriple => ClientsAnswer is not null || TransactionsAnswer is not null || FinancialCounterpartsAnswer is not null,
        FieldType.EnumMulti or FieldType.CountryMulti => SelectedValues.Count > 0,
        FieldType.Bool or FieldType.TriState => BoolValue is not null || !string.IsNullOrWhiteSpace(TextValue),
        _ => !string.IsNullOrWhiteSpace(TextValue),
    };

    public void Clear()
    {
        TextValue = null;
        BoolValue = null;
        ClientsAnswer = null;
        TransactionsAnswer = null;
        FinancialCounterpartsAnswer = null;
        SelectedValues.Clear();
    }
}
