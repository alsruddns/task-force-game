# Task Force Game (가칭)

Steam / Windows PC용 오프라인 싱글 플레이 3D 쿼터뷰 분대 RTS + 전술 생존 RPG. 1인 개발과 Codex를 활용한다.

## 현재 상태

2026-12-21 기준 Phase 0 및 Phase 1 RTS 기본 프로토타입 완료. Unity 6.3 LTS에서 카메라, 개별·다중 선택, Shift 선택 변경, 우클릭 동시 이동과 NavMesh 장애물 회피를 구현했다. Edit Mode 5개, Play Mode 5개 및 Windows x64 빌드/시작 검증을 통과했다.

- GitHub 프로젝트 — [alsruddns/task-force-game](https://github.com/alsruddns/task-force-game)
- 공식 기획실 — [Task Force 개발 기획실](https://task-force-dev-compass.smokyfable9.chatgpt.site)
- 로컬 저장소 — `C:\Users\achie\git\task-force-game`
- Unity 프로젝트 — `Game/`
- 최초 작업 브랜치 — `feature/project-bootstrap`
- 실행 씬 — `Assets/TaskForce/Scenes/Phase1Rts.unity`
- Phase 1 브랜치 — `codex/phase-1-rts-prototype`

## 개발 문서

| 문서 | 역할 |
| --- | --- |
| [AGENTS.md](AGENTS.md) | 공식 Codex 개발 규칙 스냅샷 |
| [GAME_DESIGN.md](Docs/GAME_DESIGN.md) | 공식 GDD 스냅샷 |
| [ARCHITECTURE.md](Docs/ARCHITECTURE.md) | 엔진 검토, 데이터 계약, 시스템 경계 |
| [DEVELOPMENT_ROADMAP.md](Docs/DEVELOPMENT_ROADMAP.md) | 단계별 작업 및 완료 기준 |
| [PERFORMANCE.md](Docs/PERFORMANCE.md) | 목표, 측정 조건 및 결과 |
| [PHASE_1_RTS.md](Docs/PHASE_1_RTS.md) | 조작, 설정, 테스트 실행 및 검증 결과 |
| [ASSET_LICENSES.md](Docs/ASSET_LICENSES.md) | 에셋 출처 및 라이선스 기록 |

## 공식 문서 동기화

기획실에서 최신 Markdown 본문을 조회해 그대로 저장했다. 아래 정보는 문서 본문과 함께 관리하며, 기획실의 문서가 원본이다.

| 저장소 경로 | 기획실 문서 버전 | 원본 최종 수정(UTC) | 동기화 조회일(KST) |
| --- | --- | --- | --- |
| `Docs/GAME_DESIGN.md` | 3 (초안 v0.3) | 2026-12-21 04:02:36.018 | 2026-12-21 |
| `AGENTS.md` | 2 | 2026-12-21 04:02:40.756 | 2026-12-21 |

GDD 버전 3은 Unity 6.3 LTS 기준 확정과 Phase 0·1 진행 범위를 기록한다. AGENTS.md 버전 2는 정상 검증된 엔진·패키지 버전 유지 규칙을 반영한다.

각 개발 작업을 시작하기 전에 기획실 연결 도구로 최신 버전과 변경 사유를 조회한다. 로컬 변경 사항을 먼저 확인하고 스냅샷 차이를 검토한다. 충돌하거나 기획 결정이 필요한 변경은 사용자와 협의하며, 원본 문서는 승인된 변경을 기획실에 반영한 뒤 다시 동기화한다. 위 표는 동기화할 때 함께 갱신한다.

## 개발 환경

| 항목 | 확인 결과 |
| --- | --- |
| OS | Windows 11 Pro 64-bit (10.0.26300) |
| CPU | AMD Ryzen 5 5600, 논리 프로세서 12개 |
| GPU | Radeon RX 570 Series (플레이어 로그상 VRAM 4074 MB) |
| RAM | 약 32 GB |
| Git / GitHub CLI | Git 2.41.0, gh CLI 사용 가능 |
| 코드 에디터 | VS Code 1.148.0 확인 |
| Unity Hub / License | Hub 설치, Personal 라이선스 활성화 확인 |
| Unity Editor | 6000.3.31f1 (52445af23368), Windows x86_64 |
| Unity 템플릿 | Universal 3D, 실제 번들 템플릿 17.0.14 |
| URP | 17.3.0 |
| Input System | 1.20.2 |
| AI Navigation | 2.0.17 |
| Test Framework | 1.6.0 |

Unity 6.7 LTS 6000.7.1f1에서 URP 17.7.0의 소스 메타데이터 누락으로 최초 컴파일이 실패했다. Unity 6.3 LTS 6000.3.31f1에서 새 프로젝트를 생성해 정상 임포트와 빌드를 검증했으며, 이 버전을 초기 개발 기준으로 고정한다. [Unity 6000.3.31f1 릴리스](https://unity.com/releases/editor/whats-new/6000.3.31f1)

## 프로젝트 열기

1. [Unity Hub](https://docs.unity.com/en-us/hub) 및 Unity 6000.3.31f1 Editor를 설치하고, 자격을 충족하는 경우 Unity Personal 라이선스를 활성화한다.
2. 기존 Git 저장소를 clone 또는 pull한다.
3. Unity Hub의 Projects → Add → Add project from disk에서 `C:\Users\achie\git\task-force-game\Game`을 선택한다.
4. 처음 열 때 패키지 다운로드 및 에셋 임포트가 필요하다. `Phase1Rts` 씬을 열고 Play 버튼으로 실행한다.
5. Unity Test Runner에서 Edit Mode 및 Play Mode 테스트를 실행한다. Windows x64 빌드는 Build Profiles에서 Standalone Windows 대상으로 생성한다.

프로젝트 버전과 의존성은 `Game/ProjectSettings/ProjectVersion.txt`, `Game/Packages/manifest.json`, `Game/Packages/packages-lock.json`에서 확인한다. Unity Cloud 연결 및 분석·광고·구매 초기화를 사용하지 않고, 초기 템플릿의 멀티플레이 관련 패키지를 제거했다. Unity 및 패키지 버전은 사용자 승인 없이 변경하지 않는다.

## Phase 0 검증 결과

| 항목 | 결과 |
| --- | --- |
| Editor 임포트 및 C# 컴파일 | 성공 |
| Edit Mode | 2개 통과 |
| Play Mode | 1개 통과 |
| Windows Standalone x64 (Mono) | 빌드 성공 |
| Windows 플레이어 실행 | Direct3D 11, Radeon RX 570에서 15초 이상 동작 확인 |
| FPS 및 대규모 적 성능 시험 | 예정 |

로컬 실행 파일은 `Game/Builds/Windows/TaskForceGame.exe`에 생성된다. 같은 폴더의 UnityPlayer.dll, 데이터 폴더 등이 실행에 필요하며, 빌드 산출물·테스트 XML·로그는 Git에서 제외한다.

## Phase 1 조작 및 검증

- WASD 또는 방향키 카메라 이동, 마우스 휠 줌
- 좌클릭 및 드래그 선택, Shift로 선택 추가 및 해제, 우클릭 이동
- 테스트용 군인 4개, 평면과 장애물, NavMesh 우회 및 개별 목적지 배정
- Edit Mode 5개·Play Mode 5개 통과, Windows x64 빌드 및 18초 실행 확인

최신 Phase 1 실행 파일은 `Game/Builds/Phase1Windows/TaskForceGame.exe`에 생성했다. 세부 조작, 구성 데이터 및 검증 범위는 [Phase 1 테스트 문서](Docs/PHASE_1_RTS.md)를 참고한다.

## Git 작업

작업 전 `git status --short --branch`와 최신 원격 상태를 확인한다. 작은 범위로 브랜치를 만들어 리뷰 후 병합한다. main에 대한 강제 푸시와 승인 없는 병합을 금지한다. Unity 에셋과 .meta 파일은 함께 관리하고 Force Text 및 Visible Meta Files 설정을 유지한다. ProjectSettings 및 Package Manager 파일을 추적한다. 캐시, 테스트 산출물, 빌드 출력, 개인 설정 및 인증정보는 제외한다.

GitHub 저장소는 공개 상태이다. 에셋 추가 시 공개 저장소 재배포 권한까지 검토하고 [라이선스 기록](Docs/ASSET_LICENSES.md)을 갱신한다.
