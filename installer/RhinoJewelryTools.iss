; Windows installer for Rhino Jewelry Tools.
; Installs the plugin for the current user into Rhino 8's package folder, the same place Rhino's
; Package Manager puts packages, so Rhino 8 loads it on its next start. No administrator rights needed.
; Build: ISCC.exe /DAppVer=0.1.0 /DStageDir=..\dist\stage /DOutDir=..\dist installer\RhinoJewelryTools.iss

#ifndef AppVer
  #define AppVer "0.0.0"
#endif
#ifndef StageDir
  #define StageDir "..\dist\stage"
#endif
#ifndef OutDir
  #define OutDir "..\dist"
#endif

#define PackageName "rhino-jewelry-tools"
#define PackagesRoot "{userappdata}\McNeel\Rhinoceros\packages\8.0"

[Setup]
AppId={{B7A9E3C2-4D15-4F6A-9C8E-2F71D5A04B93}
AppName=Rhino Jewelry Tools
AppVersion={#AppVer}
AppPublisher=Ata
AppPublisherURL=https://github.com/atakhadiviom/rhino-jewelry-plugin
DefaultDirName={#PackagesRoot}\{#PackageName}\{#AppVer}
DisableDirPage=yes
DisableProgramGroupPage=yes
DisableReadyPage=no
PrivilegesRequired=lowest
OutputDir={#OutDir}
OutputBaseFilename=RhinoJewelryTools-{#AppVer}-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayName=Rhino Jewelry Tools {#AppVer}
CloseApplications=no

[Messages]
WelcomeLabel2=This installs Rhino Jewelry Tools {#AppVer} for Rhino 8.%n%nClose Rhino before you continue. After setup, start Rhino 8, set the model units to millimetres and type JwStudio.

[InstallDelete]
; Remove any earlier version so Rhino never loads two copies.
Type: filesandordirs; Name: "{#PackagesRoot}\{#PackageName}"

[Files]
Source: "{#StageDir}\manifest.yml"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#StageDir}\RhinoJewelry.rhp"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#StageDir}\RhinoJewelry.deps.json"; DestDir: "{app}"; Flags: ignoreversion skipifsourcedoesntexist

[UninstallDelete]
Type: filesandordirs; Name: "{#PackagesRoot}\{#PackageName}"

[Code]
function RhinoIsRunning(): Boolean;
var
  ResultCode: Integer;
begin
  // tasklist prints the process when Rhino is open; findstr then exits with 0.
  Result := Exec(ExpandConstant('{cmd}'), '/C tasklist /FI "IMAGENAME eq Rhino.exe" | findstr /I "Rhino.exe" >nul',
    '', SW_HIDE, ewWaitUntilTerminated, ResultCode) and (ResultCode = 0);
end;

function InitializeSetup(): Boolean;
begin
  Result := True;
  if not (RegKeyExists(HKLM64, 'SOFTWARE\McNeel\Rhinoceros\8.0') or RegKeyExists(HKCU, 'SOFTWARE\McNeel\Rhinoceros\8.0')) then
    if MsgBox('Rhino 8 does not seem to be installed on this computer. Install the plugin anyway?', mbConfirmation, MB_YESNO) = IDNO then
      Result := False;
  while Result and RhinoIsRunning() do
    if MsgBox('Rhino is open. Close Rhino, then press OK to continue (or Cancel to stop).', mbInformation, MB_OKCANCEL) = IDCANCEL then
      Result := False;
end;
