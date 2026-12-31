#define MyAppName "OTIS Análisis Basic"
#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif

[Setup]
AppId={{8D4A6B7C-2F19-4A63-9D51-8A4E2D7C1B60}
AppName={#MyAppName}
AppVersion={#AppVersion}
AppPublisher=OTIS
DefaultDirName={autopf}\OTIS Análisis Basic
DefaultGroupName=OTIS Análisis Basic
DisableProgramGroupPage=yes
OutputDir=..\artifacts\installer
OutputBaseFilename=Instalar_OTIS
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
UninstallDisplayIcon={app}\OTIS.Desktop.exe
CloseApplications=yes
RestartApplications=no
SetupLogging=yes

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[Tasks]
Name: "desktopicon"; Description: "Crear un acceso directo en el escritorio"; GroupDescription: "Accesos directos:"
Name: "exceladdin"; Description: "Instalar y activar el complemento OTIS para Microsoft Excel"; GroupDescription: "Componentes opcionales:"; Flags: unchecked

[Files]
Source: "..\artifacts\OTIS-Complete\Desktop\OTIS.Desktop.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\artifacts\OTIS-Complete\ExcelAddIn\OTIS.ExcelAddIn.xll"; DestDir: "{app}\ExcelAddIn"; Flags: ignoreversion; Tasks: exceladdin
Source: "..\artifacts\OTIS-Complete\ExcelAddIn\OTIS.ExcelAddIn-x86.xll"; DestDir: "{app}\ExcelAddIn"; Flags: ignoreversion; Tasks: exceladdin
Source: "..\artifacts\OTIS-Complete\Prerequisites\windowsdesktop-runtime-x64.exe"; DestDir: "{tmp}"; Flags: deleteafterinstall; Tasks: exceladdin
Source: "..\artifacts\OTIS-Complete\Prerequisites\windowsdesktop-runtime-x86.exe"; DestDir: "{tmp}"; Flags: deleteafterinstall; Tasks: exceladdin

[Icons]
Name: "{group}\OTIS Análisis Basic"; Filename: "{app}\OTIS.Desktop.exe"
Name: "{autodesktop}\OTIS Análisis Basic"; Filename: "{app}\OTIS.Desktop.exe"; Tasks: desktopicon

[Run]
Filename: "{tmp}\windowsdesktop-runtime-x64.exe"; Parameters: "/install /quiet /norestart"; StatusMsg: "Instalando .NET 10 Desktop Runtime para Excel de 64 bits..."; Flags: runhidden waituntilterminated; Check: IsExcel64Selected
Filename: "{tmp}\windowsdesktop-runtime-x86.exe"; Parameters: "/install /quiet /norestart"; StatusMsg: "Instalando .NET 10 Desktop Runtime para Excel de 32 bits..."; Flags: runhidden waituntilterminated; Check: IsExcel32Selected
Filename: "{app}\OTIS.Desktop.exe"; Description: "Abrir OTIS Análisis Basic"; Flags: postinstall nowait skipifsilent

[Code]
var
  ExcelArchPage: TWizardPage;
  ExcelArchCombo: TNewComboBox;

function DetectExcelBitness: string;
var
  Value: string;
begin
  Result := '';
  if RegQueryStringValue(HKLM64, 'SOFTWARE\Microsoft\Office\ClickToRun\Configuration', 'Platform', Value) then
  begin
    Value := Lowercase(Value);
    if Pos('x86', Value) > 0 then Result := 'x86'
    else if Pos('x64', Value) > 0 then Result := 'x64';
  end;
  if (Result = '') and RegQueryStringValue(HKLM64, 'SOFTWARE\Microsoft\Office\16.0\Outlook', 'Bitness', Value) then
  begin
    Value := Lowercase(Value);
    if Pos('32', Value) > 0 then Result := 'x86'
    else if Pos('64', Value) > 0 then Result := 'x64';
  end;
  if (Result = '') and RegQueryStringValue(HKLM32, 'SOFTWARE\Microsoft\Office\16.0\Outlook', 'Bitness', Value) then
  begin
    Value := Lowercase(Value);
    if Pos('32', Value) > 0 then Result := 'x86'
    else if Pos('64', Value) > 0 then Result := 'x64';
  end;
  if Result = '' then
  begin
    if RegKeyExists(HKLM32, 'SOFTWARE\Microsoft\Office\16.0\Excel\InstallRoot') then Result := 'x86'
    else if RegKeyExists(HKLM64, 'SOFTWARE\Microsoft\Office\16.0\Excel\InstallRoot') then Result := 'x64';
  end;
end;

function GetExcelVersion: string;
var
  Versions: array[0..3] of string;
  I: Integer;
  Key: string;
begin
  Versions[0] := '16.0';
  Versions[1] := '15.0';
  Versions[2] := '14.0';
  Versions[3] := '12.0';
  Result := '16.0';
  for I := 0 to 3 do
  begin
    Key := 'SOFTWARE\Microsoft\Office\' + Versions[I] + '\Excel';
    if RegKeyExists(HKLM64, Key) or RegKeyExists(HKLM32, Key) or RegKeyExists(HKCU, Key) then
    begin
      Result := Versions[I];
      Exit;
    end;
  end;
end;

procedure InitializeWizard;
var
  Detected: string;
begin
  ExcelArchPage := CreateCustomPage(wpSelectTasks, 'Arquitectura de Excel', 'Selecciona la arquitectura de Microsoft Excel instalada en este equipo.');
  ExcelArchCombo := TNewComboBox.Create(ExcelArchPage);
  ExcelArchCombo.Parent := ExcelArchPage.Surface;
  ExcelArchCombo.Left := 0;
  ExcelArchCombo.Top := ScaleY(12);
  ExcelArchCombo.Width := ScaleX(300);
  ExcelArchCombo.Style := csDropDownList;
  ExcelArchCombo.Items.Add('Excel de 64 bits');
  ExcelArchCombo.Items.Add('Excel de 32 bits');
  Detected := DetectExcelBitness;
  if Detected = 'x86' then ExcelArchCombo.ItemIndex := 1
  else ExcelArchCombo.ItemIndex := 0;
end;

function ShouldSkipPage(CurPageID: Integer): Boolean;
begin
  Result := (CurPageID = ExcelArchPage.ID) and ((not WizardIsTaskSelected('exceladdin')) or (DetectExcelBitness <> ''));
end;

function GetExcelRegistryRoot: Integer;
begin
  if ExcelArchCombo.ItemIndex = 1 then Result := HKCU32
  else Result := HKCU64;
end;

function FindFreeOpenValue(const RootKey: Integer; const Key: string; const XllPath: string): string;
var
  I: Integer;
  Candidate: string;
  Existing: string;
begin
  Result := 'OPEN';
  for I := 0 to 99 do
  begin
    if I = 0 then Candidate := 'OPEN'
    else Candidate := 'OPEN' + IntToStr(I);
    if not RegQueryStringValue(RootKey, Key, Candidate, Existing) then
    begin
      Result := Candidate;
      Exit;
    end;
    if Pos(Lowercase(XllPath), Lowercase(Existing)) > 0 then
    begin
      Result := Candidate;
      Exit;
    end;
  end;
end;

procedure RegisterExcelAddIn;
var
  Key: string;
  XllPath: string;
  ValueName: string;
  Version: string;
  BitnessText: string;
  RootKey: Integer;
begin
  Version := GetExcelVersion;
  Key := 'Software\Microsoft\Office\' + Version + '\Excel\Options';
  RootKey := GetExcelRegistryRoot;
  if ExcelArchCombo.ItemIndex = 1 then
    XllPath := ExpandConstant('{app}\ExcelAddIn\OTIS.ExcelAddIn-x86.xll')
  else
    XllPath := ExpandConstant('{app}\ExcelAddIn\OTIS.ExcelAddIn.xll');

  if not FileExists(XllPath) then
  begin
    SuppressibleMsgBox('No se encontró el complemento de Excel para la arquitectura seleccionada. OTIS Desktop sí quedó instalado. Puedes volver a ejecutar el instalador y seleccionar la arquitectura correcta.', mbError, MB_OK, IDOK);
    Exit;
  end;

  ValueName := FindFreeOpenValue(RootKey, Key, XllPath);
  if not RegWriteStringValue(RootKey, Key, ValueName, '/R "' + XllPath + '"') then
    SuppressibleMsgBox('OTIS se instaló, pero Windows no permitió registrar el complemento automáticamente. Puedes activarlo desde Excel > Archivo > Opciones > Complementos > Ir > Examinar.', mbError, MB_OK, IDOK)
  else
  begin
    if ExcelArchCombo.ItemIndex = 1 then BitnessText := '32' else BitnessText := '64';
    SuppressibleMsgBox('El complemento OTIS quedó instalado y registrado para Excel de ' + BitnessText + ' bits. Cierra y vuelve a abrir Excel para cargarlo.', mbInformation, MB_OK, IDOK);
  end;
end;

function IsExcel64Selected: Boolean;
begin
  Result := WizardIsTaskSelected('exceladdin') and (ExcelArchCombo.ItemIndex = 0);
end;

function IsExcel32Selected: Boolean;
begin
  Result := WizardIsTaskSelected('exceladdin') and (ExcelArchCombo.ItemIndex = 1);
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if (CurStep = ssDone) and WizardIsTaskSelected('exceladdin') then
    RegisterExcelAddIn;
end;

procedure CompactOpenValues(const RootKey: Integer; const Key: string);
var
  SourceIndex: Integer;
  TargetIndex: Integer;
  SourceName: string;
  TargetName: string;
  Existing: string;
begin
  TargetIndex := 0;
  for SourceIndex := 0 to 99 do
  begin
    if SourceIndex = 0 then SourceName := 'OPEN'
    else SourceName := 'OPEN' + IntToStr(SourceIndex);
    if RegQueryStringValue(RootKey, Key, SourceName, Existing) then
    begin
      if TargetIndex = 0 then TargetName := 'OPEN'
      else TargetName := 'OPEN' + IntToStr(TargetIndex);
      if TargetIndex <> SourceIndex then
      begin
        RegWriteStringValue(RootKey, Key, TargetName, Existing);
        RegDeleteValue(RootKey, Key, SourceName);
      end;
      TargetIndex := TargetIndex + 1;
    end;
  end;
end;

procedure RemoveOTISOpenValues(const RootKey: Integer; const Key: string);
var
  J: Integer;
  ValueName: string;
  Existing: string;
  XllMarker: string;
begin
  XllMarker := Lowercase('OTIS.ExcelAddIn');
  for J := 0 to 99 do
  begin
    if J = 0 then ValueName := 'OPEN'
    else ValueName := 'OPEN' + IntToStr(J);
    if RegQueryStringValue(RootKey, Key, ValueName, Existing) then
      if Pos(XllMarker, Lowercase(Existing)) > 0 then
        RegDeleteValue(RootKey, Key, ValueName);
  end;
  CompactOpenValues(RootKey, Key);
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Versions: array[0..3] of string;
  I: Integer;
  Key: string;
begin
  if CurUninstallStep = usUninstall then
  begin
    Versions[0] := '16.0';
    Versions[1] := '15.0';
    Versions[2] := '14.0';
    Versions[3] := '12.0';
    for I := 0 to 3 do
    begin
      Key := 'Software\Microsoft\Office\' + Versions[I] + '\Excel\Options';
      RemoveOTISOpenValues(HKCU32, Key);
      RemoveOTISOpenValues(HKCU64, Key);
    end;
  end;
end;
