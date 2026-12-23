$ErrorActionPreference = 'Stop'

$RepoRoot     = Split-Path -Parent $PSScriptRoot
$ProjectDir   = Join-Path $RepoRoot 'TubaWinUi3.WinUI3'
$ISCC        = 'C:\Program Files (x86)\Inno Setup 6\ISCC.exe'
$Version     = '1.0.2.0'
$VersionShort = '1.0.2'

function Remove-UnnecessaryFiles {
    param([string]$Root, [string]$Arch)

    Get-ChildItem -LiteralPath $Root -Filter '*.pdb' -Recurse -Force -ErrorAction SilentlyContinue |
        Remove-Item -Force -ErrorAction SilentlyContinue

    & (Join-Path $PSScriptRoot 'build-prune-tools.ps1') -Root $Root -Arch $Arch
}

function Publish-Tui {
    param([string]$Arch)

    $tuiProject = Join-Path $RepoRoot 'TubaWinUi3.Tui\TubaWinUi3.Tui.csproj'
    $tuiOut = Join-Path $RepoRoot "publish_tui_$Arch"

    if (Test-Path -LiteralPath $tuiOut) { Remove-Item -LiteralPath $tuiOut -Recurse -Force }

    dotnet publish $tuiProject -c Release -r "win-$Arch" -o $tuiOut 2>&1 | Select-Object -Last 3

    $tuiExe = Join-Path $tuiOut '图吧工具箱TUI兼容版.exe'
    if (-not (Test-Path -LiteralPath $tuiExe)) {
        Write-Host "  WARNING: TUI publish failed for $Arch, installer will not bundle it" -ForegroundColor Yellow
        return $false
    }

    Copy-Item -LiteralPath $tuiExe -Destination (Join-Path $RepoRoot "publish_$Arch") -Force
    Write-Host '  Bundled TUI compatibility edition' -ForegroundColor Green
    return $true
}

function Publish-Arch {
    param([string]$Arch)

    Write-Host ''
    Write-Host '========================================' -ForegroundColor Cyan
    Write-Host "  Publishing win-$Arch" -ForegroundColor Cyan
    Write-Host '========================================' -ForegroundColor Cyan

    # packaging/inno/installer.iss 的 [Files] 从脚本目录回到仓库根读取发布目录（publish_x64 / publish_arm64），
    # 输出必须落在根目录；放到 TubaWinUi3.WinUI3\publish_* 会让 ISCC 找不到文件。
    $outDir = Join-Path $RepoRoot "publish_$Arch"

    if (Test-Path -LiteralPath $outDir) { Remove-Item -LiteralPath $outDir -Recurse -Force }

    $readyToRun = if ($Arch -eq 'x64') { 'true' } else { 'false' }
    dotnet publish $ProjectDir -c Release -r "win-$Arch" --self-contained true -p:Platform=$Arch -p:PublishTrimmed=false -p:PublishReadyToRun=$readyToRun -p:TubaMainAssemblyReadyToRun=$readyToRun -p:WindowsAppSDKSelfContained=true -p:WindowsPackageType=None -o $outDir 2>&1 | Select-Object -Last 3

    $publishExit = $LASTEXITCODE
    if ($publishExit -ne 0 -or -not (Test-Path -LiteralPath (Join-Path $outDir 'TubaWinUi3.exe'))) {
        Write-Host "  ERROR: Publish failed for $Arch" -ForegroundColor Red
        return $false
    }

    $priFile = Join-Path $ProjectDir "bin\$Arch\Release\net10.0-windows10.0.26100.0\win-$Arch\TubaWinUi3.pri"
    if (Test-Path -LiteralPath $priFile) {
        Copy-Item -LiteralPath $priFile -Destination $outDir -Force
        Write-Host '  Restored TubaWinUi3.pri' -ForegroundColor Green
    }

    Write-Host '  Removing unnecessary files...' -ForegroundColor Yellow
    Remove-UnnecessaryFiles $outDir $Arch

    Write-Host '  Trimming WinUI MUI language resources...' -ForegroundColor Yellow
    & (Join-Path $PSScriptRoot 'build-trim-publish.ps1') -Root $outDir

    Remove-Item -LiteralPath (Join-Path $outDir 'TubaWinUi3.pdb') -Force -ErrorAction SilentlyContinue

    New-Item -ItemType File -Path (Join-Path $outDir '.installed') -Force | Out-Null

    $files = Get-ChildItem -LiteralPath $outDir -Recurse -File
    $totalSize = [math]::Round(($files | Measure-Object -Property Length -Sum).Sum / 1MB, 1)
    Write-Host "  Done: $($files.Count) files, $totalSize MB" -ForegroundColor Green
    return $true
}

Write-Host 'TubaWinUi3 Setup Builder' -ForegroundColor Magenta
Write-Host "Version: $Version" -ForegroundColor Magenta
Write-Host ''

$ok = Publish-Arch 'x64'
if (-not $ok) {
    Write-Host 'FAILED to publish x64' -ForegroundColor Red
    exit 1
}
Publish-Tui 'x64' | Out-Null

$arm64Ok = Publish-Arch 'arm64'
if (-not $arm64Ok) {
    Write-Host 'ARM64 publish failed, building x64-only installer' -ForegroundColor Yellow
} else {
    Publish-Tui 'arm64' | Out-Null
}

Write-Host ''
Write-Host '========================================' -ForegroundColor Cyan
Write-Host '  Building Inno Setup installer' -ForegroundColor Cyan
Write-Host '========================================' -ForegroundColor Cyan

Set-Location -LiteralPath $RepoRoot

$issPath = Join-Path $RepoRoot 'packaging\inno\installer.iss'
if (-not $arm64Ok) {
    $issContent = [System.IO.File]::ReadAllText($issPath, [System.Text.Encoding]::UTF8)
    $issContent = $issContent.Replace('ArchitecturesAllowed=x64compatible arm64', 'ArchitecturesAllowed=x64compatible')
    $issContent = $issContent.Replace('ArchitecturesInstallIn64BitMode=x64compatible arm64', 'ArchitecturesInstallIn64BitMode=x64compatible')
    $lines = $issContent -split "`r?`n"
    $lines = $lines | Where-Object { $_ -notlike '*publish_arm64*' }
    $issContent = $lines -join "`r`n"
    $tempIss = Join-Path (Split-Path -Parent $issPath) ("temp-" + [guid]::NewGuid() + ".iss")
    [System.IO.File]::WriteAllText($tempIss, $issContent, [System.Text.UTF8Encoding]::new($true))
    $issPath = $tempIss
}

try {
    & $ISCC $issPath 2>&1 | Select-Object -Last 15
} finally {
    if (-not $arm64Ok) { Remove-Item -LiteralPath $tempIss -ErrorAction SilentlyContinue }
}

if ($LASTEXITCODE -ne 0) {
    Write-Host 'Inno Setup compilation FAILED' -ForegroundColor Red
    exit 1
}

Write-Host ''
Write-Host '========================================' -ForegroundColor Green
Write-Host '  BUILD COMPLETE' -ForegroundColor Green
Write-Host '========================================' -ForegroundColor Green

$setupDir = Join-Path $RepoRoot 'SetupOutput'
if (Test-Path -LiteralPath $setupDir) {
    Get-ChildItem -LiteralPath $setupDir -Filter '*.exe' | ForEach-Object {
        $size = [math]::Round($_.Length / 1MB, 1)
        Write-Host "  $($_.Name)  ($size MB)" -ForegroundColor White
        Write-Host "  Path: $($_.FullName)" -ForegroundColor Gray
    }
}

Write-Host ''
Write-Host 'Double-click the setup exe to install.' -ForegroundColor Cyan
Write-Host 'Start Menu gets both GUI and TUI entries; desktop shortcut is opt-in.' -ForegroundColor Cyan
