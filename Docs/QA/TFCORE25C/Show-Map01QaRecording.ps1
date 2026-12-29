[CmdletBinding()]
param(
    [string]$RunDirectory,
    [string]$RecordingRoot = (Join-Path ([Environment]::GetFolderPath('UserProfile')) 'AppData\LocalLow\Task Force\Task Force Game QA 25C\QA-Performance'),
    [switch]$Csv
)

$invariant = [Globalization.CultureInfo]::InvariantCulture
$notAvailable = 'N/A'

function Read-Number($value, [switch]$Positive, [switch]$Integer) {
    if ($null -eq $value -or $value -is [bool] -or
        ($value -isnot [ValueType] -and $value -isnot [string])) { return }
    $number = 0.0
    $raw = [Convert]::ToString($value, $invariant)
    if (![double]::TryParse($raw, [Globalization.NumberStyles]::Float, $invariant, [ref]$number) -or
        [double]::IsNaN($number) -or [double]::IsInfinity($number) -or $number -lt 0) { return }
    if (($Positive -and $number -eq 0) -or ($Integer -and [Math]::Floor($number) -ne $number)) { return }
    $number
}

function Format-Measure($number, [string]$format = '0.######') {
    if ($null -eq $number) { return $notAvailable }
    $number.ToString($format, $invariant)
}

function Highest($current, $sample) {
    if ($null -eq $sample) { return $current }
    if ($null -eq $current -or $sample -gt $current) { return $sample }
    $current
}

if (!$RunDirectory -and (Test-Path -LiteralPath $RecordingRoot -PathType Container)) {
    $latest = Get-ChildItem -LiteralPath $RecordingRoot -Directory -ErrorAction SilentlyContinue |
        Where-Object {
            (Test-Path -LiteralPath (Join-Path $_.FullName 'summary.json') -PathType Leaf) -or
            (Test-Path -LiteralPath (Join-Path $_.FullName 'trace.csv') -PathType Leaf) -or
            (Test-Path -LiteralPath (Join-Path $_.FullName 'session.lock') -PathType Leaf)
        } | Sort-Object Name -Descending | Select-Object -First 1
    if ($latest) { $RunDirectory = $latest.FullName }
}

$summary = $null
$state = '기록 없음'
$ending = $notAvailable
$maxElapsed = $maxCpuSamples = $maxFrames = $maxNpc = $maxPopulation = $null
$sampleRows = 0
$traceState = $notAvailable
if ($RunDirectory -and (Test-Path -LiteralPath $RunDirectory -PathType Container)) {
    $summaryPath = Join-Path $RunDirectory 'summary.json'
    $tracePath = Join-Path $RunDirectory 'trace.csv'
    $state = '요약 파일 없음 · 경기 시작 전 또는 기록 미완료'
    if (Test-Path -LiteralPath $summaryPath -PathType Leaf) {
        try {
            $raw = Get-Content -LiteralPath $summaryPath -Raw -Encoding UTF8 -ErrorAction Stop
            if (!$raw -or !$raw.TrimStart().StartsWith('{')) { throw 'Invalid JSON root' }
            $summary = ConvertFrom-Json -InputObject $raw -ErrorAction Stop
            if ($null -ne $summary.schemaVersion -and $summary.schemaVersion -notin @(0, 1, 2)) {
                $summary = $null
                $state = '지원하지 않는 요약 형식'
            }
            elseif ($summary.build -and $summary.endedUtc) { $state = '요약 파일 있음' }
            else { $state = '일부 필드가 없는 요약' }
        }
        catch {
            $summary = $null
            $state = '요약 파일을 읽을 수 없음'
        }
    }

    if (Test-Path -LiteralPath $tracePath -PathType Leaf) {
        try {
            Import-Csv -LiteralPath $tracePath -Encoding UTF8 -ErrorAction Stop -WarningAction SilentlyContinue |
                ForEach-Object {
                    if ($_.type -cne 'sample') { return }
                    $seconds = Read-Number $_.real_seconds
                    if ($null -eq $seconds) { return }
                    $sampleRows++
                    $maxElapsed = Highest $maxElapsed $seconds
                    $maxCpuSamples = Highest $maxCpuSamples (Read-Number $_.cpu_samples -Integer)
                    $maxFrames = Highest $maxFrames (Read-Number $_.observed_frames -Integer)
                    $npc = Read-Number $_.active_npc -Integer
                    $squad = Read-Number $_.active_squad -Integer
                    $maxNpc = Highest $maxNpc $npc
                    if ($null -ne $npc -and $null -ne $squad) {
                        $maxPopulation = Highest $maxPopulation ($npc + $squad)
                    }
                }
            $traceState = if ($sampleRows -gt 0) { '표본 있음' } else { '유효한 표본 없음' }
        }
        catch { $traceState = '일부 또는 전체를 읽을 수 없음' }
    }

    $ending = switch ($summary.endingStatus) {
        'match_resolved' { '경기 정산 신호 기록'; break }
        'capture_stopped_early' { '기록 조기 종료'; break }
        default { $notAvailable }
    }
}

$build = if ($summary.build -is [string] -and $summary.build -cmatch '^[A-Za-z0-9][A-Za-z0-9._-]{0,95}$') {
    $summary.build
} else { $notAvailable }
$width = Read-Number $summary.width -Positive -Integer
$height = Read-Number $summary.height -Positive -Integer
$resolution = if ($null -ne $width -and $null -ne $height) { "${width}×${height}" } else { $notAvailable }
$elapsed = Read-Number $summary.realSeconds
$elapsedSource = if ($null -ne $elapsed) { '요약 기록' } else { $notAvailable }
if ($null -eq $elapsed -and $null -ne $maxElapsed) { $elapsed = $maxElapsed; $elapsedSource = 'CSV 마지막 관측까지' }
$cpuSamples = Read-Number $summary.cpuSamples -Integer
$frames = Read-Number $summary.observedFrames -Integer
$peakNpc = Read-Number $summary.peakActiveNpc -Integer
if ($null -eq $cpuSamples) { $cpuSamples = $maxCpuSamples }
if ($null -eq $frames) { $frames = $maxFrames }
$peakNpc = Highest $peakNpc $maxNpc
$canUseRenderMetrics = $summary.graphicsApi -is [string] -and $summary.graphicsApi -notin @('', 'Null', 'N/A') -and
    $summary.mode -ne 'bounded_headless_smoke'
$gpu = $fps = $visible = $verifiedRender = $frameMean = $null
$gpuSamples = Read-Number $summary.gpuTimingSamples -Integer
$fpsSamples = Read-Number $summary.fpsSamples -Integer
$foregroundPlayer = $canUseRenderMetrics -and $summary.mode -ceq 'map01_survival' -and
    $null -ne $width -and $null -ne $height
if ($foregroundPlayer -and $summary.fpsSource -ceq 'unity_realtime_foreground_intervals' -and $fpsSamples -gt 0) {
    $frameSeconds = Read-Number $summary.interactiveFrameSeconds -Positive
    $frameMean = Read-Number $summary.interactiveFrameMeanMs -Positive
    if ($null -ne $frameSeconds -and $null -ne $frameMean) { $fps = Read-Number $summary.fps -Positive }
}
if ($foregroundPlayer -and $summary.gpuTimingSource -ceq 'unity_frame_timing_foreground' -and $gpuSamples -gt 0) {
    $gpu = Read-Number $summary.gpuFrameMs -Positive
}
if ($null -eq $fps) {
    $frameMean = $null
    if ($fpsSamples -gt 0) { $fpsSamples = $null }
}
if ($null -eq $gpu -and $gpuSamples -gt 0) { $gpuSamples = $null }
if ($canUseRenderMetrics) {
    $visible = Read-Number $summary.peakVisibleObjects -Integer
    $verifiedRender = Read-Number $summary.verifiedRenderedObjects -Integer
}
$cpuP50 = $cpuP95 = $cpuP99 = $null
if ($cpuSamples -gt 0) {
    $cpuP50 = Read-Number $summary.cpuP50Ms -Positive
    $cpuP95 = Read-Number $summary.cpuP95Ms -Positive
    $cpuP99 = Read-Number $summary.cpuP99Ms -Positive
}

$mode = switch ($summary.mode) {
    'map01_survival' { 'Map01 플레이'; break }
    'bounded_headless_smoke' { '비가시 자동 점검'; break }
    'map01_realtime_scripted' { '실시간 자동 진단'; break }
    'noncombat_navmesh_renderer_load' { '별도 인스턴스 진단'; break }
    default { $notAvailable }
}

$result = [pscustomobject][ordered]@{
    '기록 상태' = $state
    'CSV 상태' = $traceState
    '종료 상태' = $ending
    '기록 유형' = $mode
    '빌드 ID' = $build
    '실제 경과 시간 (초)' = Format-Measure $elapsed
    '경과 시간 출처' = $elapsedSource
    '시작 해상도' = $resolution
    '관측 프레임 수' = Format-Measure $frames
    'CPU 표본 수' = Format-Measure $cpuSamples
    'CPU 메인 스레드 p50 (ms)' = Format-Measure $cpuP50
    'CPU 메인 스레드 p95 (ms)' = Format-Measure $cpuP95
    'CPU 메인 스레드 p99 (ms)' = Format-Measure $cpuP99
    '활성 NPC 정점' = Format-Measure $peakNpc
    '현재 바닥 물자 묶음 (기록 종료)' = Format-Measure (Read-Number $summary.livePickups -Integer)
    '현재 바닥 물자 개수 (기록 종료)' = Format-Measure (Read-Number $summary.livePickupUnits -Integer)
    '바닥 물자 묶음 최대 관측' = Format-Measure (Read-Number $summary.peakLivePickups -Integer)
    '현재 화면 물자 마커 (기록 종료)' = if ($canUseRenderMetrics) {
        Format-Measure (Read-Number $summary.drawnPickupMarkers -Integer)
    } else { $notAvailable }
    '활성 대원과 NPC 정점 (동일 CSV 표본)' = Format-Measure $maxPopulation
    '화면에 보인 오브젝트 정점' = Format-Measure $visible
    '활성 시각 오브젝트 수 (기록값)' = Format-Measure (Read-Number $summary.activeVisualObjects -Positive -Integer)
    '렌더 확인 오브젝트 수 (기록값)' = Format-Measure $verifiedRender
    'GPU 프레임 표본 수' = Format-Measure $gpuSamples
    'GPU 평균 프레임 시간 (ms)' = Format-Measure $gpu
    'GPU 측정 출처' = if ($null -ne $gpu) { 'Unity FrameTimingManager' } else { $notAvailable }
    '전경 프레임 간격 표본 수' = Format-Measure $fpsSamples
    '전경 프레임 평균 간격 (ms)' = Format-Measure $frameMean
    '기록된 FPS' = Format-Measure $fps
    'FPS 측정 출처' = if ($null -ne $fps) { 'Unity 전경 업데이트의 실제 경과 시간' } else { $notAvailable }
}
$populationBands = [ordered]@{
    '0–500' = 0
    '501–1000' = 501
    '1001–2500' = 1001
    '2501–5000' = 2501
    '5001–7500' = 5001
    '>7500' = 7501
}
$hasPopulation = $summary.cpuPopulationSource -ceq 'last_active_npc_snapshot' -and
    $summary.cpuPopulationBands -is [array] -and $summary.cpuPopulationBucketLimitMs -eq 1000
$result | Add-Member -NotePropertyName '개체 수 분류 기준' -NotePropertyValue $(if ($hasPopulation) {
    '최근 활성 NPC 스냅샷 · CPU 백분위는 1ms 구간 상한'
} else { $notAvailable })
$unclassified = if ($hasPopulation) { Read-Number $summary.cpuPopulationUnclassifiedSamples -Integer }
$result | Add-Member -NotePropertyName '개체 수 미분류 CPU 표본' -NotePropertyValue (Format-Measure $unclassified)
foreach ($label in $populationBands.Keys) {
    $value = $notAvailable
    if ($hasPopulation) {
        $rows = @($summary.cpuPopulationBands | Where-Object { (Read-Number $_.min -Integer) -eq $populationBands[$label] })
        if ($rows.Count -eq 1) {
            $band = $rows[0]
            $count = Read-Number $band.samples -Integer
            if ($null -ne $count) {
                $percentiles = foreach ($field in 'p50UpperMs', 'p95UpperMs', 'p99UpperMs') {
                    $ms = Read-Number $band.$field -Positive -Integer
                    if ($count -eq 0 -or $null -eq $ms -or $ms -gt 1001) { $notAvailable }
                    elseif ($ms -eq 1001) { '>1000' }
                    else { Format-Measure $ms }
                }
                $age = if ($count -gt 0) { Read-Number $band.maxSnapshotAgeSeconds }
                $value = '표본 {0} · p50/p95/p99 {1} ms · 최대 스냅샷 나이 {2} s' -f
                    (Format-Measure $count), ($percentiles -join '/'), (Format-Measure $age)
            }
        }
    }
    $result | Add-Member -NotePropertyName "활성 NPC $label CPU" -NotePropertyValue $value
}
if ($Csv) {
    if ($PSVersionTable.PSVersion.Major -lt 6) { $result | ConvertTo-Csv -NoTypeInformation }
    else { $result | ConvertTo-Csv }
}
else { $result.PSObject.Properties | ForEach-Object { '{0} = {1}' -f $_.Name, $_.Value } }
