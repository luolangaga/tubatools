function TubaUnderDir(const Path, Base: String): Boolean;
begin
  Result := (Base <> '') and
    (Pos(Lowercase(AddBackslash(ExpandFileName(Base))), Lowercase(AddBackslash(Path))) = 1);
end;

// Let Inno handle explicit /DIR overrides. Only reuse a real, persistent installation.
function TubaDefaultDir(Param: String): String;
var
  Key, Previous: String;
begin
  Result := ExpandConstant('{autopf}\TubaWinUi3');
  Key := 'SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\' +
    ExpandConstant('{#SetupSetting("AppId")}') + '_is1';
  if not RegQueryStringValue(HKLM, Key, 'InstallLocation', Previous) then
    if not RegQueryStringValue(HKLM, Key, 'Inno Setup: App Path', Previous) then Exit;
  if Previous = '' then Exit;
  Previous := RemoveBackslashUnlessRoot(ExpandFileName(Previous));
  if TubaUnderDir(Previous, GetEnv('TEMP')) or TubaUnderDir(Previous, GetEnv('TMP')) or
     TubaUnderDir(Previous, ExpandConstant('{localappdata}\Temp')) or
     TubaUnderDir(Previous, ExpandConstant('{win}\Temp')) then Exit;
  if FileExists(AddBackslash(Previous) + '{#MyAppExeName}') then Result := Previous;
end;

// Explorer merges the current and public desktops. Keep a Store shortcut intact.
function TubaHasPrivateShortcut: Boolean;
begin
  Result := FileExists(ExpandConstant('{userdesktop}\{#MyAppName}.lnk')) or
            FileExists(ExpandConstant('{userdesktop}\{#MyAppName} (Win32).lnk'));
end;
