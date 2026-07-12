using System.Reflection;
using ClosedXML.Excel;
using DoraIncidentNotification.Data;
using DoraIncidentNotification.Models;
using DoraIncidentNotification.ViewModels;

namespace DoraIncidentNotification.Services;

/// <summary>
/// Fills the official AMF dora-incident-reporting-template-v1.2.xlsx with current field values.
/// Values are translated via the "List reference" sheet (raw enum key → display label).
/// Multi-value fields (EnumMulti, lists) are written one value per row starting at DataRow.
/// </summary>
public sealed class ExcelExportService
{
    private const int DataRow = 4;

    // (1-based column index, field ref) for sheet3 — Initial notification
    private static readonly (int Col, string Ref)[] InitialCols =
    [
        ( 1, "1.2"),  ( 2, "1.3a"), ( 3, "1.3b"),
        // cols 4-6: 1.4/1.5/1.6 handled per-entity below
        ( 7, "1.7"),  ( 8, "1.8"),  ( 9, "1.9"),
        (10, "1.10"), (11, "1.11"), (12, "1.12"),
        (13, "1.13"), (14, "1.14"), (15, "1.15"),
        // col 16 (P) is a visual separator in the template
        (17, "2.1"),  (18, "2.2"),  (19, "2.3"),  (20, "2.4"),
        (21, "2.5"),  (22, "2.6"),  (23, "2.7"),  (24, "2.8"),
        (25, "2.9"),  (26, "2.10"),
    ];

    // (1-based column index, field ref) for sheet4 — Intermediate report
    private static readonly (int Col, string Ref)[] IntermediateCols =
    [
        ( 1, "3.1"),  ( 2, "3.2"),  ( 3, "3.3"),
        ( 4, "3.4"),  ( 5, "3.5"),  ( 6, "3.6"),  ( 7, "3.7"),
        ( 8, "3.8"),  ( 9, "3.9"),  (10, "3.10"), (11, "3.11"),
        (12, "3.12"), (13, "3.13"), (14, "3.14"), (15, "3.15"),
        (16, "3.16"), (17, "3.17"), (18, "3.18"), (19, "3.19"),
        (20, "3.20"), (21, "3.21"), (22, "3.22"), (23, "3.23"),
        (24, "3.24"), (25, "3.25"), (26, "3.26"),
        (27, "3.27"), (28, "3.28"), (29, "3.29"), (30, "3.30"),
        (31, "3.31"), (32, "3.32"), (33, "3.33"), (34, "3.34"),
        (35, "3.35"),
    ];

    // (1-based column index, field ref) for sheet5 — Final report
    private static readonly (int Col, string Ref)[] FinalCols =
    [
        ( 1, "4.1"),  ( 2, "4.2"),  ( 3, "4.3"),  ( 4, "4.4"),
        ( 5, "4.5"),  ( 6, "4.6"),  ( 7, "4.7"),  ( 8, "4.8"),
        ( 9, "4.9"),  (10, "4.10"), (11, "4.11"), (12, "4.12"),
        (13, "4.13"), (14, "4.14"), (15, "4.15"), (16, "4.16"),
    ];

    public void Export(MainViewModel vm, string outputPath)
    {
        using var templateStream = Assembly.GetExecutingAssembly()
            .GetManifestResourceStream("DoraIncidentNotification.Resources.amf-template-v1.2.xlsx")
            ?? throw new InvalidOperationException("Template AMF v1.2 introuvable dans les ressources.");

        using var wb = new XLWorkbook(templateStream);

        // Build the display-value lookup from the "List reference" sheet (sheet 6)
        var lookup = BuildValueLookup(wb.Worksheet(6));

        // sheet indices (1-based):
        // 1=Reporting instructions, 2=Type of submission, 3=Initial notification,
        // 4=Intermediate report, 5=Final report, 6=List reference
        FillSubmissionTypeSheet(wb.Worksheet(2), vm, lookup);
        FillInitialNotificationSheet(wb.Worksheet(3), vm, lookup);
        FillColumnarSheet(wb.Worksheet(4), IntermediateCols, vm, lookup);
        FillColumnarSheet(wb.Worksheet(5), FinalCols, vm, lookup);

        wb.SaveAs(outputPath);
    }

    // ── List reference lookup ──────────────────────────────────────────────────

    /// <summary>
    /// Scans the "List reference" sheet for paired columns: the header of each LIST column
    /// starts with "LIST", and the DESC column immediately follows. Builds a case-insensitive
    /// dict from raw enum key → display label.
    /// </summary>
    private static Dictionary<string, string> BuildValueLookup(IXLWorksheet listRef)
    {
        var lookup = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        int lastRow = listRef.LastRowUsed()?.RowNumber() ?? 1;
        int lastCol = listRef.LastColumnUsed()?.ColumnNumber() ?? 1;

        for (int col = 1; col <= lastCol; col++)
        {
            var header = listRef.Cell(1, col).GetString();
            if (!header.StartsWith("LIST", StringComparison.OrdinalIgnoreCase))
                continue;

            int descCol = col + 1;
            for (int row = 2; row <= lastRow; row++)
            {
                var raw = listRef.Cell(row, col).GetString().Trim();
                var desc = listRef.Cell(row, descCol).GetString().Trim();
                if (raw.Length > 0 && desc.Length > 0 && !raw.StartsWith('#'))
                    lookup.TryAdd(raw, desc);
            }
        }

        return lookup;
    }

    // ── Sheet fillers ──────────────────────────────────────────────────────────

    private static void FillSubmissionTypeSheet(IXLWorksheet ws, MainViewModel vm,
        Dictionary<string, string> lookup)
    {
        var raw = FormatSubmissionType(vm.CurrentSubmissionType);
        ws.Cell(DataRow, 1).Value = Translate(raw, lookup);
    }

    private static void FillInitialNotificationSheet(IXLWorksheet ws, MainViewModel vm,
        Dictionary<string, string> lookup)
    {
        FillColumnarSheet(ws, InitialCols, vm, lookup);

        // Affected entities: 1.4 (type) → col 4, 1.5 (name) → col 5, 1.6 (LEI) → col 6
        // Each entity gets its own row starting at DataRow.
        var entities = vm.AffectedEntities;
        for (int i = 0; i < entities.Count; i++)
        {
            int row = DataRow + i;
            var e = entities[i];

            // Types can be multiple: one per sub-row
            var types = e.TypeField.SelectedValues.ToList();
            for (int t = 0; t < types.Count; t++)
                ws.Cell(row + t, 4).Value = Translate(types[t], lookup);

            ws.Cell(row, 5).Value = e.NameField.TextValue ?? string.Empty;
            ws.Cell(row, 6).Value = e.LeiField.TextValue ?? string.Empty;
        }
    }

    private static void FillColumnarSheet(IXLWorksheet ws, (int Col, string Ref)[] cols,
        MainViewModel vm, Dictionary<string, string> lookup)
    {
        foreach (var (col, fieldRef) in cols)
        {
            var values = GetValues(fieldRef, vm);
            for (int i = 0; i < values.Count; i++)
                ws.Cell(DataRow + i, col).Value = Translate(values[i], lookup);
        }
    }

    // ── Value extraction ───────────────────────────────────────────────────────

    private static IReadOnlyList<string> GetValues(string fieldRef, MainViewModel vm)
    {
        var def = FieldRegistry.All.FirstOrDefault(f => f.Ref == fieldRef);
        if (def is null) return [];

        switch (def.Type)
        {
            case FieldType.EnumMulti:
            case FieldType.CountryMulti:
            case FieldType.ActualEstimateTriple:
                return vm.GetList(fieldRef);

            case FieldType.Bool:
                return vm.GetBool(fieldRef) switch
                {
                    true => ["yes"],
                    false => ["no"],
                    null => [],
                };

            default:
                var s = vm.GetString(fieldRef);
                return string.IsNullOrEmpty(s) ? [] : [s];
        }
    }

    // ── Helpers ────────────────────────────────────────────────────────────────

    private static string Translate(string raw, Dictionary<string, string> lookup) =>
        lookup.TryGetValue(raw, out var display) ? display : raw;

    private static string FormatSubmissionType(SubmissionType type) => type switch
    {
        SubmissionType.Initial => "INITIAL_NOTIFICATION",
        SubmissionType.Intermediate => "INTERMEDIATE_REPORT",
        SubmissionType.Final => "FINAL_REPORT",
        SubmissionType.Reclassified => "MAJOR_INCIDENT_RECLASSIFIED_AS_NON-MAJOR",
        _ => string.Empty,
    };
}
