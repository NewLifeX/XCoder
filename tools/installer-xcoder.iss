; 码神工具 Windows 安装包脚本（Inno Setup 6）
; 用法：
;   1. 先执行 pwsh -File tools/pack-windows.ps1 生成 Bin/Release/win-x64
;   2. iscc tools/installer-xcoder.iss /DAppVersion=8.2.2026.1111
; 产物：Bin/Release/XCoder-Setup-{版本}-win-x64.exe
;
; 注意：本文件必须保存为 UTF-8 with BOM，否则 Inno Setup 的简体中文会乱码。

#define AppName "码神工具"
#define AppExe "XCoder.exe"
#define AppPublisher "新生命开发团队"
#define AppUrl "https://newlifex.com/core/coder"
#define SourceDir "..\Bin\Release\win-x64"

#ifndef AppVersion
  #define AppVersion "0.0.0.0"
#endif

[Setup]
AppId={{7C2B1A94-3E5D-4F17-9A6C-2D8B5E1F04A7}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL={#AppUrl}
AppSupportURL={#AppUrl}
DefaultDirName={autopf}\XCoder
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
OutputDir=..\Bin\Release
OutputBaseFilename=XCoder-Setup-{#AppVersion}-win-x64
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
UninstallDisplayIcon={app}\{#AppExe}
SetupIconFile=..\XCoder.App\Assets\leaf.ico
MinVersion=10.0

[Languages]
Name: "chinesesimplified"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
; 自包含发布产物全部打包
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{group}\卸载 {#AppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; 只清理安装目录内的文件，用户配置（%AppData%\NewLife\XCoder）保留
Type: filesandordirs; Name: "{app}"
