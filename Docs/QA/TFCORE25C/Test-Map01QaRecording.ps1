$ErrorActionPreference = 'Stop'
$viewer = Join-Path $PSScriptRoot 'Show-Map01QaRecording.ps1'
$root = Join-Path ([IO.Path]::GetTempPath()) ('tf-qa-report-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $root | Out-Null

function Assert-Value($actual, $expected) {
    if ($actual -cne $expected) { throw "Expected '$expected', got '$actual'." }
}

function Read-Report([string]$directory) {
    & $viewer -RunDirectory $directory -Csv | ConvertFrom-Csv
}

function New-Run([string]$name, [string]$json, [string[]]$trace = @()) {
    $path = Join-Path $root $name
    New-Item -ItemType Directory -Path $path | Out-Null
    if ($json) { [IO.File]::WriteAllText((Join-Path $path 'summary.json'), $json) }
    if ($trace.Count) { [IO.File]::WriteAllLines((Join-Path $path 'trace.csv'), $trace) }
    $path
}

try {
    $report = & $viewer -RecordingRoot $root -Csv | ConvertFrom-Csv
    Assert-Value $report.'기록 상태' '기록 없음'
    Assert-Value $report.'기록된 FPS' 'N/A'

    $trace = @(
        'type,real_seconds,game_seconds,detail,observed_frames,cpu_samples,active_squad,active_npc'
        'sample,12.125,8000,,100,95,8,4'
        'sample,18.250,12000,,145,138,2,9'
        'end,18.250,12000,"quit, early",,,,,'
        'sample,unfinished,,,,100000,100000,100000'
    )
    $full = New-Run '20261228-200100-test' '{"schemaVersion":2,"build":"qa-build-25C","endedUtc":"2026-12-28T20:01:22Z","endingStatus":"capture_stopped_early","graphicsApi":"Direct3D11","mode":"map01_survival","width":1920,"height":1080,"observedFrames":145,"cpuSamples":138,"cpuP50Ms":2.125,"cpuP95Ms":9.25,"cpuP99Ms":16.75,"peakActiveNpc":9,"peakVisibleObjects":201,"activeVisualObjects":235,"verifiedRenderedObjects":196,"realSeconds":18.25,"gpuFrameMs":"12.300","gpuTimingSamples":22,"fps":"55.25","fpsSamples":93,"fpsSource":"unity_realtime_foreground_intervals","interactiveFrameSeconds":1.683258,"interactiveFrameMeanMs":18.099548,"gpuTimingSource":"unity_frame_timing_foreground"}' $trace
    $before = [IO.File]::ReadAllText((Join-Path $full 'summary.json'))
    $rawTrace = [IO.File]::ReadAllText((Join-Path $full 'trace.csv'))
    $report = Read-Report $full
    Assert-Value $report.'빌드 ID' 'qa-build-25C'
    Assert-Value $report.'종료 상태' '기록 조기 종료'
    Assert-Value $report.'시작 해상도' '1920×1080'
    Assert-Value $report.'CPU 표본 수' '138'
    Assert-Value $report.'관측 프레임 수' '145'
    Assert-Value $report.'CPU 메인 스레드 p50 (ms)' '2.125'
    Assert-Value $report.'CPU 메인 스레드 p95 (ms)' '9.25'
    Assert-Value $report.'CPU 메인 스레드 p99 (ms)' '16.75'
    Assert-Value $report.'활성 대원과 NPC 정점 (동일 CSV 표본)' '12'
    Assert-Value $report.'활성 NPC 정점' '9'
    Assert-Value $report.'화면에 보인 오브젝트 정점' '201'
    Assert-Value $report.'활성 시각 오브젝트 수 (기록값)' '235'
    Assert-Value $report.'렌더 확인 오브젝트 수 (기록값)' '196'
    Assert-Value $report.'GPU 평균 프레임 시간 (ms)' '12.3'
    Assert-Value $report.'기록된 FPS' '55.25'
    Assert-Value $report.'전경 프레임 간격 표본 수' '93'
    Assert-Value $report.'전경 프레임 평균 간격 (ms)' '18.099548'
    Assert-Value $report.'GPU 프레임 표본 수' '22'
    Assert-Value $report.'GPU 측정 출처' 'Unity FrameTimingManager'
    Assert-Value ([IO.File]::ReadAllText((Join-Path $full 'summary.json'))) $before
    Assert-Value ([IO.File]::ReadAllText((Join-Path $full 'trace.csv'))) $rawTrace

    $nullRun = New-Run '20261228-200200-test' '{"schemaVersion":1,"graphicsApi":"Null","mode":"bounded_headless_smoke","width":0,"height":0,"cpuSamples":0,"cpuP95Ms":9,"fpsSamples":93,"fps":"55.25","gpuTimingSamples":22,"gpuFrameMs":"12.300","verifiedRenderedObjects":-1,"activeVisualObjects":0}' $trace
    $report = Read-Report $nullRun
    Assert-Value $report.'CPU 메인 스레드 p95 (ms)' 'N/A'
    Assert-Value $report.'CPU 표본 수' '0'
    Assert-Value $report.'시작 해상도' 'N/A'
    Assert-Value $report.'기록된 FPS' 'N/A'
    Assert-Value $report.'GPU 평균 프레임 시간 (ms)' 'N/A'
    Assert-Value $report.'렌더 확인 오브젝트 수 (기록값)' 'N/A'
    Assert-Value $report.'활성 시각 오브젝트 수 (기록값)' 'N/A'

    $prior = New-Run '20261228-200300-test' '{"schemaVersion":1,"build":"legacy","cpuSamples":45,"cpuP95Ms":12.125,"graphicsApi":"Direct3D11","mode":"map01_survival","width":1920,"height":1080,"gpuFrameMs":"4.0","gpuTimingSamples":20,"fps":"60","fpsSamples":60}'
    $report = Read-Report $prior
    Assert-Value $report.'기록 상태' '일부 필드가 없는 요약'
    Assert-Value $report.'빌드 ID' 'legacy'
    Assert-Value $report.'CPU 메인 스레드 p95 (ms)' '12.125'
    Assert-Value $report.'CPU 메인 스레드 p50 (ms)' 'N/A'
    Assert-Value $report.'실제 경과 시간 (초)' 'N/A'
    Assert-Value $report.'GPU 평균 프레임 시간 (ms)' 'N/A'
    Assert-Value $report.'기록된 FPS' 'N/A'

    $malformed = New-Run '20261228-200400-test' '{"schemaVersion":1,' $trace
    $report = & $viewer -RecordingRoot $root -Csv | ConvertFrom-Csv
    Assert-Value $report.'기록 상태' '요약 파일을 읽을 수 없음'
    Assert-Value $report.'실제 경과 시간 (초)' '18.25'
    Assert-Value $report.'경과 시간 출처' 'CSV 마지막 관측까지'
    Assert-Value $report.'CPU 표본 수' '138'
    Assert-Value $report.'CPU 메인 스레드 p95 (ms)' 'N/A'
    Assert-Value $report.'기록된 FPS' 'N/A'
    Assert-Value ([IO.File]::ReadAllText((Join-Path $malformed 'summary.json'))) '{"schemaVersion":1,'

    $incomplete = New-Run '20261228-200500-test' '' $trace
    $report = Read-Report $incomplete
    Assert-Value $report.'기록 상태' '요약 파일 없음 · 경기 시작 전 또는 기록 미완료'
    Assert-Value $report.'경과 시간 출처' 'CSV 마지막 관측까지'
    Assert-Value $report.'기록된 FPS' 'N/A'

    $future = New-Run '20261228-200600-test' '{"schemaVersion":99,"cpuSamples":3,"cpuP95Ms":999}'
    $report = Read-Report $future
    Assert-Value $report.'기록 상태' '지원하지 않는 요약 형식'
    Assert-Value $report.'CPU 메인 스레드 p95 (ms)' 'N/A'

    $scripted = New-Run '20261228-200700-test' ($before.Replace('map01_survival', 'map01_realtime_scripted'))
    $report = Read-Report $scripted
    Assert-Value $report.'기록된 FPS' 'N/A'
    Assert-Value $report.'GPU 평균 프레임 시간 (ms)' 'N/A'

    $invalid = New-Run '20261228-200800-test' ($before.Replace('"interactiveFrameSeconds":1.683258', '"interactiveFrameSeconds":0').Replace('"gpuFrameMs":"12.300"', '"gpuFrameMs":"NaN"'))
    $report = Read-Report $invalid
    Assert-Value $report.'기록된 FPS' 'N/A'
    Assert-Value $report.'전경 프레임 간격 표본 수' 'N/A'
    Assert-Value $report.'GPU 평균 프레임 시간 (ms)' 'N/A'

    $addedFields = ',"cpuPopulationSource":"last_active_npc_snapshot","cpuPopulationBucketLimitMs":1000,"cpuPopulationUnclassifiedSamples":2,"cpuPopulationBands":[{"min":0,"samples":3,"p50UpperMs":2,"p95UpperMs":7,"p99UpperMs":1001,"maxSnapshotAgeSeconds":1.2},{"min":501,"samples":0,"p50UpperMs":0,"p95UpperMs":0,"p99UpperMs":0}]}'
    $population = New-Run '20261228-200900-test' ($before.Substring(0, $before.Length - 1) + $addedFields)
    $report = Read-Report $population
    Assert-Value $report.'개체 수 미분류 CPU 표본' '2'
    Assert-Value $report.'활성 NPC 0–500 CPU' '표본 3 · p50/p95/p99 2/7/>1000 ms · 최대 스냅샷 나이 1.2 s'
    Assert-Value $report.'활성 NPC 501–1000 CPU' '표본 0 · p50/p95/p99 N/A/N/A/N/A ms · 최대 스냅샷 나이 N/A s'
    Assert-Value $report.'활성 NPC >7500 CPU' 'N/A'
    $report = Read-Report $prior
    Assert-Value $report.'활성 NPC 0–500 CPU' 'N/A'

    'QA summary fixtures passed (10 cases).'
}
finally {
    foreach ($folder in Get-ChildItem -LiteralPath $root -Directory) {
        foreach ($file in Get-ChildItem -LiteralPath $folder.FullName -File) { Remove-Item -LiteralPath $file.FullName }
        Remove-Item -LiteralPath $folder.FullName
    }
    Remove-Item -LiteralPath $root
}
