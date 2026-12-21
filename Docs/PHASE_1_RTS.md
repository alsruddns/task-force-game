# Phase 1 — RTS 기본 프로토타입

- 작성일: 2026-12-21
- 기획실 원본: GAME_DESIGN.md v0.3 (문서 버전 3), AGENTS.md 버전 2
- Unity 6000.3.31f1, URP 17.3.0, Input System 1.20.2, AI Navigation 2.0.17
- 프로젝트 진입 씬: `Game/Assets/TaskForce/Scenes/Phase1Rts.unity`

## 실행 및 조작

Unity Hub에서 `Game/`을 열어 Phase1Rts 씬의 Play 버튼을 누른다. Windows 빌드의 첫 번째 씬도 Phase1Rts이다. 기존 Bootstrap 씬은 보존한다.

| 조작 | 기능 |
| --- | --- |
| W/A/S/D 및 방향키 | 카메라 기준 평면 이동 |
| 마우스 휠 위/아래 | 확대/축소 |
| 좌클릭 | 유닛 한 명 선택, 빈 공간 클릭 시 선택 해제 |
| 좌클릭 드래그 | 화면 사각형 안의 유닛 중심점을 기준으로 다중 선택 |
| Shift + 클릭 | 기존 선택을 유지하면서 대상 추가 또는 해제 |
| Shift + 드래그 | 사각형에 포함된 유닛들의 선택 상태 전환 |
| Shift + 빈 공간 클릭 | 현재 선택 유지 |
| 우클릭 | 선택된 유닛에게 이동 명령 |
| RESET CAMERA 버튼 | 초기 카메라 위치와 확대/축소 복원 |

HUD 위에서 좌클릭·우클릭을 하면 월드 선택/명령이 발생하지 않는다. HUD에서 시작하거나 HUD 위에서 끝나는 선택 드래그는 취소한다. 카메라 휠 조작도 HUD 위에서는 무시한다. HUD의 텍스트는 기본 글꼴의 프로토타입용 영문 표기이며, 출시용 UI 디자인·언어는 추후 기획한다.

## 구현 구성

- 테스트 맵은 64 x 52m 평면, 중앙 바리케이드와 임시 건물 3개, 임시 군인 4개로 구성했다. 기본 도형과 URP 재질만 사용했다.
- `RtsPrototypeSettings` ScriptableObject의 `Phase1Settings.asset`에서 카메라 각도, 초기 초점, 이동 속도와 범위, 줌 범위, 드래그 임계값, 이동 속도와 가속도, 에이전트 크기 및 목적지 간격을 조정할 수 있다. 모든 수치는 현재 테스트용이다.
- `RtsControls.inputactions`에서 RTS 입력 매핑을 조정한다. 기존 UI 입력 설정은 Unity의 EventSystem이 독립적으로 사용한다.
- `PrototypeSoldier.prefab`은 유닛 루트, NavMeshAgent, 캡슐 충돌체와 VisualModel, Selection Anchor, Selection Ring을 분리한다. 각 씬 인스턴스에 안정적인 유닛 ID를 지정한다.
- `UnitSelection`은 유닛 등록과 선택 집합을 관리하고, `RtsInputController`는 화면 좌표와 레이캐스트로 입력을 전달한다. 선택 표시 및 HUD는 선택 상태를 표시한다.
- `UnitCommand`는 개별 목적지의 NavMesh 유효성과 경로 완전성, 목적지 간 최소 간격을 검증한 뒤 `UnitNavigation`에 경로를 전달한다. 전체 경로 계획에 실패하면 이전 명령을 보존한다. 실제 경로 적용 중 실패하면 부분 적용 결과를 HUD에 표시한다.
- `NavMeshSurface`는 지형과 장애물 레이어를 대상으로 베이크된 `Phase1NavMesh.asset`을 사용한다. 유닛끼리 회피는 NavMeshAgent의 obstacle avoidance가 담당한다. 유닛 프리팹의 NavMeshAgent는 비활성 상태에서 시작하고, 유닛의 Start에서 베이크된 NavMesh가 준비된 위치를 확인한 뒤 활성화한다.
- 지형, 장애물 또는 스폰 위치/에이전트 크기를 변경하면 Map의 NavMeshSurface를 다시 Bake하여 씬과 NavMeshData를 저장한다. 에디터 메뉴 `Task Force/Create Phase 1 RTS Scene`는 최초 자산을 생성하는 도구이며 이미 존재하는 씬을 덮어쓰지 않는다.

## 테스트 실행 및 결과

Unity Test Runner 또는 Unity CLI를 이용한다. 로컬 CLI 실행 예시는 Git 저장소 루트 기준이다.

```powershell
$unity = "$env:LOCALAPPDATA\Unity\bin\unity.exe"
$project = (Resolve-Path ./Game).Path
New-Item -ItemType Directory -Path (Join-Path $project "TestResults") -Force | Out-Null
& $unity test $project --mode EditMode --output (Join-Path $project "TestResults/Phase1-EditMode.xml")
& $unity test $project --mode PlayMode --output (Join-Path $project "TestResults/Phase1-PlayMode.xml")
& $unity build $project --target StandaloneWindows64 --output-path (Join-Path $project "Builds/Phase1Windows/TaskForceGame.exe")
```

| 검증 | 테스트 및 결과 |
| --- | --- |
| Edit Mode | 5개 통과, 실패 0 (NavMeshAgent 지연 활성화 회귀 검사 포함) |
| Play Mode | 5개 통과, 실패 0 |
| 선택 | 실제 Input System 키보드·마우스 상태 이벤트로 클릭, Shift 추가/해제, 역방향 드래그, 빈 공간 선택 해제 및 HUD 클릭 보존 확인 |
| 카메라 | 실제 키 입력·휠 이벤트로 이동/줌 확인, 범위 초과 입력 시 클램프 검사 |
| 길찾기 | 실제 우클릭 명령으로 4개 유닛 경로 배정, 중앙 바리케이드 우회, 서로 다른 목표 지점 및 실제 도착 검증 |
| 명령 실패 | 장애물 클릭·맵 밖 좌표 명령 거부, 기존 목적지 유지 검사 |
| 유닛 생명주기 | 비활성 유닛의 선택 제거 확인 |
| Windows x64 | 게임 빌드 성공, Radeon RX 570 / Direct3D 11 플레이어 시작 및 18초 실행 확인 |
| 플레이어 오류 | 수정 후 시작 로그에서 NavMesh 활성화 오류, 런타임 예외 및 치명 오류 미발견 |

실제 결과 파일은 `Game/TestResults/Phase1-EditMode-final.xml`, `Game/TestResults/Phase1-PlayMode-final.xml`이고 Windows 빌드/실행 로그는 `Game/Logs/phase1-windows-build-final.log`, `Game/Logs/phase1-windows-player-final.log`에 있다. 캐시·빌드·로그·테스트 XML은 Git에서 제외한다.

### 확인된 문제와 처리

- 최초 씬 생성 시 에디터 자산 참조 순서 오류를 수정하고 씬·프리팹·NavMeshData를 재생성했다.
- 초기 Play Mode 테스트에서 백그라운드 입력 이벤트가 에디터에 라우팅되던 문제와 씬 제거 시 Drag Selection UI 참조 오류를 수정했다. 테스트에서만 입력 동작 설정을 조정하고 종료 시 원래 환경을 복원한다.
- 최초 Windows 빌드에서 네이티브 NavMeshAgent가 NavMesh 데이터 등록보다 앞서 활성화되며 오류가 발생했다. 프리팹을 비활성 에이전트로 변경하고, Start에서 유효 위치 확인 후 활성화하도록 수정했다. 이후 테스트와 Windows 빌드를 재실행하여 시작 오류가 재발하지 않음을 확인했다.
- Windows 직접 화면 캡처/수동 마우스 조작은 데스크톱 액세스 거부로 검증하지 못했다. 선택·조작·경로 동작은 Play Mode의 실제 Input System 테스트로 확인했다. Windows 빌드에서는 실행 및 오류 로그를 확인했다.
- FPS, 대규모 적 성능, 다양한 해상도 및 최종 아트는 미측정/미검증이며 전투, 몬스터 AI, 웨이브, 인벤토리, 성장 시스템은 Phase 1 이후 구현한다.
