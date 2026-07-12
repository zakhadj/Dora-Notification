# DORA Incident Notification

Application de bureau Windows 11 pour remplir et générer des fichiers JSON de notification
d'incident majeur lié aux TIC, conformes au schéma ACPR **`IR-1.3.0`** (Règlement d'exécution UE
2025/302). Couvre les quatre types de remise du cycle DORA : notification initiale, rapport
intermédiaire, rapport final, et reclassification en incident non majeur.

## Formats d'export

Le dossier saisi peut être exporté sous trois formes :

- **JSON `IR-1.3.0`** — le livrable réglementaire, conforme au schéma ACPR et validé avant export.
- **Excel AMF** — remplissage du **modèle officiel de l'AMF** (`dora-incident-reporting-template-v1.2.xlsx`)
  avec les valeurs saisies. Les clés d'énumération sont traduites en libellés lisibles via la feuille
  « List reference » du modèle, les champs multi-valeurs sont écrits une valeur par ligne, et chaque
  type de remise alimente sa feuille dédiée (notification initiale, rapport intermédiaire, rapport
  final). Produit un classeur prêt à être déposé sur le portail AMF.
- **PDF** — récapitulatif imprimable du dossier.

## Téléchargement

Deux livrables sont publiés dans les [Releases](../../releases) :

- **Installeur** (`DoraIncidentNotification-Setup-x.y.z.exe`) — recommandé. Assistant
  d'installation classique : raccourcis menu Démarrer, désinstalleur propre, et **vérification
  automatique du runtime .NET 8 Desktop** (téléchargé et installé silencieusement s'il est absent).
  Léger (build framework-dépendant).
- **Exécutable autonome** (`DoraIncidentNotification.exe`) — un seul fichier self-contained
  (~68 Mo, runtime .NET embarqué) exécutable sur une machine Windows 11 vierge, sans installation
  ni prérequis.

## Build

Le SDK .NET 8 doit être installé. Exécutable autonome self-contained (un seul `.exe`, aucun
prérequis sur la machine cible) :

```powershell
cd DoraIncidentNotification
dotnet publish -c Release -r win-x64
```

Version framework-dépendante (légère, requiert le runtime .NET 8 Desktop sur la machine cible —
c'est celle qu'empaquette l'installeur) :

```powershell
dotnet publish DoraIncidentNotification\DoraIncidentNotification.csproj `
  -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true `
  -o publish\framework-dependent
```

Pour compiler et lancer en développement :

```powershell
dotnet build DoraIncidentNotification\DoraIncidentNotification.csproj
dotnet run --project DoraIncidentNotification
```

### Installeur

Le script Inno Setup `installer/DoraIncidentNotification.iss` produit `Setup.exe` à partir de la
build framework-dépendante. Il faut [Inno Setup 6](https://jrsoftware.org/isdl.php) installé :

```powershell
& "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe" installer\DoraIncidentNotification.iss
```

Le setup est généré dans `installer\Output\`.

## Architecture

- `Models/` : `FieldType`, `FieldDefinition`, `Enums` (catalogue des énumérations Annexe A),
  `Dtos/` (mappage 1:1 avec le schéma IR-1.3.0).
- `Data/` : `FieldRegistry` (les 77 champs du formulaire, source unique de vérité pilotant
  l'interface), `SectionRegistry` (regroupement en cartes), `ProBtpEntities`, `RootCauseMapping`.
- `Services/` : `JsonExportService` / `JsonImportService` (état ↔ JSON), `ValidationService`
  (règles de champ, caractère majeur, validation JSON Schema via NJsonSchema), `PdfExportService`
  (récapitulatif PDF via PDFsharp-MigraDoc), `SettingsService` (persistance locale).
- `ViewModels/` : `MainViewModel` (état complet du dossier), `FieldViewModel`, `SectionViewModel`,
  `AffectedEntityViewModel`, `AppShellViewModel` (navigation écran de démarrage ↔ espace de travail).
- `Views/` : `StartView`, `MainView` (espace de travail à trois zones), `Templates/`
  (`DataTemplateSelector` par `FieldType`, un éditeur par type plutôt que des champs codés en dur).

L'interface est **pilotée par le registre** : aucun des 77 champs n'est codé en dur dans le XAML.
`FieldRegistry` définit chaque champ une fois (référence, intitulé, type d'éditeur, bloc,
obligation, aide contextuelle) ; les `FieldViewModel` sont générés dynamiquement et l'éditeur est
choisi via `FieldEditorSelector` selon le `FieldType`.

## Note sur le schéma NJsonSchema

NJsonSchema 11.6.1 ne résout pas correctement un `$ref` vers `$defs` situé à plus d'un niveau de
profondeur depuis la racine du document (par ex. `incident` → `classificationTypes.items` →
`$ref ClassificationType`). `ValidationService` contourne ce comportement en aplatissant tous les
`$defs` du schéma avant de le transmettre à NJsonSchema ; cela n'affecte que la copie en mémoire
utilisée pour la validation, jamais le schéma embarqué ni le JSON produit.

## Licences des bibliothèques tierces

- `System.Text.Json` : intégré au runtime .NET.
- `NJsonSchema` : licence MIT.
- `PDFsharp-MigraDoc` : licence MIT (ligne 6.x, sans dépendance GDI+, compatible publication
  single-file self-contained).
- Polices **IBM Plex Sans** / **IBM Plex Mono** : licence SIL Open Font License 1.1 (redistribuable),
  embarquées dans `Resources/Fonts/`.
