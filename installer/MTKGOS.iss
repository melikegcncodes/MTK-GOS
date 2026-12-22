#ifndef PublishDir
  #error PublishDir tanimlanmalidir
#endif
#ifndef OutputDir
  #define OutputDir "."
#endif
[Setup]
AppId={{86F826EC-93A2-4B38-B14F-1FC6C719CF2E}
AppName=MTK-GOS
AppVersion=1.0.0
AppPublisher=Melike Gucin
DefaultDirName={localappdata}\Programs\MTK-GOS
DefaultGroupName=MTK-GOS
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir={#OutputDir}
OutputBaseFilename=MTK-GOS-Setup-1.0.0-win-x64
Compression=lzma2/fast
SolidCompression=yes
WizardStyle=modern
DisableWelcomePage=no
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\MTKGOS.WinForms.exe
MinVersion=10.0
[Languages]
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"
[Tasks]
Name: "desktopicon"; Description: "Masaüstü kısayolu oluştur"; Flags: unchecked
[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{group}\MTK-GOS"; Filename: "{app}\MTKGOS.WinForms.exe"
Name: "{autodesktop}\MTK-GOS"; Filename: "{app}\MTKGOS.WinForms.exe"; Tasks: desktopicon
[Run]
Filename: "{app}\MTKGOS.WinForms.exe"; Description: "MTK-GOS uygulamasını aç"; Flags: nowait postinstall skipifsilent unchecked
