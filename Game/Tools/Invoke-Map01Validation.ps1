param(
    [Parameter(Mandatory)]
    [ValidateSet('Live','Crowd')]
    [string]$Mode,
    [Parameter(Mandatory)]
    [ValidatePattern('^[a-zA-Z0-9_-]{1,64}$')]
    [string]$Run,
    [int]$Seed = 3112
)

$ErrorActionPreference = 'Stop'
$game = Split-Path -Parent $PSScriptRoot
$binary = Join-Path $game 'Builds/TFCORE16A/TaskForce.exe'
$traceRoot = Join-Path $game 'Logs/TFCORE16A-Trace'
$trace = Join-Path $traceRoot $Run
$log = Join-Path $game "Logs/TFCORE16A-$Run-player.log"
$supervisor = Join-Path $game "Logs/TFCORE16A-$Run-watchdog.log"
if (!(Test-Path -LiteralPath $binary -PathType Leaf)) { throw "Build TFCORE16A is missing." }
if ((Test-Path -LiteralPath $trace) -or (Test-Path -LiteralPath $log) -or (Test-Path -LiteralPath $supervisor)) {
    throw "Validation run already exists. Supply a new run name."
}

function Write-Watchdog([string]$Message) {
    $line = '{0:O} {1}' -f [DateTime]::UtcNow, $Message
    Add-Content -LiteralPath $supervisor -Value $line -Encoding utf8
    Write-Output $line
}

$flag = if ($Mode -eq 'Live') { '-tfPerformanceLive' } else { '-tfPerformanceCrowd' }
$maximumSeconds = if ($Mode -eq 'Live') { 66 * 60 } else { 10 * 60 }
$arguments = @('-batchmode','-nographics','-noaudio','-job-worker-count','2',$flag,
    '-tfFarmSeed',$Seed,'-tfPerformanceBuild','TFCORE16A','-tfPerformanceOutput',('"{0}"' -f $traceRoot),
    '-tfPerformanceRun',$Run,'-logFile',('"{0}"' -f $log))
if ($Mode -eq 'Live') { $arguments += '-tfPerformance' }

$child = Start-Process -FilePath $binary -ArgumentList $arguments -WindowStyle Hidden -PassThru
if (!$child.HasExited) { $child.PriorityClass = 'BelowNormal' }
$clock = [Diagnostics.Stopwatch]::StartNew()
$stop = Join-Path $trace 'stop.request'
$stopAt = $null
$lastProgress = -60
$lastTracePath = $null
$lastTraceLength = 0
$lastTraceProgress = 0
$peak = 0
Write-Watchdog "START mode=$Mode run=$Run pid=$($child.Id) priority=BelowNormal seed=$Seed"

while (!$child.WaitForExit(5000)) {
    $child.Refresh()
    if ($child.HasExited) { break }
    $workingSet = $child.WorkingSet64
    $peak = [Math]::Max($peak, $workingSet)
    $seconds = $clock.Elapsed.TotalSeconds
    $rootExists = Test-Path -LiteralPath $trace -PathType Container
    $samples = if ($rootExists) { Get-ChildItem -LiteralPath $trace -Filter 'trace.csv' -File -Recurse }
    $last = $samples | Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 1
    if ($last) {
        try {
            $traceStream = [IO.File]::Open($last.FullName, 'Open', 'Read', 'ReadWrite')
            try { $length = $traceStream.Length } finally { $traceStream.Dispose() }
            if ($last.FullName -ne $lastTracePath -or $length -ne $lastTraceLength) {
                $lastTracePath = $last.FullName
                $lastTraceLength = $length
                $lastTraceProgress = $seconds
            }
        } catch [IO.IOException] {
            # The writer may be changing files between load stages. Recheck on the next poll.
        }
    }
    $stale = $seconds - $lastTraceProgress;

    if ($seconds - $lastProgress -ge 60) {
        Write-Watchdog ('RUNNING real={0:F1}s workingSet={1} lastTraceAge={2:F1}s' -f $seconds, $workingSet, $stale)
        $lastProgress = $seconds
    }
    if ($null -eq $stopAt) {
        $reason = if ($rootExists -and (Test-Path -LiteralPath $stop -PathType Leaf)) { 'requested' }
            elseif ($workingSet -ge 14GB) { 'working_set_ceiling' }
            elseif ($seconds -ge $maximumSeconds) { 'wall_time_ceiling' }
            elseif ($stale -ge 100) { 'trace_not_updating' }
        if ($reason) {
            if ($rootExists -and !(Test-Path -LiteralPath $stop)) { Set-Content -LiteralPath $stop -Value $reason }
            $stopAt = $seconds
            Write-Watchdog "STOP_REQUEST reason=$reason"
        }
    } elseif ($seconds - $stopAt -ge 40) {
        if (!$child.HasExited) {
            Write-Watchdog 'FORCE_STOP child did not exit after the grace period'
            $child.Kill()
            $child.WaitForExit()
        }
        break
    }
}

$child.Refresh()
Write-Watchdog ('EXIT code={0} real={1:F1}s peakWorkingSet={2}' -f $child.ExitCode, $clock.Elapsed.TotalSeconds, $peak)
exit $child.ExitCode
