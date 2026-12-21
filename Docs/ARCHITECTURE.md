# 기술 아키텍처

- 작성일: 2026-12-21
- 기준 문서: GDD 버전 3 (v0.3), AGENTS.md 버전 2
- 상태: Phase 0 및 Phase 1 RTS 프로토타입 구현, Play Mode 테스트와 Windows 빌드 검증 완료.

## 1. 엔진과 기술 후보

| 기술 | 채택 검토 이유 및 계획 |
| --- | --- |
| Unity 6 LTS + C# | PC 3D, 에디터 기반 씬·프리팹, 테스트 환경과 콘텐츠 제작에 적합한 후보 |
| URP | 기획된 세미 리얼리스틱 쿼터뷰에 필요한 조명·재질과 품질 단계 조정으로 중급 GPU에서도 검증하기에 적합 |
| Input System | 카메라와 유닛 명령의 입력 액션을 분리하고 키 설정 변경을 지원 |
| AI Navigation | 초기에 NavMesh 기반 길찾기와 장애물 회피 구현에 활용. 대량 에이전트 비용 계측 후 보완 |
| Unity Test Framework | 핵심 규칙 Edit Mode 테스트와 실제 씬 흐름 Play Mode 테스트 |
| ScriptableObject | 에디터에서 게임 정의 데이터를 작성하고 Unity 에셋 참조와 연결 |
| Unity Profiler | CPU, GPU, GC와 활성 개체 관련 병목 계측 |

2026-12-21 Unity 6.7 LTS 6000.7.1f1로 첫 Universal 3D 프로젝트를 생성했으나 번들 URP 17.7.0의 누락된 .meta 파일 때문에 CS0246 컴파일 오류가 발생했다. Unity 6.3 LTS 6000.3.31f1로 새 프로젝트를 생성하여 컴파일, Edit/Play Mode 테스트, Windows x64 빌드 및 플레이어 시작을 검증했다. GDD v0.3 기준 개발 버전은 6000.3.31f1로 고정하며 엔진 및 패키지 업그레이드는 사용자 승인과 별도 호환성 검증이 필요하다. [6000.3.31f1 릴리스](https://unity.com/releases/editor/whats-new/6000.3.31f1)

현재 패키지는 URP 17.3.0, Input System 1.20.2, AI Navigation 2.0.17, Test Framework 1.6.0이며, 의존성 잠금은 Game/Packages/packages-lock.json에 기록한다. 초기 Windows 빌드는 Mono 스크립팅 백엔드를 사용한다. 프로젝트는 Unity Cloud에 연결하지 않고 템플릿의 멀티플레이·Collaboration·Analytics·Visual Scripting 의존성을 제거했다.

초기 구현은 GameObject와 C# 컴포넌트 방식으로 시작하고 50/100/300/500 활성 적 시험에서 병목을 측정한 뒤 Jobs, Burst, ECS/DOTS의 비용 대비 효과를 검토한다. Unity 공식 패키지만으로 최소 구성을 우선 검증한다. [URP](https://docs.unity.com/en-us/engine/6000.3/manual/render-pipelines/universal-render-pipeline/urp-introduction), [AI Navigation](https://docs.unity.com/en-us/engine/6000.3/manual/packages-list/packages-all/pack-safe/com-unity-ai-navigation), [Input System](https://docs.unity.com/en-us/engine/6000.3/manual/packages-list/packages-all/pack-core/com-unity-inputsystem)

## 2. 저장소 구조

저장소 루트는 기획 및 개발 문서를 관리한다. Unity Hub의 Universal 3D 템플릿으로 `Game/` 프로젝트를 생성했다. 템플릿의 기본 씬을 `Assets/TaskForce/Scenes/Bootstrap.unity`로 구성하고 원본 GUID를 유지했다. Phase 1에서 Phase1Rts 씬과 Scripts, Data, Prefabs, Art 및 Editor 폴더를 추가했다. UI는 현재 씬에 배치했다.

    task-force-game/
    ├── AGENTS.md
    ├── README.md
    ├── .gitignore
    ├── .gitattributes
    ├── Docs/
    │   ├── GAME_DESIGN.md
    │   ├── ARCHITECTURE.md
    │   ├── DEVELOPMENT_ROADMAP.md
    │   ├── PERFORMANCE.md
    │   └── ASSET_LICENSES.md
    └── Game/                         (생성 완료)
        ├── Assets/
        │   ├── Settings/             (템플릿 렌더링 설정)
        │   └── TaskForce/
        │       ├── Scenes/           (Bootstrap, Phase1Rts)
        │       ├── Scripts/          (TaskForce.Rts)
        │       │   ├── Data/
        │       │   ├── Gameplay/
        │       │   └── Presentation/
        │       ├── Data/             (Phase1Settings, NavMesh, Input Actions)
        │       ├── Prefabs/          (PrototypeSoldier)
        │       ├── Art/              (Prototype 재질)
        │       ├── Editor/           (Phase1SceneAuthoring)
        │       └── Tests/
        │           ├── EditMode/
        │           └── PlayMode/
        ├── Packages/
        └── ProjectSettings/

실제 스크립트, 설정 자산, 씬이 필요한 시점에 하위 폴더를 추가한다. Unity 파일 및 폴더의 .meta는 생성된 GUID를 보존해 함께 추적한다.

## 3. 책임 분리

- Domain — Unity 씬이나 입력 의존성이 없는 순수 C# 규칙과 런타임 상태. 가능하면 UnityEngine 참조가 없는 어셈블리 정의를 사용해 규칙 단위 테스트를 수행한다.
- Gameplay — Unity 씬에서 도메인을 조율하는 명령 처리, 물리, NavMesh, 고정/분산 Tick, 스폰 및 세션 수명주기. ScriptableObject 정의를 읽고 검사한 뒤 도메인에 전달한다.
- Presentation — 카메라, 입력 변환, UI, 선택 표시, 모델, 애니메이션, VFX, 사운드. 게임플레이에 명령/의도를 보내고 결과 상태를 표시한다.
- Editor와 Tests — 정의 데이터 검증 도구와 Edit/Play Mode 테스트. 런타임 빌드와 분리한다.

현재 Bootstrap 씬을 보존하고 Phase1Rts 씬을 Build Settings의 첫 번째 활성 씬으로 지정했다. Phase1Rts에는 평면 지형, 임시 장애물과 군인 4명, 카메라와 입력 및 HUD가 배치되어 있다. 필요한 서비스는 씬의 초기화 구성 요소와 Inspector 참조로 조립한다. 물리·NavMesh 등 Unity 기반 상태는 Unity 메인 스레드에서 접근하며, 도메인 규칙을 UI나 애니메이터 상태에 의존시키지 않는다.

## 4. 모듈 및 개발 순서

| 모듈 | 담당 범위 |
| --- | --- |
| Camera / Input | 쿼터뷰, 이동·줌, 입력 액션과 사용자 설정 |
| UnitSelection | 선택 가능 유닛의 ID 집합, 개별·드래그 선택 및 유효성 |
| UnitCommand | 이동·공격 명령, 선택 대상 스냅샷과 명령 수행 |
| Navigation | NavMesh, 이동 목표 및 분배, 장애물, 경로 실패 상태 |
| Combat / Stats | 공격, 피격, 사망, 스탯과 수정치 계산 |
| Squad / Leadership | 팀명, 편성 한도, 선택된 팀장, 병과별 효과 |
| Skills / Progression / Traits | 스킬, XP, 레벨, 포인트, 특성 해금과 런별 장착 |
| Inventory / Loot | 개별 대원 장비, 탄약, 물자, 드롭 및 획득 |
| Factions / AI | 세력 관계, 대상 선택, AI 상태 및 Tick 스케줄 |
| Wave / GameModes / Maps | 웨이브와 스폰 영역, 모드별 승패 및 보급, 맵 호환 |
| SaveSystem | 로컬 프로필, 결과, 특성 해금 및 게임 저장 데이터 |

Phase 1의 실제 데이터 흐름

    Input Action → UnitSelection / Camera
    화면 좌표와 Raycast → 선택 대상 ID 또는 지면 목표
    UnitCommand → 유효성 검사 및 목적지 계산 → Navigation
    유닛 이동 상태 / 선택 집합 → Presentation

클릭과 드래그는 화면 좌표로 판정하고 지면 목표는 물리 Raycast로 구한다. 카메라 조작, 지면 명령, 선택 가능 레이어 및 장애물을 구분한다. 유닛 여러 개의 이동 목표는 개별 유효 지점으로 분배하며 경로가 없으면 해당 상태를 명시적으로 전달한다. 사망/비활성 유닛은 선택과 명령 대상에서 제거한다. UI가 입력을 소비하는 경우 월드 명령으로 전달되지 않도록 검사한다. 카메라는 RTS Input Action을 카메라 기준 XZ 이동으로 변환하고, Orthographic Size로 줌을 조정한다. 클릭은 Ground/Obstacle/Unit 레이캐스트의 첫 충돌로 판정하고, 드래그는 활성 유닛의 화면 좌표를 사각형과 비교한다. Shift는 클릭·드래그 결과의 선택 상태를 전환한다.

Phase 1은 TaskForce.Rts 어셈블리 내 Gameplay(유닛·선택·명령·경로)와 Presentation(카메라·입력·HUD·선택 표현)으로 구성한다. NavMeshSurface의 저장된 데이터가 활성화된 뒤 UnitNavigation이 에이전트를 활성화한다. 명령은 가능한 목적지와 완전한 경로를 모두 계획한 뒤 적용한다. 실패한 계획은 기존 경로를 유지한다. 선택과 내비게이션 상태는 루트 컴포넌트에 있으며, 시각 모델은 VisualModel 자식으로 교체할 수 있다. 자세한 검증은 [PHASE_1_RTS.md](PHASE_1_RTS.md)에 기록한다.

## 5. 데이터 기반 설정 계약

Phase 1은 Phase1Settings.asset(ScriptableObject)과 RtsControls.inputactions에 카메라, 선택 임계값, 이동·목표 분배 및 키 매핑을 정의했다. 게임 설정 정의 자산은 ScriptableObject로 작성하고 게임 시작 전 필요한 데이터를 검증하여 런타임 상태와 분리한다. 정의 ID는 이름 및 파일 경로와 독립적인 영구 문자열이다. 저장 중에는 런타임 인스턴스 ID를 정의 ID와 함께 사용한다. Unity 참조 GUID는 에셋 연결에 사용한다.

| 정의 데이터 | 주요 필드 예시 (수치 미확정) |
| --- | --- |
| ClassDefinition | ID, 기본 Stats 정의, 스킬/장비 참조, 병과별 인원 한도, 리더십 효과 |
| Stats / SkillDefinition | 스탯 종류 및 초기값, 스킬 비용·단계, 쿨타임, 효과와 대상 |
| ProgressionDefinition | 레벨별 요구 XP, SP/AP 지급, 레벨 제한 |
| Item / WeaponDefinition | ID, 유형, 탄약 참조, 장비 슬롯, 공격 및 장착 효과, 시각 자산 |
| DropTable / SupplyDefinition | 아이템 ID, 가중치, 획득량, 보급 정책 |
| FactionDefinition | ID 및 세력 관계(플레이어·감염체·PMC 등) |
| MonsterDefinition | ID, 스탯, AI 설정, 스폰·시각 참조 |
| TraitDefinition | ID, 별도 해금 조건, 적용 대상과 효과, 장착 규칙 참조 |
| WaveDefinition | 적 구성, 출현 시기/영역 정책, 난이도 및 보급 참조 |
| MapDefinition | ID, 씬 참조, maxSquadSize, 지원 모드, 시작/스폰/파밍/구조선/방어 지점 |
| GameModeDefinition | ID, 웨이브 참조, 승패·보급·출현 정책 |
| Input / Camera / Navigation | 입력 바인딩, 카메라 이동·줌 범위, 목표 간격 및 탐색 조정값 |

데이터 검증은 ID 중복·공백, 필수 참조 누락, 범위 오류, 유효하지 않은 맵/모드 조합 및 정책의 누락을 포함한다. 에디터 검증과 세션 시작 시 검증을 함께 사용한다. 엔진에서 지원하지 않는 동작 유형 또는 미정 값은 명시적으로 보고한다. 작성 가능한 속성이나 동작 유형은 필요한 기능을 구현할 때 추가한다.

플레이 중 상태는 각 대원이 독립적으로 보유하며 정의 데이터를 수정하지 않는다. Squad 상태에는 팀명, 선택 대원 ID 집합, 팀장 ID를 포함하고 실제 도메인에서 전체 최대 인원·병과별 한도·팀장 포함 여부를 함께 검증한다. 스탯의 기본값, 장비·스킬·리더십·특성 수정치를 개별 출처와 대상별로 관리한다. 합연산·곱연산·상한 및 상태 갱신 순서는 해당 GDD 결정 뒤 명시하여 테스트한다.

해금 조건과 효과는 별도 정의로 설계한다. 특성 해금은 클리어 결과를 평가하며 기존 해금 ID 집합에 중복 없이 반영한다. 현재 런에 장착된 특성은 런 설정 데이터로 저장한다. 맵과 모드는 분리하고 세력 관계는 관계표에서 결정한다. 유효한 랜덤 위치를 선택하기 위한 검증은 맵 데이터와 내비게이션을 함께 사용한다.

## 6. 로컬 저장과 에셋 교체

로컬 저장 설계는 설정, 영구 프로필(해금·결과), 게임 세션(런 상태)을 구분한다. 저장 DTO는 schemaVersion, 안정적 정의 ID, 런타임 개체 ID 및 필요한 상태를 담고 Unity GameObject 참조를 직렬화하지 않는다. 저장 경로는 Unity persistentDataPath를 사용하며 임시 파일에 기록·검증 후 원본을 교체하고 직전 정상본을 복구용으로 유지하는 방식을 검토한다. 지원하는 버전별 마이그레이션과 손상, 미지원 버전, 참조 ID 누락 처리를 테스트한다. 자동·수동·중간 저장의 구체 정책은 아직 미정이다.

유닛 프리팹의 루트는 게임플레이 ID/상태 연결과 이동·판정을 담당하고 시각 자식은 VisualModel, Animator, WeaponVisual, VFX 및 Audio 참조를 가진다. UI 아이콘은 정의 데이터와 연결한다. 축 규격은 Unity 좌표계 Y-up, 전방 +Z, 단위 1m를 기준으로 검토한다. 장착 소켓과 피격·충돌 범위는 별도 설정하고 모델 교체 시 이동, 피격 및 애니메이션 정합성을 검증한다.

## 7. 검증과 결정 사항

- Edit Mode: 인원 제한, 팀장 여부, 정의 검증, 명령 대상, 수정치 계산, XP/SP/AP 지급, 특성 해금/장착, 세력 관계, 모드 조건 및 저장 마이그레이션. 모듈 구현 단계에 정상·경계·실패 사례를 추가한다.
- Play Mode: 카메라, 클릭/드래그 선택, 이동 및 장애물, 공격/사망, 파밍, 스폰/웨이브, 탈출·모드 종료를 실제 씬에서 검증한다.
- Windows Standalone: Phase 0에서 초기 컴파일, 패키지 잠금, Windows x64 빌드 및 플레이어 시작을 검증했다. 이후 게임 조작·저장·성능 기능을 구현할 때 검증 범위를 넓힌다.
- 아직 확정되지 않은 입력 세부 바인딩, 게임 밸런스, 특성 계산식, 초기 맵·분대 인원 및 저장 정책은 설계/검증 시 결정한다.

성능 기준과 측정 방법은 [PERFORMANCE.md](PERFORMANCE.md)를 따른다. Phase별 검증 완료 조건은 [DEVELOPMENT_ROADMAP.md](DEVELOPMENT_ROADMAP.md)에 기록한다.
