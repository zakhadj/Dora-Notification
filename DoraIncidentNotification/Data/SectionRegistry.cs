using DoraIncidentNotification.Models;

namespace DoraIncidentNotification.Data;

/// <summary>One card in the center workspace: a titled group of consecutive, related field refs.</summary>
public sealed record SectionDefinition(string Id, string TitleFr, FieldBlock Block, IReadOnlyList<string> FieldRefs);

/// <summary>
/// Groups FieldRegistry entries into the mockup's cards. Mirrors the mockup's own card
/// boundaries where it renders one (g-entity, g-affected, ... m-type), and extends the same
/// grouping logic to the blocks the mockup only partially demoed.
/// </summary>
public static class SectionRegistry
{
    public static readonly IReadOnlyList<SectionDefinition> All =
    [
        new("g-entity", "Entité soumettant le rapport", FieldBlock.General, ["1.2", "1.3a", "1.3b"]),
        new("g-affected", "Entité financière touchée", FieldBlock.General, ["1.6", "1.4"]),
        new("g-parent", "Société mère ultime", FieldBlock.General, ["1.13", "1.14"]),
        new("g-contacts", "Personnes de contact", FieldBlock.General, ["1.7", "1.8", "1.9", "1.10", "1.11", "1.12"]),
        new("g-currency", "Monnaie de déclaration", FieldBlock.General, ["1.15"]),

        new("i-ref", "Référence et horodatage", FieldBlock.Initial, ["2.1", "2.2", "2.3"]),
        new("i-desc", "Description de l'incident", FieldBlock.Initial, ["2.4"]),
        new("i-class", "Critères de classification", FieldBlock.Initial, ["2.5", "2.6"]),
        new("i-detect", "Détection et origine", FieldBlock.Initial, ["2.7", "2.8"]),
        new("i-cont", "Continuité et autres informations", FieldBlock.Initial, ["2.9", "2.10"]),

        new("m-auth", "Suivi autorité compétente", FieldBlock.Intermediate, ["3.1"]),
        new("m-time", "Chronologie et durées", FieldBlock.Intermediate, ["3.2", "3.3", "3.15", "3.16", "3.17"]),
        new("m-assets", "Actifs touchés", FieldBlock.Intermediate, ["3.4", "3.5", "3.6", "3.7", "3.8", "3.9", "3.10", "3.11", "3.12"]),
        new("m-rep", "Réputation et pertes de données", FieldBlock.Intermediate, ["3.13", "3.14", "3.18", "3.19", "3.20", "3.21", "3.22"]),
        new("m-type", "Type d'incident et menaces", FieldBlock.Intermediate, ["3.23", "3.24", "3.25", "3.26", "3.35"]),
        new("m-infra", "Infrastructure et intérêts financiers", FieldBlock.Intermediate, ["3.27", "3.28", "3.29", "3.30"]),
        new("m-auth2", "Autorités et actions temporaires", FieldBlock.Intermediate, ["3.31", "3.32", "3.33", "3.34"]),

        new("f-root", "Causes originelles", FieldBlock.Final, ["4.1", "4.2", "4.3", "4.4", "4.5"]),
        new("f-res", "Résolution", FieldBlock.Final, ["4.6", "4.7", "4.8", "4.9", "4.10", "4.11"]),
        new("f-cost", "Conséquences et récurrence", FieldBlock.Final, ["4.12", "4.13", "4.14", "4.15", "4.16"]),
    ];
}
