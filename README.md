# Task Force Game (가칭)

Steam / Windows PC용 오프라인 싱글 플레이 3D 쿼터뷰 분대 RTS + 전술 생존 RPG. 1인 개발과 Codex를 활용한다.

## 현재 상태

2026-12-21 기준 Phase 0의 저장소 초기화 및 사전 기술 설계를 진행 중이다. 공식 기획서 및 개발 규칙을 동기화했다. Unity Hub와 Editor의 설치를 확인하지 못했으므로 실제 URP 프로젝트 생성, 패키지 확정, 컴파일, 실행, Windows 빌드, 게임 기능 구현 및 성능 테스트가 남아 있다.

- GitHub 프로젝트 — [alsruddns/task-force-game](https://github.com/alsruddns/task-force-game)
- 공식 기획실 — [Task Force 개발 기획실](https://task-force-dev-compass.smokyfable9.chatgpt.site)
- 로컬 저장소 — `C:\Users\achie\git\task-force-game`
- 최초 작업 브랜치 — `feature/project-bootstrap`

## 개발 문서

| 문서 | 역할 |
| --- | --- |
| [AGENTS.md](AGENTS.md) | 공식 Codex 개발 규칙 스냅샷 |
| [GAME_DESIGN.md](Docs/GAME_DESIGN.md) | 공식 GDD 스냅샷 |
| [ARCHITECTURE.md](Docs/ARCHITECTURE.md) | 엔진 검토, 데이터 계약, 시스템 경계 |
| [DEVELOPMENT_ROADMAP.md](Docs/DEVELOPMENT_ROADMAP.md) | 단계별 작업 및 완료 기준 |
| [PERFORMANCE.md](Docs/PERFORMANCE.md) | 목표, 측정 조건 및 결과 |
| [ASSET_LICENSES.md](Docs/ASSET_LICENSES.md) | 에셋 출처 및 라이선스 기록 |

## 공식 문서 동기화

기획실에서 최신 Markdown 본문을 조회해 그대로 저장했다. 아래 정보는 문서 본문과 함께 관리하며, 기획실의 문서가 원본이다.

| 저장소 경로 | 기획실 문서 버전 | 원본 최종 수정(UTC) | 동기화 조회일(KST) |
| --- | --- | --- | --- |
| `Docs/GAME_DESIGN.md` | 2 (초안 v0.2) | 2026-12-21 02:27:08.945 | 2026-12-21 |
| `AGENTS.md` | 1 | 2026-12-21 02:00:00.000 | 2026-12-21 |

GDD 버전 2 변경 사유는 인체실험 유출 사고, 감염체·변종 괴물 및 Task Force 조사 임무의 기본 세계관 추가이다. AGENTS.md 버전 1은 초기 개발 규칙 등록이다.

각 개발 작업을 시작하기 전에 기획실 연결 도구로 최신 버전과 변경 사유를 조회한다. 로컬 변경 사항을 먼저 확인하고 스냅샷 차이를 검토한다. 충돌하거나 기획 결정이 필요한 변경은 사용자와 협의하며, 원본 문서는 승인된 변경을 기획실에 반영한 뒤 다시 동기화한다. 위 표는 동기화할 때 함께 갱신한다.

## 개발 환경 확인

| 항목 | 확인 결과 |
| --- | --- |
| OS | Windows 11 Pro 64-bit (10.0.26300) |
| CPU | AMD Ryzen 5 5600, 논리 프로세서 12개 |
| GPU | Radeon RX 570 Series (보고된 VRAM 약 4 GB) |
| RAM | 약 32 GB |
| 디스크 | C: 약 137 GiB 여유 (확인 시점) |
| Git / GitHub CLI | Git 2.41.0, gh CLI 사용 가능 |
| 코드 에디터 | VS Code 1.148.0 확인 |
| Unity Hub / Editor | 표준 설치 경로, 등록 프로그램, PATH 및 Hub 설정 경로에서 확인되지 않음 |
| .NET SDK | PATH에서 확인되지 않음, Unity 프로젝트 자체는 Unity Editor로 컴파일 예정 |

## Unity 설치 및 프로젝트 생성 절차

1. [Unity Hub 공식 다운로드](https://docs.unity.com/en-us/hub)에서 Windows용 Hub를 설치한다.
2. Unity 계정에 로그인하고 자격을 충족하는 경우 무료 Unity Personal 라이선스를 활성화한다. [Unity Personal](https://unity.com/products/unity-personal)
3. Hub의 Installs에서 Unity 6.7 LTS를 선택한다. 2026-12-21 기준 확인된 패치 후보는 6000.7.1f1이다. 실제 설치 가능한 안정 패치와 라이선스를 확인한 뒤 버전을 고정한다. [릴리스 노트](https://unity.com/releases/editor/whats-new/6000.7.1f1)
4. Windows x86-64 빌드 지원을 확인한다. IL2CPP를 사용하게 되면 해당 모듈과 호환 C++ 빌드 도구를 추가한다. 초기 C# 작업에는 기존 VS Code 또는 Visual Studio를 사용한다.
5. Hub에서 New project → Universal 3D(URP) 템플릿을 선택하고 Project name을 `Game`, Location을 `C:\Users\achie\git\task-force-game`로 지정한다. 결과 프로젝트 경로는 `Game/`이다. 이 단계는 Codex가 설치 확인 후 진행할 수 있다.
6. 첫 에셋 임포트, 컴파일, URP 씬 렌더링, Play Mode 및 Windows Standalone 빌드를 점검한다. 에셋 직렬화 Force Text 및 .meta 파일 추적을 확인한다. Git에서 변경 사항을 검토하고 `Game/ProjectSettings/ProjectVersion.txt`, `Game/Packages/manifest.json`, `Game/Packages/packages-lock.json`과 추적 가능한 에셋 및 .meta 파일을 커밋한다.

Unity 관련 버전과 패키지는 실제 프로젝트 생성 이후 확정 기록한다. 엔진의 최종 채택은 사용자 결정과 단계별 성능 검증 결과를 바탕으로 한다.

## Git 작업

작업 전 `git status --short --branch`와 최신 원격 상태를 확인한다. 작은 범위로 브랜치를 만들어 리뷰 후 병합한다. main에 대한 강제 푸시와 승인 없는 병합을 금지한다. Unity 에셋과 .meta 파일은 함께 관리하고, ProjectSettings 및 Package Manager 파일을 추적한다. 캐시, 테스트 산출물, 빌드 출력, 개인 설정 및 인증정보는 제외한다.

GitHub 저장소는 공개 상태이다. 에셋을 추가할 때는 공개 저장소 재배포 권한까지 검토하고 [라이선스 기록](Docs/ASSET_LICENSES.md)을 갱신한다.
