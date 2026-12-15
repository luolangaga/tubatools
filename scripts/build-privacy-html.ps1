<#
.SYNOPSIS
    从 PrivacyPolicy.txt（唯一事实来源）生成 docs/privacy-policy.html。

.DESCRIPTION
    仓库里曾经同时存在手写的 PrivacyPolicy.txt 与 PrivacyPolicy.html，两边靠人肉同步，
    文案已经出现漂移。现在只保留 PrivacyPolicy.txt 作为源文件，网页版由本脚本生成：
      - 「===== / 标题 / =====」包住的行识别为章节标题（「中文 / English」拆分显示）
      - 以 "- " 或 "1. " 开头的行起列表块，紧随其后的缩进行作为该条目的英文说明
      - 其余普通行按段落处理：段落首行为中文，后续行为英文说明
    生成结果带「请勿直接编辑」注释，改文案请改 PrivacyPolicy.txt 后重新运行本脚本。

.EXAMPLE
    pwsh scripts/build-privacy-html.ps1          # 重新生成
    pwsh scripts/build-privacy-html.ps1 -Check   # 只校验是否与源文件一致（可挂 CI）
#>
[CmdletBinding()]
param(
    [string]$Source = (Join-Path $PSScriptRoot '..\docs\legal\PrivacyPolicy.txt'),
    [string]$Output = (Join-Path $PSScriptRoot '..\docs\privacy-policy.html'),
    [switch]$Check
)

$ErrorActionPreference = 'Stop'

function ConvertTo-HtmlText([string]$Text) {
    $Text.Replace('&', '&amp;').Replace('<', '&lt;').Replace('>', '&gt;').Replace('"', '&quot;')
}

$sourcePath = (Resolve-Path -LiteralPath $Source).Path
$raw = [System.IO.File]::ReadAllText($sourcePath)
$norm = $raw -replace "`r`n", "`n"

# 章节标题：= 分隔线 + 标题行 + = 分隔线
$norm = [regex]::Replace($norm, '(?m)^=+\n(.+?)\n=+\n', "[[SECTION]]`$1`n")

$blocks = $norm -split "\n\s*\n" | Where-Object { $_.Trim() -ne '' }

# 先解析成节点，再统一渲染
$nodes = New-Object System.Collections.Generic.List[object]
$currentPara = $null
$currentList = $null
$isFirst = $true

foreach ($block in $blocks) {
    $lines = @($block -split "`n" | Where-Object { $_.Trim() -ne '' })
    # 空行是段落/列表的硬边界：每个块重新开始
    $currentPara = $null
    $currentList = $null

    # 章节标题块
    if ($lines[0].StartsWith('[[SECTION]]')) {
        $title = $lines[0].Substring(11).Trim()
        $parts = $title -split ' / ', 2
        $nodes.Add([pscustomobject]@{
                Kind = 'h2'
                Zh   = $parts[0]
                En   = if ($parts.Count -gt 1) { $parts[1] } else { '' }
            })
        $currentPara = $null; $currentList = $null
        continue
    }

    # 首页标题块：中文 / English
    if ($isFirst -and $lines.Count -eq 1 -and $lines[0] -match ' / ') {
        $parts = $lines[0] -split ' / ', 2
        $nodes.Add([pscustomobject]@{ Kind = 'h1'; Zh = $parts[0]; En = $parts[1] })
        $isFirst = $false
        continue
    }
    $isFirst = $false

    foreach ($line in $lines) {
        $trim = $line.Trim()
        $indented = $line -match '^\s{2,}'

        # 列表条目
        if ($line -match '^-\s' -or $line -match '^\d+\.\s') {
            if ($null -eq $currentList) {
                $tag = if ($line -match '^\d+\.\s') { 'ol' } else { 'ul' }
                $currentList = [pscustomobject]@{ Kind = 'list'; Tag = $tag; Items = New-Object System.Collections.Generic.List[object] }
                $nodes.Add($currentList)
                $currentPara = $null
            }
            $currentList.Items.Add([pscustomobject]@{
                    Zh = ($trim -replace '^[-\d.]+\.?\s+', '')
                    En = @()
                })
            continue
        }

        # 缩进行 = 上一段落/条目的英文说明
        if ($indented) {
            if ($null -ne $currentList -and $currentList.Items.Count -gt 0) {
                $item = $currentList.Items[$currentList.Items.Count - 1]
                $item.En += $trim
                continue
            }
            if ($null -ne $currentPara) {
                $currentPara.En += $trim
                continue
            }
        }

        # 普通文本行
        $currentList = $null
        if ($null -eq $currentPara) {
            $currentPara = [pscustomobject]@{ Kind = 'p'; Zh = $trim; En = @() }
            $nodes.Add($currentPara)
        } else {
            $currentPara.En += $trim
        }
    }
}

$html = [System.Text.StringBuilder]::new()
[void]$html.AppendLine('<!DOCTYPE html>')
[void]$html.AppendLine('<html lang="zh-CN">')
[void]$html.AppendLine('<head>')
[void]$html.AppendLine('<meta charset="utf-8">')
[void]$html.AppendLine('<meta name="viewport" content="width=device-width, initial-scale=1">')
[void]$html.AppendLine('<title>隐私政策 - 图吧工具箱CE</title>')
[void]$html.AppendLine('<style>')
[void]$html.AppendLine('    body { max-width: 860px; margin: 40px auto; padding: 0 20px; font-family: "Segoe UI", "Microsoft YaHei", sans-serif; color: #333; line-height: 1.8; }')
[void]$html.AppendLine('    h1 { font-size: 1.8em; margin-bottom: .2em; }')
[void]$html.AppendLine('    h2 { font-size: 1.2em; margin-top: 2em; color: #444; border-bottom: 1px solid #eee; padding-bottom: .3em; }')
[void]$html.AppendLine('    ul, ol { margin: .4em 0 .8em 1.2em; }')
[void]$html.AppendLine('    li { margin: .35em 0; }')
[void]$html.AppendLine('    .lang-en { color: #888; font-size: .92em; }')
[void]$html.AppendLine('    code { background: #f5f5f5; padding: 1px 4px; border-radius: 3px; }')
[void]$html.AppendLine('</style>')
[void]$html.AppendLine('</head>')
[void]$html.AppendLine('<body>')
[void]$html.AppendLine('<!-- 本文件由 scripts/build-privacy-html.ps1 从 PrivacyPolicy.txt 生成，请勿直接编辑；修改文案请改源文件后重新生成。 -->')

foreach ($node in $nodes) {
    switch ($node.Kind) {
        'h1' {
            [void]$html.AppendLine("<h1>$(ConvertTo-HtmlText $node.Zh) <span class=""lang-en"">$(ConvertTo-HtmlText $node.En)</span></h1>")
        }
        'h2' {
            $zh = ConvertTo-HtmlText $node.Zh
            $en = if ($node.En) { ' <span class="lang-en">' + (ConvertTo-HtmlText $node.En) + '</span>' } else { '' }
            [void]$html.AppendLine("<h2>$zh$en</h2>")
        }
        'p' {
            $para = ConvertTo-HtmlText $node.Zh
            foreach ($extra in $node.En) {
                $para += '<br><span class="lang-en">' + (ConvertTo-HtmlText $extra) + '</span>'
            }
            [void]$html.AppendLine("<p>$para</p>")
        }
        'list' {
            [void]$html.Append("<$($node.Tag)>")
            foreach ($item in $node.Items) {
                $li = ConvertTo-HtmlText $item.Zh
                foreach ($extra in $item.En) {
                    $li += '<br><span class="lang-en">' + (ConvertTo-HtmlText $extra) + '</span>'
                }
                [void]$html.Append("<li>$li</li>")
            }
            [void]$html.AppendLine("</$($node.Tag)>")
        }
    }
}

[void]$html.AppendLine('</body>')
[void]$html.AppendLine('</html>')

$generated = $html.ToString()

if ($Check) {
    if (-not (Test-Path -LiteralPath $Output)) {
        Write-Host "缺少生成文件：$Output" -ForegroundColor Red
        exit 1
    }
    $existing = ([System.IO.File]::ReadAllText((Resolve-Path -LiteralPath $Output).Path)) -replace "`r`n", "`n"
    $expected = $generated -replace "`r`n", "`n"
    if ($existing.TrimEnd() -ne $expected.TrimEnd()) {
        Write-Host "docs/privacy-policy.html 与 PrivacyPolicy.txt 不一致，请运行 scripts/build-privacy-html.ps1 重新生成。" -ForegroundColor Red
        exit 1
    }
    Write-Host "隐私政策网页版与源文件一致。" -ForegroundColor Green
    exit 0
}

$outFull = [System.IO.Path]::GetFullPath($Output)
$outDir = Split-Path -Parent $outFull
if (-not (Test-Path -LiteralPath $outDir)) { New-Item -ItemType Directory -Path $outDir -Force | Out-Null }
[System.IO.File]::WriteAllText($outFull, $generated, (New-Object System.Text.UTF8Encoding($false)))
Write-Host "已生成 $outFull"
