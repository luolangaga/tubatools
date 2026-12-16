param(
    [string]$ToolsRoot = "$env:LOCALAPPDATA\Packages\tubawinui3.dev_e38ekat8xt1hr\LocalState\TubaWinUi3\Tools",
    [string]$ProjectRoot = (Split-Path -Parent $PSScriptRoot)
)

Add-Type -AssemblyName System.Drawing

$plan = Get-Content -LiteralPath (Join-Path $ProjectRoot 'scripts\icon-plan.json') -Raw -Encoding utf8 | ConvertFrom-Json
$outDir = Join-Path $ProjectRoot 'public\icons\tools'
New-Item -ItemType Directory -Path $outDir -Force | Out-Null

if (-not (Test-Path -LiteralPath $ToolsRoot)) {
    Write-Output "TOOLS_ROOT_MISSING: $ToolsRoot"
    exit 0
}

$ok = 0; $miss = @(); $failed = @()
foreach ($item in $plan) {
    $target = Join-Path $outDir ($item.slug + '.png')
    if (Test-Path -LiteralPath $target) { $ok++; continue }
    if ([string]::IsNullOrWhiteSpace($item.dir)) { $miss += $item.slug; continue }

    $dirItem = $null
    if ($item.category) {
        $direct = Join-Path (Join-Path $ToolsRoot $item.category) $item.dir
        if (Test-Path -LiteralPath $direct -PathType Container) { $dirItem = Get-Item -LiteralPath $direct }
    }
    if (-not $dirItem) {
        $fallback = Join-Path $ToolsRoot $item.dir
        if (Test-Path -LiteralPath $fallback -PathType Container) { $dirItem = Get-Item -LiteralPath $fallback }
    }
    if (-not $dirItem) { $miss += $item.slug; continue }

    $exe = $null
    $categoryRoot = if ($item.category) { Join-Path $ToolsRoot $item.category } else { $ToolsRoot }
    foreach ($launch in $item.launchPaths) {
        if ([string]::IsNullOrWhiteSpace($launch)) { continue }
        foreach ($c in @(
            (Join-Path $categoryRoot $launch),
            (Join-Path $dirItem.FullName $launch)
        )) {
            if (Test-Path -LiteralPath $c -PathType Leaf) { $exe = Get-Item -LiteralPath $c; break }
        }
        if ($exe) { break }
    }
    if (-not $exe) {
        $exes = @(Get-ChildItem -LiteralPath $dirItem.FullName -Filter *.exe -File -ErrorAction SilentlyContinue)
        $exe = $exes | Where-Object { $_.Name -match '(?i)(x64|64)' -and $_.Name -notmatch '(?i)(x86|32|setup|install|unins)' } | Select-Object -First 1
        if (-not $exe) { $exe = $exes | Where-Object { $_.Name -notmatch '(?i)(setup|install|unins)' } | Select-Object -First 1 }
        if (-not $exe) { $exe = $exes | Select-Object -First 1 }
    }
    if (-not $exe) { $miss += ($item.slug + '(no-exe)'); continue }

    try {
        $ico = [System.Drawing.Icon]::ExtractAssociatedIcon($exe.FullName)
        if (-not $ico) { throw 'no icon' }
        $bmp = $ico.ToBitmap()
        $bmp.Save($target, [System.Drawing.Imaging.ImageFormat]::Png)
        $bmp.Dispose(); $ico.Dispose()
        $ok++
        Write-Output "OK $($item.slug) <- $($exe.Name)"
    } catch {
        $failed += ($item.slug + ':' + $_.Exception.Message)
        Write-Output "FAIL $($item.slug): $($_.Exception.Message)"
    }
}

$report = [ordered]@{
    extracted = $ok
    missing = $miss
    failed = $failed
    total = $plan.Count
}
$report | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $ProjectRoot 'scripts\icon-report.json') -Encoding utf8
Write-Output "extracted=$ok / $($plan.Count); missing=$($miss.Count); failed=$($failed.Count)"
