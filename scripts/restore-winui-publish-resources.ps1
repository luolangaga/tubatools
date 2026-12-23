param(
    [Parameter(Mandatory)][string]$BuildDirectory,
    [Parameter(Mandatory)][string]$PublishDirectory
)
$ErrorActionPreference = 'Stop'
$build = [IO.Path]::GetFullPath((Resolve-Path -LiteralPath $BuildDirectory).Path)
$publish = [IO.Path]::GetFullPath((Resolve-Path -LiteralPath $PublishDirectory).Path)
if ([string]::Equals($build,$publish,[StringComparison]::OrdinalIgnoreCase)) {
    throw 'Build and publish directories must be distinct.'
}
if (!(Test-Path -LiteralPath (Join-Path $publish 'TubaWinUi3.exe') -PathType Leaf)) {
    throw 'Finish the same-build dotnet publish first.'
}
$prefix = $publish.TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
$resources = @(Get-ChildItem -LiteralPath $build -Filter '*.xbf' -File -Recurse |
    Where-Object { !$_.FullName.StartsWith($prefix,[StringComparison]::OrdinalIgnoreCase) })
$resources += Get-Item -LiteralPath (Join-Path $build 'TubaWinUi3.pri') -ErrorAction Stop
if ($resources.Count -lt 2) { throw 'Compiled WinUI resources are missing from build output.' }
$copied = 0
foreach ($source in $resources) {
    $relative = [IO.Path]::GetRelativePath($build,$source.FullName)
    $destination = [IO.Path]::GetFullPath((Join-Path $publish $relative))
    if (!$destination.StartsWith($prefix,[StringComparison]::OrdinalIgnoreCase)) {
        throw "Resource escapes the publish directory: $relative"
    }
    $sha = (Get-FileHash -LiteralPath $source.FullName -Algorithm SHA256).Hash
    if (Test-Path -LiteralPath $destination) {
        if ((Get-FileHash -LiteralPath $destination -Algorithm SHA256).Hash -ne $sha) {
            throw "Different existing resource; rebuild coherently rather than mixing: $relative"
        }
    } else {
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($destination))
        Copy-Item -LiteralPath $source.FullName -Destination $destination
        $copied++
    }
    if ((Get-FileHash -LiteralPath $destination -Algorithm SHA256).Hash -ne $sha) {
        throw "Resource verification failed: $relative"
    }
}
Write-Host "Verified $($resources.Count) same-build PRI/XBF resources ($copied supplemented)."
