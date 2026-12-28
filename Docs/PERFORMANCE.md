# 성능 요구사항 및 측정 기록

- 기준: GDD v0.3 (기획실 버전 3), AGENTS.md 버전 2
- 작성일: 2026-12-21
- 상태: Phase 1의 4개 유닛 이동 기능 및 Windows 실행 확인, 성능 계측 대기

## 1. 목표 후보 및 측정 환경

동시 활성 적 50 → 100 → 300 → 500 단계별 검증과 50분 이상 실시간 플레이를 목표로 한다. 1920×1080 / 60 FPS는 GDD의 목표 후보이다. 60 FPS의 프레임 시간 예산 환산값은 약 16.67ms이며 실제 측정값은 아직 없다.

| 항목 | 초기 확인 결과 |
| --- | --- |
| 개발 PC | Windows 11 Pro 64-bit |
| CPU | Ryzen 5 5600 (6코어/12스레드) |
| GPU | Radeon RX 570 Series, 드라이버 31.0.21921.1000 |
| RAM | 약 32 GB |
| Unity 및 URP 버전 | 6000.3.31f1 (52445af23368) / URP 17.3.0 |
| 기준 PC / 그래픽 품질 / API | 기준 PC·품질 미확정, 초기 Windows 실행 Direct3D 11 (feature level 11.1) |
| 실제 FPS, 프레임 시간, 메모리 | 미측정 |

이 PC의 하드웨어 정보를 첫 측정 환경 기록에 활용하고 출시 기준 PC는 사용자와 함께 확정한다. 원격 디스플레이 어댑터도 감지되어 실제 GPU와 실행 세션의 렌더러를 측정 시 기록한다.

## 2. 테스트 방식

- 동일 씬, 동일 맵/장애물·스폰 위치, 난수 시드, 선호 카메라 위치, 해상도와 품질 옵션을 고정한 Windows Standalone Development Build에서 CPU/GPU/메모리 계측을 수집한다.
- 활성 적은 게임 오브젝트 수만 세지 않고 활성 AI 및 이동·전투 처리 대상 수를 기록한다. 플레이어 대원, 투사체 및 VFX 수는 별도 기록한다.
- 초기 로딩·워밍업 구간을 별도 처리하고, 정해진 측정 시간 동안 동일한 전투/이동 상황을 여러 차례 실행한다.
- CPU main/render thread 및 GPU frame time, FPS 평균과 프레임 시간 p50/p95/p99, GC allocation/collection, managed/native 메모리, 드로우콜 및 경로 요청/실패 수와 활성 적 수를 수집한다.
- 릴리스 빌드에서도 기본 실행 성능을 추가 측정하고 프로파일러 오버헤드를 구분한다.
- 50분 이상 테스트에서 메모리 추이와 스폰/소멸 반복, 풀의 활성·비활성 수, 경로 작업, 씬/세션 종료 후 자원 회수를 확인한다.

[Unity Profiler 공식 매뉴얼](https://docs.unity.com/en-us/engine/6000.0/manual/analysis/profiler)

## 3. 구현 방향

| 대상 | 설계 및 검증 방향 |
| --- | --- |
| 몬스터·투사체·효과 | Object Pooling, 재사용 상태 초기화, 풀 용량·고갈 처리와 참조 회수 |
| 전투 대상 탐색 | 인접 대상만 조회하는 Spatial Hash Grid 등, 위치 갱신 및 제거 무결성 |
| AI | 그룹별 분산 Tick, 필요 시 관심 대상 캐시, 행동 지연과 정확도 검증 |
| 길찾기 | 경로 요청 예산, 목표 변경에 따른 경로 갱신, 실패·대기 처리, 분산 목적지 |
| 충돌 | 레이어 분리, 회피 및 재탐색 빈도 조절, 접촉 상태와 좁은 통로 테스트 |
| 메모리 | 재사용 버퍼, 핫패스 반복 할당 및 LINQ 회피, 객체 수와 할당 크기 추적 |
| 렌더링 | URP 품질 계층, 그림자·광원·드로우콜 비용, LOD, 애니메이션 컬링, 인스턴싱 검증 |

기준 측정과 병목을 먼저 확보한다. Jobs/Burst/ECS/DOTS 도입은 실측 성능과 코드·콘텐츠 복잡성의 균형을 확인한 후 결정한다.

## 4. 결과 표

| 테스트 | 활성 적 | Windows 빌드 / 해상도 | FPS 및 CPU/GPU 프레임 | 메모리/GC | 결과 |
| --- | ---: | --- | --- | --- | --- |
| P0 URP 씬 기본 실행 | 0 | Windows x64 / 800×450 요청 설정 | 미측정 | 미측정 | 시작 후 15초 동작 확인 |
| P1 4개 플레이어 유닛 이동 | 0 | Windows x64 실행 / 1280×720 요청 | 미측정 | 미측정 | Play Mode 장애물 우회·4개 목적지 도착 확인 |
| P2-50 | 50 | 미측정 | 미측정 | 미측정 | 예정 |
| P2-100 | 100 | 미측정 | 미측정 | 미측정 | 예정 |
| P2-300 | 300 | 미측정 | 미측정 | 미측정 | 예정 |
| P2-500 | 500 | 미측정 | 미측정 | 미측정 | 예정 |
| 장시간 세션(50분 이상) | 실제 부하 기록 예정 | 미측정 | 미측정 | 미측정 | 예정 |

2026-12-21 실행 로그에서 실제 GPU Radeon RX 570 Series, VRAM 4074 MB, 드라이버 31.0.21921.1000 및 Direct3D 11 디바이스 초기화가 확인됐다. 시작 확인만 수행했으며 프레임·메모리 계측은 아직 없다. 로컬 로그는 Game/Logs/bootstrap-windows-build.log 및 Game/Logs/bootstrap-windows-player.log에 있다.

실행 시 커밋, Unity/패키지 버전, 빌드 타입, 장비, 그래픽 API/품질, 테스트 시간, 실제 활성 수, 로그/프로파일 캡처 위치 및 병목을 결과와 함께 기록한다.

## 5. TF-CORE-15A Map01 개발용 성능 기록

Map01 플레이어에 `-tfPerformance`를 넘겨 기록을 켠다. 편성 화면에서 출격한 뒤부터 수집한다. `-tfFarmSeed`는 경기 난수를 고정한다. 빌드 ID를 `-tfPerformanceBuild`, 절대 출력 루트를 `-tfPerformanceOutput`, 새 폴더 이름을 `-tfPerformanceRun`으로 지정한다. 빌드 ID와 폴더 이름에는 영문·숫자·하이픈·밑줄을 최대 64자까지 사용할 수 있다. 실행마다 새 폴더를 사용하며, 경기 저장은 그 폴더 안 `IsolatedSlots`로 격리된다. 일반 계정과 표시 설정을 쓰는 실행은 기존 경로를 따른다.

- `trace.csv`는 초당 약 한 번의 표본과 기상·지역 경보·웨이브 안내/시작·구조선 상태·저장 성공·정산 이벤트의 시각을 담는다. 실제 경과는 단조 시계 기준이고 게임 시간은 Map01 탈출 시계 기준이다. 일시정지 중에도 실제 경과는 늘어난다. 화면과 실시간 경기 입력 없이 가속한 테스트의 경기 시간은 실제 소요 시간으로 해석하지 않는다.
- `summary.json`은 명시적 중단, 정상 종료 또는 경기 종료 시 작성한다. 실행 중 해당 폴더에 빈 `stop.request`를 만들면 다음 표본에서 기록을 종료한다. 종료 원인과 마지막까지 모은 통계를 저장하며, 수동 경기 자체는 계속할 수 있다. 프로세스가 강제 종료된 경우에는 마지막으로 플러시된 CSV 표본까지 확인할 수 있다.
- CPU는 Unity ProfilerRecorder의 `Main Thread` 카운터를 ns에서 ms로 변환한다. 평균·p95·p99는 유효 표본에 대해 계산하며 백분위는 순위 올림을 사용한다. 관측 프레임 수와 유효 표본 수를 구분한다. 유효 표본이 0이면 CPU 시간 수치는 미측정이다. 100만 표본을 넘긴 경우 제외 수를 기록한다. GPU 프레임 시간과 FPS는 이 기록에서 `N/A`다.
- Unity 전체 할당 메모리와 Mono 사용 메모리, 프레임 GC 할당 바이트의 누계와 유효 표본 수, 세대별 수집 횟수의 변화량을 기록한다. 활성 대원·생존 활성 NPC·대기 풀을 구분한다. 웨이브와 배회는 예정 요청 및 실제 생성 누계를 따로 남긴다. 카운터에는 Unity 개발 빌드 및 기록 도구 자체의 비용이 포함될 수 있으므로 같은 빌드와 옵션끼리 비교한다.

별도 Windows x64 개발 빌드는 `TaskForce.Rts.Editor.Map01SceneAuthoring.BuildPerformanceWindows`를 통해 생성한다. 저부하 확인은 숨김 BelowNormal에서 `-batchmode -nographics -noaudio -job-worker-count 2 -tfPerformance -tfPerformanceSmoke -tfFarmSeed 3112 -tfPerformanceBuild TFCORE15A -tfPerformanceOutput <절대-경로> -tfPerformanceRun <새-실행-이름>`으로 실행한다. 자동 스모크는 실제 1인 편성 메뉴를 사용하고, 첫 배회 배치 1회만 허용한 후 격리 저장과 부분 기록 중단을 확인한다. 별도 승인 후 전체 경기 검사에서는 진단 플래그 및 같은 seed를 사용하고, 스모크와 배치 플래그를 빼고 정상 편성·출격으로 진입한다. 화면 조건, 주사율, 품질 설정, 같은 행동 또는 발생 시점을 함께 기록한다.

12A의 웨이브·배회 수량 및 45/50/55분 경계 검증은 가상 시계와 계수 싱크의 결과다. 본 스모크와 합쳐도 50분 실시간 렌더링, 2,500개체 동시 활성 또는 목표 FPS를 검증한 결과는 아니다.

### Windows 저부하 실측

TFCORE15A 개발 빌드 0.1.0, Unity 6000.3.31f1, Windows 11, Ryzen 5 5600, seed 3112, 보통 난이도. 숨김 BelowNormal 및 Null 그래픽 장치. 편성 1명, 배회 300개 예정 중 검증용 한 배치 8개 생성·활성, 대기 풀 0개, 웨이브 0개. 실제 3.330초, 게임 3.069초를 기록했다. 시작 구간을 포함한 유효 메인 스레드 표본 1,980개에서 평균 1.668ms, p95 2.546ms, p99 5.584ms를 측정했다. 종료 시 Unity 할당 176,487,741바이트, Mono 사용 14,704,640바이트, GC 할당 표본 누계 4,229,616바이트였다. 격리 수동 저장 한 번과 `stop_requested` 종료를 확인했고, Windows 실행 종료 코드는 0이었다.

기록은 `Game/Logs/TFCORE15A-Trace/smoke-3112/trace.csv`, `summary.json`, 플레이어 로그는 `Game/Logs/TFCORE15A-Windows.log`에 있다. 실제 GUI, GPU/FPS, 50분 실시간 및 2,500개체 동시 활성은 성능 검증 대기다.

### TF-CORE-15C 그래픽 설정 메타데이터

`summary.json`의 `graphicsAtStart`와 `graphicsAtEnd`에는 그래픽 프리셋, 그림자 선택, 저장 FPS 제한, Unity의 실제 렌더링 배율·그림자 거리·VSync 카운트·목표 FPS가 기록된다. 저장 FPS 제한 0은 무제한 선택, Unity 목표 FPS -1은 앱 제한 미지정을 뜻한다. VSync 사용 시 Unity 목표 FPS는 -1이고 저장 제한은 별도로 남는다. 그래픽 장치·FPS·GPU 시간의 측정 가능 여부는 이전과 같이 분리한다. 전체 진단 모드에서는 편성 전에 그래픽을 설정할 수 있고, 그 설정은 진단 세션 내부에만 적용된다.

### TF-CORE-15D 카메라·조명 메타데이터

`summary.json`의 `cameraSceneAtStart`와 `cameraSceneAtEnd`에는 이동·회전·줌 감도 백분율과 조명 선택이 기록된다. 조명 선택은 보통 0, 은은하게 1, 밝게 2다. `sunIntensityAtStart`와 `sunIntensityAtEnd`는 해당 씬의 실제 방향 조명 밝기 값이며 조명 참조가 없으면 -1이다.

## 6. TF-CORE-16A 실시간 경기와 군중 부하 검증

별도 Windows x64 개발 빌드는 `TaskForce.Rts.Editor.Map01SceneAuthoring.BuildRealTimeValidationWindows`로 만든다. 사용자 PC에서 실시간 경기와 고부하 진단을 실행할 수 있는 시간에만 시작한다. 두 모드는 같은 검증 빌드를 사용하되 별도 프로세스로 순차 실행한다.

- 실시간 경기: `Game/Tools/Invoke-Map01Validation.ps1 -Mode Live -Run live-3112 -Seed 3112`. Map01 편성 메뉴에서 표준 8인을 출격시킨다. 게임 속도는 1배이고 Unity 목표 설정은 60 FPS다. 첫 10초부터 120초 간격으로 예정된 마당 지점에 기존 월드 명령을 내리고, 20초 간격으로 살아 있는 대원의 근처 물자·치료 HUD 버튼을 시도한다. 로그의 버튼 값은 버튼 실행 여부다. 구조선이 공개되면 접근하고 탑승이 열리면 기존 구조선 월드 입력을 반복한다. 실시간 경과와 게임 시간, 실제 생성 수, 결과, 자동저장 및 정산을 기록한다. 조기 전멸·부분 탈출·시간 만료 결과도 그대로 보존한다.
- 군중 부하: `Game/Tools/Invoke-Map01Validation.ps1 -Mode Crowd -Run crowd-3112 -Seed 3112`. 별도 장면 실행에서 300/500/1,000/2,500 순서로 캡슐 MeshRenderer와 NavMeshAgent가 있는 비전투 대체 개체를 배치한다. 고정 시드의 NavMesh 지점과 짧은 고정 이동 목표를 사용한다. 생성은 프레임당 16개로 나누고, 이전 단계 개체를 비활성 풀에 반환한 후 다음 단계에서 재사용한다. 단계마다 1초 준비 후 실제 6초 동안 CPU와 메모리를 기록하며, 요청 수·실제 인스턴스·활성 렌더러·NavMesh 등록·이동 요청 승인·반환 풀 수를 구분한다. 정규 경기의 몬스터 AI나 실제 GPU 래스터화의 부하와는 별도 표본이다.
- 실행 창을 숨기고 BelowNormal 및 Null 그래픽 장치를 사용한다. 로그는 `Game/Logs/TFCORE16A-Trace/<실행명>`과 플레이어·감시 로그에 남긴다. `stop.request`를 해당 실행 폴더에 만들면 기록을 마무리한다. 감시기는 자체 프로세스의 작업 집합 14GiB, 기록 갱신 100초 지연, 실시간 경기 66분 또는 군중 부하 10분 경계에서 중단을 요청하며, 정상 종료에 40초 유예를 준다. 군중 단계는 Unity 할당 12GiB도 감시한다. 정상 종료가 불가능하면 감시기가 시작한 프로세스만 종료한다.

### 2026-12-29 Windows 실측

TFCORE16A 개발 빌드, Unity 6000.3.31f1, Ryzen 5 5600, seed 3112, 숨김 BelowNormal 및 Null 그래픽. 실시간 경기는 실제 **2,811.585초**, 게임 **2,806.482초**에 실패 정산으로 종료됐다. 구조선 `rescue-02`는 게임 2,700.044초에 공개됐고 접근 명령은 성공을 반환했다. 사망 8명, 탈출 0명, 미회수 0명이다. 이번 실시간 기록은 50분 도착·탑승·55분 마감까지 도달하지 않았다. 기존 12A 가속 검증의 범위는 이전 기록에서 확인할 수 있다.

- 정규 웨이브는 9회. 생성 예정/실제는 웨이브 8,199/8,199개, 배회 2,600/2,600개. 종료 및 표본 최대 활성은 10,693개, 종료 시 대기 풀은 0개. 정산은 한 번 처리됐다. 웨이브 저장 9회와 복구 저장 15회를 기록했다. 마당 이동, 근처 물자 버튼 시도 및 구조선 접근까지 기록됐고, 치료 버튼 실행과 탑승은 이 경로에서 기록되지 않았다.
- 유효 메인 스레드 표본 113,077개, 평균 **24.856ms**, p95 **62.354ms**, p99 **107.304ms**. 종료 시 Unity 할당 331,940,488바이트, 프로세스 작업 집합 최대 871,514,112바이트. 전체 경기의 활성 수 증가와 프레임 지연 상위 구간이 기록됐으며, 개별 서브시스템의 비용은 이번 계측에서 분리되지 않았다.
- `live-3112`의 `result.json`, `summary.json`, `trace.csv`와 `TFCORE16A-live-3112-watchdog.log`를 보존했다. 실행 종료 코드 0은 계측 완료를 뜻한다.

군중 부하의 각 단계는 활성 인스턴스·렌더러·NavMeshAgent 수를 확인하고 측정 후 풀 반환까지 완료했다. 시간은 60 FPS 목표 설정을 포함한 Unity 메인 스레드 표본이다.

| 요청/실제/활성 렌더러/NavMeshAgent/반환 풀 | 이동 요청 승인 | CPU 표본 | 평균/p95/p99 ms | 종료 Unity 할당 바이트 |
| --- | ---: | ---: | --- | ---: |
| 300/300/300/300/300 | 300 | 359 | 16.672/16.679/16.838 | 49,725,558 |
| 500/500/500/500/500 | 499 | 356 | 16.818/16.765/17.869 | 50,220,102 |
| 1,000/1,000/1,000/1,000/1,000 | 998 | 359 | 16.667/16.677/16.691 | 52,126,250 |
| 2,500/2,500/2,500/2,500/2,500 | 2,493 | 359 | 16.672/16.678/16.855 | 58,352,558 |

군중 실행 총 33.7초, 작업 집합 최대 205,455,360바이트, 종료 코드 0. 단계별 로그는 `crowd-3112/crowd-{300,500,1000,2500}`에 있다. 두 실행 모두 GPU 프레임 시간·화면 FPS는 `N/A`이며, 수동 화면 플레이와 실제 오프스크린 래스터화는 미검증이다.


## 7. TF-CORE-16B 대원 목록 텍스트 할당

Map01의 대원 목록은 그룹 인원수, 대원 이름·대장 여부, 표시 상태·언어가 바뀔 때 해당 라벨만 다시 만든다. 선택 표시와 체력 바는 기존 HUD 갱신에서 계속 읽는다.

Windows x64 Unity 6000.3.31f1 일반 빌드를 같은 PC에서 두 번 실행했다. 기준은 `7d681e3`에 같은 진단 진입점만 추가한 빌드다. 두 실행은 Null 그래픽 장치, BelowNormal, seed 3112, 격리된 저장 경로에서 편성 메뉴로 8명을 출격시켰다. 첫 배회 묶음에서 실제 NPC 8개를 생성하고 이후 배회 생성은 진단에서만 보류했다. 그룹 1에 8명이 배정되고 대원 카드 8번째가 표시되는 것을 확인했다. HUD 갱신 128회 예열 후 각 실행에서 512회씩 5개 표본을 수집했다.

| 512회당 Mono 사용 힙 증가량 (바이트) | 1 | 2 | 3 | 4 | 5 | 중앙값 |
|---|---:|---:|---:|---:|---:|---:|
| 변경 전 | 520,192 | 548,864 | 548,864 | 548,864 | 548,864 | 548,864 |
| 변경 후 | 147,456 | 180,224 | 180,224 | 180,224 | 180,224 | 180,224 |

중앙값은 갱신당 1,072바이트에서 352바이트로 67.2% 감소했다. 측정 구간의 해당 플레이어에서만 GC를 잠시 비활성화한 뒤 원래 모드로 복구했다. 1 MiB 검증 할당에서 Mono 사용 힙은 양쪽 모두 1,052,672바이트 증가했다. 현재 스레드 할당 카운터는 검증 할당에서도 0을 반환해 비교에 쓰지 않았다. 힙 증가량은 메모리 블록 단위의 국소 비교값이다. 경과 시간, 전체 경기 프레임 비용, GC 정지 시간은 이 진단에서 비교하지 않았다. GPU/FPS는 N/A이며 16A의 실시간 경기와 2,500개 부하 결과는 이전 기록을 참조한다.

별도 빌드 `Game/Builds/TFCORE16B/TaskForce.exe`는 `TaskForce.Rts.Editor.Map01SceneAuthoring.BuildRosterAllocationsWindows`로 생성한다. 기준 빌드 재현 시 진단과 `RefreshRosterStrip`의 내부 호출 접근을 유지하고 HUD 라벨 변경만 적용하지 않는다. 숨김·BelowNormal로 아래 인수를 사용하고 각 실행에 새 폴더 이름을 지정한다.

```text
-batchmode -nographics -noaudio -job-worker-count 2 -tfRosterAllocations -tfFarmSeed 3112 -tfPerformanceOutput <절대-경로> -tfPerformanceBuild <빌드-ID> -tfPerformanceRun <새-실행-이름>
```

그래픽 작업 담당이 대기한 뒤 같은 빌드로 한 번 더 순차 실행해 표의 수치를 그대로 재현했다. 로컬 원본은 `Game/Logs/TFCORE16B/{before-idle,after-idle}/roster-allocations.json`이다. 두 플레이어 종료 코드 0.


## 8. TF-CORE-16C 숨김 RenderTexture 렌더 진단

Unity 6000.3.31f1, Windows, Radeon RX 570과 Direct3D 11에서 FHD(1920×1080)와 QHD(2560×1440)를 별도 숨김 Editor 배치 프로세스로 순차 실행했다. 그래픽 작업은 대기 상태였다. 빈 임시 씬에 16A와 같은 단계 수의 기본 캡슐을 추가했다. 직교 카메라 1개, 공용 URP Unlit 재질, ARGB32와 깊이 24비트, MSAA 1, 그림자·충돌·NavMesh·게임 로직 없음. 카메라는 꺼 둔 채 지정된 RenderTexture로만 URP 렌더 요청을 보냈다.

활성 오브젝트와 활성 렌더러를 셌다. 단계마다 예열 직후 렌더 타깃을 한 번 읽어 검정 배경과 캡슐별 흰색 중심 픽셀을 확인했다. 아래 CPU 시간은 예열 요청 12회에 이어 80회의 각 URP 렌더 요청 호출에 걸린 CPU 벽시계 시간이다. 이미지 읽기와 오브젝트 생성은 80개 표본에서 제외했다.

| 활성 / 픽셀 확인 | FHD 평균 / p95 / p99 (ms) | QHD 평균 / p95 / p99 (ms) |
|---:|---:|---:|
| 300 / 300 | 0.906 / 1.145 / 1.432 | 0.910 / 1.250 / 1.931 |
| 500 / 500 | 1.054 / 1.321 / 1.614 | 1.242 / 1.900 / 3.032 |
| 1,000 / 1,000 | 1.593 / 1.887 / 2.449 | 1.769 / 2.287 / 3.820 |
| 2,500 / 2,500 | 3.644 / 6.630 / 15.829 | 4.134 / 6.424 / 23.998 |

두 해상도에서 픽셀 검증을 통과했다. Unity FrameTimingManager가 유효 GPU 시간 표본을 반환하지 않아 GPU 프레임 시간과 FPS는 N/A다. 프로젝트의 Frame Timing Stats 설정은 그대로 유지했다. 해상도 간 p95 차이는 단일 짧은 실행의 결과이며 해상도별 우열 판단에는 사용하지 않는다. 16A의 NavMesh 부하, 전체 게임 프레임, 50분 실경기와는 별도 계측이다.

Null 장치 대조 실행에서도 같은 수의 활성 캡슐과 단계당 Editor 업데이트 80회를 확인했다. 픽셀 확인은 N/A(JSON `verifiedRenderedObjects=-1`), GPU 시간과 FPS도 N/A다. Null의 CPU 값은 렌더 요청 시간이 아닌 Editor 업데이트 간격으로 구분해 기록한다.

### 재현

`Game` 프로젝트에서 숨김·BelowNormal로 Unity Editor를 실행한다. `-quit`은 생략한다. 진단이 마지막 단계 또는 오류에서 종료한다. QHD는 해상도 인수를 `2560x1440`으로 바꾸고 새 실행 이름을 사용한다. Null 대조는 `-force-d3d11` 대신 `-nographics`를 사용한다.

```text
-batchmode -force-d3d11 -noaudio -job-worker-count 2 -projectPath <Game의 절대 경로>
-executeMethod TaskForce.Rts.Editor.OffscreenCrowdValidation.Run
-tfOffscreenResolution 1920x1080 -tfPerformanceBuild <빌드 ID>
-tfPerformanceOutput <절대 로그 경로> -tfPerformanceRun <새 실행 이름> -logFile <절대 로그 파일 경로>
```

실행 폴더의 `stop.request`, Unity 할당 메모리 4 GiB 초과, 단계 12초와 실행 75초를 중단 조건으로 검사한다. Unity가 멈추는 경우 실행 도구가 자체 배치 프로세스만 중단하도록 외부 시간 제한을 함께 사용한다. 로컬 원본은 `Game/Logs/TFCORE16C/{fhd-d3d11,qhd-d3d11,fhd-null}/crowd-*/{summary.json,trace.csv}`. 세 프로세스 모두 종료 코드 0.

## 9. TF-CORE-21A 보급품 화면 표식 투영

Map01의 직교 카메라에서 HUD가 보급품 표식마다 호출하던 Unity 화면 좌표 변환을 그리기 패스당 한 번 읽은 카메라 행렬과 뷰포트로 계산한다. 원근 또는 스테레오 카메라, 화면과 카메라 깊이의 경계에 가까운 지점, 우클릭 적중 판정에는 기존 Unity 변환을 사용한다. 층별 표시와 시야 판정 및 습득 조건은 기존 호출을 그대로 사용한다.

Windows 11 / Unity 6000.3.31f1의 숨김 BelowNormal EditMode에서 시드 3112, 보급품 데이터 2,500개, 960×720 계산 영역으로 측정했다. 경로마다 40회 예열한 뒤, 같은 프로세스에서 실행 순서를 교대로 바꿔 각 600회 측정했다. 양쪽 모두 화면 경계 검사까지 1,514개를 통과했다. 아래 수치는 한 패스의 투영·화면 경계 검사에 걸린 CPU 경과 시간이다.

| 경로 | p95 (ms) | p99 (ms) | 600회 스레드 할당 | Gen0 수집 |
|---|---:|---:|---:|---:|
| Unity 직접 변환 | 0.9319 | 1.8335 | 0 B | 0 |
| 패스별 카메라 상태 재사용 | 0.4588 | 0.8583 | 0 B | 0 |

공유 Mono 힙 사용량은 비교 전체의 시작 609,087,488 B, 종료 615,387,136 B였다. 같은 Editor 프로세스 값이므로 경로별 메모리 차이로 귀속할 수 없다. 표식 데이터는 렌더러 2,500개를 생성하지 않는다. 표식 드로잉과 시야 콜백 비용, 실제 50분 경기 프레임 시간은 이번 측정 범위 밖이다. Null Graphics 실행으로 GPU 시간 및 FPS는 N/A다.

숨김 Unity Editor에서 아래 인수와 별도 결과 파일을 사용한다. EditMode 4개는 카메라 각도 50° 및 90°, 원근 폴백, 화면 가장자리·카메라 뒤·빈 상자·보급품 위치 오프셋 및 2,500개 표식을 확인한다.

```text
-batchmode -nographics -noaudio -job-worker-count 2 -projectPath <Game의 절대 경로>
-runTests -testPlatform EditMode -testFilter SupplyMarkerProjectionTests -tfMeasureSupplyMarkers
-testResults <XML 경로> -logFile <로그 경로>
```

측정 원본은 `Game/Logs/TFCORE21A-EditMode-Final.xml`의 `MeasureSupplyMarkerProjection` 결과와 같은 이름의 `.log`에 있다.

PlayMode의 `ActualRightClickAndEscapeWorkOnlyForActiveMember` 1개를 숨김 배치에서 통과했다. Map01Floors 편성 메뉴를 거쳐 가상 입력으로 활성 대원의 접근·Esc 취소·재시도·습득을 확인했다. 결과는 `Game/Logs/TFCORE21A-PlayMode.xml` 및 같은 이름의 `.log`에 있다. 수동 화면 및 별도 Windows 플레이어 빌드는 이번에 확인하지 않았다.

## 10. TF-CORE-21C 사용자용 Map01 성능 기록

Windows 내부 QA 빌드 `Game/Builds/TFCORE21C/TaskForce.exe`에서만 수동 캡처 플래그를 사용할 수 있다. 일반 실행과 출시용 빌드에서는 성능 기록이 기본 OFF다. QA 실행은 별도 제품 이름과 전용 저장 경로를 사용한다.

### 시작과 종료

1. PowerShell에서 아래 실행 파일을 시작한다. FHD는 `1920`, `1080`을 각각 사용한다. 두 해상도를 비교할 때는 실행을 분리하고 같은 편성·그래픽 설정을 사용한다.
2. 기존 편성 메뉴에서 Map01 생존 경기를 시작하면 기록이 시작된다. 정상 경기 결과가 확정되거나 게임 창을 정상 종료하면 요약을 저장한다. 경기 중 기록만 끝내려면 해당 실행 폴더에 빈 `stop.request` 파일을 만든다. 최대 약 1초 뒤 기록이 종료되며 게임은 계속된다.
3. `%USERPROFILE%\AppData\LocalLow\Task Force\Task Force Game QA 21C\QA-Performance` 아래 가장 최근 실행 폴더를 연다. 공유할 경우 먼저 `summary.json`을 확인하고, 시간대별 개체 수가 필요하면 `trace.csv`를 함께 사용한다. 강제 종료 등으로 요약이 없으면 마지막으로 기록한 CSV까지 남을 수 있다.

```powershell
& 'C:\Users\achie\git\task-force-game\Game\Builds\TFCORE21C\TaskForce.exe' -tfQaPerformance -screen-fullscreen 0 -screen-width 2560 -screen-height 1440
```

- `summary.json`은 실제 경과와 게임 시작·종료 시각, 시작·종료 시점의 표시 설정, 1초 표본에서 본 최대 활성 NPC, 마지막 대원·NPC·풀 수, CPU 메인 스레드 평균·p95·p99, Unity 메모리와 GC를 기록한다. NPC 수는 생성 요청 수와 구분한다. CPU와 GC 값은 해당 표본 수가 0이면 관측되지 않았다.
- `frameTimingSamples`는 Unity가 유효한 CPU 또는 GPU 프레임 시간을 반환한 고유 표본 수다. `gpuTimingSamples`가 있을 때만 GPU 평균 시간이 표시된다. FPS는 렌더링이 있는 일반 플레이어에서 관측된 프레임 수와 해당 프레임의 실제 시간으로 계산한다. 유효한 관측이 없으면 N/A다.
- `endingStatus`는 경기 결과가 확정된 경우(`match_resolved`)와 기록을 먼저 종료한 경우(`capture_stopped_early`)를 구분한다. 결과가 확정된 경우 `matchOutcome`과 `matchFinalWave`를 함께 읽으면 50분 도달 전 탈락과 최종 웨이브 도달을 구분할 수 있다.
- 기록은 로컬에 저장한다. 사용자 화면, 입력 내용, 다른 앱의 데이터는 수집하지 않는다.

### 검증

Windows 숨김·BelowNormal 실행에서 플래그 없는 QA 플레이어는 캡처 폴더를 만들지 않았다. 같은 빌드의 opt-in 제한 검증은 약 3초 동안 활성 NPC 최대 8개를 기록하고 `stop_requested`로 요약과 CSV를 남겼다. Null Graphics에서 읽은 메인 스레드 CPU 표본은 3,207개였다. Unity 프레임 타이밍·GPU·FPS 및 프레임별 GC 할당 표본은 얻지 못했다. `PerformanceTraceTests` EditMode 4개와 `Map01PerformanceTests` PlayMode 1개를 통과했다. 플레이어 및 빌드 로그는 `Game/Logs/TFCORE21C-*.log`에 있다. 실제 화면에서의 FHD/QHD, NPC 2,500개 부하 및 실시간 50분 플레이는 이번 작업에서 재측정하지 않았다.
