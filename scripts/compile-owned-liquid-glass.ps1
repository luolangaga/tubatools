# Rebuild the checked-in Direct2D pixel shader (Windows SDK 10.0.26100.0).
param([string]$SdkVersion='10.0.26100.0')
$ErrorActionPreference='Stop'
$kit=Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10'
$fxc=Join-Path $kit "bin\$SdkVersion\x64\fxc.exe"
$include=Join-Path $kit "Include\$SdkVersion\um"
if(!(Test-Path -LiteralPath $fxc)){throw "Windows SDK compiler not found: $fxc"}
$asset=Join-Path (Split-Path -Parent $PSScriptRoot) 'TubaWinUi3.WinUI3\Assets\LiquidGlass'
$src=Join-Path $asset 'OwnedLens.hlsl'
$temp=Join-Path ([IO.Path]::GetTempPath()) ('TubaOwnedLens-'+[Guid]::NewGuid().ToString('N'))
$null=New-Item -ItemType Directory -Path $temp
try {
    $lib=Join-Path $temp 'OwnedLens.fxlib';$shader=Join-Path $temp 'OwnedLens.bin'
    & $fxc /nologo /T lib_4_0_level_9_3_ps_only /D D2D_FUNCTION /D D2D_ENTRY=main /I $include /Fo $lib $src
    if($LASTEXITCODE){throw 'FXC export compile failed'}
    & $fxc /nologo /T ps_4_0_level_9_3 /E main /D D2D_FULL_SHADER /D D2D_ENTRY=main /I $include /Fo $shader $src
    if($LASTEXITCODE){throw 'FXC full shader compile failed'}
    & $fxc /nologo /dumpbin /setprivate $lib /Fo $shader $shader
    if($LASTEXITCODE){throw 'FXC shader linking failed'}
    Copy-Item -LiteralPath $shader -Destination (Join-Path $asset 'OwnedLens.bin') -Force
} finally {
    foreach($name in @('OwnedLens.fxlib','OwnedLens.bin')){if(Test-Path -LiteralPath (Join-Path $temp $name)){Remove-Item -LiteralPath (Join-Path $temp $name) -Force}}
    Remove-Item -LiteralPath $temp
}
