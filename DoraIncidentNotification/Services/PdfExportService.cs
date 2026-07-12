using System.IO;
using DoraIncidentNotification.Data;
using DoraIncidentNotification.Models;
using DoraIncidentNotification.ViewModels;
using MigraDoc.DocumentObjectModel;
using MigraDoc.Rendering;
using PdfSharp.Fonts;

namespace DoraIncidentNotification.Services;

/// <summary>Builds a read-only PDF summary of the current form state (spec section 12).</summary>
public sealed class PdfExportService
{
    static PdfExportService()
    {
        // PDFsharp 6.x is GDI-free by default: with no font resolver registered, it cannot
        // resolve any font request (not even the "Segoe UI"/"Courier New" used by the document
        // styles or by MigraDoc's own internal error rendering), and rendering throws
        // "the font ... cannot be resolved" instead of producing a PDF. UseWindowsFontsUnderWindows
        // makes it read real TrueType files straight from the Windows Fonts folder, which is
        // always present on the Windows 11 target machine this app ships to.
        if (GlobalFontSettings.FontResolver is null)
        {
            GlobalFontSettings.FontResolver = new WindowsFontResolver();
        }
    }

    public void Export(MainViewModel viewModel, string filePath)
    {
        var document = new Document();
        DefineStyles(document);

        var section = document.AddSection();
        section.PageSetup.TopMargin = "2cm";
        section.PageSetup.BottomMargin = "2cm";
        section.PageSetup.LeftMargin = "2cm";
        section.PageSetup.RightMargin = "2cm";

        AddHeader(section, viewModel);
        AddFooter(section);
        AddBody(section, viewModel);

        var renderer = new PdfDocumentRenderer { Document = document };
        renderer.RenderDocument();
        renderer.PdfDocument.Save(filePath);
    }

    private static void DefineStyles(Document document)
    {
        var normal = document.Styles["Normal"]!;
        normal.Font.Name = "Segoe UI";
        normal.Font.Size = 9.5;

        var heading = document.Styles.AddStyle("BlockHeading", "Normal");
        heading.Font.Size = 14;
        heading.Font.Bold = true;
        heading.Font.Color = new Color(0x17, 0x1C, 0x26);
        heading.ParagraphFormat.SpaceBefore = "0.6cm";
        heading.ParagraphFormat.SpaceAfter = "0.2cm";

        var cardTitle = document.Styles.AddStyle("CardTitle", "Normal");
        cardTitle.Font.Size = 10.5;
        cardTitle.Font.Bold = true;
        cardTitle.ParagraphFormat.SpaceBefore = "0.35cm";
        cardTitle.ParagraphFormat.SpaceAfter = "0.1cm";

        var refLabel = document.Styles.AddStyle("FieldRef", "Normal");
        refLabel.Font.Name = "Consolas";
        refLabel.Font.Size = 8;
        refLabel.Font.Color = new Color(0x4B, 0x2E, 0xA6);

        var fieldLabel = document.Styles.AddStyle("FieldLabel", "Normal");
        fieldLabel.Font.Size = 9;
        fieldLabel.Font.Bold = true;

        var fieldValue = document.Styles.AddStyle("FieldValue", "Normal");
        fieldValue.Font.Size = 9.5;
        fieldValue.ParagraphFormat.SpaceAfter = "0.25cm";

        var footer = document.Styles.AddStyle("FooterText", "Normal");
        footer.Font.Size = 8;
        footer.Font.Color = new Color(0x8A, 0x93, 0xA2);
    }

    private static void AddHeader(Section section, MainViewModel vm)
    {
        var header = section.Headers.Primary.AddParagraph();
        header.Format.Font.Size = 9;
        header.AddFormattedText("DORA Incident Notification", TextFormat.Bold);
        header.AddTab();
        header.AddText(vm.SubmissionTypeLabel);

        var title = section.AddParagraph();
        title.Format.Font.Size = 18;
        title.Format.Font.Bold = true;
        title.Format.SpaceAfter = "0.1cm";
        title.AddText("Notification d'incident majeur lié aux TIC");

        var sub = section.AddParagraph();
        sub.Format.Font.Size = 9.5;
        sub.Format.Font.Color = new Color(0x5C, 0x66, 0x75);
        sub.Format.SpaceAfter = "0.5cm";
        sub.AddText($"Type de remise : {vm.SubmissionTypeLabel}");
        sub.AddLineBreak();
        sub.AddText($"Code de référence interne (2.1) : {vm.GetString("2.1") ?? "(non renseigné)"}");
        sub.AddLineBreak();
        sub.AddText($"Entité soumettante : {vm.GetString("1.2") ?? "(non renseigné)"}");
        sub.AddLineBreak();
        sub.AddText($"Document généré le : {DateTime.Now:dd/MM/yyyy à HH:mm}");

        var rule = section.AddParagraph();
        rule.Format.Borders.Bottom.Width = "0.5pt";
        rule.Format.Borders.Bottom.Color = new Color(0xE4, 0xE8, 0xEE);
        rule.Format.SpaceAfter = "0.3cm";
    }

    private static void AddFooter(Section section)
    {
        var footer = section.Footers.Primary.AddParagraph();
        footer.Style = "FooterText";
        footer.Format.Alignment = ParagraphAlignment.Center;
        footer.AddText("Document de travail, non transmis automatiquement. Page ");
        footer.AddPageField();
        footer.AddText(" / ");
        footer.AddNumPagesField();
    }

    private static void AddBody(Section section, MainViewModel vm)
    {
        foreach (var blockSection in vm.Sections)
        {
            if (blockSection.Definition.Id == "g-affected")
            {
                AddAffectedEntities(section, vm);
                continue;
            }

            var visibleFields = blockSection.Fields.Where(f => f.IsVisible && f.HasValue()).ToList();
            if (visibleFields.Count == 0)
            {
                continue;
            }

            var cardTitle = section.AddParagraph(blockSection.Definition.TitleFr);
            cardTitle.Style = "CardTitle";

            foreach (var field in visibleFields)
            {
                AddField(section, field.Definition, FormatValue(field));
            }
        }
    }

    private static void AddAffectedEntities(Section section, MainViewModel vm)
    {
        var entities = vm.AffectedEntities.Where(e => e.NameField.HasValue() || e.LeiField.HasValue()).ToList();
        if (entities.Count == 0)
        {
            return;
        }

        var cardTitle = section.AddParagraph("Entités financières touchées");
        cardTitle.Style = "CardTitle";

        for (var i = 0; i < entities.Count; i++)
        {
            var entity = entities[i];
            AddField(section, FieldRegistry.Get("1.5"), entity.NameField.TextValue ?? "(non renseigné)", $"Entité {i + 1}");
            AddField(section, FieldRegistry.Get("1.6"), entity.LeiField.TextValue ?? "(non renseigné)", $"Entité {i + 1}");
            AddField(section, FieldRegistry.Get("1.4"), string.Join(", ", entity.TypeField.SelectedValues), $"Entité {i + 1}");
        }
    }

    private static void AddField(Section section, FieldDefinition definition, string value, string? prefix = null)
    {
        var p = section.AddParagraph();
        p.Style = "FieldValue";

        var refRun = p.AddFormattedText(definition.Ref, "FieldRef");
        refRun.Font.Size = 8;
        p.AddText("  ");
        p.AddFormattedText((prefix is null ? string.Empty : prefix + " - ") + definition.LabelFr + " : ", "FieldLabel");
        p.AddText(value);
    }

    private static string FormatValue(FieldViewModel field) => field.Definition.Type switch
    {
        FieldType.ActualEstimateTriple => string.Join(", ", field.GetListValue()),
        FieldType.EnumMulti or FieldType.CountryMulti => string.Join(", ", field.SelectedValues),
        FieldType.Bool => field.BoolValue is true ? "Oui" : field.BoolValue is false ? "Non" : "(non renseigné)",
        _ => field.TextValue ?? string.Empty,
    };
}

/// <summary>
/// PDFsharp 6.x ships GDI-free: with no resolver registered it cannot turn a font family name
/// into glyph data at all, including for MigraDoc's own internal default/error font ("Courier
/// New"). Reads the actual TrueType files straight from the Windows Fonts folder, which is
/// always present on the Windows 11 machines this app targets; any unrecognized family name
/// (MigraDoc internals, future style additions) falls back to Segoe UI rather than throwing.
/// </summary>
internal sealed class WindowsFontResolver : IFontResolver
{
    private static readonly string FontsDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);

    public byte[] GetFont(string faceName) => File.ReadAllBytes(Path.Combine(FontsDirectory, faceName));

    public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic)
    {
        var file = familyName switch
        {
            "Consolas" => isBold ? "consolab.ttf" : "consola.ttf",
            "Courier New" => isBold && isItalic ? "courbi.ttf" : isBold ? "courbd.ttf" : isItalic ? "couri.ttf" : "cour.ttf",
            _ => isBold && isItalic ? "segoeuiz.ttf" : isBold ? "segoeuib.ttf" : isItalic ? "segoeuii.ttf" : "segoeui.ttf",
        };

        return new FontResolverInfo(file);
    }
}
