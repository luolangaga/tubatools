#define MyAppName "图吧工具箱CE"
#define MyAppVersion "1.9.3"
#define MyAppPublisher "罗澜嘎嘎"
#define MyAppExeName "TubaWinUi3.exe"
#define MyTuiExeName "图吧工具箱TUI兼容版.exe"
#define MyTuiIconName "AppIconTui.ico"
#define MyAppCopyright "Copyright (C) 2025 罗澜嘎嘎"

[Setup]
AppId={{DA3D64F4-winui3-Tuba-2025}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL=https://github.com/luolangaga/tubatools
AppSupportURL=https://github.com/luolangaga/tubatools
AppCopyright={#MyAppCopyright}
DefaultDirName={autopf}\TubaWinUi3
DefaultGroupName={#MyAppName}
AllowNoIcons=yes
LicenseFile=..\..\docs\legal\EULA.txt
InfoBeforeFile=
InfoAfterFile=
OutputDir=..\..\SetupOutput
OutputBaseFilename=TubaWinUi3_Setup_{#MyAppVersion}
SetupIconFile=..\..\TubaWinUi3.WinUI3\Assets\AppIcon.ico
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppName}
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible arm64
ArchitecturesInstallIn64BitMode=x64compatible arm64
LanguageDetectionMethod=locale
ShowLanguageDialog=no
UpdateUninstallLogAppName=yes
UsePreviousAppDir=yes
UsePreviousGroup=yes
UsePreviousSetupType=yes
UsePreviousTasks=no
DisableDirPage=no
DirExistsWarning=no
AppendDefaultDirName=yes
; 主实例互斥体（SingleInstanceService.MutexName）。程序关主窗口后会留在托盘继续运行，
; 此时覆盖安装会把 XBF/DLL 换成半新半旧的一套，下次启动直接 XamlParseException（Issue #281）。
; 用互斥体而不是窗口检测：托盘常驻时同样没有主窗口，但进程仍在跑。
AppMutex=TubaWinUi3.MainInstance

[Languages]
Name: "chinesesimplified"; MessagesFile: "ChineseSimplified.isl"

[Messages]
SetupAppTitle=安装 - {#MyAppName}
SetupWindowTitle=安装 - {#MyAppName}
WelcomeLabel2=此向导将引导您完成 [name/ver] 的安装过程。%n%n建议在继续之前关闭所有其他应用程序，以便安装程序更新相关的系统文件，无需重新启动计算机。
SelectDirBrowseLabel=如需安装到其他位置，请单击"浏览"选择目标文件夹。%n%n点击"安装"开始安装。
DiskSpaceWarning=至少需要 %1 KB 的可用空间才能安装，但所选驱动器只有 %2 KB 可用。%n%n是否仍要继续？
SelectStartMenuFolderBrowseLabel=如需选择其他文件夹，请单击"浏览"。%n%n点击"安装"开始安装。
ReadyLabel2a=单击"安装"开始安装，或单击"上一步"修改设置。
ReadyLabel2b=单击"安装"开始安装。
FinishedLabel=[name] 已成功安装到您的计算机中。
FinishedLabelNoIcons=[name] 已成功安装到您的计算机中。

ButtonBack=< 上一步(&B)
ButtonNext=下一步(&N) >
ButtonInstall=安装(&I)
ButtonFinish=完成(&F)
ButtonBrowse=浏览(&R)...
ButtonWizardBrowse=浏览(&R)...
ButtonNewFolder=新建文件夹(&M)

SelectLanguageTitle=选择安装语言
SelectLanguageLabel=选择安装过程中使用的语言：

[CustomMessages]
CreateTuiIcon=创建「图吧工具箱 TUI 兼容版」开始菜单快捷方式

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "tuishortcut"; Description: "{cm:CreateTuiIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "..\..\publish_x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs restartreplace; Check: IsX64
Source: "..\..\publish_arm64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs restartreplace; Check: IsARM64
Source: "..\..\TubaWinUi3.Tui\Assets\{#MyTuiIconName}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\{#MyAppName} TUI 兼容版"; Filename: "{app}\{#MyTuiExeName}"; IconFilename: "{app}\{#MyTuiIconName}"; Tasks: tuishortcut; Check: TuiShortcutAvailable
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"
Name: "{commondesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#MyAppName}}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: dirifempty; Name: "{app}"

[Code]
#include "installer-user-tools.iss"
function TuiShortcutAvailable: Boolean;
begin
  Result := FileExists(ExpandConstant('{app}\{#MyTuiExeName}'));
end;

function IsX64: Boolean;
begin
  Result := Is64BitInstallMode and (ProcessorArchitecture = paX64);
end;

function IsARM64: Boolean;
begin
  Result := Is64BitInstallMode and (ProcessorArchitecture = paARM64);
end;

var
  CustomPrevPath: String;

// AppMutex 检查发生在 InitializeSetup 之后：这里先给用户一个「关闭并继续」的机会，
// 避免只弹一句“请关闭程序”然后把用户丢回任务管理器。
function TubaCloseRunningApp: Boolean;
var
  ResultCode: Integer;
  Attempt: Integer;
begin
  Result := True;
  if not CheckForMutexes('TubaWinUi3.MainInstance') then
    Exit;

  if not WizardSilent then
  begin
    if MsgBox('检测到「图吧工具箱CE」正在运行。' + #13#10#13#10 +
              '是否立即关闭它并继续安装？' + #13#10 +
              '正在运行的工具、监控和未保存的设置会被中断。',
              mbConfirmation, MB_YESNO) <> IDYES then
    begin
      Result := False;
      Exit;
    end;
  end;

  Exec(ExpandConstant('{cmd}'),
    '/C taskkill /IM TubaWinUi3.exe /F /T >nul 2>&1',
    '', SW_HIDE, ewWaitUntilTerminated, ResultCode);

  // 托盘常驻进程退出、互斥体释放需要一点时间；最多等 6 秒。
  for Attempt := 1 to 12 do
  begin
    Sleep(500);
    if not CheckForMutexes('TubaWinUi3.MainInstance') then
      Exit;
  end;

  if not WizardSilent then
    MsgBox('未能自动关闭「图吧工具箱CE」。' + #13#10 +
           '请在任务管理器结束 TubaWinUi3.exe 后重新运行安装程序。',
           mbError, MB_OK);
  Result := False;
end;

function InitializeSetup: Boolean;
begin
  Result := True;
  if not TubaCloseRunningApp then
  begin
    Result := False;
    Exit;
  end;
  CustomPrevPath := '';
  if not RegQueryStringValue(HKLM, 'SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{DA3D64F4-winui3-Tuba-2025}_is1',
    'InstallLocation', CustomPrevPath) then
    RegQueryStringValue(HKLM, 'SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{DA3D64F4-winui3-Tuba-2025}_is1',
    'Inno Setup: App Path', CustomPrevPath);
end;

procedure CurWizardChanged(CurPageID: Integer);
begin
  if (CurPageID = wpSelectDir) and (CustomPrevPath <> '') then
  begin
    WizardForm.DirEdit.Text := CustomPrevPath;
    CustomPrevPath := '';
  end;
end;

// 主程序快捷方式置「以管理员身份运行」标志：Inno 无原生 RunAs 参数，按 MS-SHLLINK 在
// .lnk 生成后补丁字节——LinkFlags DWORD 位于偏移 0x14，SLDF_RUNAS_USER=0x2000，
// 即第 22 字节（1-based）|= 0x20。Explorer 随后直接弹 UAC 并以管理员单进程启动，
// 跳过主程序内部的提权重启。仅主程序快捷方式；TUI/卸载快捷方式不加。
procedure TubaSetShortcutRunAs(const Path: String);
var
  Bytes: AnsiString;
begin
  if not FileExists(Path) then Exit;
  if not LoadStringFromFile(Path, Bytes) then Exit;
  if Length(Bytes) < 24 then Exit;
  if Copy(Bytes, 1, 4) <> 'L' + #0 + #0 + #0 then Exit;
  Bytes[22] := Chr(Ord(Bytes[22]) or $20);
  SaveStringToFile(Path, Bytes, False);
end;

// 安装后确认程序本体完整（Issue #281）。与主程序 Services/InstallIntegrityCheck.RequiredFiles
// 使用同一份清单：缺任何一个，启动时都可能抛 XamlParseException。
// 当前 WinUI 构建把 MainWindow/App 的 XAML 编译产物并入 TubaWinUi3.pri 与主程序集，
// publish 目录不再生成独立的 *.xbf；这里只检查真正落盘的文件，避免把正常安装误判成半套文件。
// 注意 Inno Pascal Script 不支持嵌套函数，逐项检查写成带 var 参数的顶层 procedure。
procedure TubaRequireFile(const FileName: String; MinBytes: Int64; var Missing: String);
var
  Full: String;
  Size: Int64;
begin
  Full := ExpandConstant('{app}\') + FileName;
  if not FileExists(Full) then
    Missing := Missing + #13#10 + '  · ' + FileName + '：文件缺失'
  else if (not FileSize64(Full, Size)) then
    Missing := Missing + #13#10 + '  · ' + FileName + '：无法读取文件大小'
  else if Size < MinBytes then
    Missing := Missing + #13#10 + '  · ' + FileName + '：文件疑似不完整（' + IntToStr(Size) + ' 字节）'
end;

procedure TubaCheckAppFiles;
var
  Missing: String;
begin
  Missing := '';
  TubaRequireFile('TubaWinUi3.exe', 0, Missing);
  TubaRequireFile('TubaWinUi3.dll', 262144, Missing);
  TubaRequireFile('TubaWinUi3.pri', 1048576, Missing);
  TubaRequireFile('Microsoft.ui.xaml.dll', 1048576, Missing);
  TubaRequireFile('Microsoft.WindowsAppRuntime.dll', 262144, Missing);

  if Missing <> '' then
    MsgBox('安装文件不完整，程序可能无法启动：' + Missing + #13#10#13#10 +
           '请把安装目录加入杀毒软件白名单后重新运行安装程序；' + #13#10 +
           '若仍失败，请先在任务管理器结束「图吧工具箱」进程再安装。', mbError, MB_OK);
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
  begin
    SaveStringToFile(ExpandConstant('{app}\.installed'), 'installed', False);
    TubaSetShortcutRunAs(ExpandConstant('{group}\{#MyAppName}.lnk'));
    TubaSetShortcutRunAs(ExpandConstant('{commondesktop}\{#MyAppName}.lnk'));
    if not FileExists(ExpandConstant('{app}\TubaWinUi3.PluginSdk.dll')) then
      MsgBox('安装文件不完整：缺少 TubaWinUi3.PluginSdk.dll。' + #13#10 +
        '请把安装目录加入杀毒软件白名单后重新运行安装程序。', mbError, MB_OK);
    // Issue #281：主窗口 XAML 编译产物/资源包缺失或半新半旧 → 下次启动即 XamlParseException。
    TubaCheckAppFiles;
  end;
end;

function IsWindowsVersionOk: Boolean;
var
  Version: TWindowsVersion;
begin
  GetWindowsVersionEx(Version);
  // Windows 10 2004/20H1 = Build 19041 (与 MSIX 商店版门禁一致)
  Result := (Version.Major > 10) or
            ((Version.Major = 10) and (Version.Build >= 19041));
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Msg: String;
begin
  if not IsWindowsVersionOk then
  begin
    Msg := '本程序需要 Windows 10 2004 (Build 19041) 或更高版本。' + #13#10 +
           '您当前的系统版本过低，无法运行本程序。' + #13#10#13#10 +
           '请先更新 Windows 系统后再安装。';
    MsgBox(Msg, mbCriticalError, MB_OK);
    Result := '系统版本不满足要求，安装已取消。';
    Exit;
  end;

  Result := TubaBackupLegacyToolMetadata;
end;

// === 卸载：询问是否删除用户数据（默认保留；静默卸载自动取默认"否"） ===
var
  UninstallDeleteData: Boolean;
  UninstallCustomDataDir: String;

function IsUninstallAbsolutePath(const S: String): Boolean;
begin
  // 仅把 "X:\..." 视为安装目录外的绝对路径；相对路径都在 {app} 内，会随程序一起删除
  Result := (Length(S) >= 3) and (S[2] = ':') and (S[3] = '\');
end;

procedure TubaAskDeleteUserData;
var
  MarkerPath: String;
  MarkerContent: AnsiString;
  CustomPos: Integer;
begin
  UninstallDeleteData := False;
  UninstallCustomDataDir := '';

  if DirExists(ExpandConstant('{app}\Data')) or
     DirExists(ExpandConstant('{localappdata}\TubaWinUi3')) or
     FileExists(ExpandConstant('{app}\Data\.config_location')) then
  begin
    if SuppressibleMsgBox('是否同时删除本软件的用户数据？' + #13#10 + #13#10 +
              '删除内容包括：' + #13#10 +
              '· 设置与配置' + #13#10 +
              '· 收藏、自定义与社区工具（含文件）' + #13#10 +
              '· AI 助手聊天记录与记忆' + #13#10 +
              '· 图标缓存、WebView2 缓存等' + #13#10 + #13#10 +
              '默认数据位于 ' + ExpandConstant('{localappdata}\TubaWinUi3') + '；' + #13#10 +
              '若您曾把数据迁移到自定义目录，对应目录也会一并删除。' + #13#10 +
              '此操作不可恢复。' + #13#10 + #13#10 +
              '选择"是"删除用户数据，选择"否"仅卸载程序、保留数据。',
              mbConfirmation, MB_YESNO or MB_DEFBUTTON2, IDNO) = IDYES then
    begin
      UninstallDeleteData := True;

      // 数据位置标记：AppRoot=安装目录内（仅同意删除用户数据时清理）；Custom:=外部自定义目录
      MarkerPath := ExpandConstant('{app}\Data\.config_location');
      if FileExists(MarkerPath) and LoadStringFromFile(MarkerPath, MarkerContent) then
      begin
        MarkerContent := Trim(Utf8Decode(MarkerContent));
        CustomPos := Pos('Custom:', MarkerContent);
        if CustomPos > 0 then
        begin
          UninstallCustomDataDir := Copy(MarkerContent, CustomPos + 7, MaxInt);
          if not IsUninstallAbsolutePath(UninstallCustomDataDir) then
            UninstallCustomDataDir := ''; // 相对路径位于 {app} 内，无需单独删除
        end;
      end;
    end;
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
    TubaAskDeleteUserData
  else if CurUninstallStep = usPostUninstall then
  begin
    if UninstallDeleteData then
    begin
      DelTree(ExpandConstant('{localappdata}\TubaWinUi3'), True, True, True);
      DelTree(ExpandConstant('{app}\Data'), True, True, True);
      DelTree(ExpandConstant('{app}\Tools'), True, True, True);
      if (UninstallCustomDataDir <> '') and
         (LowerCase(UninstallCustomDataDir) <>
          LowerCase(ExpandConstant('{localappdata}\TubaWinUi3'))) then
        DelTree(UninstallCustomDataDir, True, True, True);
    end;
  end;
end;
