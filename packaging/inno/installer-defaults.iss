// Explorer merges the current and public desktops. Keep a Store shortcut intact.
function TubaHasPrivateShortcut: Boolean;
begin
  Result := FileExists(ExpandConstant('{userdesktop}\{#MyAppName}.lnk')) or
            FileExists(ExpandConstant('{userdesktop}\{#MyAppName} (Win32).lnk'));
end;
