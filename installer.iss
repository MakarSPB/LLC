[Setup]
AppId={{8E9A4B21-3C7D-4F12-9A56-7B1E2D3C4F5A}
AppName=LLC (Linux-Like Clipboard)
AppVersion=1.3
AppPublisher=MakarSPB
AppPublisherURL=https://github.com/MakarSPB
AppSupportURL=https://github.com/LLC
DefaultDirName={autopf}\LLC
DefaultGroupName=LLC
OutputDir=Output
OutputBaseFilename=LLC_Setup_v1.3
SetupIconFile=app.ico
UninstallDisplayIcon={app}\LLC.exe
InfoBeforeFile=info_before.txt
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes

[Languages]
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"

[Messages]
WelcomeLabel1=Добро пожаловать в установщик [name]!
WelcomeLabel2=Утилита [name/ver] добавляет в Windows удобное копирование при выделении мышью и вставку по нажатию колёсика.%n%nНажмите «Далее», чтобы ознакомиться с горячими клавишами и продолжить установку.
FinishedHeadingLabel=Установка [name] завершена!
FinishedLabel=Утилита [name] готова к работе. Её иконка появится в системном трее рядом с часами.

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "startup"; Description: "Запускать вместе с Windows"; GroupDescription: "Дополнительные задачи:"

[Files]
Source: "bin\Release\net10.0-windows\win-x64\publish\LLC.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\LLC"; Filename: "{app}\LLC.exe"
Name: "{group}\Удалить LLC"; Filename: "{uninstallexe}"
Name: "{autodesktop}\LLC"; Filename: "{app}\LLC.exe"; Tasks: desktopicon
Name: "{userstartup}\LLC"; Filename: "{app}\LLC.exe"; Tasks: startup

[Run]
Filename: "{app}\LLC.exe"; Description: "Запустить LLC сейчас"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: filesandordirs; Name: "{userappdata}\LLC"

[Registry]
Root: HKCU; Subkey: "SOFTWARE\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "LLC"; Flags: deletevalue uninsdeletevalue
