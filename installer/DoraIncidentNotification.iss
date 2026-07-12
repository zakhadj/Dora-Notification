; Inno Setup script — DORA Incident Notification
; Empaquette la build framework-dependante (publish\framework-dependent\) et vérifie / installe
; le runtime .NET 8 Desktop (win-x64) s'il est absent de la machine cible.
;
; Compilation : & "%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe" installer\DoraIncidentNotification.iss
; Prérequis   : avoir d'abord produit publish\framework-dependent\DoraIncidentNotification.exe
;               (dotnet publish ... --self-contained false -p:PublishSingleFile=true)

#define AppName "DORA Incident Notification"
#define AppVersion "1.3.0"
#define AppPublisher "Zak Hadj"
#define AppExeName "DoraIncidentNotification.exe"
; URL evergreen officiel Microsoft vers le dernier runtime .NET 8 Desktop x64
#define DotNetRuntimeUrl "https://aka.ms/dotnet/8.0/windowsdesktop-runtime-win-x64.exe"

[Setup]
AppId={{B7E5D3A1-4C9F-4E2A-9D6B-1F0A8C3E5D72}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
AppVerName={#AppName} {#AppVersion}
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
UninstallDisplayName={#AppName}
UninstallDisplayIcon={app}\{#AppExeName}
OutputDir=Output
OutputBaseFilename=DoraIncidentNotification-Setup-{#AppVersion}
SetupIconFile=..\DoraIncidentNotification\Resources\AppIcon.ico
WizardStyle=modern
Compression=lzma2/max
SolidCompression=yes
; Installation par-utilisateur par défaut (aucun UAC) ; l'utilisateur peut choisir "tous les
; utilisateurs" (Program Files) via la boîte de dialogue d'élévation.
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
DisableProgramGroupPage=yes

[Languages]
Name: "french"; MessagesFile: "compiler:Languages\French.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "..\publish\framework-dependent\{#AppExeName}"; DestDir: "{app}"; Flags: ignoreversion
; Copie tout autre fichier d'accompagnement éventuel de la build framework-dependante.
Source: "..\publish\framework-dependent\*"; DestDir: "{app}"; Excludes: "{#AppExeName}"; Flags: ignoreversion recursesubdirs skipifsourcedoesntexist

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExeName}"
Name: "{group}\{cm:UninstallProgram,{#AppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExeName}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[Code]
var
  DownloadPage: TDownloadWizardPage;

{ Détecte un runtime .NET 8 Desktop (x64) via la présence d'un dossier 8.* sous
  <ProgramFiles>\dotnet\shared\Microsoft.WindowsDesktop.App — méthode la plus fiable,
  indépendante de la présence de dotnet.exe sur le PATH. }
function DotNetDesktop8Installed: Boolean;
var
  FindRec: TFindRec;
  BaseDir: String;
begin
  Result := False;
  BaseDir := GetEnv('ProgramW6432');
  if BaseDir = '' then
    BaseDir := ExpandConstant('{commonpf}');
  BaseDir := BaseDir + '\dotnet\shared\Microsoft.WindowsDesktop.App';
  if FindFirst(BaseDir + '\8.*', FindRec) then
  try
    repeat
      if (FindRec.Attributes and FILE_ATTRIBUTE_DIRECTORY) <> 0 then
      begin
        Result := True;
        Break;
      end;
    until not FindNext(FindRec);
  finally
    FindClose(FindRec);
  end;
end;

procedure InitializeWizard;
begin
  DownloadPage := CreateDownloadPage(
    'Prérequis : runtime .NET 8 Desktop',
    'Téléchargement du composant Microsoft requis pour exécuter l''application.', nil);
end;

function NextButtonClick(CurPageID: Integer): Boolean;
var
  ResultCode: Integer;
begin
  Result := True;
  if (CurPageID = wpReady) and (not DotNetDesktop8Installed) then
  begin
    DownloadPage.Clear;
    DownloadPage.Add('{#DotNetRuntimeUrl}', 'windowsdesktop-runtime-8-win-x64.exe', '');
    DownloadPage.Show;
    try
      try
        DownloadPage.Download;
      except
        SuppressibleMsgBox(
          'Le téléchargement du runtime .NET 8 Desktop a échoué (connexion Internet ?).' + #13#10 +
          'Installez-le manuellement depuis :' + #13#10 +
          'https://dotnet.microsoft.com/download/dotnet/8.0/runtime' + #13#10 +
          'puis relancez cette installation.',
          mbError, MB_OK, IDOK);
        Result := False;
        Exit;
      end;
    finally
      DownloadPage.Hide;
    end;
    { Installe le runtime en silencieux (déclenche une invite UAC : l'installeur MS s'élève). }
    if Exec(ExpandConstant('{tmp}\windowsdesktop-runtime-8-win-x64.exe'),
            '/install /quiet /norestart', '', SW_SHOWNORMAL, ewWaitUntilTerminated, ResultCode) then
    begin
      { 0 = succès ; 3010 = succès nécessitant un redémarrage. }
      if (ResultCode <> 0) and (ResultCode <> 3010) then
      begin
        SuppressibleMsgBox(
          Format('L''installation du runtime .NET a renvoyé le code %d.', [ResultCode]) + #13#10 +
          'L''application pourrait ne pas démarrer tant que le runtime .NET 8 Desktop n''est pas installé.',
          mbError, MB_OK, IDOK);
      end;
    end
    else
    begin
      SuppressibleMsgBox('Impossible de lancer l''installeur du runtime .NET.', mbError, MB_OK, IDOK);
      Result := False;
    end;
  end;
end;
