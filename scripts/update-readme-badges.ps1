<#
.SYNOPSIS
  生成 README 顶部的本地 SVG 徽章（中英双语），并同步 README / 官网中的工具数与 SEO 标签。

.DESCRIPTION
  GitHub 会把 README 里的外部图片统一走 camo.githubusercontent.com 中转，
  该域名在国内网络经常超时，导致 shields.io 徽章整行显示为空白。
  因此徽章继续使用仓库内置 SVG（外观按 shields flat-square 复刻），
  由 GitHub Actions（.github/workflows/update-readme-badges.yml）定时、发版、目录元数据变更时自动运行并提交。

  本脚本不依赖 System.Drawing / GDI+，也不调用 curl.exe，可直接在 Windows / Linux (ubuntu-latest) 的 pwsh 7 下运行。
  动态数据来源：
    - 最新版：GitHub releases/latest（tag_name）
    - 下载量：GitHub 全部分页 release 附件下载数之和 + GitCode download_statistics_history_total
    - 收录工具：Metadata/tools.json 中非 builtin 条目数（随包第三方工具）
    - 内置工具：BuiltinToolRegistry.cs 的 RegisterDefaults() 中 Register(new ...) 条数
    - .NET：TubaWinUi3.csproj 的 TargetFramework 主版本号
    - 平台：docs/guide/getting-started.md 中的 Windows 10 最低版本
  网络请求失败时回退到 website-winui3/src/site/generated/projectStats.json 中的上次成功值，不会把徽章清零。

  手动运行：
      pwsh -File scripts/update-readme-badges.ps1
  离线指定数值（不联网）：
      pwsh -File scripts/update-readme-badges.ps1 -Offline -ReleaseTag v2.0.1 -Downloads 211949 -GitCodeDownloads 6964976

.PARAMETER Repository
  GitHub 仓库全名，默认 luolangaga/tubatools。

.PARAMETER GitCodeRepository
  GitCode 仓库全名，默认 luolangaga/tubatool。

.PARAMETER GitHubToken
  GitHub API Token；省略时依次读取环境变量 GH_TOKEN、GITHUB_TOKEN，最后尝试本机 gh auth token。

.PARAMETER ReleaseTag
  指定最新版本 tag（省略则从 GitHub API 读取）。

.PARAMETER Downloads
  指定 GitHub 累计下载量（省略则从 GitHub API 读取）。

.PARAMETER GitCodeDownloads
  指定 GitCode 累计下载量（省略则从 GitCode API 读取）。

.PARAMETER Offline
  完全不访问网络，仅使用显式参数与仓库本地文件 / 上次快照。
#>
[CmdletBinding()]
param(
    [string]$Repository = 'luolangaga/tubatools',
    [string]$GitCodeRepository = 'luolangaga/tubatool',
    [string]$GitHubToken,
    [string]$ReleaseTag,
    [long]$Downloads = -1,
    [long]$GitCodeDownloads = -1,
    [switch]$Offline
)

$ErrorActionPreference = 'Stop'
$inv = [System.Globalization.CultureInfo]::InvariantCulture
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)

$root = Split-Path -Parent $PSScriptRoot
$badgeDir = Join-Path $root 'docs/images/readme/badges'
$generatedDir = Join-Path $root 'website-winui3/src/site/generated'
$snapshotPath = Join-Path $generatedDir 'projectStats.json'
foreach ($dir in @($badgeDir, $generatedDir)) {
    if (-not (Test-Path -LiteralPath $dir)) {
        New-Item -ItemType Directory -Path $dir -Force | Out-Null
    }
}

function Write-Utf8File([string]$Path, [string]$Content) {
    [System.IO.File]::WriteAllText($Path, $Content, $utf8NoBom)
}

# ---------- 上次成功快照（网络失败时兜底） ----------
$previous = $null
if (Test-Path -LiteralPath $snapshotPath) {
    try { $previous = Get-Content -LiteralPath $snapshotPath -Raw | ConvertFrom-Json } catch { $previous = $null }
}
function Get-PrevLong([string]$Name, [long]$Fallback) {
    if ($previous -and $previous.PSObject.Properties[$Name] -and [long]$previous.$Name -gt 0) {
        return [long]$previous.$Name
    }
    return $Fallback
}
function Get-PrevStr([string]$Name, [string]$Fallback) {
    if ($previous -and $previous.PSObject.Properties[$Name] -and -not [string]::IsNullOrWhiteSpace([string]$previous.$Name)) {
        return [string]$previous.$Name
    }
    return $Fallback
}

# ---------- 仓库本地静态事实（永远以当前代码/目录为准） ----------
$csprojPath = Join-Path $root 'TubaWinUi3.WinUI3/TubaWinUi3.csproj'
$csproj = Get-Content -LiteralPath $csprojPath -Raw
$projectVersion = if ($csproj -match '<Version>([^<]+)</Version>') { $Matches[1].Trim() } else { '0.0.0' }
$dotnetVersion = if ($csproj -match '<TargetFramework>\s*net(\d+)\.') { $Matches[1] } else { '10' }
$license = if ($csproj -match '<PackageLicenseExpression>([^<]+)</PackageLicenseExpression>') { $Matches[1].Trim() } else { 'GPL-3.0' }

$gettingStartedPath = Join-Path $root 'docs/guide/getting-started.md'
$platform = 'Windows 10 1809+'
if (Test-Path -LiteralPath $gettingStartedPath) {
    $gs = Get-Content -LiteralPath $gettingStartedPath -Raw
    if ($gs -match 'Windows 10 (\d{4})') { $platform = "Windows 10 $($Matches[1])+" }
}

$toolsJsonPath = Join-Path $root 'TubaWinUi3.WinUI3/Metadata/tools.json'
$tools = @((Get-Content -LiteralPath $toolsJsonPath -Raw | ConvertFrom-Json).tools)
$bundledTools = @($tools | Where-Object { [string]::IsNullOrWhiteSpace([string]$_.builtin) }).Count
$placedBuiltinCount = @($tools | Where-Object { -not [string]::IsNullOrWhiteSpace([string]$_.builtin) }).Count

$registryPath = Join-Path $root 'TubaWinUi3.WinUI3/Services/BuiltinToolRegistry.cs'
$registryRaw = Get-Content -LiteralPath $registryPath -Raw
$defaultsMatch = [regex]::Match($registryRaw, 'public static void RegisterDefaults\(\)\s*\{(?<body>[\s\S]*?)\n\s*\}')
$builtinTools = if ($defaultsMatch.Success) {
    [regex]::Matches($defaultsMatch.Groups['body'].Value, 'Register\(new\s+\w+\(\)\)').Count
} else { $placedBuiltinCount }
if ($builtinTools -le 0) { $builtinTools = $placedBuiltinCount }
$totalTools = $bundledTools + $builtinTools

# ---------- 网络数据 ----------
if ([string]::IsNullOrWhiteSpace($GitHubToken)) {
    $GitHubToken = $env:GH_TOKEN
}
if ([string]::IsNullOrWhiteSpace($GitHubToken)) {
    $GitHubToken = $env:GITHUB_TOKEN
}
if ([string]::IsNullOrWhiteSpace($GitHubToken) -and (Get-Command gh -ErrorAction SilentlyContinue)) {
    try {
        $ghTok = (& gh auth token 2>$null | Out-String).Trim()
        if ($LASTEXITCODE -eq 0 -and $ghTok) { $GitHubToken = $ghTok }
    } catch { }
}

function Invoke-GitHubApi([string]$Url) {
    $headers = @{
        Accept                 = 'application/vnd.github+json'
        'User-Agent'           = 'tuba-badge-builder'
        'X-GitHub-Api-Version' = '2022-11-28'
    }
    if (-not [string]::IsNullOrWhiteSpace($GitHubToken)) {
        $headers['Authorization'] = "Bearer $GitHubToken"
    }
    $result = Invoke-RestMethod -Uri $Url -Headers $headers -TimeoutSec 25
    # Invoke-RestMethod 以非枚举方式返回数组，必须显式逐项写入管道，
    # 否则调用处 @(...) 会把整个数组包成 1 个元素导致外层循环失效。
    if ($result -is [System.Collections.IEnumerable] -and $result -isnot [string] -and $result -isnot [pscustomobject]) {
        foreach ($item in $result) { Write-Output $item }
    } elseif ($null -ne $result) {
        Write-Output $result
    }
}

$ghDownloadsFallback = Get-PrevLong 'githubDownloads' 0
$gcDownloadsFallback = Get-PrevLong 'gitcodeDownloads' 0
$prevTag = Get-PrevStr 'version' ($projectVersion)
if (-not $prevTag.StartsWith('v')) { $prevTag = "v$prevTag" }

if (-not $ReleaseTag -or $Downloads -lt 0) {
    if (-not $Offline) {
        Write-Host '读取 GitHub API ...'
        try {
            if (-not $ReleaseTag) {
                $latest = Invoke-GitHubApi "https://api.github.com/repos/$Repository/releases/latest"
                $ReleaseTag = [string]$latest.tag_name
            }
            if ($Downloads -lt 0) {
                [long]$sum = 0
                $seenReleases = 0
                for ($page = 1; $page -le 10; $page++) {
                    $batch = @(Invoke-GitHubApi "https://api.github.com/repos/$Repository/releases?per_page=100&page=$page")
                    foreach ($r in $batch) {
                        $seenReleases++
                        if ($r.draft) { continue }
                        foreach ($a in @($r.assets)) { $sum += [long]$a.download_count }
                    }
                    if ($batch.Count -lt 100) { break }
                }
                if ($seenReleases -eq 0) { throw 'GitHub releases 返回为空，使用上次快照兜底' }
                $Downloads = $sum
            }
        } catch {
            Write-Warning "GitHub API 请求失败，使用上次快照兜底：$($_.Exception.Message)"
            if (-not $ReleaseTag) { $ReleaseTag = $prevTag }
            if ($Downloads -lt 0) { $Downloads = $ghDownloadsFallback }
        }
    } else {
        if (-not $ReleaseTag) { $ReleaseTag = $prevTag }
        if ($Downloads -lt 0) { $Downloads = $ghDownloadsFallback }
    }
}

if ($GitCodeDownloads -lt 0) {
    if (-not $Offline) {
        try {
            Write-Host '读取 GitCode 累计下载量 ...'
            $gc = Invoke-RestMethod -Uri "https://api.gitcode.com/api/v5/repos/$GitCodeRepository/download_statistics?direction=desc" `
                -Headers @{ Accept = 'application/json'; 'User-Agent' = 'tuba-badge-builder' } -TimeoutSec 20
            $GitCodeDownloads = [long]$gc.download_statistics_history_total
            if ($GitCodeDownloads -le 0) { throw 'GitCode 返回的累计下载量无效' }
        } catch {
            Write-Warning "GitCode 下载量接口不可用，使用上次快照兜底：$($_.Exception.Message)"
            $GitCodeDownloads = $gcDownloadsFallback
        }
    } else {
        $GitCodeDownloads = $gcDownloadsFallback
    }
}

$stars = Get-PrevLong 'stars' 0
if (-not $Offline) {
    try {
        $repoInfo = Invoke-GitHubApi "https://api.github.com/repos/$Repository"
        if ([long]$repoInfo.stargazers_count -gt 0) { $stars = [long]$repoInfo.stargazers_count }
    } catch {
        Write-Warning "GitHub stars 获取失败，沿用快照值 $stars：$($_.Exception.Message)"
    }
}

if ([string]::IsNullOrWhiteSpace($ReleaseTag)) { $ReleaseTag = "v$projectVersion" }
$releaseVersion = $ReleaseTag -replace '^v', ''
$totalDownloads = $Downloads + $GitCodeDownloads

function Format-DownloadsCn([long]$n) {
    if ($n -ge 10000) {
        $val = [Math]::Round($n / 10000.0, 1).ToString('0.0', $inv).TrimEnd('0').TrimEnd('.')
        return "${val}万"
    }
    return $n.ToString($inv)
}
function Format-DownloadsEn([long]$n) {
    if ($n -ge 1000000) {
        $val = [Math]::Round($n / 1000000.0, 2).ToString('0.##', $inv)
        return "${val}M"
    }
    if ($n -ge 1000) { return ('{0}k' -f [long][Math]::Round($n / 1000.0, 0)) }
    return $n.ToString($inv)
}

# ---------- 文本度量（Verdana 11px advance width 表，跨平台与 GDI+ 结果一致，不依赖 System.Drawing）----------
$charAdv = @{
    '32'=3.867; '33'=4.329; '34'=5.049; '35'=9.002; '36'=6.993; '37'=11.838; '38'=7.992; '39'=2.954; '40'=4.995; '41'=4.995
    '42'=6.993; '43'=9.002; '44'=4.001; '45'=4.995; '46'=4.001; '47'=4.995; '48'=6.993; '49'=6.993; '50'=6.993; '51'=6.993
    '52'=6.993; '53'=6.993; '54'=6.993; '55'=6.993; '56'=6.993; '57'=6.993; '58'=4.995; '59'=4.995; '60'=9.002; '61'=9.002
    '62'=9.002; '63'=6; '64'=11; '65'=7.52; '66'=7.541; '67'=7.681; '68'=8.476; '69'=6.956; '70'=6.322; '71'=8.529
    '72'=8.266; '73'=4.63; '74'=5; '75'=7.622; '76'=6.123; '77'=9.271; '78'=8.229; '79'=8.658; '80'=6.633; '81'=8.658
    '82'=7.648; '83'=7.52; '84'=6.778; '85'=8.051; '86'=7.52; '87'=10.876; '88'=7.536; '89'=6.768; '90'=7.536; '91'=4.995
    '92'=4.995; '93'=4.995; '94'=9.002; '95'=6.993; '96'=6.993; '97'=6.606; '98'=6.854; '99'=5.731; '100'=6.854; '101'=6.553
    '102'=3.867; '103'=6.854; '104'=6.961; '105'=3.019; '106'=3.787; '107'=6.51; '108'=3.019; '109'=10.699; '110'=6.961; '111'=6.676
    '112'=6.854; '113'=6.854; '114'=4.694; '115'=5.731; '116'=4.334; '117'=6.961; '118'=6.51; '119'=9.002; '120'=6.51; '121'=6.51
    '122'=5.779; '123'=6.982; '124'=4.995; '125'=6.982; '126'=9.002
}

function Get-TextWidth([string]$text) {
    [double]$sum = 0
    foreach ($ch in $text.ToCharArray()) {
        $code = [int]$ch
        $key = $code.ToString($inv)
        if ($charAdv.ContainsKey($key)) { $sum += [double]$charAdv[$key] }
        else { $sum += 12.0 }
    }
    return [int][Math]::Round($sum, 0, [MidpointRounding]::AwayFromZero)
}

function ConvertTo-XmlText([string]$s) {
    return [System.Security.SecurityElement]::Escape($s)
}

# ---------- 徽章几何：高 20，左右内边距各 5（shields flat-square）----------
function New-BadgeSvg {
    param(
        [string]$Label,
        [string]$Value,
        [string]$ValueFill,
        [string]$ValueFillDark,
        [string]$ValueInkDark,
        [string]$TitleOverride
    )
    $labelW = (Get-TextWidth $Label) + 10
    $valueW = (Get-TextWidth $Value) + 10
    $w = $labelW + $valueW
    $labelLen = $labelW - 10
    $valueLen = $valueW - 10
    $labelCx = [int](($labelW / 2) * 10)
    $valueCx = [int](($labelW + $valueW / 2) * 10)
    $titleText = if ([string]::IsNullOrWhiteSpace($TitleOverride)) { "${Label}：${Value}" } else { $TitleOverride }
    $title = ConvertTo-XmlText $titleText

    $font = 'Verdana,Geneva,DejaVu Sans,Microsoft YaHei,PingFang SC,sans-serif'

    return @"
<svg xmlns="http://www.w3.org/2000/svg" width="$w" height="20" viewBox="0 0 $w 20" role="img" aria-label="$title">
  <title>$title</title>
  <style>
    svg { --label-bg:#303644; --label-ink:#ffffff; --value-bg:$ValueFill; --value-ink:#333333; }
    @media (prefers-color-scheme: dark) { svg { --value-bg:$ValueFillDark; --value-ink:$ValueInkDark; } }
  </style>
  <g shape-rendering="crispEdges">
    <rect width="$labelW" height="20" fill="var(--label-bg)"/>
    <rect x="$labelW" width="$valueW" height="20" fill="var(--value-bg)"/>
  </g>
  <g fill="var(--label-ink)" text-anchor="middle" font-family="$font" text-rendering="geometricPrecision" font-size="110">
    <text x="$labelCx" y="140" textLength="$($labelLen * 10)" transform="scale(.1)">$(ConvertTo-XmlText $Label)</text>
    <text x="$valueCx" y="140" textLength="$($valueLen * 10)" transform="scale(.1)" fill="var(--value-ink)">$(ConvertTo-XmlText $Value)</text>
  </g>
</svg>
"@
}

# ---------- 徽章清单 ----------
# .NET 紫色、Windows 蓝色与中性灰，分别用于版本、平台与辅助信息。
$purple = @{ Light = '#e9e3ff'; Dark = '#453277'; Ink = '#f5f2ff' }
$blue   = @{ Light = '#dceeff'; Dark = '#183e64'; Ink = '#eff7ff' }
$gray   = @{ Light = '#e9edf2'; Dark = '#394353'; Ink = '#f3f5fa' }

$dlCnShort = Format-DownloadsCn $totalDownloads
$dlEnShort = Format-DownloadsEn $totalDownloads
$dlTitleCn = "累计下载量：$dlCnShort（GitHub $(Format-DownloadsCn $Downloads) + GitCode $(Format-DownloadsCn $GitCodeDownloads)）"
$dlTitleEn = "Total downloads: $dlEnShort (GitHub $(Format-DownloadsEn $Downloads) + GitCode $(Format-DownloadsEn $GitCodeDownloads))"

$specs = @(
    @{ File = 'release-cn.svg';     Label = '最新版';        Value = $ReleaseTag;            Color = $purple },
    @{ File = 'downloads-cn.svg';   Label = '下载量';        Value = $dlCnShort;             Color = $purple; Title = $dlTitleCn },
    @{ File = 'platform-cn.svg';    Label = '平台';          Value = $platform;              Color = $blue },
    @{ File = 'dotnet-cn.svg';      Label = '.NET';          Value = $dotnetVersion;         Color = $purple },
    @{ File = 'toolkit-cn.svg';     Label = '收录工具';      Value = "${bundledTools} 款";   Color = $gray },
    @{ File = 'license-cn.svg';     Label = '许可证';        Value = $license;               Color = $gray },
    @{ File = 'release-en.svg';     Label = 'Latest';        Value = $ReleaseTag;            Color = $purple },
    @{ File = 'downloads-en.svg';   Label = 'Downloads';     Value = $dlEnShort;             Color = $purple; Title = $dlTitleEn },
    @{ File = 'platform-en.svg';    Label = 'Platform';      Value = $platform;              Color = $blue },
    @{ File = 'dotnet-en.svg';      Label = '.NET';          Value = $dotnetVersion;         Color = $purple },
    @{ File = 'toolkit-en.svg';     Label = 'Bundled Tools'; Value = "$bundledTools apps";   Color = $gray },
    @{ File = 'license-en.svg';     Label = 'License';       Value = $license;               Color = $gray }
)

foreach ($spec in $specs) {
    $color = $spec.Color
    $svgParams = @{
        Label         = $spec.Label
        Value         = $spec.Value
        ValueFill     = $color.Light
        ValueFillDark = $color.Dark
        ValueInkDark  = $color.Ink
    }
    if ($spec.Title) { $svgParams.TitleOverride = $spec.Title }
    $svg = New-BadgeSvg @svgParams
    $path = Join-Path $badgeDir $spec.File
    Write-Utf8File $path ($svg.Replace("`r`n", "`n") + "`n")
    Write-Host ("  {0,-18} {1}：{2}" -f $spec.File, $spec.Label, $spec.Value)
}

# ---------- 同步 README / 指南标题 / SEO 文案中的硬编码数字 ----------
function Update-TextFile([string]$RelPath, [array]$Rules) {
    $full = Join-Path $root $RelPath
    if (-not (Test-Path -LiteralPath $full)) { return }
    $text = [System.IO.File]::ReadAllText($full)
    $original = $text
    foreach ($rule in $Rules) {
        $text = [regex]::Replace($text, $rule.Pattern, $rule.Replacement)
    }
    if ($text -ne $original) {
        Write-Utf8File $full $text
        Write-Host "已同步文本：$RelPath"
    }
}

Update-TextFile 'README.md' @(
    @{ Pattern = 'alt="收录 \d+ 款随包工具"'; Replacement = "alt=`"收录 $bundledTools 款随包工具`"" },
    @{ Pattern = '\*\*\d+ 款经典工具与 \d+ 款原生工具\*\*'; Replacement = "**${bundledTools} 款经典工具与 ${builtinTools} 款原生工具**" },
    @{ Pattern = '\[内置工具（\d+ 款）\]'; Replacement = "[内置工具（${builtinTools} 款）]" },
    @{ Pattern = '\[收录工具（\d+ 款）\]'; Replacement = "[收录工具（${bundledTools} 款）]" }
)

Update-TextFile 'README_EN.md' @(
    @{ Pattern = 'alt="\d+ bundled tools"'; Replacement = "alt=`"$bundledTools bundled tools`"" },
    @{ Pattern = '\*\*\d+ classic tools and \d+ native utilities\*\*'; Replacement = "**${bundledTools} classic tools and ${builtinTools} native utilities**" },
    @{ Pattern = '\[Built-in Tools \(\d+\)\]'; Replacement = "[Built-in Tools ($builtinTools)]" },
    @{ Pattern = '\[Bundled Tools \(\d+\)\]'; Replacement = "[Bundled Tools ($bundledTools)]" }
)

Update-TextFile 'docs/guide/bundled-tools.md' @(
    @{ Pattern = '(?m)^# 收录工具（\d+ 款）'; Replacement = "# 收录工具（${bundledTools} 款）" },
    @{ Pattern = '(?m)^> 随包收录 \*\*\d+ 款\*\*'; Replacement = "> 随包收录 **${bundledTools} 款**" }
)
Update-TextFile 'docs/guide/builtin-tools.md' @(
    @{ Pattern = '(?m)^# 内置工具（\d+ 款）'; Replacement = "# 内置工具（${builtinTools} 款）" }
)
Update-TextFile 'docs/guide/en/bundled-tools.md' @(
    @{ Pattern = '(?m)^# Bundled Tools \(\d+\)'; Replacement = "# Bundled Tools ($bundledTools)" },
    @{ Pattern = '(?m)^> \*\*\d+\*\* classic third-party tools'; Replacement = "> **${bundledTools}** classic third-party tools" }
)
Update-TextFile 'docs/guide/en/builtin-tools.md' @(
    @{ Pattern = '(?m)^# Built-in Tools \(\d+\)'; Replacement = "# Built-in Tools ($builtinTools)" }
)

$seoRules = @(
    @{ Pattern = '\d+ 个精选工具条目与 \d+ 款内置实用工具'; Replacement = "${totalTools} 个精选工具条目与 ${builtinTools} 款内置实用工具" },
    @{ Pattern = '\d+ 个工具条目与 \d+ 款内置工具'; Replacement = "${totalTools} 个工具条目与 ${builtinTools} 款内置工具" },
    @{ Pattern = 'with \d+ tools, free, offline'; Replacement = "with $totalTools tools, free, offline" }
)
Update-TextFile 'website-winui3/src/site/seoData.mjs' $seoRules
Update-TextFile 'website-winui3/index.html' $seoRules

# ---------- 写入官网构建期默认统计快照（前端运行时仍会通过 /api/site/stats 实时刷新） ----------
$snapshot = [ordered]@{
    version          = $releaseVersion
    bundledTools     = $bundledTools
    builtinTools     = $builtinTools
    totalTools       = $totalTools
    dotnetVersion    = $dotnetVersion
    platform         = $platform
    stars            = $stars
    githubDownloads  = $Downloads
    gitcodeDownloads = $GitCodeDownloads
    downloads        = $totalDownloads
}
Write-Utf8File $snapshotPath (($snapshot | ConvertTo-Json) + "`n")

Write-Host ""
Write-Host "完成：版本 $ReleaseTag，GitHub 下载 $Downloads + GitCode 下载 $GitCodeDownloads = $totalDownloads；工具条目 $totalTools（收录 $bundledTools + 内置 $builtinTools）"
