[Setup]
AppId={{8E9A4B21-3C7D-4F12-9A56-7B1E2D3C4F5A}
AppName=LinuxClipboard
AppVersion=1.3
AppPublisher=MakarSPB
AppPublisherURL=https://github.com/makarspb
AppSupportURL=https://github.com/makarspb
DefaultDirName={autopf}\LinuxClipboard
DefaultGroupName=LinuxClipboard
OutputDir=Output
OutputBaseFilename=LinuxClipboard_Setup_v1.3
SetupIconFile=app.ico
UninstallDisplayIcon={app}\LinuxClipboard.exe
InfoBeforeFile=info_before.txt
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes

[Messages]
WelcomeLabel1=Добро пожаловать в установщик [name]!
WelcomeLabel2=Утилита [name/ver] добавляет в Windows удобное копирование при выделении мышью и вставку по нажатию колёсика.%n%nНажмите «Далее», чтобы ознакомиться с горячими клавишами и продолжить установку.
FinishedHeadingLabel=Установка [name] завершена!
FinishedLabel=Утилита [name] готова к работе. Её иконка появится в системном трее рядом с часами.

[Languages]
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "startup"; Description: "Запускать вместе с Windows"; GroupDescription: "Дополнительные задачи:"

[Files]
Source: "bin\Release\net10.0-windows\win-x64\publish\LinuxClipboard.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\LinuxClipboard"; Filename: "{app}\LinuxClipboard.exe"
Name: "{group}\Удалить LinuxClipboard"; Filename: "{uninstallexe}"
Name: "{autodesktop}\LinuxClipboard"; Filename: "{app}\LinuxClipboard.exe"; Tasks: desktopicon
Name: "{userstartup}\LinuxClipboard"; Filename: "{app}\LinuxClipboard.exe"; Tasks: startup

[Run]
Filename: "{app}\LinuxClipboard.exe"; Description: "Запустить LinuxClipboard сейчас"; Flags: nowait postinstall skipifsilent
