#define ProductVersion "0.4.2"
#define ProjectRoot AddBackslash(SourcePath) + ".."

[Setup]
AppId={{E7E44FB0-5FC7-4C36-92FC-127A9E50E8B4}
AppName=Pulse
AppVersion={#ProductVersion}
AppPublisher=Prbov
DefaultDirName={autopf}\Prbov
UsePreviousAppDir=no
DisableDirPage=yes
DefaultGroupName=Prbov
DisableProgramGroupPage=yes
PrivilegesRequired=admin
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os
MinVersion=10.0.22000
WizardStyle=modern
SetupIconFile={#ProjectRoot}\assets\Pulso.ico
UninstallDisplayIcon={app}\Pulso.exe
UninstallDisplayName=Pulse
OutputDir={#ProjectRoot}\artifacts\installer
OutputBaseFilename=Pulse-Setup-{#ProductVersion}-win-x64
Compression=lzma2
SolidCompression=yes
DiskSpanning=no
AppMutex=Local\Pulso.App
CloseApplications=yes
RestartApplications=no
RestartIfNeededByRun=no
VersionInfoVersion={#ProductVersion}
VersionInfoCompany=Prbov
VersionInfoDescription=Instalador e atualizador do Pulse

[Languages]
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Tasks]
; Pô, se vai copiar o código ao menos manda um pix simbólico pra: midgardbarbershop@gmail.com
Name: "desktopicon"; Description: "Criar atalho na área de trabalho"; Flags: unchecked
Name: "sensordriver"; Description: "Instalar o driver de sensores da CPU (PawnIO), se necessário"; Flags: checkedonce; Check: NeedSensorDriver

[Files]
Source: "{#ProjectRoot}\artifacts\installer-app\Pulso.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#ProjectRoot}\artifacts\installer-app\Pulso.exe"; Flags: dontcopy
Source: "{#ProjectRoot}\artifacts\service\*"; DestDir: "{app}\Collector"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#ProjectRoot}\licenses\*"; DestDir: "{app}\Licenses"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#ProjectRoot}\extension\*"; DestDir: "{app}\Extension"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#ProjectRoot}\README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#ProjectRoot}\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#ProjectRoot}\THIRD-PARTY.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#ProjectRoot}\third-party-sources.json"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#ProjectRoot}\docs\images\*"; DestDir: "{app}\docs\images"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\Prbov\Pulse"; Filename: "{app}\Pulso.exe"; WorkingDir: "{app}"
Name: "{autodesktop}\Pulse"; Filename: "{app}\Pulso.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[InstallDelete]
Type: files; Name: "{autoprograms}\Prbov\Pulso.lnk"
Type: files; Name: "{autodesktop}\Pulso.lnk"

[Run]
Filename: "{app}\Pulso.exe"; Parameters: "--configure-browser"; StatusMsg: "Preparando integração local dos navegadores…"; Flags: runasoriginaluser runhidden waituntilterminated
Filename: "{app}\Pulso.exe"; Description: "Abrir o Pulse"; WorkingDir: "{app}"; Flags: postinstall nowait skipifsilent runasoriginaluser

[UninstallRun]
Filename: "{app}\Pulso.exe"; Parameters: "--installer-uninstall-service"; Flags: runhidden waituntilterminated skipifdoesntexist; RunOnceId: "RemovePulsoCollector"

[Code]
var
    DriverNeedsRestart: Boolean;

function NeedSensorDriver: Boolean;
var
    InstalledVersion: String;
    FirstDot: Integer;
begin
    Result := True;
    if RegQueryStringValue(HKLM64, 'SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\PawnIO', 'DisplayVersion', InstalledVersion) then
    begin
        FirstDot := Pos('.', InstalledVersion);
        if FirstDot > 0 then
            InstalledVersion := Copy(InstalledVersion, 1, FirstDot - 1);
        Result := StrToIntDef(InstalledVersion, 0) < 2;
    end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
    ResultCode: Integer;
begin
    Result := '';
    if CompareText(ExpandConstant('{app}'), ExpandConstant('{autopf}\Prbov')) <> 0 then
    begin
        Result := 'O destino desta instalação deve ser a pasta Prbov em Arquivos de Programas.';
        Exit;
    end;

    ExtractTemporaryFile('Pulso.exe');
    if not Exec(ExpandConstant('{tmp}\Pulso.exe'), '--installer-stop-service', '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then
    begin
        Result := 'Não foi possível preparar o coletor para a instalação.';
        Exit;
    end;
    if ResultCode <> 0 then
        Result := 'Não foi possível parar o coletor existente. Código: ' + IntToStr(ResultCode);
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
    ResultCode: Integer;
begin
    if CurStep <> ssPostInstall then
        Exit;

    if WizardIsTaskSelected('sensordriver') and NeedSensorDriver then
    begin
        WizardForm.StatusLabel.Caption := 'Instalando acesso aos sensores da CPU…';
        if not Exec(ExpandConstant('{app}\Collector\PawnIO_setup.exe'), '-install -silent', '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then
            RaiseException('Não foi possível iniciar a instalação do driver de sensores.');
        if ResultCode = 3010 then
            DriverNeedsRestart := True
        else if ResultCode <> 0 then
            RaiseException('O driver de sensores não foi instalado. Código: ' + IntToStr(ResultCode));
    end;

    WizardForm.StatusLabel.Caption := 'Configurando o coletor do Pulse…';
    if not Exec(ExpandConstant('{app}\Pulso.exe'), '--installer-install-service', '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then
        RaiseException('Não foi possível configurar o coletor.');
    if ResultCode <> 0 then
        RaiseException('Falha na configuração do coletor. Código: ' + IntToStr(ResultCode) + '. Consulte ProgramData\Prbov\installer.log.');
end;

function NeedRestart: Boolean;
begin
    Result := DriverNeedsRestart;
end;
