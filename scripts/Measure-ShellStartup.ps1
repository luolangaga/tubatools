# Run only on a clean / authorized test profile. This launches the normal app and leaves it open.
[CmdletBinding()] param(
    [Parameter(Mandatory,Position=0)][string] $Executable,
    [ValidateRange(10,180)][int] $TimeoutSeconds = 45
)
$ErrorActionPreference = 'Stop'
$exe = Get-Item -LiteralPath $Executable
if ($exe.PSIsContainer -or $exe.Name -ne 'TubaWinUi3.exe') { throw 'Expected a TubaWinUi3.exe build.' }
if (Get-Process -Name TubaWinUi3 -ErrorAction SilentlyContinue) {
    throw 'A host is already running. This probe never closes it or forwards to it.'
}
$log = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'TubaWinUi3\startup-timing.log'
$offset = if (Test-Path -LiteralPath $log) { (Get-Item -LiteralPath $log).Length } else { 0L }
$start = New-Object System.Diagnostics.ProcessStartInfo
$start.FileName = $exe.FullName
$start.WorkingDirectory = $exe.DirectoryName
$start.UseShellExecute = $false
$start.EnvironmentVariables['TUBA_STARTUP_TIMING'] = '1'
$p = [Diagnostics.Process]::Start($start)
try {
    $clock = [Diagnostics.Stopwatch]::StartNew()
    while ($clock.Elapsed.TotalSeconds -lt $TimeoutSeconds) {
        Start-Sleep -Milliseconds 150
        if (!(Test-Path -LiteralPath $log)) { continue }
        try {
            $fs = [IO.File]::Open($log,[IO.FileMode]::Open,[IO.FileAccess]::Read,[IO.FileShare]::ReadWrite)
            try {
                if ($fs.Length -le $offset) { continue }
                $null=$fs.Seek($offset,[IO.SeekOrigin]::Begin)
                $reader = New-Object IO.StreamReader($fs)
                try { $append = $reader.ReadToEnd() } finally { $reader.Dispose() }
            } finally { $fs.Dispose() }
        } catch [IO.IOException] { continue }
        # A UAC handoff may produce a different PID. Do not accidentally attribute another process's trace.
        if ($append -notmatch "(?m)^==== [^\r\n]*\bpid=$($p.Id) ====\r?$") { continue }
        if ($append -notmatch '(?m)\b(first low-priority dispatcher callback|presentation probe timed out)') { continue }
        $startIndex = $append.IndexOf("pid=$($p.Id) ====")
        $part = $append.Substring($startIndex)
        $endIndex = $part.IndexOf("==== ",16)
        if ($endIndex -gt 0) { $part=$part.Substring(0,$endIndex) }
        $marks = foreach($match in [regex]::Matches($part,'(?m)^\s*(\d+)\s+ms\s+([^\r\n]+)')) {
            [pscustomobject]@{ processId=$p.Id; milliseconds=[long]$match.Groups[1].Value; milestone=$match.Groups[2].Value }
        }
        if ($marks) { $marks;return }
    }
    throw 'No matching completed startup trace. Check for a normal privilege handoff, startup dialog, hidden startup or a blocked UI; no process was terminated.'
} finally { $p.Dispose() }
