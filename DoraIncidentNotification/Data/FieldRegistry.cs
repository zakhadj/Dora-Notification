using DoraIncidentNotification.Models;

namespace DoraIncidentNotification.Data;

/// <summary>
/// The ordered, exhaustive list of every field in the IR-1.3.0 form (spec Annex C), with its
/// JSON location (Annex B), editor type (section 5), block, and required-ness rules
/// (sections 6.1/6.2). This is the single source of truth the UI is generated from: nothing
/// is hardcoded per field in XAML.
///
/// French label wording and several help-text clarifications (precise percentage
/// denominators for 3.5/3.7/3.10, the suggested vocabulary for 3.27) are cross-checked
/// against the ACPR's own reference workbook (reference/DORA_champs.xlsx, sheets
/// DORA.IR.i18n and DORA.IR.Annotations), not just the prompt's prose.
///
/// RequiredIn for block-1 fields includes <see cref="SubmissionType.Reclassified"/> (the
/// submitting/affected entity still needs identifying even when reclassifying an incident as
/// non-major); RequiredIn for block 2-4 fields omits it per the legend ("O" = always required
/// "hors reclassification"), since section 4 only adds field 2.10 as required there.
///
/// Field 2.1 is marked "O (F strict)" in the prompt's prose table, which is ambiguous; the
/// embedded schema is authoritative here and only hard-requires incident.financialEntityCode
/// in the intermediate_report and final_report dependency branches, not initial_notification,
/// so RequiredIn is Intermediate|Final (the field is still shown, just not yet mandatory, from
/// the initial notification onward since it is the user's own incident reference number).
/// </summary>
public static class FieldRegistry
{
    private const SubmissionType AllFour =
        SubmissionType.Initial | SubmissionType.Intermediate | SubmissionType.Final | SubmissionType.Reclassified;

    private const SubmissionType AllThree =
        SubmissionType.Initial | SubmissionType.Intermediate | SubmissionType.Final;

    private const SubmissionType InterFinal = SubmissionType.Intermediate | SubmissionType.Final;

    private const SubmissionType FinalOnly = SubmissionType.Final;

    public static readonly IReadOnlyList<FieldDefinition> All =
    [
        // ===================== BLOC 1 : Informations generales =====================
        new(
            Ref: "1.1",
            LabelFr: "Type de soumission",
            JsonPath: "incidentSubmission",
            Type: FieldType.EnumSingle,
            Block: FieldBlock.General,
            EnumKey: EnumKey.IncidentSubmission,
            RequiredIn: AllFour,
            RequiredWhen: null,
            Default: "initial_notification",
            Help: new FieldHelp(
                "Type de soumission",
                "Détermine le cycle de déclaration et le périmètre de blocs affichés : notification initiale, rapport intermédiaire, rapport final, ou reclassification en incident non majeur.",
                Note: "À mettre à jour à chaque nouvelle remise, même quand on reprend les données de la notification initiale dans un rapport ultérieur.",
                InfoNote: "Le modèle est cumulatif : chaque type ajoute ses propres blocs à ceux du type précédent, sauf la reclassification qui n'ajoute que le champ 2.10.")),

        new(
            Ref: "1.2",
            LabelFr: "Nom de l'entité soumettant le rapport",
            JsonPath: "submittingEntity.name",
            Type: FieldType.Text,
            Block: FieldBlock.General,
            EnumKey: null,
            RequiredIn: AllFour,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Nom de l'entité soumettant le rapport",
                "Dénomination légale de l'entité financière qui transmet la déclaration à l'autorité compétente.")),

        new(
            Ref: "1.3a",
            LabelFr: "Code LEI de l'entité soumettante",
            JsonPath: "submittingEntity.LEI",
            Type: FieldType.Lei,
            Block: FieldBlock.General,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: lookup => string.IsNullOrWhiteSpace(lookup.GetString("1.3b")),
            Default: null,
            Help: new FieldHelp(
                "Code LEI de l'entité soumettant le rapport",
                "Identifiant LEI sur 20 caractères.",
                Format: "^[A-Z0-9]{18}[0-9]{2}$",
                Note: "Seul le LEI brut est accepté, sans préfixe ni texte additionnel. Renseigne 1.3a ou 1.3b (au moins l'un des deux).")),

        new(
            Ref: "1.3b",
            LabelFr: "Code d'identification EU ID",
            JsonPath: "submittingEntity.code",
            Type: FieldType.Text,
            Block: FieldBlock.General,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: lookup => string.IsNullOrWhiteSpace(lookup.GetString("1.3a")),
            Default: null,
            Help: new FieldHelp(
                "Code d'identification de l'entité soumettant le rapport (EU ID)",
                "Code d'identification alternatif au LEI, à fournir pour l'entité soumettante.",
                Note: "Renseigne 1.3a ou 1.3b (au moins l'un des deux) ; les deux peuvent coexister.")),

        new(
            Ref: "1.4",
            LabelFr: "Type d'entité financière touchée",
            JsonPath: "affectedEntity[].affectedEntityType",
            Type: FieldType.EnumMulti,
            Block: FieldBlock.General,
            EnumKey: EnumKey.AffectedEntityType,
            RequiredIn: AllFour,
            RequiredWhen: null,
            Default: new[] { "insurance_and_reinsurance_undertaking" },
            Help: new FieldHelp(
                "Type d'entité financière touchée",
                "Catégorie réglementaire de l'entité touchée. Liste fermée (23 valeurs).",
                Note: "Valeur par défaut pour le groupe : insurance_and_reinsurance_undertaking.")),

        new(
            Ref: "1.5",
            LabelFr: "Nom de l'entité financière touchée",
            JsonPath: "affectedEntity[].name",
            Type: FieldType.Text,
            Block: FieldBlock.General,
            EnumKey: null,
            RequiredIn: AllFour,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Nom de l'entité financière touchée",
                "Alimenté automatiquement par la sélection du champ 1.6. Passe en saisie libre si « Autre » est sélectionné.",
                Note: "Utilise toujours la même orthographe (le nom légal de l'entité, pas une abréviation) afin de permettre les recoupements entre déclarations.")),

        new(
            Ref: "1.6",
            LabelFr: "Sélection de l'entité touchée et LEI",
            JsonPath: "affectedEntity[].LEI",
            Type: FieldType.EntitySelector,
            Block: FieldBlock.General,
            EnumKey: null,
            RequiredIn: AllFour,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Sélection de l'entité financière touchée",
                "La sélection d'une entité du groupe copie automatiquement les 20 caractères du LEI dans ce champ, renseigne le nom (1.5) et pré-renseigne la société mère ultime (1.13/1.14). « Autre » permet une saisie manuelle du LEI (format toujours contrôlé).",
                Note: "Certaines déclarations ajoutent à tort un préfixe (« LEI : ») ou un autre code : seul le LEI brut est accepté.",
                InfoNote: "Entités pré-enregistrées : BTP Prévoyance, Prodigeo, RegardBTP, PRO BTP Finance, SAF BTP Vie, SAF BTP IARD.")),

        new(
            Ref: "1.13",
            LabelFr: "Nom de la société mère ultime",
            JsonPath: "ultimateParentUndertaking.name",
            Type: FieldType.Text,
            Block: FieldBlock.General,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Nom de la société mère ultime",
                "Sélection rapide de la société mère ultime. Pré-rempli sur « BTP Prévoyance » : la société mère ultime du périmètre est toujours cette entité d'assurance, quelle que soit l'entité touchée en 1.6. Choisis « Autre » pour saisir un nom manuellement.",
                Note: "Emploie toujours la même orthographe (nom légal, pas d'abréviation) d'une déclaration à l'autre.")),

        new(
            Ref: "1.14",
            LabelFr: "Code LEI de la société mère ultime",
            JsonPath: "ultimateParentUndertaking.LEI",
            Type: FieldType.Lei,
            Block: FieldBlock.General,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Code LEI de la société mère ultime",
                "Pré-rempli depuis la sélection rapide de 1.13, reste éditable.",
                Format: "^[A-Z0-9]{18}[0-9]{2}$",
                Note: "N'indique que le LEI brut, sans préfixe « LEI : ».")),

        new(
            Ref: "1.7",
            LabelFr: "Nom du contact principal",
            JsonPath: "primaryContact.name",
            Type: FieldType.Text,
            Block: FieldBlock.General,
            EnumKey: null,
            RequiredIn: AllFour,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Nom de la personne de contact principale",
                "Nom du contact principal pour le suivi de l'incident par l'autorité.",
                Note: "Vérifie que l'adresse associée (1.8) est réellement relevée : les boîtes communes bloquent parfois les retours de l'autorité.")),

        new(
            Ref: "1.8",
            LabelFr: "Email du contact principal",
            JsonPath: "primaryContact.email",
            Type: FieldType.Text,
            Block: FieldBlock.General,
            EnumKey: null,
            RequiredIn: AllFour,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Adresse électronique de la personne de contact principale",
                "Adresse électronique du contact principal. Doit être une adresse activement suivie et utilisable pour faciliter les retours sur l'incident.")),

        new(
            Ref: "1.9",
            LabelFr: "Téléphone du contact principal",
            JsonPath: "primaryContact.phone",
            Type: FieldType.Phone,
            Block: FieldBlock.General,
            EnumKey: null,
            RequiredIn: AllFour,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Numéro de téléphone de la personne de contact principale",
                "Numéro de téléphone joignable du contact principal, format international recommandé (ex. +33...).")),

        new(
            Ref: "1.10",
            LabelFr: "Nom du deuxième contact",
            JsonPath: "secondaryContact.name",
            Type: FieldType.Text,
            Block: FieldBlock.General,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Nom de la deuxième personne de contact",
                "Contact secondaire, optionnel mais recommandé pour garantir la joignabilité pendant la gestion de l'incident.")),

        new(
            Ref: "1.11",
            LabelFr: "Email du deuxième contact",
            JsonPath: "secondaryContact.email",
            Type: FieldType.Text,
            Block: FieldBlock.General,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Adresse électronique de la deuxième personne de contact",
                "Adresse électronique du contact secondaire.")),

        new(
            Ref: "1.12",
            LabelFr: "Téléphone du deuxième contact",
            JsonPath: "secondaryContact.phone",
            Type: FieldType.Phone,
            Block: FieldBlock.General,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Numéro de téléphone de la deuxième personne de contact",
                "Numéro de téléphone joignable du contact secondaire.")),

        new(
            Ref: "1.15",
            LabelFr: "Monnaie de déclaration",
            JsonPath: "reportCurrency",
            Type: FieldType.EnumSingle,
            Block: FieldBlock.General,
            EnumKey: EnumKey.ReportCurrency,
            RequiredIn: AllFour,
            RequiredWhen: null,
            Default: "EUR",
            Help: new FieldHelp(
                "Monnaie de déclaration",
                "Monnaie utilisée pour tous les montants du dossier. Liste fermée, valeur par défaut EUR.")),

        // ===================== BLOC 2 : Notification initiale =====================
        new(
            Ref: "2.1",
            LabelFr: "Code de référence interne de l'incident",
            JsonPath: "incident.financialEntityCode",
            Type: FieldType.InternalCode,
            Block: FieldBlock.Initial,
            EnumKey: null,
            RequiredIn: InterFinal,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Code de référence de l'incident attribué par l'entité financière",
                "Code libre interne, limité aux caractères alphanumériques et au tiret.",
                Format: "^[A-Za-z0-9-]+$",
                Note: "En cas d'incident multi-entités, utilise un numéro commun complété d'un suffixe par entité (ex. 312245-a, 312245-b) : les codes doivent rester distincts pour chaque entité qui soumet un reporting. Devient strictement obligatoire à partir du rapport intermédiaire.")),

        new(
            Ref: "2.2",
            LabelFr: "Date-heure de détection",
            JsonPath: "incident.detectionDateTime",
            Type: FieldType.DateTimeUtc,
            Block: FieldBlock.Initial,
            EnumKey: null,
            RequiredIn: AllThree,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Date et heure de détection de l'incident majeur lié aux TIC",
                "Moment de détection de l'incident.",
                Format: "YYYY-MM-DDThh:mm:ssZ",
                Note: "Cohérence attendue avec la survenance (3.2), la durée (3.15) et la reprise du service (3.3).")),

        new(
            Ref: "2.3",
            LabelFr: "Date-heure de classification majeur",
            JsonPath: "incident.classificationDateTime",
            Type: FieldType.DateTimeUtc,
            Block: FieldBlock.Initial,
            EnumKey: null,
            RequiredIn: AllThree,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Date et heure de classification de l'incident lié aux TIC comme majeur",
                "Moment où l'incident a été classé comme majeur.",
                Format: "YYYY-MM-DDThh:mm:ssZ")),

        new(
            Ref: "2.4",
            LabelFr: "Description de l'incident",
            JsonPath: "incident.incidentDescription",
            Type: FieldType.TextArea,
            Block: FieldBlock.Initial,
            EnumKey: null,
            RequiredIn: AllThree,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Description de l'incident majeur lié aux TIC",
                "Description compréhensible par un lecteur externe à l'entité : explique précisément le problème et en quoi il est majeur, sans abréviations internes.")),

        new(
            Ref: "2.5",
            LabelFr: "Critères de classification",
            JsonPath: "incident.classificationTypes[].classificationCriterion",
            Type: FieldType.EnumMulti,
            Block: FieldBlock.Initial,
            EnumKey: EnumKey.ClassificationCriterion,
            RequiredIn: AllThree,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Critères de classification donnant lieu à la déclaration d'incident",
                "Liste des critères qui rendent l'incident déclarable. Sélectionne uniquement les critères réellement remplis ; chaque critère coché ouvre ses propres sous-champs dans les blocs 3 et 4.",
                Note: "Majeur si et seulement si : (A) un type d'incident est cybersecurity-related, OU (B) critical_services_affected coché ET au moins 2 autres critères parmi les 6 (voir le validateur sous ce champ). Vérifie ces critères avant de notifier un incident qui ne serait, en réalité, pas majeur.")),

        new(
            Ref: "2.6",
            LabelFr: "Pays touchés (répartition géographique)",
            JsonPath: "incident.classificationTypes[geographical_spread].countryCodeMaterialityThresholds",
            Type: FieldType.CountryMulti,
            Block: FieldBlock.Initial,
            EnumKey: EnumKey.CountryCode,
            RequiredIn: SubmissionType.None,
            RequiredWhen: lookup => lookup.GetList("2.5").Contains("geographical_spread"),
            Default: null,
            Help: new FieldHelp(
                "Seuils d'importance significative pour le critère de classification « répartition géographique »",
                "Liste fermée de codes pays EEE.",
                Note: "Obligatoire si le critère geographical_spread est retenu en 2.5.")),

        new(
            Ref: "2.7",
            LabelFr: "Mode de détection",
            JsonPath: "incident.incidentDiscovery",
            Type: FieldType.EnumSingle,
            Block: FieldBlock.Initial,
            EnumKey: EnumKey.IncidentDiscovery,
            RequiredIn: AllThree,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Détection de l'incident majeur lié aux TIC",
                "Origine de la détection de l'incident. Liste fermée.")),

        new(
            Ref: "2.8",
            LabelFr: "Origine : prestataire tiers",
            JsonPath: "incident.originatesFromThirdPartyProvider",
            Type: FieldType.Text,
            Block: FieldBlock.Initial,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Mention indiquant si l'incident majeur lié aux TIC est imputable à un prestataire tiers ou à une autre entité financière",
                "Si un prestataire est à l'origine de l'incident : indique son nom et un code identifiant unique (LEI, EUID...), en précisant quel code est utilisé.",
                Note: "Ne pas écrire « oui ». Laisse le champ vide si l'incident n'est pas causé par un tiers.")),

        new(
            Ref: "2.9",
            LabelFr: "Activation du plan de continuité",
            JsonPath: "incident.isBusinessContinuityActivated",
            Type: FieldType.Bool,
            Block: FieldBlock.Initial,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Activation du plan de continuité des activités, s'il est activé",
                "Indique si le plan de continuité d'activité (PCA) a été activé en réponse à l'incident.")),

        new(
            Ref: "2.10",
            LabelFr: "Autres informations utiles",
            JsonPath: "incident.otherInformation",
            Type: FieldType.TextArea,
            Block: FieldBlock.Initial,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: lookup => lookup.CurrentSubmissionType == SubmissionType.Reclassified,
            Default: null,
            Help: new FieldHelp(
                "Autres informations utiles",
                "Informations non couvertes par le modèle.",
                Note: "Obligatoire en cas de reclassification en incident non majeur : ce champ doit alors motiver la décision de reclassifier l'incident.")),

        // ===================== BLOC 3 : Rapport intermediaire =====================
        new(
            Ref: "3.1",
            LabelFr: "Code de référence ACPR",
            JsonPath: "incident.competentAuthorityCode",
            Type: FieldType.Text,
            Block: FieldBlock.Intermediate,
            EnumKey: null,
            RequiredIn: InterFinal,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Code de référence de l'incident attribué par l'autorité compétente",
                "Code transmis par l'ACPR dans l'accusé de réception de la remise initiale. Usuellement composé de l'année (4 chiffres), d'un I (incident) ou M (menace), puis de 7 chiffres, mais aucun format n'est imposé par le schéma : saisie libre.",
                Note: "À récupérer dans l'accusé de réception initial, envoyé par mail, avant de remplir le rapport intermédiaire.")),

        new(
            Ref: "3.2",
            LabelFr: "Date-heure de survenance",
            JsonPath: "incident.incidentOccurrenceDateTime",
            Type: FieldType.DateTimeUtc,
            Block: FieldBlock.Intermediate,
            EnumKey: null,
            RequiredIn: InterFinal,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Date et heure auxquelles l'incident majeur lié aux TIC est survenu",
                "Moment de survenance effective de l'incident.",
                Format: "YYYY-MM-DDThh:mm:ssZ",
                Note: "Cohérence avec la durée (3.15), l'interruption (3.16) et la reprise du service (3.3).")),

        new(
            Ref: "3.3",
            LabelFr: "Date-heure de reprise du service",
            JsonPath: "impactAssessment.serviceImpact.serviceRestorationDateTime",
            Type: FieldType.DateTimeUtc,
            Block: FieldBlock.Intermediate,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Date et heure auxquelles les services, activités ou opérations ont repris",
                "Date et heure de reprise des services, activités ou opérations.",
                Format: "YYYY-MM-DDThh:mm:ssZ")),

        new(
            Ref: "3.4",
            LabelFr: "Nombre de clients touchés",
            JsonPath: "impactAssessment.affectedAssets.affectedClients.number",
            Type: FieldType.Integer,
            Block: FieldBlock.Intermediate,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: lookup => lookup.GetList("2.5").Contains("clients_financial_counterparts_and_transactions_affected"),
            Default: null,
            Help: new FieldHelp(
                "Nombre des clients touchés",
                "Valeur absolue, sans séparateur de milliers.",
                Note: "Cohérence attendue avec le pourcentage (3.5). Qualification majeur (UE 2025/302) : critère clients_financial_counterparts_and_transactions_affected retenu si ce nombre dépasse 100 000.")),

        new(
            Ref: "3.5",
            LabelFr: "Pourcentage de clients touchés",
            JsonPath: "impactAssessment.affectedAssets.affectedClients.percentage",
            Type: FieldType.Percentage,
            Block: FieldBlock.Intermediate,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: lookup => lookup.GetList("2.5").Contains("clients_financial_counterparts_and_transactions_affected"),
            Default: null,
            Help: new FieldHelp(
                "Pourcentage de clients touchés",
                "5 chiffres max dont 1 décimale (arrondi au supérieur), sans symbole %. Exemple : 150.45 devient 150.5.",
                Note: "Calculé par rapport au nombre total de clients de l'entité. Cohérence attendue avec le nombre (3.4). Qualification majeur (UE 2025/302) : critère clients_financial_counterparts_and_transactions_affected retenu si ce pourcentage dépasse 10%.")),

        new(
            Ref: "3.6",
            LabelFr: "Nombre de contreparties financières touchées",
            JsonPath: "impactAssessment.affectedAssets.affectedFinancialCounterparts.number",
            Type: FieldType.Integer,
            Block: FieldBlock.Intermediate,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: lookup => lookup.GetList("2.5").Contains("clients_financial_counterparts_and_transactions_affected"),
            Default: null,
            Help: new FieldHelp(
                "Nombre des contreparties financières touchées",
                "Valeur absolue, sans séparateur de milliers.",
                Note: "Cohérence attendue avec le pourcentage (3.7).")),

        new(
            Ref: "3.7",
            LabelFr: "Pourcentage de contreparties financières touchées",
            JsonPath: "impactAssessment.affectedAssets.affectedFinancialCounterparts.percentage",
            Type: FieldType.Percentage,
            Block: FieldBlock.Intermediate,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: lookup => lookup.GetList("2.5").Contains("clients_financial_counterparts_and_transactions_affected"),
            Default: null,
            Help: new FieldHelp(
                "Pourcentage de contreparties financières touchées",
                "5 chiffres max dont 1 décimale (arrondi au supérieur), sans symbole %.",
                Note: "Calculé par rapport au nombre total de contreparties de l'entité. Qualification majeur (UE 2025/302) : critère clients_financial_counterparts_and_transactions_affected retenu si ce pourcentage dépasse 30%.")),

        new(
            Ref: "3.8",
            LabelFr: "Incidence sur clients ou contreparties importants",
            JsonPath: "impactAssessment.hasImpactOnRelevantClients",
            Type: FieldType.Bool,
            Block: FieldBlock.Intermediate,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: lookup => lookup.GetList("2.5").Contains("clients_financial_counterparts_and_transactions_affected"),
            Default: null,
            Help: new FieldHelp(
                "Incidence sur les clients ou contreparties financières importants",
                "Indique si l'incident a une incidence sur des clients ou contreparties financières particulièrement importants pour l'entité.")),

        new(
            Ref: "3.9",
            LabelFr: "Nombre de transactions touchées",
            JsonPath: "impactAssessment.affectedAssets.affectedTransactions.number",
            Type: FieldType.Integer,
            Block: FieldBlock.Intermediate,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: lookup => lookup.GetList("2.5").Contains("clients_financial_counterparts_and_transactions_affected"),
            Default: null,
            Help: new FieldHelp(
                "Nombre des transactions touchées",
                "Valeur absolue, sans séparateur de milliers.",
                Note: "Cohérence attendue avec le pourcentage (3.10).")),

        new(
            Ref: "3.10",
            LabelFr: "Pourcentage de transactions touchées",
            JsonPath: "impactAssessment.affectedAssets.affectedTransactions.percentage",
            Type: FieldType.Percentage,
            Block: FieldBlock.Intermediate,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: lookup => lookup.GetList("2.5").Contains("clients_financial_counterparts_and_transactions_affected"),
            Default: null,
            Help: new FieldHelp(
                "Pourcentage de transactions touchées",
                "5 chiffres max dont 1 décimale (arrondi au supérieur), sans symbole %.",
                Note: "Calculé par rapport au nombre moyen journalier de transactions effectuées par l'entité, et non par rapport aux transactions survenues pendant l'incident : il est donc normal de ne tomber qu'exceptionnellement sur un pourcentage exact. Qualification majeur (UE 2025/302) : critère clients_financial_counterparts_and_transactions_affected retenu si ce pourcentage dépasse 10%.")),

        new(
            Ref: "3.11",
            LabelFr: "Valeur des transactions touchées",
            JsonPath: "impactAssessment.affectedAssets.valueOfAffectedTransactions",
            Type: FieldType.Decimal,
            Block: FieldBlock.Intermediate,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: lookup => lookup.GetList("2.5").Contains("clients_financial_counterparts_and_transactions_affected"),
            Default: null,
            Help: new FieldHelp(
                "Valeur des transactions touchées (en k-monnaie)",
                "Montant exprimé en k-monnaie : la valeur 1 vaut 1 000 unités de la monnaie de déclaration (1.15).",
                Note: "Valeur absolue, aucun séparateur de milliers.")),

        new(
            Ref: "3.12",
            LabelFr: "Chiffres réels ou estimés",
            JsonPath: "impactAssessment.affectedAssets.numbersActualEstimate",
            Type: FieldType.ActualEstimateTriple,
            Block: FieldBlock.Intermediate,
            EnumKey: EnumKey.NumbersActualEstimate,
            RequiredIn: InterFinal,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Mention précisant si les chiffres sont réels ou sont des estimations, ou s'il n'y a pas eu d'incidence",
                "Trois réponses obligatoires : une pour les clients, une pour les transactions, une pour les contreparties financières (chiffres réels, estimation, ou pas d'impact).")),

        new(
            Ref: "3.13",
            LabelFr: "Atteinte à la réputation",
            JsonPath: "incident.classificationTypes[reputational_impact].reputationalImpactType",
            Type: FieldType.EnumMulti,
            Block: FieldBlock.Intermediate,
            EnumKey: EnumKey.ReputationalImpactType,
            RequiredIn: SubmissionType.None,
            RequiredWhen: lookup => lookup.GetList("2.5").Contains("reputational_impact"),
            Default: null,
            Help: new FieldHelp(
                "Atteinte à la réputation",
                "Liste fermée des manifestations de l'atteinte à la réputation observées.",
                Note: "Obligatoire si le critère reputational_impact est retenu en 2.5.")),

        new(
            Ref: "3.14",
            LabelFr: "Informations sur l'atteinte à la réputation",
            JsonPath: "incident.classificationTypes[reputational_impact].reputationalImpactDescription",
            Type: FieldType.TextArea,
            Block: FieldBlock.Intermediate,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: lookup => lookup.GetList("2.5").Contains("reputational_impact"),
            Default: null,
            Help: new FieldHelp(
                "Informations contextuelles sur l'atteinte à la réputation",
                "Décris le type de médias et la couverture médiatique (locale, nationale, internationale), les risques pour les clients mis en évidence, la communication faite aux médias, et toute fausse information ayant circulé.")),

        new(
            Ref: "3.15",
            LabelFr: "Durée de l'incident",
            JsonPath: "incident.incidentDuration",
            Type: FieldType.Duration,
            Block: FieldBlock.Intermediate,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Durée de l'incident majeur lié aux TIC",
                "Format Jours:Heures:Minutes. Un incident de 4h12 s'écrit 00:04:12.",
                Note: "Qualification majeur (UE 2025/302) : critère duration_and_service_downtime retenu si la durée dépasse 24h.")),

        new(
            Ref: "3.16",
            LabelFr: "Interruption de service",
            JsonPath: "impactAssessment.serviceImpact.serviceDowntime",
            Type: FieldType.Duration,
            Block: FieldBlock.Intermediate,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Interruptions de service",
                "Format Jours:Heures:Minutes.",
                Note: "Qualification majeur (UE 2025/302) : critère duration_and_service_downtime retenu si l'interruption dépasse 2h. Cohérence attendue avec la durée (3.15) : l'interruption de service ne peut excéder la durée totale de l'incident.")),

        new(
            Ref: "3.17",
            LabelFr: "Durée et interruption réelles ou estimées",
            JsonPath: "informationDurationServiceDowntimeActualOrEstimate",
            Type: FieldType.EnumSingle,
            Block: FieldBlock.Intermediate,
            EnumKey: EnumKey.InformationDurationServiceDowntimeActualOrEstimate,
            RequiredIn: SubmissionType.None,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Mention précisant si les chiffres relatifs à la durée et à l'interruption de service sont réels ou sont des estimations",
                "Précise si les valeurs de durée (3.15) et d'interruption (3.16) sont des chiffres réels, des estimations, un mélange, ou si l'information n'est pas disponible.")),

        new(
            Ref: "3.18",
            LabelFr: "Types d'incidence dans les États membres",
            JsonPath: "incident.classificationTypes[geographical_spread].memberStatesImpactType",
            Type: FieldType.EnumMulti,
            Block: FieldBlock.Intermediate,
            EnumKey: EnumKey.MemberStatesImpactType,
            RequiredIn: SubmissionType.None,
            RequiredWhen: lookup => lookup.GetList("2.5").Contains("geographical_spread"),
            Default: null,
            Help: new FieldHelp(
                "Types d'incidence dans les États membres",
                "Catégories d'acteurs touchés dans chaque État membre listé en 2.6 : choisis une réponse du menu déroulant, pas une saisie libre.",
                Note: "Obligatoire si le critère geographical_spread est retenu en 2.5.")),

        new(
            Ref: "3.19",
            LabelFr: "Description de l'incidence par État membre",
            JsonPath: "incident.classificationTypes[geographical_spread].memberStatesImpactTypeDescription",
            Type: FieldType.TextArea,
            Block: FieldBlock.Intermediate,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: lookup => lookup.GetList("2.5").Contains("geographical_spread"),
            Default: null,
            Help: new FieldHelp(
                "Description de la manière dont l'incident majeur lié aux TIC a une incidence dans d'autres États membres",
                "Décris l'incidence et la gravité dans chaque État membre touché, y compris l'évaluation pour : les clients, les contreparties financières, les succursales de l'entité, les autres entités financières du groupe actives dans cet État membre, les infrastructures de marché, et les prestataires tiers communs à d'autres entités financières le cas échéant.",
                Note: "Obligatoire si le critère geographical_spread est retenu en 2.5.")),

        new(
            Ref: "3.20",
            LabelFr: "Seuils pour le critère pertes de données",
            JsonPath: "incident.classificationTypes[data_losses].dataLosseMaterialityThresholds",
            Type: FieldType.EnumMulti,
            Block: FieldBlock.Intermediate,
            EnumKey: EnumKey.DataLosseMaterialityThresholds,
            RequiredIn: SubmissionType.None,
            RequiredWhen: lookup => lookup.GetList("2.5").Contains("data_losses"),
            Default: null,
            Help: new FieldHelp(
                "Seuils d'importance significative pour le critère de classification « pertes de données »",
                "Propriétés de sécurité de l'information affectées : disponibilité, authenticité, intégrité, confidentialité.",
                Note: "Obligatoire si le critère data_losses est retenu en 2.5.")),

        new(
            Ref: "3.21",
            LabelFr: "Description des pertes de données",
            JsonPath: "incident.classificationTypes[data_losses].dataLossesDescription",
            Type: FieldType.TextArea,
            Block: FieldBlock.Intermediate,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: lookup => lookup.GetList("2.5").Contains("data_losses"),
            Default: null,
            Help: new FieldHelp(
                "Description des pertes de données",
                "Description factuelle des données perdues, indisponibles ou compromises et de leur volume.",
                Note: "Obligatoire si le critère data_losses est retenu en 2.5.")),

        new(
            Ref: "3.22",
            LabelFr: "Services critiques touchés",
            JsonPath: "impactAssessment.criticalServicesAffected",
            Type: FieldType.TextArea,
            Block: FieldBlock.Intermediate,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: lookup => lookup.GetList("2.5").Contains("critical_services_affected"),
            Default: null,
            Help: new FieldHelp(
                "Critère de classification « services critiques touchés »",
                "Liste et décris les services critiques ou importants affectés par l'incident.",
                Note: "Obligatoire si le critère critical_services_affected est retenu en 2.5.")),

        new(
            Ref: "3.23",
            LabelFr: "Type d'incident majeur",
            JsonPath: "incident.incidentType.incidentClassification",
            Type: FieldType.EnumMulti,
            Block: FieldBlock.Intermediate,
            EnumKey: EnumKey.IncidentClassification,
            RequiredIn: InterFinal,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Type de l'incident majeur lié aux TIC",
                "Liste fermée. En cas de « other », décris précisément la classification dans le champ 3.24.",
                Note: "La présence de cybersecurity-related suffit à elle seule à établir le caractère majeur (voie A du validateur).")),

        new(
            Ref: "3.24",
            LabelFr: "Autres types d'incidents",
            JsonPath: "incident.incidentType.otherIncidentClassification",
            Type: FieldType.TextArea,
            Block: FieldBlock.Intermediate,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: lookup => lookup.GetList("3.23").Contains("other"),
            Default: null,
            Help: new FieldHelp(
                "Autres types d'incidents",
                "Description du type d'incident lorsque « other » est sélectionné en 3.23.")),

        new(
            Ref: "3.25",
            LabelFr: "Menaces et techniques utilisées",
            JsonPath: "incident.incidentType.threatTechniques",
            Type: FieldType.EnumMulti,
            Block: FieldBlock.Intermediate,
            EnumKey: EnumKey.ThreatTechniques,
            RequiredIn: SubmissionType.None,
            RequiredWhen: lookup => lookup.GetList("3.23").Contains("cybersecurity-related"),
            Default: null,
            Help: new FieldHelp(
                "Menaces et techniques utilisées par l'acteur de la menace",
                "Techniques d'attaque identifiées. Obligatoire si le type d'incident est cybersecurity-related ; en cas de « other », décris la technique dans le champ 3.26.")),

        new(
            Ref: "3.26",
            LabelFr: "Autres techniques",
            JsonPath: "incident.incidentType.otherThreatTechniques",
            Type: FieldType.TextArea,
            Block: FieldBlock.Intermediate,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: lookup => lookup.GetList("3.25").Contains("other"),
            Default: null,
            Help: new FieldHelp(
                "Autres types de techniques",
                "Description de la technique lorsque « other » est sélectionné en 3.25.")),

        new(
            Ref: "3.27",
            LabelFr: "Domaines fonctionnels et processus touchés",
            JsonPath: "impactAssessment.affectedFunctionalAreas",
            Type: FieldType.TextArea,
            Block: FieldBlock.Intermediate,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Informations sur les domaines fonctionnels et les processus opérationnels touchés",
                "Champ libre, mais il est recommandé de se limiter au vocabulaire du règlement d'exécution (UE) 2025/302.",
                Note: "Domaines fonctionnels usuels : marketing et développement commercial, service client, gestion produit, conformité réglementaire, gestion des risques, finance et comptabilité, RH et services généraux, informatique. Processus métier usuels (extrait) : gestion de la relation client, paiements et virements, gestion des sinistres et prestations, conservation d'actifs, gestion des investissements, compensation et règlement, souscription d'assurance, gestion de portefeuille.")),

        new(
            Ref: "3.28",
            LabelFr: "Composants d'infrastructure touchés",
            JsonPath: "impactAssessment.isAffectedInfrastructureComponents",
            Type: FieldType.TriState,
            Block: FieldBlock.Intermediate,
            EnumKey: EnumKey.YesNoUnknown,
            RequiredIn: FinalOnly,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Composants d'infrastructure touchés soutenant les processus opérationnels",
                "Indique si des composants d'infrastructure TIC ont été touchés (oui / non / information indisponible).")),

        new(
            Ref: "3.29",
            LabelFr: "Description des composants d'infrastructure",
            JsonPath: "impactAssessment.affectedInfrastructureComponents",
            Type: FieldType.TextArea,
            Block: FieldBlock.Intermediate,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Informations sur les composants d'infrastructure touchés soutenant les processus opérationnels",
                "Description des composants d'infrastructure TIC affectés (type, fournisseur, rôle).")),

        new(
            Ref: "3.30",
            LabelFr: "Incidence sur les intérêts financiers des clients",
            JsonPath: "impactAssessment.isImpactOnFinancialInterest",
            Type: FieldType.TriState,
            Block: FieldBlock.Intermediate,
            EnumKey: EnumKey.YesNoUnknown,
            RequiredIn: SubmissionType.None,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Incidence sur les intérêts financiers des clients",
                "Indique si l'incident a une incidence sur les intérêts financiers des clients (oui / non / information indisponible).")),

        new(
            Ref: "3.31",
            LabelFr: "Déclaration à d'autres autorités",
            JsonPath: "reportingToOtherAuthorities",
            Type: FieldType.EnumMulti,
            Block: FieldBlock.Intermediate,
            EnumKey: EnumKey.ReportingToOtherAuthorities,
            RequiredIn: InterFinal,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Déclaration à d'autres autorités",
                "Liste fermée, champ obligatoire.",
                Note: "Réponds « none » si seule l'autorité compétente DORA a été notifiée.")),

        new(
            Ref: "3.32",
            LabelFr: "Indication des autres autorités",
            JsonPath: "reportingToOtherAuthoritiesOther",
            Type: FieldType.TextArea,
            Block: FieldBlock.Intermediate,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: lookup => lookup.GetList("3.31").Contains("other"),
            Default: null,
            Help: new FieldHelp(
                "Indication des « autres » autorités",
                "Précise le nom de toutes les autres autorités ayant reçu un reporting de l'incident, lorsque « other » est sélectionné en 3.31.")),

        new(
            Ref: "3.33",
            LabelFr: "Actions temporaires prises ou prévues",
            JsonPath: "impactAssessment.serviceImpact.isTemporaryActionsMeasuresForRecovery",
            Type: FieldType.Bool,
            Block: FieldBlock.Intermediate,
            EnumKey: null,
            RequiredIn: InterFinal,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Actions/mesures temporaires prises ou prévues pour le rétablissement après l'incident",
                "Indique si des actions ou mesures temporaires de rétablissement ont été prises ou sont prévues.")),

        new(
            Ref: "3.34",
            LabelFr: "Description des actions temporaires",
            JsonPath: "impactAssessment.serviceImpact.descriptionOfTemporaryActionsMeasuresForRecovery",
            Type: FieldType.TextArea,
            Block: FieldBlock.Intermediate,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: lookup => lookup.GetBool("3.33") == true,
            Default: null,
            Help: new FieldHelp(
                "Description de toute action et mesure temporaire prise ou prévue pour le rétablissement après l'incident",
                "Décris les actions immédiates prises (isolement réseau, procédures de contournement, blocage de ports, activation du site de reprise...), avec leur date et heure de mise en œuvre et la date prévue de retour au site primaire.",
                Note: "Obligatoire si 3.33 est « Oui ».")),

        new(
            Ref: "3.35",
            LabelFr: "Indicateurs de compromission",
            JsonPath: "incident.incidentType.indicatorsOfCompromise",
            Type: FieldType.TextArea,
            Block: FieldBlock.Intermediate,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: lookup => lookup.GetList("3.23").Contains("cybersecurity-related"),
            Default: null,
            Help: new FieldHelp(
                "Indicateurs de compromission",
                "IoC techniques : domaines C2, hashes, clés de registre, etc.",
                Note: "Obligatoire si le type d'incident est cybersecurity-related.")),

        // ===================== BLOC 4 : Rapport final =====================
        new(
            Ref: "4.1",
            LabelFr: "Classification générale des causes",
            JsonPath: "incident.rootCauseHLClassification",
            Type: FieldType.EnumMulti,
            Block: FieldBlock.Final,
            EnumKey: EnumKey.RootCauseHLClassification,
            RequiredIn: FinalOnly,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Classification générale des causes originelles de l'incident",
                "Liste fermée de causes originelles de haut niveau, obligatoire dans le rapport final.")),

        new(
            Ref: "4.2",
            LabelFr: "Classification détaillée des causes",
            JsonPath: "incident.rootCausesDetailedClassification",
            Type: FieldType.EnumMulti,
            Block: FieldBlock.Final,
            EnumKey: EnumKey.RootCausesDetailedClassification,
            RequiredIn: FinalOnly,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Classification détaillée des causes originelles de l'incident",
                "Liste fermée de 28 causes détaillées. Une cohérence est attendue avec 4.1 : par exemple, si 4.1 contient system_failure_malfunction, choisis des causes détaillées préfixées par system_failure_.",
                Note: "Obligatoire dans le rapport final. Quatre de ces causes (préfixées process_failure_insufficient_monitoring..., process_failure_ICT_risk_management..., process_failure_insufficient_or_failure_of_ict_operations... et process_failure_inadequate_ict_systems_acquisition...) rendent le champ 4.3 obligatoire et en filtrent les options.")),

        new(
            Ref: "4.3",
            LabelFr: "Classification additionnelle des causes",
            JsonPath: "incident.rootCausesAdditionalClassification",
            Type: FieldType.EnumMulti,
            Block: FieldBlock.Final,
            EnumKey: EnumKey.RootCausesAdditionalClassification,
            RequiredIn: SubmissionType.None,
            RequiredWhen: lookup => RootCauseMapping.AnyTriggerSelected(lookup.GetList("4.2")),
            Default: null,
            Help: new FieldHelp(
                "Classification supplémentaire des causes originelles de l'incident",
                "Les options proposées sont filtrées pour n'afficher que celles des familles réellement déclenchées en 4.2. La précision doit rester cohérente avec la cause détaillée choisie (un problème de surveillance doit être précisé parmi les options de surveillance, pas ailleurs).",
                Note: "Visible et obligatoire uniquement si au moins une des quatre causes déclenchantes est sélectionnée en 4.2.")),

        new(
            Ref: "4.4",
            LabelFr: "Autres types de causes",
            JsonPath: "incident.rootCausesOther",
            Type: FieldType.TextArea,
            Block: FieldBlock.Final,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: lookup => lookup.GetList("4.2").Any(v => v.EndsWith("_other", StringComparison.Ordinal)),
            Default: null,
            Help: new FieldHelp(
                "Autres types de causes originelles",
                "Description requise lorsque 4.2 contient une valeur se terminant par _other.")),

        new(
            Ref: "4.5",
            LabelFr: "Informations sur les causes (mode opératoire)",
            JsonPath: "incident.rootCausesInformation",
            Type: FieldType.TextArea,
            Block: FieldBlock.Final,
            EnumKey: null,
            RequiredIn: FinalOnly,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Informations sur les causes originelles de l'incident",
                "En cas d'action malveillante : décris le mode opératoire, les tactiques, techniques et procédures utilisées, ainsi que le vecteur d'entrée. Sinon : décris la séquence des événements ayant conduit à l'incident.",
                Note: "Toujours obligatoire dans le rapport final, qu'il y ait eu malveillance ou non.")),

        new(
            Ref: "4.6",
            LabelFr: "Résumé de la résolution",
            JsonPath: "incident.incidentResolutionSummary",
            Type: FieldType.TextArea,
            Block: FieldBlock.Final,
            EnumKey: null,
            RequiredIn: FinalOnly,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Résumé de la résolution de l'incident",
                "Décris les actions de résolution définitive (hors actions temporaires), la part respective du prestataire tiers et de l'entité, les éventuelles adaptations de procédures, les contrôles supplémentaires mis en place avec leur calendrier, et les enseignements tirés de l'incident.")),

        new(
            Ref: "4.7",
            LabelFr: "Date-heure de traitement de la cause",
            JsonPath: "incident.rootCauseAddressingDateTime",
            Type: FieldType.DateTimeUtc,
            Block: FieldBlock.Final,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Date et heure de traitement de la cause originelle de l'incident",
                "Moment où la cause originelle de l'incident a été traitée.",
                Format: "YYYY-MM-DDThh:mm:ssZ")),

        new(
            Ref: "4.8",
            LabelFr: "Date-heure de résolution",
            JsonPath: "incident.incidentResolutionDateTime",
            Type: FieldType.DateTimeUtc,
            Block: FieldBlock.Final,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Date et heure de résolution de l'incident",
                "Moment de résolution définitive de l'incident.",
                Format: "YYYY-MM-DDThh:mm:ssZ")),

        new(
            Ref: "4.9",
            LabelFr: "Écart vs mise en œuvre prévue",
            JsonPath: "incident.incidentResolutionVsPlannedImplementation",
            Type: FieldType.TextArea,
            Block: FieldBlock.Final,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Informations indiquant si la date de résolution définitive de l'incident diffère de la date de mise en œuvre initialement prévue",
                "Décris l'écart entre la résolution effective et le plan de reprise initialement prévu (ex. RTO du plan de continuité).")),

        new(
            Ref: "4.10",
            LabelFr: "Évaluation des risques pour les fonctions critiques",
            JsonPath: "incident.assessmentOfRiskToCriticalFunctions",
            Type: FieldType.TextArea,
            Block: FieldBlock.Final,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Évaluation des risques pour les fonctions critiques aux fins de la résolution",
                "Évaluation du risque résiduel pour les fonctions critiques de l'entité après résolution.")),

        new(
            Ref: "4.11",
            LabelFr: "Informations utiles aux autorités de résolution",
            JsonPath: "incident.informationRelevantToResolutionAuthorities",
            Type: FieldType.TextArea,
            Block: FieldBlock.Final,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Informations utiles aux autorités de résolution",
                "Informations pertinentes pour les autorités de résolution : impact sur les fonctions critiques, sur le plan de résolution, sur la solvabilité ou la liquidité, etc.")),

        new(
            Ref: "4.12",
            LabelFr: "Seuil pour le critère conséquences économiques",
            JsonPath: "incident.classificationTypes[economic_impact].economicImpactMaterialityThreshold",
            Type: FieldType.Text,
            Block: FieldBlock.Final,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: lookup => lookup.GetList("2.5").Contains("economic_impact"),
            Default: null,
            Help: new FieldHelp(
                "Seuil d'importance significative pour le critère de classification « conséquences économiques »",
                "Précise le seuil de matérialité économique atteint (ex. pourcentage du revenu net annuel total).",
                Note: "Obligatoire si le critère economic_impact est retenu en 2.5.")),

        new(
            Ref: "4.13",
            LabelFr: "Coûts et pertes directs et indirects bruts",
            JsonPath: "incident.grossAmountIndirectDirectCosts",
            Type: FieldType.Decimal,
            Block: FieldBlock.Final,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Montant des coûts et pertes directs et indirects bruts",
                "Montant exprimé en k-monnaie : « 0.1 » correspond à 100 unités de la monnaie de déclaration.",
                Note: "Valeur absolue, sans séparateur de milliers. En dessous de 100 000 (k-monnaie), une alerte invite à reconsidérer la qualification majeur au regard des autres critères.")),

        new(
            Ref: "4.14",
            LabelFr: "Montant des recouvrements",
            JsonPath: "incident.financialRecoveriesAmount",
            Type: FieldType.Decimal,
            Block: FieldBlock.Final,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Montant des recouvrements financiers",
                "Montant exprimé en k-monnaie, valeur absolue sans séparateur de milliers.")),

        new(
            Ref: "4.15",
            LabelFr: "Incidents non majeurs récurrents",
            JsonPath: "incident.recurringNonMajorIncidentsDescription",
            Type: FieldType.TextArea,
            Block: FieldBlock.Final,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Mention précisant si les incidents non majeurs ont été récurrents",
                "Décris les incidents non majeurs récurrents liés à la même cause sous-jacente, avec leurs références.")),

        new(
            Ref: "4.16",
            LabelFr: "Date-heure des incidents récurrents",
            JsonPath: "incident.recurringIncidentDate",
            Type: FieldType.DateTimeUtc,
            Block: FieldBlock.Final,
            EnumKey: null,
            RequiredIn: SubmissionType.None,
            RequiredWhen: null,
            Default: null,
            Help: new FieldHelp(
                "Date et heure auxquelles les incidents récurrents sont survenus",
                "Date du premier des incidents non majeurs récurrents décrits en 4.15.",
                Format: "YYYY-MM-DDThh:mm:ssZ")),
    ];

    private static readonly Dictionary<string, FieldDefinition> ByRef =
        All.ToDictionary(f => f.Ref, StringComparer.Ordinal);

    public static FieldDefinition Get(string @ref) => ByRef[@ref];

    public static bool TryGet(string @ref, out FieldDefinition? field) => ByRef.TryGetValue(@ref, out field);

    public static IEnumerable<FieldDefinition> ByBlock(FieldBlock block) => All.Where(f => f.Block == block);
}
