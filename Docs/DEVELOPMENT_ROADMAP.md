# 개발 로드맵

## CORE84I 공유 물품의 획득 중복 방지

본편 경기에서 이미 집계한 아이템 인스턴스 ID를 저장한다. 같은 아이템을 양도하거나 보관함에서 꺼내고 바닥에 내려놓은 뒤 다시 주워도 최초 획득 수량은 유지된다. 실제 사용은 사용한 대원에게 기록한다. ID 목록이 없던 기존 저장의 획득 합계는 유지하며, 과거 아이템 ID는 추정하지 않는다.

변경 전용 격리 PlayMode `SharedSupplyInstanceIsAcquiredOnlyOnceAndUseBelongsToItsFinalOwner` 1/1 통과. 양도·보관·인출·드롭·임시 저장 복원·재획득과 최종 사용자 기록을 한 흐름에서 확인했다. 첫 실행의 테스트 기대값이 보관함 설치 사용을 빠뜨려 회복품 사용을 별도로 검증하도록 수정했다. 실제 결과 화면과 사용자 저장은 미검증이다.

## CORE84H 본편 아이템 획득 통계

GDD §11의 대원·분대별 아이템 획득 수량을 본편에 연결했다. 바닥 물품 직접 선택·근처 획득·이동 중 자동 획득에서 실제 인벤토리로 넘어간 인스턴스만 물품별로 센다. 실패한 획득과 대원 사이의 양도는 이 집계에 포함하지 않는다. 저장·이어하기와 경기 결과 상세에서 사용 수량과 별도로 조회할 수 있다. 기존 기록에 획득 필드가 없으면 빈 목록으로 읽는다.

임시 파일을 사용한 변경 전용 PlayMode `AcquiredItemsCountSuccessfulWorldPickupsAndSurviveContinue` 1/1 통과. 세 획득 경로와 묶음 수량, 중복·공간 부족 거부, 이전 필드 생략, 복원 후 결과 통계를 확인했다. 실제 결과 화면 렌더링과 사용자 저장은 미검증이다.

## CORE84G 본편 시설 MP 회복 상태

가상 시설에서 MP를 회복하는 동안 인벤토리 자동 회복이 해당 작업을 덮어쓰지 않는다. 회복 중 대원이 최대 MP에 도달하면 같은 갱신에서 시설 이용 상태를 끝낸다. 이어하기는 거리·층·대원 상태·남은 시설 자원을 다시 검사해 유효한 회복 작업만 복원한다.

임시 파일을 사용한 변경 전용 PlayMode `FacilityRecoveryBlocksAutomaticItemsThroughContinueAndEndsAtFullEnergy` 1/1 통과. 시설 ID와 회복 대상 복원, 자동 회복품 보존, 최대 MP에서 이용 상태와 저장 명단 정리를 확인했다. 실제 사용자 화면·저장과 새 빌드는 미검증이다.

## CORE84F 본편 일시정지의 입력 상태

본편 F10과 일시정지 버튼의 공통 진입점에서 스킬 투자창과 확정 전 위치 지정을 닫는다. 이미 승인된 이동·예약과 SP·MP·인벤토리는 유지한다. Esc로 일시정지를 닫은 프레임은 기존 입력 차단 규칙을 적용한다.

변경 전용 격리 PlayMode `PauseClosesUnsubmittedWorldInputWithoutChangingMovementOrResources` 1/1 통과. 일시정지 버튼과 Esc 처리 경로로 투자와 아이템 위치 지정의 정리, 이동·예약·자원 보존을 확인했다. 첫 실행에서 숨김 환경의 합성 F10 입력이 도착하지 않아 공통 진입점을 직접 검증했다. 물리 F10과 실제 사용자 화면은 미검증이다.

## CORE84E 층간 이동 중 체크포인트 복원

활성 대원은 저장 위치와 같은 층에서 검증된 NavMesh 좌표에 복원한다. 배치 뒤 저장 원좌표로 다시 덮어쓰지 않는다. 일반 이동 목적지와 예약도 본편 지원용 층 규칙을 포함해 다시 검사한다.

격리 PlayMode `PausedRampCheckpointResumesOnItsBakedSurfaceAndCompletesBothFloors` 1/1 통과. 기존 Map01Floors 경사로에 정상 체크포인트 경로를 테스트 설정으로 연결했다. 경사면 위 미세한 오프셋을 같은 층 보행면으로 교정하고 일시정지, 2층 도착, 이어지는 1층 예약 이동을 확인했다. 최초 시도는 전용 장면에 본편 저장용 배회 일정이 없어 중단됐으며 테스트 설정을 보완했다. 실제 사용자 저장과 배포 장면 전체는 미검증이며 장면 자산은 변경하지 않았다.

## CORE84D 본편 일반 이동 저장 복원

정상 경기의 현재 이동과 예약 목적지를 복원할 때 지도 경계, 보행면, 층과 경로를 확인한다. 불가능한 이동을 건너뛰어도 나머지 예약은 복원되며, 예약 목록이 없는 저장은 빈 목록으로 읽는다.

격리 임시 파일 PlayMode `MinimapCheckpointRestoresValidMovesAndSkipsInvalidOrMissingOrders` 1/1 통과. 현재 층·이동, 유효한 미니맵 예약과 Esc 취소를 확인했다. 지도 밖 현재 이동·예약 2건과 보행면이 없는 높이의 예약 1건을 건너뛰었다. 최초 검사에서 전용 층 장면은 본편 저장을 지원하지 않았고 다음 본편 시도의 강제 위치가 복원 가능한 표면에서 벗어나 있었다. 정규 시작점에서 재검증했다. 층간 저장 재개, 실제 화면·물리 입력·사용자 저장 및 새 빌드는 미검증이다.

## CORE84C 본편 미니맵 일반 이동

층 표시가 있는 Map01에서는 미니맵 우클릭도 월드 클릭과 같은 표면 판정을 사용한다. 표시 층보다 높은 표면을 건너뛰며, 선택된 목적지의 기존 NavMesh·층 유효성 검사를 거친다. Shift 우클릭은 일반 이동을 예약하고 수정 키 없는 우클릭은 기존 이동 예약을 교체한다.

변경 전용 격리 PlayMode `MinimapUsesVisibleFloorAndCanAppendWithoutReplacingAcceptedMove` 1/1 통과. 같은 지도 좌표에서 2층과 1층 목적지, 이동 예약 및 경계 밖 요청 거부 후 기존 목적지·예약 유지, 일반 이동으로 교체 시 예약 해제를 확인했다. 물리 마우스·키보드와 실제 사용자 화면은 미검증이다.

## CORE84B 본편 수동 아이템 사용 거부

수동 아이템 사용 전에 현재 상태와 아이템의 재사용 시간을 확인한다. 재사용 대기 중인 응급 의료 키트, 최대 스태미나에서의 회복품, 해제 대상이 없는 상태 해제품은 진행 중인 자동 회복을 취소하지 않는다. 일반 슬롯과 상태 해제 단축 명령이 공통 검사를 사용한다.

변경 전용 격리 PlayMode `RejectedConsumablesPreservePendingAutomaticRecovery` 1/1 통과. 세 입력 모두 기존 자동 MP 회복 슬롯·아이템·MP를 보존했고, 회복 장비의 재사용 시간도 유지됐다. 물리 입력, 사용자 저장 및 새 빌드는 미검증이다.

## CORE84A 본편 인벤토리와 자동 회복

패시브 장비·연료·보관 전용 물품의 사용 요청이 진행 중인 자동 회복을 취소하던 문제를 수정했다. 패시브 슬롯은 기존 패시브 안내를 반환하고, 보관 전용 슬롯은 사용 불가를 알린다. 수동 회복 아이템 선택은 기존 우선권을 적용한다.

격리 PlayMode `PassiveInventoryShortcutPreservesPendingAutomaticRecovery` 1/1 통과. 야간 투시경 슬롯을 눌러도 자동 MP 회복의 슬롯과 두 아이템의 인스턴스가 유지되며, MP 회복 아이템을 직접 선택하면 수동 사용으로 전환된다. 첫 실행은 분대 배치 직후 입력 금지 프레임에서 실패해 본편 입력 가능 시점 이후 검사하도록 수정했다. 실제 사용자 화면·물리 입력과 신규 빌드는 검증 범위에 들지 않는다.

## CORE83Y 12월 31일 오전 개발 기준

| 대상 | 연결 상태 | 이후 남은 단계 |
| --- | --- | --- |
| 정상 9병과 | QWER 36슬롯 등록, 코드 `Implemented` 표시 34슬롯, 일반 RPG 기능 연결 15슬롯, 비활성 R 2슬롯. CORE83W의 B1 거부 시 이동 보존을 적용했다. | 각 슬롯의 부분 연결 검증과 실제 사용자 플레이가 남아 있다. |
| 신규 7병과 | QA16의 QWER/B 35칸은 일반 기능 22, 중립 수치 연습 7, 정의·표시 6이다. 기존 9와 혼합 편성, 전용 진행 및 독립 복원을 제공한다. | 정상 경기 활성화와 시작 장비·해금·고유 특성 등 미확정 규칙은 별도다. QA16 실행 메뉴가 들어간 Windows 패키지는 아직 제작하지 않았다. |
| 괴수 31+2 | 정규 카탈로그 31종은 지상 26·공중 4·지하 1, 별도 Silence와 감염 나무 2종은 정규 풀 외부다. | 하이브 마더 LV2 종 배분, 와이번·기상 중첩과 미분류 공간, 레비아탄 전용 물가 영역 및 지역 ID를 확정해야 한다. |
| 아이템 63개 / 일반 추첨 58개 | 승인 초기 고유 ID 합계와 신규 정상 경기 추첨 후보 수다. 기존 시작 장비 5개는 추첨에 포함하지 않는다. | 고정 배치·시간 조건·QA16 부분집합과 효과 작동은 별도 범위다. |

CORE83U–X는 각 격리 PlayMode 1건씩 통과했다. B2 독립 보호막 연습, 이전 QA16 파일의 필드·랭크 검증, 정상 B1 이동 유지, QA16 물품 거부와 시설 위치 지정의 상태를 각각 확인했다. 돌풍 보급 거리의 기획·코드 차이와 병과별 상태는 [QA16 최신 상태표](QA16_DEVELOPMENT_STATUS.md#core83y-12월-31일-오전-기준)에 기록했다. CORE83Y에서 새 이동 경로가 승인된 QA16 대원만 진행 중 작업을 취소하도록 고쳤다. 미니맵 이동 거절과 이후 승인에 대해 변경 전용 PlayMode 1/1 통과했다. 실제 화면·물리 입력·사용자 저장과 신규 빌드는 이번 검증 범위에 들지 않는다.

- 기준: GDD v0.3 (기획실 버전 3), AGENTS.md 버전 2
- 작성일: 2026-12-21
- 상태 표기: 완료(확인됨), 진행 중, 대기, 예정

## Phase 0. 프로젝트 초기화

| 작업 | 상태 | 완료 기준 |
| --- | --- | --- |
| GitHub 및 로컬 저장소 조사 | 완료 | 빈 원격 확인, 지정 경로에 clone 및 초기 브랜치 생성 |
| 개발 환경 조사 | 완료 | OS, 하드웨어, Git, IDE, Unity 설치 여부 기록 |
| 공식 GDD·AGENTS 스냅샷 | 완료 | 최신 기획실 버전 및 원본 날짜 기록, 두 Markdown 본문 보존 |
| 엔진 적합성 검토 | 완료 | Unity LTS/URP/C# 후보 및 검증 계획 작성 |
| Git 설정 | 완료 | 캐시·빌드·로컬 설정·인증정보 제외 및 텍스트 속성 설정 |
| 아키텍처/데이터 설계 | 완료 | 모듈 경계, 확장 가능한 정의와 상태 모델, 검증 계획 |
| 라이선스 및 성능 기록 | 완료 | 관리 규칙, 시험 단계·결과 상태 문서 작성 |
| Unity Hub 및 Editor 준비 | 완료 | Hub, Personal 라이선스, Unity 6000.3.31f1 x64, Windows 지원 확인 |
| 실제 URP 프로젝트 생성 | 완료 | Universal 3D 프로젝트 생성, 버전·패키지·ProjectSettings 고정 |
| 디렉터리 구조 구성 | 완료 | Docs, Game/Assets/TaskForce/Scenes 및 EditMode/PlayMode 테스트 폴더 구성 |
| 실행·빌드 검증 | 완료 | 컴파일 성공, Edit Mode 2개 및 Play Mode 1개 통과, Windows x64 빌드와 플레이어 시작 확인 |

2026-12-21 Phase 0 완료. Unity 6.7 LTS의 URP 17.7.0에서 CS0246 오류가 발생한 뒤 6.3 LTS 6000.3.31f1로 전환하여 초기 임포트·컴파일, 테스트 및 Windows 빌드 실행을 확인했다. 성능 측정은 Phase 1/2에서 시작한다.

## Phase 1. RTS 기초 프로토타입

2026-12-21 Phase 1 구현 및 검증 완료. Unity 기본 프리미티브로 테스트 환경을 구성했다.

| 단위 | 구현 범위 | 완료 기준 | 상태 |
| --- | --- | --- | --- |
| 1.1 카메라 | 쿼터뷰, 평면 이동, 확대/축소, 이동 및 줌 설정 | 조작과 범위 제한이 실제 씬에서 작동 | 완료 |
| 1.2 유닛 | 테스트 유닛 프리팹, 충돌체와 시각 표현 구조 | 여러 개체를 독립 생성하며 모델 교체 가능 | 완료 |
| 1.3 선택 | 클릭, 드래그 다중 선택, 선택 표시 | 빈 공간, 선택 해제, 비활성 유닛, 여러 유닛 경계 검사 | 완료 |
| 1.4 명령 | 우클릭 이동, 다중 명령 전달, 지면 Raycast | 선택된 활성 유닛만 각각 이동 검사 | 완료 |
| 1.5 길찾기 | NavMesh, 장애물 회피, 개별 목적지 분배 | 여러 유닛이 유효 지면으로 이동하고 막힌 경로는 실패 표시 | 완료 |

Edit Mode 5개, Play Mode 5개가 통과했고 Windows x64 빌드와 실행 로그 확인을 완료했다. Play Mode 입력 테스트에서 카메라, 선택, UI 차단, 4개 유닛의 장애물 우회와 이동 완료를 검증했다. Windows 직접 화면 캡처는 데스크톱 액세스 제한으로 미검증 상태이다. 상세 절차와 결과는 [PHASE_1_RTS.md](PHASE_1_RTS.md)에 기록했다.

## Phase 2 이후

| Phase | 범위 | 우선 검증 |
| --- | --- | --- |
| 2. 전투·대규모 적 프로토타입 | 기본 공격/피격, 감염체 AI, 스폰, 풀, 세력 관계, 분산 AI·경로 탐색 | 50마리 활성 사례부터 100/300/500 단계별 계측 |
| 3. 분대·성장 | Task Force 편성, 팀장, 병과, 스탯, 스킬, XP/레벨, SP/AP | 도메인 수준 편성 검증, 독립 대원 성장 |
| 4. 파밍·생존 | 무기/탄약/인벤토리, 웨이브, 최초 맵, 생존 모드, 탈출과 패배 | 한 런의 루프 및 50분 이상 실시간 세션 |
| 5. 로컬 저장·특성 | 로컬 결과 및 저장, 영구 해금, 장착, 마이그레이션 | 중복 해금 방지, 저장/로드 및 손상 복구 |
| 6. 모드 확장 | PMC 난입 및 방어 | 데이터 기반 세력 관계, 모드·맵 호환 및 승패 |
| 7. 콘텐츠 및 마감 | 추가 맵과 에셋 교체, 밸런스, 최적화, Windows 빌드 | 라이선스 추적, 반복 플레이, 성능 및 메모리 검증 |
| 8. Steam 출시 준비 | 데모, 설정 및 접근성, 배포용 빌드와 출시 체크 | Windows 호환, 오프라인 동작, 출시 요건 확인 |

Phase 2 이후 일정과 세부 범위는 프로토타입 결과 및 사용자 확정 기획에 따라 조정한다.

## 개발 반복 절차

1. 현재 Git 상태와 기획실 원본 최신 버전을 확인한다.
2. 승인된 요구사항에 맞춰 작은 작업의 완료 조건을 정의한다.
3. 기능을 구현하고 변경된 규칙과 실제 구현 상태에 맞춰 개발 문서를 갱신한다.
4. 테스트 및 수동 검증을 실행하고 실제 결과만 기록한다.
5. 브랜치에서 커밋하고 적절한 리뷰 절차를 거친다.
6. 완료 파일·결정·검증·이슈·사용자 결정 사항·다음 단계를 보고한다.

## 사용자 결정이 필요한 항목

- Unity 6.3 LTS + URP + C#의 검증된 버전을 사용한다. 변경은 사용자 승인과 별도 검증 후 진행한다.
- GDD에서 미정으로 지정한 세계관 상세, 맵, 병과 인원, 스탯/스킬 및 특성 수치와 판정 규칙은 해당 개발 시점에 협의한다.
- 벤치마크 기준 PC와 목표 성능은 50마리 초기 측정을 거쳐 확정한다.

## TF-RESUME-01 및 TF-MAP-01A

- 기준 작업 트리는 `develop`의 `8203d21`이며 훈련장과 Bootstrap 씬, 기존 Windows 빌드, 미커밋 TF-LOC-01 파일을 확인했다. 현지화의 기존 Edit Mode 6건과 Play Mode 11건, Windows 빌드 및 960×720 영어→한국어 편성·한글 팀명 표시는 기록상 검증됐다. Windows 재실행 후 언어 유지와 실제 전투 HUD 수동 전환은 미확인이다.
- 기획실 AGENTS.md v17과 GAME_DESIGN.md v0.55를 저장소에 동기화했다. 기획실 GDD에 있던 한 칸 끝 공백만 정리했다. 승인된 Map01 배치도와 높은 RTS 시점 컨셉 이미지를 블록아웃 참고로 확인했다.
- `Map01Layout.cs` 및 `Map01Layout.asset`에 3,000×3,000m, 500m 구획 36개, 7개 지역, 강과 분기, 내부 대교 3곳 및 외곽 연결교 2곳, 웨이브 20곳과 구조선 후보 5곳을 데이터로 둔다. 후보는 맵 좌표 초안이며 개념도의 상세 위치를 정밀 측량한 값이 아니다. 생존 스폰 또는 탑승 로직에 연결하지 않았다.
- `Map01SceneAuthoring.cs`로 `Map01.unity`, 독립 설정·NavMesh 및 임시 머티리얼을 구성했다. 기존 선택, 편성, 우클릭, 카메라·HUD를 재사용한다. `UnitCommand.cs`와 `PrototypeHud.cs`의 Map01 분기로 생존 데모를 비활성화한다. 기존 훈련장은 프로젝트의 기본 씬이다. Map01 전용 빌드는 `Game/Builds/TFMAP01A/TaskForce.exe`에서 바로 열리고, 편성 후 **Use default squad**로 진입한다.
- NavMesh가 있는 곳은 남서 전진기지 500×440m 구간의 지상 출입구와 마당이다. 기지 3층은 덩어리 배치만 표현한다. 나머지 지역·강·도로·교량은 시각 블록아웃이다. 50–90° 휠 각도, +/− 줌을 유지하고 직교 카메라 기본 크기 170을 임시값으로 적용했다. 1 Unity 단위를 1m로 쓰며 Map01 기본 이동만 3.0 × 10 = 30m/s다. 훈련장과 기존 전투·시야·XP는 기존 프로토타입 수치 그대로다.
- 다음 묶음은 맵 에디터 확장, 이동 가능한 지역·층·교량 구성, 7개 지역×5개 구조선 경로 길이·시간 검증이다. 완성 맵 및 2,500개체 부하 수치는 이 작업에서 확인하지 않았다.

### TF-MAP-01A 실행 및 검증

- Play Mode 선별 필터 `TaskForce.Rts.Tests.Map01PreviewTests` 및 `TaskForce.Tests.PlayMode.FormationFlowTests.MenuBlocksWorldInputAndDeploysTheSelectedRosterIntoCombat` 2/2 통과. Map01에서 새 배치, 300m 완전 경로, 선택/우클릭, 실제 출입구 통과를 검증했다. 훈련장 편성 및 이동 진입도 통과했다.
- Windows x64 빌드 성공. 자동 계측은 Ryzen 5 5600 / Radeon RX 570, 1920×1080 창 모드, VSync 0, 프레임 제한 해제, 대원 4명·활성 적 0명 조건에서 25초 실행했다. 300.0m 직선 도착까지 10.930초(가감속 포함), 순항 30.00m/s, 순항 기준 300m 환산 10.001초였다.
- 잠긴 Windows 세션의 Unity 게임 루프 샘플 159,746개에서 평균 0.157ms, p95 0.208ms, p99 0.254ms를 기록했다. 디스플레이에 실제 제시된 프레임이나 GPU 프로파일 결과는 아니다. 잠금 상태로 수동 플레이와 20~30초 화면 녹화는 확인하지 못했다. 잠금 해제 상태의 성능 기준 검증은 후속이다.
- 재현은 Map01 전용 플레이어에 `-screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -popupwindow -tfMap01Measure -logFile MAP01A-Windows-Auto.log`를 전달한다. 이 옵션은 기본 분대를 자동 편성한 뒤 첫 대원을 300m 시험선으로 보내고 로그를 남긴 후 종료한다. 직접 조작할 때는 `-tfMap01Measure`를 빼고 시작한다. 로그는 현재 `Game/Logs/MAP01A-Windows-Auto.log`에 있다.
- 로컬 작업 트리에 보존했다. 원격 develop 기준은 `8203d21`이며 커밋·푸시·머지는 수행하지 않았다.

## TF-MAP-01B 개발용 편집과 전역 경로

AGENTS v17 및 GAME_DESIGN v0.55 §8.3·§10.5.1 기준. 로컬 `develop` `8203d21` 위의 TF-MAP-01A·TF-LOC-01 변경을 이어받았다. 기존 Phase1 진입점, Map01A 빌드와 지역 NavMesh 자산을 보존했다.

- `Map01LayoutInspector.cs`에서 `Map01Layout.asset`을 선택해 Scene 보기의 36개 구획, 7개 지역, 출격점, 웨이브 20곳, 구조선 5곳을 표시한다. 마커를 눌러 편집하고 **Save layout**으로 저장한다. **Validate data**는 필수값, ID·후보 좌표 중복, 경계를 확인한다. **Audit current NavMesh**는 도달 불가 대상의 좌표와 이유를 표시한다.
- `Map01NavigationBaker.cs`와 `Map01Audit.cs`가 이전 시각 블록아웃의 강·교량 데이터를 재사용해 500m 구획 단위 지상 메시와 전역 NavMesh를 저장한다. 기존 기지의 건물·출입구 충돌을 사용한다. 이동 금지 구역은 1층 NavMesh 베이크에 반영된다. 층 수·위치 및 차폐·설치 가능 플래그는 편집 데이터다. 고층 이동, 실제 차폐·설치 판정 연결, 강·교량의 시각 메시 자동 재생성은 후속이다.
- `wave-12`를 (1220, 930)에서 (1220, 1060)으로 130m 북쪽으로 옮겼다. 강을 제외한 첫 베이크에서 유일하게 NavMesh가 없었던 후보였다. 교량·나머지 후보·속도·웨이브·탈출 시각은 유지했다.
- `MapRoute.cs`의 실제 NavMesh 경로 계산을 편집 감사와 Play Mode가 공유한다. 재베이크 후 35/35 완전 경로, 웨이브 20곳, 직선 교량 구간 5곳과 순환도로 4변, 36개 구획 표본 및 4면 외부 경계 표본에 오류가 없었다. 구획당 9개 후보 중 도달 가능한 지점이 있는지를 확인했다.
- 직접 영향 필터 `TaskForce.Rts.Tests.Map01WorldRouteTests` 및 `TaskForce.Rts.Tests.Map01PreviewTests` 각 1건 통과. 정상 편성 입구로 진입해 우클릭·출입구 통과를 확인했다. 동일 이동 명령의 8× 테스트 시계에서 `forward-base → rescue-04`는 2,478.8m NavMesh 경로에 게임 시간 80.18초, `forest-checkpoint → rescue-02`는 373.4m에 13.37초가 걸렸다. 아래 표의 예상값은 NavMesh 코너 합계 ÷ 30m/s이며 실제 에이전트 주행에는 코너 조향 및 가감속이 적용된다.
- 300.0m 계측선은 직선 통과 가능이며 전역 베이크 이후 코너 합산 경로는 304.61m다. 직선 300m의 순항 예상 10.00초와 경로 합계의 10.15초를 구분했다. 훈련장과 Map01의 기본 이동 설정은 바꾸지 않았다.
- 전용 Windows 빌드 경로는 `Game/Builds/TFMAP01B/TaskForce.exe`다. 실행 후 **Use default squad**, 좌클릭 선택, 우클릭 목적지 지정. 맵 데이터 편집 후에는 **Bake world navigation and audit**로 씬·NavMesh를 다시 저장한다.
- 확장 시 경로 계산은 맵 ID에 의존하지 않으며 다른 맵의 실제 베이크·Inspector 적용은 미검증이다. 다음 단계 후보는 2~3층 이동, 차폐·설치 속성의 실제 게임 판정 연결, 전역 이동 경계와 복수 대원 혼잡 검증이다. 대규모 활성 개체 성능 검증은 별도다.

### 35개 구조선 경로

출발 45:00 기준 도착 표시는 초 단위 올림. 여유는 초 단위이며 45:00 공개 후 50:00 도착과 55:00 종료, 50:00에 출발하는 경우를 구분한다. 이 표에는 전투·가감속·대기·탑승 소요가 포함되지 않는다.

| Region | Rescue | NavMesh | m | Travel s | Arrive from 45:00 | Slack to 50:00 s | Slack to 55:00 s | Slack if leaving at 50:00 s |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| forward-base | rescue-01 | Complete | 228.3 | 7.6 | 45:08 | 292.4 | 592.4 | 292.4 |
| forward-base | rescue-02 | Complete | 2402.6 | 80.1 | 46:21 | 219.9 | 519.9 | 219.9 |
| forward-base | rescue-03 | Complete | 3803.8 | 126.8 | 47:07 | 173.2 | 473.2 | 173.2 |
| forward-base | rescue-04 | Complete | 2478.8 | 82.6 | 46:23 | 217.4 | 517.4 | 217.4 |
| forward-base | rescue-05 | Complete | 2116.0 | 70.5 | 46:11 | 229.5 | 529.5 | 229.5 |
| military | rescue-01 | Complete | 2814.7 | 93.8 | 46:34 | 206.2 | 506.2 | 206.2 |
| military | rescue-02 | Complete | 959.1 | 32.0 | 45:32 | 268.0 | 568.0 | 268.0 |
| military | rescue-03 | Complete | 1534.1 | 51.1 | 45:52 | 248.9 | 548.9 | 248.9 |
| military | rescue-04 | Complete | 3007.4 | 100.2 | 46:41 | 199.8 | 499.8 | 199.8 |
| military | rescue-05 | Complete | 1866.2 | 62.2 | 46:03 | 237.8 | 537.8 | 237.8 |
| research | rescue-01 | Complete | 3643.1 | 121.4 | 47:02 | 178.6 | 478.6 | 178.6 |
| research | rescue-02 | Complete | 2192.3 | 73.1 | 46:14 | 226.9 | 526.9 | 226.9 |
| research | rescue-03 | Complete | 378.3 | 12.6 | 45:13 | 287.4 | 587.4 | 287.4 |
| research | rescue-04 | Complete | 2780.2 | 92.7 | 46:33 | 207.3 | 507.3 | 207.3 |
| research | rescue-05 | Complete | 1610.3 | 53.7 | 45:54 | 246.3 | 546.3 | 246.3 |
| port | rescue-01 | Complete | 2426.9 | 80.9 | 46:21 | 219.1 | 519.1 | 219.1 |
| port | rescue-02 | Complete | 3612.8 | 120.4 | 47:01 | 179.6 | 479.6 | 179.6 |
| port | rescue-03 | Complete | 2389.3 | 79.6 | 46:20 | 220.4 | 520.4 | 220.4 |
| port | rescue-04 | Complete | 292.1 | 9.7 | 45:10 | 290.3 | 590.3 | 290.3 |
| port | rescue-05 | Complete | 847.1 | 28.2 | 45:29 | 271.8 | 571.8 | 271.8 |
| forest-checkpoint | rescue-01 | Complete | 2285.3 | 76.2 | 46:17 | 223.8 | 523.8 | 223.8 |
| forest-checkpoint | rescue-02 | Complete | 373.4 | 12.4 | 45:13 | 287.6 | 587.6 | 287.6 |
| forest-checkpoint | rescue-03 | Complete | 2505.2 | 83.5 | 46:24 | 216.5 | 516.5 | 216.5 |
| forest-checkpoint | rescue-04 | Complete | 3457.9 | 115.3 | 46:56 | 184.7 | 484.7 | 184.7 |
| forest-checkpoint | rescue-05 | Complete | 2403.4 | 80.1 | 46:21 | 219.9 | 519.9 | 219.9 |
| city-hospital | rescue-01 | Complete | 2546.6 | 84.9 | 46:25 | 215.1 | 515.1 | 215.1 |
| city-hospital | rescue-02 | Complete | 2383.9 | 79.5 | 46:20 | 220.5 | 520.5 | 220.5 |
| city-hospital | rescue-03 | Complete | 1549.1 | 51.6 | 45:52 | 248.4 | 548.4 | 248.4 |
| city-hospital | rescue-04 | Complete | 1455.2 | 48.5 | 45:49 | 251.5 | 551.5 | 251.5 |
| city-hospital | rescue-05 | Complete | 318.2 | 10.6 | 45:11 | 289.4 | 589.4 | 289.4 |
| industry-logistics | rescue-01 | Complete | 1032.9 | 34.4 | 45:35 | 265.6 | 565.6 | 265.6 |
| industry-logistics | rescue-02 | Complete | 2707.5 | 90.3 | 46:31 | 209.7 | 509.7 | 209.7 |
| industry-logistics | rescue-03 | Complete | 3122.9 | 104.1 | 46:45 | 195.9 | 495.9 | 195.9 |
| industry-logistics | rescue-04 | Complete | 1664.1 | 55.5 | 45:56 | 244.5 | 544.5 | 244.5 |
| industry-logistics | rescue-05 | Complete | 1324.3 | 44.1 | 45:45 | 255.9 | 555.9 | 255.9 |

### Windows 확인 및 미검증

Windows x64 빌드 성공. `-tfMap01Measure`로 실행한 1920×1080 Windows 플레이어에서 자동 편성·이동 명령·도착을 확인했다. 기존 계측 출력의 접두사는 MAP01A로 유지되지만 실행 파일과 로그는 TF-MAP-01B다. 기준 PC Ryzen 5 5600 / Radeon RX 570에서 직선 300m 시험선 도착 10.937초, 순항 30.00m/s를 기록했다. 이 실측은 앞 표의 35개 예상 시간과 별개다.

Windows 잠금 상태로 수동 Unity 편집기 조작, 실제 화면에서 시야각·줌·가독성 비교, 20~30초 영상 및 디스플레이 프레임 성능은 미검증이다. 비시각 게임 루프 수치를 렌더링 결과로 사용하지 않았다. 기존 미커밋 변경과 이번 변경은 로컬에 보존했으며 커밋·푸시·머지하지 않았다.

## TF-MAP-01C 층 이동·공유 시야·설치 판정

AGENTS v17 및 GAME_DESIGN v0.55의 거리·층·시야 규칙 기준. 기존 `Map01.unity`, TF-MAP-01B NavMesh와 빌드, TF-LOC-01 작업을 보존했다. 층 검증은 `Map01Floors.unity`, `Map01FloorSettings.asset`, `Map01LayeredNavMesh.asset`에서 진행한다.

- `Map01FloorAuthoring.cs`로 전진기지 별관의 지면, 2·3층 바닥, 경사로 두 곳, 2층 연결 통로를 구성했다. `Map01NavigationBaker.cs`에서 같은 NavMesh 베이크를 사용하며, `UnitCommand.cs`는 목적지 샘플링이 층을 바꾸는 경우를 거부한다. 기존 우클릭 및 카메라를 재사용한다. 점프 구현은 확인되지 않아 이번 변경에 포함하지 않았다.
- `MapFloorSurface.cs`, `MapFloorRules.cs`, `SquadVision.cs`, `SightOcclusion.cs`, `FlareVision.cs`에서 층이 지정된 표면과 편집기 차폐 구역을 기존 공유 시야에 연결했다. 일반 시야는 아래층에서 위층을 드러내지 않고, 위에서 아래를 볼 때 차폐를 적용한다. 햇빛·날씨 시뮬레이션 없이 낮 기준 200m와 층마다 +50m를 적용한다. 기존 테스트 조명탄은 Map01 층 씬에서만 수평 반경 300m, 20초이며 층·차폐와 무관하다. 기존 훈련장의 시야와 조명탄 설정을 유지했다.
- HUD **Auto floor / View floor**를 눌러 자동→1→2→3→자동으로 순환한다. 자동은 첫 선택 대원의 바닥 층을 따른다. 선택한 표시 층 위의 바닥과 지붕은 반투명 소재를 사용하고 지면 선택에서 건너뛴다. 시야 차폐용 콜라이더는 표시층과 별개로 유지한다. 상층 목적지는 해당 층을 표시한 상태에서 우클릭한다.
- **Test placement**를 누르고 지면을 클릭하면 허용 구역, 바닥 지지·높이, 맵 경계와 기존 표식의 동일 층 겹침을 검사한다. 성공 시 별관의 시험 구역에 비전투 표식 프리팹 하나를 놓는다. 테스트 폭 2m이며 자원·건설 시간·정식 설치물은 연결하지 않았다. 별관 지상과 2층에 허용 구역이 있다.
- 7개 지역 × 5개 구조선 연결은 **35/35**, 구획·교량·순환도로와 후보 검증은 오류 0건이다. 30경로는 표시 정밀도에서 TF-MAP-01B와 같았다. 경로가 달라진 5건은 모두 rescue-01 방향으로, 전진기지 +1.8m, 군사시설 +40.7m, 연구소 −7.3m, 산림·검문소 +40.6m, 도심·병원 +12.7m다. 가장 큰 증가는 순항 기준 약 1.36초다. 전체 표는 `Game/Logs/MAP01C-Routes.md`에 저장했다.
- Play Mode 필터 `TaskForce.Rts.Tests.Map01FloorTests` 3건 및 `TaskForce.Tests.PlayMode.RtsPrototypeTests.TestFlareButtonRevealsGroundAndExpiryStopsDirectFire` 1건을 선별했다. 첫 실행의 설치 테스트는 프리팹 이름 단정이 실패했다. 정상/금지/겹침 판정을 통과한 뒤 생성된 표식 개수를 확인하도록 판정 코드를 그대로 두고 테스트를 수정했다.
- 다음 개발 후보는 계단 전용 패턴과 층 위 임무·보급 데이터, 장비 소비·시전 규칙을 갖춘 정식 설치물, 별관 층 렌더링 실기 검수다. 기존 구획 메시의 일부 긴 삼각형에 대해 Unity 충돌 경고가 표시되며, 블록아웃 장시간 물리 검증은 별도다.

선별 Play Mode 4건이 서로 다른 케이스 기준 모두 통과했다. Windows x64 전용 빌드 `Game/Builds/TFMAP01C/TaskForce.exe`는 **Use default squad**로 진입한다. 재현 옵션은 `-tfMap01Floors -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -logFile MAP01C-Windows.log`이며, 편성 후 기존 이동 명령으로 2·3층에 순서대로 도착하고 시험 표식 설치와 중복 차단을 검사한다. 로컬 `Game/Logs/MAP01C-Windows.log`의 결과는 아래와 같다.

~~~text
MAP01C: reached floor 2 at 9.69s.
MAP01C: reached floor 3 at 16.32s.
MAP01C: 1920x1080; placement=Placed; duplicate=Occupied.
~~~

잠긴 Windows 세션의 자동 실행 결과다. 실제 화면, 지붕의 투명도 외관, 마우스 직접 조작, 영상 및 화면 렌더링 프레임 성능은 미검증이다. 작업과 문서를 기존 로컬 develop에 남겼으며 커밋·푸시·머지하지 않았다.

## TF-CORE-01A 경기 능력치와 성장

기준 AGENTS v17 및 GDD v0.55 §§3, 6.1, 6.3. 기존 Map01 A/B/C 씬·이동 경로와 미커밋 TF-LOC-01 변경을 보존했다.

- `MatchCoreRules.cs`에 GDD 9병과 HP·MP·기본 이동 스탯을 정의했다. Map01 출격 시 선택 병과의 값을 기존 `Combatant.cs`와 `UnitNavigation.cs`에 적용한다. 기본 분대는 소총수 프로필이며, 편성 UI에서 기존 소총수·의무병을 선택할 수 있다. 나머지 7병과의 데이터는 준비됐으며 해금·편성 선택·병과 스킬은 미연결이다. 기본 이동 3.0은 30m/s로 1회 환산한다. HP/MP는 각 0.5/s로 최대치까지 회복한다. 기존 시야 서비스에는 낮 지상 200m, 층당 +50m를 적용했다.
- `ExperienceSharing.cs`, `Encounter.cs`, `UnitProgression.cs`에 기존 처치 및 적 풀 세대 중복 차단을 재사용했다. 등급별 0.5/4/12/30 XP를 300m 이내 생존·미탈출 대상에 각각 인원별 비율로 지급한다. 만렙 대원은 인원 보정에서 제외하고 받는 XP는 별도 통계에 기록한다. 성장 가능 대원이 0명인 경우, 범위 내 만렙 대원의 통계에는 기본 XP를 기록한다. 현 Map01 실행 경로에서 LV2~4 적 콘텐츠나 웨이브를 새로 연결하지 않았다.
- Lv2~20 곡선과 시작 Lv1 SP/AP 각각 1 및 매 레벨 +1을 연결했다. Lv20에서 각각 최대 20이며 남은 XP와 이후 XP는 현재 레벨 진척과 분리한다. HUD는 소수 XP·MP와 최대 레벨 추가 XP를 표시한다. 투자 기능은 기존에 없어 착수하지 않았다. 경기 성장값을 영구 해금에 지급하는 코드도 포함하지 않았다.
- 기존 훈련장의 50m 균등 분배, 시험 레벨 곡선·전투 값은 별도 프로토타입으로 유지했다. `FormationFlowTests.cs`의 이전 분배 검증은 새 소수형 API와 호환하도록 변수 형식만 바꿨다.
- Edit Mode `TaskForce.Rts.Tests.MatchCoreTests` 및 `TaskForce.Tests.EditMode.UnitProgressionTests` 29건 통과. Play Mode는 `Map01CoreTests`, `Map01PreviewTests`, `Map01FloorTests.SharedSightRespectsFloorAndSightZonesUntilAFlareRevealsThem`, `FormationFlowTests.NearbyLivingMembersShareEachEnemyLifeAndFarMembersReceiveNothing`, `ExtractionDemoTests.FinalDeadlineSpawnsAllSitesOnceAndBoardingClearsWithEnemiesAlive` 등 서로 다른 5건 통과.

Windows x64 별도 빌드 `Game/Builds/TFCORE01A/TaskForce.exe` 성공. 일반 실행은 Map01 층 검증의 기존 분대 편성으로 진입한다. 자동 검증은 동일 실행 파일에 `-tfCore01A -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -logFile CORE01A-Windows.log`를 전달한다. 기본 분대가 출격하고 기존 적 풀에서 생성한 LV1 테스트 적을 처치해 수치를 검증한다.

~~~text
TFCORE01A: HP=300; MP=200; walk=30m/s; XP=0.425; SP=1; AP=1; pass=True.
~~~

Windows 잠금 상태에서 실행 파일의 자동 진입과 경기 규칙을 확인했다. 수동 UI, 화면 영상 및 렌더링 성능은 미검증이다. 다음 후보는 병과 해금/선택의 정식 연결과 SP/AP 사용·영구 해금 저장이다. 커밋이나 푸시 없이 로컬에 보존했다.

## TF-CORE-01B 경기 내 AP/SP 투자

AGENTS v17과 GDD v0.55 §§6.1, 6.3, 6.4를 적용했다. Map01의 TF-CORE-01A 대원별 XP·레벨·포인트를 재사용한다.

- `GrowthInvestment.cs`와 `UnitProgression.cs`에 AP 8항목, SP 5항목과 각 4단계 제한을 추가했다. R은 6/11/16/20레벨에 단계별로 열린다. 잔액 부족, 단계 제한, 이미 처리된 단계 요청은 포인트를 소비하지 않는다. 새 출격에는 대원별 SP 1/AP 1과 투자 단계 0이 적용된다.
- `Combatant.cs`, `InfectionState.cs`, `UnitCommand.cs`에서 체력·에너지 투자는 현재·최대치 각각 +25와 회복 +0.25/s를 적용한다. 외부 최대치 보정은 현재치를 회복시키지 않고 낮아진 한도로 제한한다. 기동력 1단계는 걷기 30→30.5m/s에 연결된다. 방어 1단계는 일반 방어 +10 및 기존 피격 감염 확률 −2.5%p를 적용한다. 일반 피격 피해 하한은 1이다.
- 명중·치명타 확률·치명타 배율·숙련도는 투자 단계와 계산값을 제공한다. 해당 전투 판정과 스킬 재사용 대기시간 소비 경로는 후속 작업이다. Q/W/E/R 및 군사훈련은 투자 단계만 기록하며 전투 조작을 열지 않는다.
- `PrototypeHud.cs`, `PrototypeHud.Growth.cs`, `UiText.cs`에서 생존 대원 한 명을 선택한 경우 **Details → Growth → AP / SP**로 잔액, 현재·다음 단계, R 조건을 확인한다. 투자 버튼을 누르면 즉시 반영된다. 다중 선택 시 한 명을 선택하라는 안내를 표시한다.
- Edit Mode 필터 `TaskForce.Rts.Tests.GrowthInvestmentTests|TaskForce.Rts.Tests.MatchCoreTests` 24/24 통과. Play Mode 필터 `TaskForce.Rts.Tests.Map01GrowthTests|TaskForce.Rts.Tests.Map01CoreTests` 3/3 통과. 결과는 `Game/TestResults/CORE01B-Edit.xml`과 `CORE01B-Play.xml`에 있다. 실제 편성 버튼, 선택 HUD, HP/MP 회복, 외부 최대치, 피격, 이동 명령 및 NavMeshAgent 설정·이동, 새 출격 초기화와 XP 회귀를 확인했다.

`Map01FloorAuthoring.BuildInvestmentWindows`로 별도 Windows x64 빌드 `Game/Builds/TFCORE01B/TaskForce.exe`를 생성했다. 직접 확인하려면 실행 후 **Use default squad → 대원 한 명 선택 → Details → Growth**로 이동한다. AP 탭에서 체력에 투자하면 소총수 최대 HP가 300에서 325로 바뀐다. SP 탭에서 Q는 1단계가 되고 R은 레벨 6까지 비활성 상태다.

실행 파일에 `-tfCore01B -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -logFile CORE01B-Windows.log`를 전달하면 `Map01Probe.cs`가 기본 분대 출격과 HUD 버튼 투자 경로를 자동 검사한다. 종료 코드 0 및 `TFCORE01B: HP=325; Q rank=1; AP=0; SP=0; pass=True.`를 확인했다. Windows 세션이 잠겨 있어 직접 클릭, 실제 화면 배치·한글 글립 및 렌더 성능은 미검증이다. 변경은 로컬 `develop` 작업 트리에 기록했다.

## TF-CORE-01C 대원별 자동 성장 프리셋

AGENTS v18 및 GDD v0.55 §§3, 6.3, 6.4, 10.4 기반. 기존 Map01의 대원별 경기 XP·SP/AP 지급과 수동 투자 검증을 재사용한다.

- 편성에서 대원별 **Plan**으로 Lv1~20의 AP/SP를 지정한다. 칸을 눌러 항목을 순환하며 —는 그 레벨에 투자하지 않는다. 병과 템플릿은 대원별 복사본으로 적용한다. 템플릿을 적용한 새 대원의 자동 투자는 기본 OFF다. 버전 1의 로컬 공격대 프리셋 한 슬롯에 팀명·순서·팀장·대원별 계획과 ON/OFF를 보관한다. 경기 중 소비 상태와 계정 XP는 저장하지 않는다. 알 수 없는 버전이나 지원되지 않는 편성은 기존 저장값을 보존하고 불러오기를 거부한다.
- 자동 ON에서는 출격 시 Lv1 포인트와 이후 레벨업을 각각 처리한다. AP/SP는 각자 낮은 레벨부터 처리하며, 막힌 항목 이후 같은 종류의 포인트는 보류한다. R의 레벨 6/11/16/20 및 최대 4단계는 기존 판정을 사용한다. 레벨 상승·계획 변경·자동 전환 시 다시 확인한다. 이미 적용한 단계와 대기열의 첫 도래 항목을 같은 항목의 수동 투자로 충족한 단계는 다시 차감하지 않는다.
- 전투에서 생존 대원 한 명 선택 → **Details → Growth → Auto plan**. 남은 칸을 편집하고 **Apply plan**으로 반영한다. 자동 ON/OFF 전환도 화면의 편집값을 반영한다. 적용 전 선택을 순환하는 동안에는 포인트가 소비되지 않는다. 투자 보류 사유를 표시한다. SP는 기존과 같이 스킬 단계만 기록한다.
- 구현은 `GrowthPlan.cs`, `SquadGrowthPreset.cs`, `GrowthPlanPanel.cs`와 기존 편성·성장·전투 연결점에 있다. Edit Mode 필터 `TaskForce.Rts.Tests.AutoGrowthTests|TaskForce.Rts.Tests.GrowthInvestmentTests` 9/9 통과. Play Mode 필터 `TaskForce.Rts.Tests.Map01AutoGrowthTests|TaskForce.Rts.Tests.Map01GrowthTests|TaskForce.Rts.Tests.Map01CoreTests` 4/4 통과. 결과는 `Game/TestResults/CORE01C-Edit.xml`, `Game/TestResults/CORE01C-Play.xml`에 기록했다.

Windows x64 `Game/Builds/TFCORE01C/TaskForce.exe`에서 맵 편성 → 대원 추가 → 팀장 지정 → 대원별 **Plan**으로 진행한다. **Save squad preset / Load squad preset**으로 편성을 재사용한다. 자동 검증은 실행 파일에 `-tfCore01C -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -logFile CORE01C-Windows.log`를 전달한다. 기존 편성 화면에서 Lv1 체력 투자와 자동 ON을 설정해 출격한 뒤 성장 HUD를 확인하며, 종료 코드 0과 `TFCORE01C: HP=325; AP=0; pass=True.`를 확인했다.

Windows 세션이 잠겨 있어 직접 클릭, 한글 글립과 화면 배치는 미검증이다. 프리셋은 Play Mode의 씬 재진입에서 복원을 확인했고, 별도 Windows 프로세스 재실행으로 사용자 프리셋을 저장·복원하는 수동 동선은 확인하지 않았다.

## TF-CORE-02A 공통 피해·방어 판정

AGENTS v19와 GDD v0.56 §§6.1, 7.1.1 적용. Map01 분대·경험치·AP 투자와 훈련장 감염 흐름을 재사용했다.

- `CombatDamage.cs`와 `Combatant.cs`가 명중 → 기본 피해 범위 → 크기·방어 유형 배율 → 독립 치명타 → 일반 방어 차감 또는 치명타 방어율 → 최소 1 → 쉴드·HP의 순서를 적용한다. 소수 피해·HP는 내부에 보존한다. Map01의 명중·치명타 확률/배율·일반 방어 AP가 실제 판정에 연결된다. 기본 공격 피해는 기존 설정값을 유지하고 범위 입력이 설정되면 해당 범위를 사용한다.
- Map01 기본 일반방어 5와 초기 방어구의 일반방어 40, 쉴드 40, 치명타 방어율 0%를 연결했다. 일반 공격/치명타에서 쉴드가 남아 있는 타격은 초과분을 버린다. 쉴드는 초당 1 회복하고, 고갈되면 2초가 지나야 회복을 시작한다. 고정 범위 피해는 일반·치명타 방어를 건너뛰며 쉴드 초과분이 HP를 감소시킨다. HP 직접 지속 피해는 쉴드와 방어를 건너뛴다. 기존 감염은 일반 피격으로 HP가 감소하고 생존한 경우의 상태 판정만 수행한다.
- `CombatSettings.cs`와 관련 설정 에셋에 크기·방어 유형 ID와 독립 배율 목록을 둔다. 기존 LV1 일반 감염체는 중형/일반형이다. 실게임 배율은 모두 기본 1.0이다. 고정 범위 피해와 개별 감소율은 판정 경계와 테스트만 제공하며, 해당 피해를 발생시키는 경기 콘텐츠와 장비 인벤토리는 후속 작업이다.
- Edit Mode `CombatDamageTests|GrowthInvestmentTests|MatchCoreTests` 28/28. Play Mode `Map01CombatDamageTests|Map01GrowthTests|Map01CoreTests|InfectionFlowTests` 5/5. 결과는 `Game/TestResults/CORE02A-Edit.xml`, `CORE02A-Play.xml`. Map01 편성 버튼과 실제 공격 명령으로 전투에 진입하고 중복 처치 XP가 발생하지 않는 경로까지 확인했다.

Windows x64 `Game/Builds/TFCORE02A/TaskForce.exe` 실행 후 **Use default squad → 대원 선택 → Details**에서 시작 쉴드를 볼 수 있다. 자동 재현 옵션은 `-tfCore02A -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -logFile CORE02A-Windows.log`이다. 자동 출격 후 일반 공격과 고정 피해 판정에서 일반방어 45, 쉴드 0, 일반 공격 후 HP 300, 고정 피해 HP 감소 260을 확인했다. 종료 코드 0. 쉴드 50과 HP 300의 지정 예에서는 일반 공격 후 HP 300, 고정 피해 후 HP 50을 Edit Mode에서 검증했다. Windows 잠금으로 직접 조작과 HUD 시각 검수는 남아 있다.

## TF-CORE-02B 부상·감염과 치료 판정

AGENTS v19 및 GDD v0.56 §§6.1, 6.2, 9.6 기반. Map01은 02A 피해 결과의 HP 감소와 생존을 확인한 뒤 몬스터 등급별 10/15/20/30%로 부상을 추첨한다. 방어 AP 단계마다 2.5%p 감소하며 개별 몬스터 정의가 확률과 9종 가중치를 재정의할 수 있다. 쉴드만 맞거나 빗나가거나 즉사한 경우는 추첨하지 않는다. HP 직접 지속 피해도 새 부상을 발생시키지 않는다. 기존 훈련장 감염·치료 동작은 유지했다.

- `InjuryRules.cs`, `InjuryState.cs`에 9종의 가중치·시간·치료 정책을 구현했다. GDD §6.2에 따라 동일 상태 재발 시 효과는 중첩되지 않고 지속시간만 갱신한다. 지속 피해의 기존 틱 주기는 유지한다. 중상 사망 타이머와 상급 상태에 하급이 재발했을 때의 상급 타이머는 갱신하지 않는다. 각 계열 상급은 하급을 대체하고 별개 상태는 공존한다.
- 감염과 출혈은 초당 HP 1 직접 피해, 상급 감염은 HP 자연재생을 중단한다. 팔 골절은 공격 간격·명중·사거리, 다리 골절은 이동속도·달리기, 뇌진탕은 개별 시야·명중, 경상은 달리기 스태미나 소모에 연결했다. 팔 골절 사거리 100m 감소는 현재 프로토타입의 25/30 사거리 기준에서 10단위로 환산했다. 뇌진탕은 Map01의 실제 시야 거리 50으로 고정한다. 중상은 경로와 공격 명령을 끊고 이동·공격·치료제 사용을 막는다. 기존 감염·출혈은 계속 진행하며, 180초 만료 또는 HP 0에서 사망한다.
- 치료제는 HP 150과 치료 가능한 비감염 부상 전체를 회복하고 중상은 유지한다. 감염치료제는 감염 계열만 해제한다. Map01에서 두 약품 모두 시뮬레이션 시간 1초 후 성공할 때만 소비된다. 이동, 정지 명령, Esc, 중상 또는 사망으로 도중 취소하면 약품이 남는다. 의무병 치료의 비감염 부상 및 중상 해제와 감염 치료 분리, 점프·스킬 사용 가능 여부는 도메인 정책으로 제공한다. 실제 의무병 스킬 시전, 점프, 시체·소생·회수 및 정식 소모품 배치는 후속 작업이다.
- 선택 대원의 HUD에 상태명과 남은 시간을 표시하고 중상은 대원 위에도 타이머를 표시한다. Edit Mode `InjuryRulesTests|GrowthInvestmentTests|CombatDamageTests` 25/25. Play Mode `Map01InjuryTests|Map01CombatDamageTests|Map01GrowthTests|InfectionFlowTests|SupplyFlowTests` 7/7. XML은 `Game/TestResults/CORE02B-Edit.xml`, `CORE02B-Play.xml`에 있다.

Windows x64 전용 빌드는 `Game/Builds/TFCORE02B/TaskForce.exe`다. 일반 실행에서 **Use default squad**가 진입점이며, 자동 검사는 `-tfCore02B -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -logFile CORE02B-Windows.log`를 이용한다. 출격 후 골절·1초 치료·약품 차감으로 이동속도 27→30m/s를 확인했고 종료 코드는 0이다. Windows 세션 잠금으로 실제 마우스·키보드 조작, 상태 타이머의 화면 배치와 한글 글립은 미검증이다.

### TF-CORE-02B 동일 상태 재발 정정

초기 TF-CORE-02B 보고와 구현은 동일 상태의 시간 갱신을 막았다. GDD §6.2에 맞춰 중상 이외의 동일 상태는 재발 시 지속시간을 전체 길이로 갱신한다. 스탯 수정과 지속 피해는 중첩하지 않으며 이미 진행 중인 피해 틱 주기를 유지한다. 중상의 180초 사망 기한과 상급 감염·출혈에 하급이 재발했을 때의 상급 기한은 그대로 유지한다. 이 정정은 Map01 부상 시스템에 적용했다.

선별 재검증에서 Edit Mode `InjuryRulesTests` 26/26, Play Mode `Map01InjuryTests|Map01CombatDamageTests` 3/3 통과. `Game/TestResults/CORE02B-Refresh-Edit.xml`, `CORE02B-Refresh-Play.xml`에 결과를 남겼다. Windows x64 `Game/Builds/TFCORE02B/TaskForce.exe`의 `-tfCore02B` 실행 검사는 골절 재발로 지속시간이 갱신되고 이동속도 감소가 중첩되지 않으며, 치료 후 30m/s로 복구하는 것을 확인했다. 종료 코드 0. Windows 세션 잠금으로 수동 화면 검수는 진행하지 못했다.

같은 변경 묶음에서 공식 GDD v0.57 §6.4.1과 AGENTS v20을 동기화했다. 스킬 발동 유형과 가상 투사체 이동속도는 문서에 반영했다.

## TF-CORE-03A 대원별 8칸 인벤토리와 장착

AGENTS v20 및 GDD v0.57 §§3, 6.1/6.2, 9.1/9.3/9.6 기준. Map01은 대원별 F1~F5 기타, F6 예비 탄창, F7 주무기, F8 방어구를 사용한다. 기존 훈련장은 보급·치료 흐름을 유지했다.

- `InventoryItems.cs`는 안정 ID·내부 Lv·분류·스택 한도·병과 호환·방어구 속성을 불변 정의에 두고, 각 소모품·탄창·장비의 개별 ID와 현재 소유자·장전 표시 상태를 `ItemInstance`로 분리한다. 같은 소모품은 슬롯당 최대 5개다. 시작 주무기는 장전 탄창 1개, F6은 예비 공통 탄창 8개, F8은 기본 방어구다.
- 기존 보급 상자와 치료 처리를 재사용한다. Map01 시작 구역에 치료제·감염치료제와 경량·강화 방어구 시험 배치를 두었다. 선택 대원에게 **Take Supply**로 가까운 상자를 습득하고 F1~F5 또는 해당 HUD 칸으로 1초 치료를 시작한다. 이동·Esc로 취소하거나 사용할 수 없는 경우 수량이 보존된다. UI가 포커스를 가진 동안 인벤토리 단축키 입력을 차단한다.
- 기본·경량·강화·특수 방어구·특수 강화복의 일반/치명 방어, 쉴드 최대치, 이동 보정은 데이터로 정의했다. 장착은 기존 02A와 방어 AP에 반영한다. 교체는 현재 쉴드를 새 최대치 이하로 유지하며 즉시 회복시키지 않는다. 해제 상태에서는 재생할 쉴드가 없다. 교체한 구 장비는 해당 보급 위치에 남기고, **Drop primary / Drop armor**로 내려놓은 장비도 기존 습득 경로로 되찾을 수 있다. 장전 상태는 장비 인스턴스에 남는다.
- HUD는 F6~F8의 현재 상태를 표시하며, 해당 키와 버튼은 아직 장비 효과를 발동하지 않는다. 주무기 분류·병과 제한·장전 여부는 구현했고, F7 전투 수치/파츠 효과와 F8 특수 활성 효과, 탄약 소모·재장전·사격 모드, 탄창박스·과적, 양도·분할·자동 정리와 전역 파밍은 후속 범위다.

Edit Mode `InventorySlotTests|SupplyCrateTests|CombatDamageTests` 9/9, Play Mode `Map01InventoryTests|Map01InjuryTests|Map01CombatDamageTests|Map01GrowthTests|InfectionFlowTests|SupplyFlowTests` 9/9. 결과는 `Game/TestResults/CORE03A-Edit.xml`, `CORE03A-Play.xml`에 있다. Map01 편성 진입, 상자 습득, 실제 입력 이벤트를 통한 F1과 Esc, UI 포커스 차단, AP와 방어구 교체·드롭·회수 시 현재 쉴드를 확인했다.

Windows x64 `Game/Builds/TFCORE03A/TaskForce.exe`에서 **Use default squad → 대원 한 명 선택 → Take Supply → F1** 경로를 사용한다. 자동 재현은 `-tfCore03A -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -logFile CORE03A-Windows.log`이다. 기존 편성 화면으로 출격하여 8칸, 예비 탄창 8개, 실제 상자 습득과 F1 HUD 칸 치료를 검사했다. Windows 잠금으로 직접 조작, 화면 배치와 한글 글립은 수동 검수가 남았다.

## TF-CORE-03B 탄창박스·양도·드롭·정리

AGENTS v20 및 GDD v0.57 §§9.1/9.6 기준. Map01의 기존 8칸 인벤토리·보급 상자·치료·장비 경로를 재사용했다.

- F1~F5 탄창박스는 개별 아이템이며 처음에 4개, 최대 15개를 담는다. 예비 물자는 빈 박스를 포함한 박스에 슬롯 순서대로 먼저 들어가고, 남는 수량은 F6으로 들어간다. 박스 사용은 내용물의 ID를 유지해 F6으로 옮기고 빈 박스를 남긴다. F6 수량만 과적을 계산한다. 기본 15개 초과분당 이동 스탯 −0.05(−0.5m/s), 가동 상태의 하한은 0.5(5m/s)다. 기동 AP·방어구·다리 골절과 합성하고 중상은 이동 불가가 우선한다. 특성 연결용 기준 20을 코드에 분리했으며 현재 적용 기준은 15다.
- 생존·미탈출 상태인 대원끼리 9m 이내에서 양도한다. 받는 대원의 호환·공간·사용 중 상태, 수량을 먼저 검증한다. F6 양도분도 받는 대원의 박스를 먼저 채운다. 장비 양도는 받는 대원의 호환 슬롯이 비어 있을 때만 처리하며 기존 바닥 장비 습득·교체는 유지한다. 드롭·양도·회수에서 개별 ID, 박스 내용물, 장전 상태를 보존한다.
- 한 대원 선택 후 슬롯을 **Give to**(클릭해 수신 대원 변경), **Drop here**, 또는 F1~F5 대상 칸으로 드래그한다. **Shift+드래그**는 수량 입력을 연다. **Sort supplies**는 요청 시에만 F1~F5를 합치고 정렬하며 F6~F8은 그대로 둔다. HUD에 분대 보유량, 예비 탄창, 과적, 빈칸을 표시한다. Map01 출격 지점 주변에 시험용 박스 두 곳과 예비 물자 한 곳을 배치했다.
- Edit Mode `InventoryLogisticsTests|InventorySlotTests|SupplyCrateTests` 13/13. Play Mode `Map01LogisticsTests|Map01InventoryTests|Map01InjuryTests|Map01GrowthTests|SupplyFlowTests` 8/8. `Game/TestResults/CORE03B-Edit.xml`, `CORE03B-Play.xml`에 기록했다. Map01 편성부터 HUD 습득·박스 사용·양도·2개 분할 드롭 및 회수까지 검증했다.

Windows x64 `Game/Builds/TFCORE03B/TaskForce.exe`에서 **Use default squad → 대원 선택 → 시험 상자 인근에서 Take Supply**로 시작한다. `-tfCore03B -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -logFile CORE03B-Windows.log` 실행 검사는 박스 습득·사용, F6 17개에서 이동속도 29m/s, 내용물 15개가 든 박스 양도를 확인했다. Windows 잠금으로 직접 조작, 한글 글립 및 최종 화면 배치는 미검수다. 예비 수량은 실제 공격·재장전·고장 시스템과 연결하지 않았다.

## TF-CORE-03C Map01 아이템 생성·파밍

GDD v0.58 §9.4 및 AGENTS v21 기준. Map01 출격 시 기존 고정 상자를 먼저 배치하고 경기 시간 0초에 소모품 100회, 이후 210초마다 75회를 추첨한다. 매 주기에 7개 지역별 5회를 먼저 예약하고 나머지를 맵 전체에서 추첨한다. 지역별 가중치 보너스는 없다. 파츠, 장비, 설치 장비는 각각 독립 10회 판정하며 GDD의 확률·가중치·수량을 유지한다. 경기 시간 900/1800초에 LV2/LV3 후보를 열고, 일반 파밍에서 실제 배치된 LV3와 발전기는 각 경기 누적 2개로 제한한다. 잠금 이후 첫 정규 추첨은 각각 1050/1890초다. LV 상한에 닿으면 남은 하위 LV 장비가 후보가 된다.

- Map01Layout의 파밍 정책과 맵 설정의 고정 보급 데이터를 분리했다. 실제 랜덤 위치는 1층에서 배치하며, 지역 추첨은 우선 지역 중심의 설정 반경 안에서 한다. 에디터의 **Edit fixed supply data / Validate fixed supplies**에서 고정 ID·수량·층·위치를 다룬다. 고정과 랜덤 모두 맵 경계·NavMesh·시작점으로 이어지는 경로·바닥·층·물과 장애물을 검증한다. 고정 장비 한 위치에는 장비 하나를 설정한다. 몬스터 처치 보상은 기존 XP이고, 미획득 물자는 다음 추첨에도 유지된다.
- 실제로 생성되는 항목은 예비 탄창, 탄창박스, 치료제, 감염치료제, 현재 주무기·방어구 정의다. 탄창박스 초기 내용물은 4개, 신규 주무기는 미장전이다. 파츠·패시브·설치 장비와 나머지 소모품은 GDD 확률표와 생성 계약만 준비했다. 미지원 추첨을 재추첨하거나 가짜 아이템으로 표시하지 않으므로 100/75회와 지역별 5회는 **추첨 보장**이다. 매 주기 실제 획득 가능한 물자 100/75개 및 지역별 5개 보장은 콘텐츠가 채워질 때까지 제한된다. 발전기 상한은 단위 테스트용 정의로 검증했다.
- Map01 표식은 기존 공유 시야를 사용하며, 습득은 기존 단일 대원·거리·인벤토리 규칙과 같은 층 여부를 확인한다. 다른 모드의 공급과 캠페인 규칙은 구현 범위 밖이다.

Edit Mode `FarmSessionTests|InventoryLogisticsTests|SupplyCrateTests` 15/15, Play Mode `Map01FarmingTests|Map01LogisticsTests|Map01InventoryTests|Map01FloorTests` 7/7. 결과는 `Game/TestResults/CORE03C-Edit.xml`, `CORE03C-Play.xml`에 기록했다. 시드별 추첨 순서, 210초 경계, 그룹 독립성, LV 게이트·누적 상한, 7지역 최소 추첨, 고정과 랜덤 배치 및 습득, 일시정지·미획득 물자 보존을 검증했다.

Windows x64 `Game/Builds/TFCORE03C/TaskForce.exe`에서 **Use default squad → 대원 한 명 선택 → 보급 표시 근처에서 Take Supply**. 자동 확인 옵션은 `-tfCore03C -tfFarmSeed 3103 -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -logFile CORE03C-Windows.log`이다. 시작·210초 구간을 검사하고 두 실행에서 같은 집계를 확인했다. 고정 7곳 외에 랜덤 상자 시작 62곳(소모품 56), 누적 111곳(소모품 102), 소모품 추첨 175회, 정의 미지원 98회(추가 그룹 포함), 유효 위치 부족 0회. 실제 탄창박스 습득 성공, 종료 코드 0. Windows 잠금으로 직접 조작, 화면 배치·한글 글립과 정규 시간 경과를 기다리는 수동 검수는 남아 있다.

공식 GDD v0.58, AGENTS v21, WORLD_STORY_DESIGN v0.5, ONLINE_COOP_DESIGN v0.5는 원문을 별도 문서 커밋에 동기화했다. 스토리 §7은 검토 초안이다.

## TF-CORE-03D 장비·파츠·소모품과 Map01 파밍

GDD v0.58 §§9.1–9.6 및 AGENTS v21 기준. 기존 8칸 인벤토리, 피해·쉴드, 이동, 공유 시야와 보급 습득을 재사용했다.

- 주무기 4분류·5개 정의에 병과 호환 및 개별 공격력·간격·사거리·탄창 용량을 연결했다. Map01의 사거리는 1m 월드 단위를 적용하고 기존 훈련 맵의 거리 체계를 유지한다. 장비 추첨에서 소총/근접/지원/정밀 분류에 40/30/15/15 가중치를 적용한다.
- 방어구 5종의 기존 장착 보정에 특수 방어구 F8을 연결했다. 독립 임시 쉴드 300을 3초 동안 먼저 소모하고, 재사용 대기 60초는 아이템 인스턴스에 유지한다. 기존 일반 쉴드는 교체로 충전하지 않는다.
- 조준경·배율 스코프·고급 조준 장치·손잡이·확장 탄창·경량 프레임에 분류별 1개 제한을 적용한다. 기타 슬롯에서 클릭하거나 F7으로 드래그해 1초 후 장착한다. 이동 또는 Esc로 취소할 수 있다. 교체 시 기존 파츠가 빈 원래 칸으로 돌아오며, 해제 시 수납 공간이 필요하다. F7 아래 장착 목록과 용량을 보여준다. 해제 버튼은 표시 순서의 첫 파츠에 적용된다. 장착 파츠는 주무기와 함께 양도·드롭된다. 무기별 호환 설정은 분리했고 현재 초기 주무기는 승인된 네 분류의 파츠를 허용한다.
- 전술 배낭·응급 의료 키트·에너지 팩·전술 통신 장비·강화 장비 모듈은 기타 슬롯을 각각 차지하고 동일 효과를 한 번만 적용한다. 과적 기준·HP/MP 재생·최대 HP/MP를 연결했다. 전술 통신 장비의 스킬 쿨타임 보정과 확장 탄창 용량은 각각 스킬 타이머/탄약 소모가 구현되기 전까지 데이터와 표시 범위다.
- 에너지 회복, 체력 강화, 기동 촉진, 방호 강화, 스태미나 회복은 0.5초 사용이다. 중복 강화 및 사용 취소·실패 시 수량을 보존한다. 기존 치료제와 감염치료제는 기존 경로를 사용한다. 조명탄과 조명총은 기타 슬롯 사용 후 지면 클릭으로 현재 공유 시야에 공개 영역을 추가한다. Map01 조명탄은 기존 설정인 반경 300m/20초, 조명총은 지정 거리 300m·반경 200m·45초·3회 소모를 적용한다. 조명총 시전 시간은 미정이어서 이 검증 경로는 유효 지점 클릭 시 적용한다. 연료는 수납만 지원한다.
- 기존 소모품/그룹 추첨, LV 게이트, LV3 누적 상한, 고정 배치 및 유효 위치 검사를 재사용한다. 수류탄·지뢰·미정 총구·설치 장비는 여전히 미지원으로 집계하며 해당 추첨을 반복하지 않는다. 설치 효과·보류 아이템, 정식 스킬/탄약 소비·재장전·사격 모드 및 온라인은 이 단계의 검증 범위 밖이다.

Edit Mode `EquipmentContentTests|FarmSessionTests|InventorySlotTests|InventoryLogisticsTests` 18/18. Play Mode `Map01EquipmentTests|Map01FarmingTests|Map01InventoryTests|Map01LogisticsTests|Map01CombatDamageTests|Map01InjuryTests` 9/9. 마지막 HUD·상태 수정 후 관련 `Map01EquipmentTests|Map01InventoryTests` 4/4. 파츠 취소·교체·수납 실패·드롭 귀속, 방어구 쉴드·CD, 성장과 상태이상 회귀, 강화 중복·시간·일시정지, 실제 상자 습득 및 조명총 범위·3회 소모를 확인했다. 테스트와 빌드 로그는 로컬 `Game/Logs/TFCORE03D-*`에 있다.

Windows x64 `Game/Builds/TFCORE03D/TaskForce.exe`에서 **Use default squad → 대원 선택 → 보급 상자 근처 Take Supply → 해당 기타 슬롯 사용 또는 F7으로 파츠 드래그**. 자동 재현 인수는 `-batchmode -nographics -tfCore03D -tfFarmSeed 3103 -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -logFile TFCORE03D-Windows.log`이다. 편성 화면과 HUD 버튼을 거쳐 무작위 파츠 획득 및 장착, 방호 강화 소비와 방어 +20을 확인했다. 시드 3103에서 고정 7곳, 랜덤 시작 96곳(소모품 88), 210초 포함 누적 170곳(소모품 156), 소모품 추첨 175회, 미지원 정의 38회(추가 그룹 포함), 위치 부족 0회, 종료 코드 0. 잠금 화면으로 직접 키·마우스 조작, 화면 배치 및 한글 렌더링은 수동 검수가 남았다.

## TF-CORE-04A 공통 스킬 실행과 예약 명령

GDD v0.58 §§5.0, 6.1, 6.3–6.4.1 및 AGENTS v21 기준. Map01의 성장 랭크·MP·상태이상·이동·HUD를 재사용한다.

- `SkillDefinition`에 랭크별 MP·쿨타임·충전수·사거리·준비·지연·지속·틱을 둔다. 자가·지점·생존 아군 대상을 구분한다. 패시브 정의는 액티브 명령에서 제외한다. 궁극기는 기존 성장 랭크와 6/11/16/20 제한을 사용한다. 현재 콘텐츠는 군사훈련 1단계 자가 응급치료이며 기본 분대에는 기존 소총수 역할을 적용한다.
- `UnitSkillOrders`는 대원별 요청, 시전, 충전과 결과를 관리한다. Shift+우클릭과 Shift+스킬 요청은 순서대로 실행된다. 지점·아군 스킬이 범위 밖이면 NavMesh 경로로 접근한 뒤 재검증한다. 경로나 대상·MP·CD 조건이 실패한 요청을 건너뛰고 다음 예약을 진행한다. 일반 이동·정지·Esc는 해당 대원의 예약과 시전을 취소한다. 다중 선택에서 Tab으로 스킬 실행 대원을 바꾼다.
- 준비와 예약 단계에서 MP를 차감하지 않고 실제 발동 시 확정한다. 시작한 쿨타임과 충전 간격은 숙련도와 전술 통신 장비의 감소분을 그 시점에 반영한다. 최초 충전은 가득 차며 충전을 한 번에 하나씩 회복한다. 랭크 상승은 진행 중인 타이머와 충전량을 초기화하지 않는다. 실제 발동 이후 중단하면 확정 비용을 유지하며 일시정지 중에는 시뮬레이션 시간이 흐르지 않는다.
- 즉발·지연·고정 지점으로 이동하는 가상 표시·지속 틱을 `SkillTiming`에서 관리한다. 자가 응급치료는 HP25와 하급 출혈·경상 해제, MP20·CD30이다. 기본 Q/W/E/R과 B 보조 전환, 상태·비용·충전·재사용 시간·실패 이유 표시는 기존 한영 HUD에 연결했다. 나머지 병과 스킬과 새 패시브 효과는 미지원 상태이며 미정 시전 수치·개별 효과는 검증용 데이터로만 다뤘다.

Edit Mode `SkillTimingTests|GrowthInvestmentTests` 8/8, Play Mode `Map01SkillTests|Map01InventoryTests|Map01FloorTests|Map01GrowthTests` 11/11. 충전 순차 회복과 기존 종료 시점 보존, 가상 시각 도달 및 지속 틱 중복 방지, UI 포커스와 F1 분리, NavMesh 예약·실패 후 진행, 일시정지, 발동 전후 취소 비용을 확인했다. 로그와 결과 XML은 로컬 `Game/Logs/TFCORE04A-*`에 있다.

Windows x64 `Game/Builds/TFCORE04A/TaskForce.exe`에서 **기본 분대 사용 → 대원 선택 → 성장의 군사훈련 1단계 투자 → 부상 대원에서 B → Q**. `-batchmode -nographics -tfCore04A -logFile TFCORE04A-Windows.log` 자동 실행은 기존 편성 화면을 거쳐 군사훈련을 해금하고 HUD에서 사용하여 HP +25, MP −20, 쿨타임 30초 및 종료 코드 0을 확인했다. Windows 잠금으로 직접 키·마우스 조작과 한글 렌더링·HUD 배치는 수동 미검수다.

## TF-CORE-04B 소총수·의무병·정찰병의 지원과 성장 스킬

GDD v0.58 §§6.1, 6.3–6.4 및 AGENTS v21 기준. TF-CORE-04A 스킬 실행과 랭크, 기존 부상·성장·이동과 보급 표식을 재사용했다. Map01 편성에 이미 정의된 정찰병을 노출했으며, 정찰병의 별도 인원 제한은 추가하지 않고 기존 분대 상한 4명을 적용한다.

- 소총수 Q 사격술 훈련은 명중 +2/4/6/8%p, 치명 확률 +5/10/15/20%p, 치명 피해 +50/100/150/200%p를 적용한다. 정찰병 Q는 명중 +2/4/6/8%p, 치명 확률 +3/6/9/12%p다. 수동 투자와 자동 성장 투자가 같은 랭크를 사용한다.
- 소총수 E와 의무병 E는 7초 동안 이동 스탯 +.05/.1/.15/.2, 공격 간격 −.05/.075/.1/.15초를 적용한다. MP30·CD45를 사용한다. 같은 강도를 다시 받으면 지속시간이 갱신되고 강한 효과가 약한 효과를 교체한다. 약한 효과는 강한 효과를 덮어쓰지 않는다. 중첩 없이 만료 시 능력치가 원복된다.
- 의무병 Q는 HP60/90/120/150과 비감염 부상 해제 효과를 사용한다. 공통 효과는 중상을 포함한다. 비용은 MP30/35/40/45·CD20이다. W는 하급·상급 감염에만 적용하며 HP10/20/30/40, MP25/30/35/40·CD25다. 군사훈련 2단계는 치료 스킬 회복 +20%, 3단계는 자연 MP 재생 +0.5/s를 적용하고, 1단계 자가 응급치료는 기존 B → Q 경로를 사용한다.
- 의무병 Q·W·E의 아군 사용 거리와 시전 준비시간은 미정이다. 이번 플레이 입력은 자기 대상과 04A 공통 기본 타이밍을 사용한다. 아군 클릭·접근 시전은 범위가 확정되면 연결한다. 중상 아군 치료, 사망·탈출 대상 거부는 치료 효과 계층에서 확인했으며, 중상 아군 치료를 플레이 조작에서 실행할 수 있는 단계는 아니다.
- 정찰병 E는 반경 250/300/350/400m에서 미획득 물자의 레이더 표식을 별도로 표시한다. 활성 상태에서 초당 MP1을 소모하고 기존 자연 MP 재생은 계속 적용한다. 일시정지 중 소모가 멈추며 MP 고갈·사망·탈출·행동 불가 시 꺼진다. 일반 시야·은신 탐지·습득 거리는 기존 판정을 유지한다.

Edit Mode `ClassSkillDataTests|SkillTimingTests` 6/6, Play Mode `Map01ClassSkillTests|Map01SkillTests|Map01AutoGrowthTests|Map01InjuryTests` 10/10. 랭크별 수치, Q·W 치료 범주, 훈련 효과, 자동 투자, 각성제 재부여·만료, 레이더 거리·토글·일시정지·고갈, QWER/B와 기존 단축키 분리를 확인했다.

Windows x64 `Game/Builds/TFCORE04B/TaskForce.exe`에서 Map01 출격 후 성장에서 해당 스킬을 투자한다. 자동 실행 인수는 `-batchmode -nographics -tfCore04B -tfFarmSeed 3103 -logFile TFCORE04B-Windows.log`이다. 세 병과를 편성해 의무병 Q HP +60·MP −30·CD20, Q/W의 부상·감염 분리, E 이동·공격간격 보정, 정찰병 E 실제 보급 탐지와 토글, 시뮬레이션 2초간 MP2 소모를 확인했다. Windows 실행 종료 코드 0. 결과 XML과 로그는 로컬 `Game/Logs/TFCORE04B-*`에 보관했다. 잠금 상태에서 직접 키·마우스 조작과 한글·표식 렌더링은 수동 미검수다.

## TF-CORE-04C 의무장교 1m 아군 치료·소생

GDD v0.59와 AGENTS v22 기획실 원문을 동기화했다. 04A의 이동·시전 예약, 04B의 치료·각성제 효과와 인벤토리 이전을 재사용했다.

- 의무장교 Q·W·E는 키 입력 후 생존 아군을 클릭하면 지정된다. 키를 다시 누르거나 자신을 클릭해 자기 대상으로 사용할 수 있다. R은 시체 표식을 지정한다. Shift로 이동과 스킬을 예약한다. 아군과 시체의 실제 월드 거리 1m 이내, 같은 층, 직접 접근 가능한 구간에서만 발동한다. 범위 밖에서는 NavMesh 경로로 이동하고 대상 위치가 바뀌면 재검사한다. 취소, 경로 실패, MP 부족, 이미 소생했거나 탈출한 대상은 비용을 확정하지 않는다. 기존 스킬 타이밍을 사용했으며 새 시전 준비값은 지정하지 않았다.
- Q는 중상을 포함한 비감염 부상을 해제하고 HP를 회복한다. W는 감염을 해제하고 해당 HP를 회복한다. E는 기존 각성제 규칙을 유지한다. R은 기존 Lv6/11/16/20 해금, MP80/90/100/110, 기본 CD180초, 최대 HP의 25/40/55/70%를 적용한다. 소생 시 MP·쉴드 0, 스태미나 최대, 상태이상 해제로 시작한다. 동일 대원 객체와 ID, 편성, 성장, 남은 인벤토리를 유지한다. 사망 중에는 게임 시간으로 스킬 충전 및 기존 장비 쿨타임이 흐르고 자연재생은 중지된다. 경기 일시정지 중에는 게임 시간이 멈춘다.
- 시체 표식과 남은 물품은 소생할 때까지 유지한다. 시체를 우클릭하면 기존 인벤토리 이전 범위인 9m로 접근하여 호환 물품 하나를 실제로 옮긴다. 수신 슬롯이 가득 찼거나 호환되지 않으면 시체에 남는다. 옮겨진 인벤토리 인스턴스는 소생 시 되돌아오지 않는다. Map01의 분대 등록은 유지하며 별도 숫자키 부대 저장 기능은 이 단계의 구현·검증 범위 밖이다.

Edit Mode `ClassSkillDataTests|SkillTimingTests|InventoryLogisticsTests` 15/15. Play Mode `Map01RevivalTests|Map01SkillTests|Map01ClassSkillTests|Map01FloorTests` 14/14. 정확히 1m와 1m 초과, NavMesh 접근과 목표 이동, Shift, 층 분리, 취소와 MP 부족, 유효하지 않은 시체, 사망 중 쿨타임과 일시정지, 회수 물품 인스턴스 및 소생 후 상태를 확인했다.

사용 중인 기존 빌드와 별개인 Windows x64 `Game/Builds/TFCORE04C/TaskForce.exe`를 생성했다. `-batchmode -nographics -tfCore04C -tfFarmSeed 3103 -logFile TFCORE04C-Windows.log` 자동 실행에서 Map01 편성 → HUD 대상 지정 → 접근 치료 → 시체 표식 선택 및 물품 회수 → 접근 소생을 통과했다. 로그의 3자리 거리 표기는 치료 1.000m, 소생 1.000m이고 소생 직후 HP75, MP0, 쉴드0이다. 종료 코드는 0이었다. 테스트 결과와 빌드 로그는 로컬 `Game/Logs/TFCORE04C-*`에 있다. 이 실행은 비그래픽 자동 검증이며 직접 키·마우스 조작 및 한글·표식 렌더링은 미검수다.

## TF-CORE-04D 이동 반응성과 우클릭 습득

GDD v0.60 및 AGENTS v23 기획실 원문을 동기화했다. 대원의 이동 명령은 기존 NavMesh 경로 적용과 첫 수평 이동 스텝부터 현재 속도 상한을 사용한다. 유한한 높은 가속도로 속도 램프를 없앴고, 보행·달리기 등 기존 능력치 계산과 회전·회피·감속·정지는 NavMesh 경로에서 계속 적용된다. 일반 다중 이동은 기존대로 모든 대상 경로를 먼저 계획한다. 유효 경로를 계획할 수 없는 대상이 있으면 그룹 전체의 새 이동 적용을 보류하는 계약을 유지했다.

Map01 바닥 물품 표식을 우클릭하면 활성 대원만 기존 3.5m 습득 범위로 경로를 따라 접근한다. 이미 범위 안이면 즉시 시도한다. 표식 선택에 기존 시야·아이템 레이더와 표시 층을 적용하고, 실제 습득 때는 층·거리·물품 상태·수납 가능 여부를 다시 확인한다. 같은 상자에서 장비 교체로 내용물이 바뀌었어도 이전 명령은 새 내용물을 가져가지 않는다. 경로 실패·가득 찬 인벤토리·기습득은 기존 물품 소유권을 보존하고, Esc나 같은 대원에 대한 새 수동 명령으로 접근을 취소할 수 있다.

Edit Mode `SupplyCrateTests|InventoryLogisticsTests|InventorySlotTests` 13/13 및 Play Mode `Map01MovementPickupTests|Map01PreviewTests|Map01RevivalTests|Map01InventoryTests|RtsPrototypeTests` 28/28 통과. 실제 입력 시스템으로 우클릭과 Esc, 거리 내 즉시 및 거리 밖 습득, 다중 선택에서 활성 대원만 이동, 레이더·층 표시, 상자 내용 변경, 실패와 취소 후 소유권 보존을 확인했다.

기존 빌드와 별개로 Windows x64 `Game/Builds/TFCORE04D-QA/TaskForce.exe`를 생성했다. `-batchmode -nographics -tfCore04D -tfFarmSeed 3103 -logFile TFCORE04D-QA-Windows.log` 자동 실행에서 60Hz 고정 게임 시간 기준 입력 처리 진입부터 경로 적용까지 벽시계 9.337ms, 첫 수평 이동까지 벽시계 32.618ms·게임 시간 33.333ms(2프레임)를 기록했다. 첫 수평 이동 속도는 30.000m/s였고, 299.995m를 게임 시간 10.017초에 이동했다. 두 대원 이동의 첫 수평 속도는 30.003/29.998m/s였다. 정지·접근 습득·빈 상자 재습득 거부를 포함해 종료 코드 0이었다. 경로 검증과 NavMesh 스텝을 기다리는 시간은 남으며, 이전 설정 30m/s÷16m/s²의 약 1.88초는 가속 구간 계산값이다. Windows 계측에서 수직 NavMesh 스냅을 제외했다. 수치는 헤드리스 게임 입력 처리 기준이며 물리 마우스 입력 지연·수동 조작·화면 표식은 미검수다.

## TF-CORE-04E 집단 응급처치·통신망 구축·공유 조명탄

GDD v0.60 §6.4와 AGENTS v23 기준. 기존 랭크/보조창, 치료·부상 해제, 쿨타임 확정 및 공유 시야 영역을 재사용했다. Map01 편성에 통신병을 추가하고 기존 분대 총원 상한 4명을 적용했다.

- 의무장교 군사훈련 4단계 **B → W**는 발동 순간 30m 안의 생존·미탈출 아군에게 HP40 회복을 적용하고 하급 출혈과 경상을 해제한다. 치료술 숙련 +20%가 함께 적용되면 HP48이다. MP60, 기본 CD90초다. 단일 치료의 1m 접근 경로는 그대로 사용한다.
- 통신병 Q는 랭크별 명중 +2/4/6/8%p와 치명확률 +3/6/9/12%p다. W는 MP30, 기본 CD60초이며 검증안으로 발동 순간 시전자를 포함한 60/90/120/150m 범위의 생존·미탈출 아군에게 30초간 스킬 CD −10%를 부여한다. 같은 효과를 겹쳐 적용하면 강도를 합산하지 않고 지속시간을 갱신한다. AP 숙련도·통신 장비와의 감소율은 합산하며 발동 시 확정한 쿨타임은 이후 버프 부여·만료로 바뀌지 않는다. 발동 시 수신자 기준의 검증안이며 이동 추적이나 지속 영역 적용 규칙은 후속 확정 대상이다.
- 통신병·소총수 군사훈련 2단계 **B → W**는 300m 내 지정 지점에 반경 300m, 20초의 평면 공유 시야를 추가한다. MP20, 기본 CD40초이며 인벤토리 물품을 소모하지 않는다. 범위 밖 접근·취소는 공통 스킬 명령을 사용한다. 통신병 군사훈련 1단계 자가 응급치료를 유지하고 3단계에 자연 MP 재생 +.25/s를 연결했다. 통신병 E·R 및 군사훈련 4단계 상세는 이 단계의 범위 밖이다.

Edit Mode `SupportSkillDataTests|SkillTimingTests|ClassSkillDataTests|FlareVisionTests` 15/15. Play Mode `Map01SupportSkillTests|Map01SkillTests|Map01ClassSkillTests|Map01RevivalTests|Map01FloorTests|Map01EquipmentTests` 19/19. 범위 경계·해금·부상 구분, 사망/탈출 제외, 통신망 재부여·만료와 기존 쿨타임 유지, 조명탄 취소·일시정지·공유 시야를 검사했다.

기존 빌드와 별개인 Windows x64 `Game/Builds/TFCORE04E/TaskForce.exe`에서 `-batchmode -nographics -tfCore04E -tfFarmSeed 3103 -logFile TFCORE04E-Windows.log`로 자동 실행했다. Map01 편성과 HUD 명령으로 집단 회복 HP48·MP60, 하급 출혈·경상 해제와 감염 유지, 통신망 30초·시전자 첫 CD60초·수신자 배율 .90, 조명탄 공유 시야 및 버프 중 조명탄 CD36초를 확인했다. 종료 코드 0. 실행 결과는 로컬 `Game/Logs/TFCORE04E-*`에 있다. 화면 렌더링과 직접 키·마우스 조작은 수동 미검수다.


## TF-CORE-04F 병과 패시브 및 공통 보조 스킬

GDD v0.61 §6.4·§7.4와 AGENTS v24를 적용했다. 기존 명중·피해 판정, 병과별 SP 투자, 이동, 시간, 공유 시야, 한영 HUD를 재사용했다. Map01 편성에 기관총병·스나이퍼·진압병을 추가했다. 병과가 늘어난 편성 버튼은 최대 4열로 배치했다.

- 기관총병 Q는 명중 시 이동속도 5/10/15/20%, 진압병 Q는 10/15/20/25%를 감소시킨다. 기본 지속시간은 2초이고 LV3는 1초, LV4는 0.5초다. 강한 효과를 유지하고 같은 강도의 재명중에서 시간을 갱신한다. 약한 효과는 기존 시간에 영향을 주지 않는다. MISS에는 적용되지 않고 재사용한 적의 이동속도는 초기화된다.
- 기관총병 W의 재장전 시간 감소 10/20/30/40%는 공통 시간 계산과 HUD에 연결했다. 재장전 실행 기능은 후속이다. E는 일반 공격 기본 피해 10/20/30/40% 증가를 10초간 적용한다. MP30 및 기본 CD45초를 기존 공통 스킬 경로로 처리한다. 2단계 포복 숙련은 포복 중 치명 피해 +50%p다.
- 스나이퍼 Q는 명중 +3/6/9/12%p, 치명 확률 +5/10/15/20%p, 치명 피해 +100/200/300/400%p다. 군사훈련 2단계 B→W 쌍안경은 지정거리 600m, 공개 반경 200m, 5초, MP20, 기본 CD20초다. 기존 조명탄의 임시 공유 시야를 활용한다.
- 진압병 군사훈련 2단계는 최대쉴드 +20이다. 기관총병·소총수·진압병 3단계 특급전사는 최대 스태미나 +20 및 이동스탯 +0.1(1m/s)이다. 최대치 증가분은 기존 재생으로 채운다. 공유 성장 데이터에 재블린 3단계와 정찰병 4단계 배정을 반영했다.

Edit Mode `SuppressionStrengthAndFirepowerFollowSkillRank|SuppressionKeepsApprovedMonsterGradeDuration|ClassSkillDataTests|SupportSkillDataTests|FlareVisionTests` 19/19. Play Mode `Map01CombatPassiveTests|Map01SupportSkillTests|Map01ClassSkillTests|Map01RevivalTests`에서 12개 통과 후 HUD 갱신을 기다리도록 테스트 순서를 수정했다. 해당 테스트만 다시 실행해 1/1 통과했으며 전체 대상 13개 중 미통과는 없다. 자동 검증은 타격·MISS, 둔화 강도와 갱신·만료 및 풀 재사용, 포복 해제, 훈련 후 스탯, MP·CD, 일시정지·만료·사망·탈출, 600m 지정 경계 및 공유 시야를 확인했다.

Windows x64 `Game/Builds/TFCORE04F/TaskForce.exe`를 빌드했고 `-batchmode -nographics -tfCore04F -tfFarmSeed 3103 -logFile TFCORE04F-Windows.log` 자동 실행이 종료 코드 0을 반환했다. Map01 편성 및 HUD 스킬 버튼으로 출격하여 MISS, 강한 둔화 10%, 화력 강화 1.10배·MP30·CD45초, 쌍안경 공개, 이동·스태미나·쉴드 증가를 확인했다. 수동으로는 Map01에서 3병과를 편성한 뒤 SP를 투자하고, 기관총병 E 및 스나이퍼 B→W를 사용한다. 로그는 로컬 `Game/Logs/TFCORE04F-*`에 있다. Windows 잠금 상태로 실제 키·마우스 조작, 한글과 QHD 화면 검수는 미검증이다.


## TF-CORE-04G 정찰병 은신·탐색 레이더·도약

GDD v0.61 §5.0·§6.4·§7.2·§8.4 및 AGENTS v24 기준. 기존 공통 스킬 큐, 피해 판정, 시야 표식, Map01 설치 가능 지형 및 NavMesh를 재사용했다. 주요 변경은 `ClassSkills.Support.cs`, `Combatant.ClassSkills.cs`, `Combatant.cs`, `Encounter.SupportSkills.cs`, `MapFloorRules.cs`와 스킬 HUD·Map01 실행 검증 경로다.

- 군사훈련 2단계 B→W는 은신을 켜고 끈다. 켜진 상태에서 초당 MP 1을 사용한다. 명중 여부와 관계없이 공격 시 드러나며, 마지막 공격 1초 뒤 다시 숨는다. OFF·MP 고갈·사망·탈출 시 해제한다. 일시정지 중에는 소모·재은신 시간이 멈춘다.
- 적 감지 반경은 개체 정의에 있다. 생존 중인 감지 개체가 은신 대원을 범위 내에서 감지하면 기존 적 진영 표적 판정이 공유한다. 범위 이탈이나 감지 개체 제거 뒤에는 표적 자격을 다시 검사한다. 현재 Map01 일반 감염체에는 감지 능력을 추가 배정하지 않았으며, 공유와 해제는 200m 감지 시험 개체로 검증했다.
- W 탐색 레이더는 정찰병 현재 위치의 설치 허용 발판에만 배치한다. 별도 거리 수치는 정하지 않았다. 기존 설치 면적과 중복·층 검사를 재사용하며, 만료 시 해당 위치에 다시 설치할 수 있다. 반경 600/700/800/900m, 지속 120/130/150/180초, MP30·기본 CD60초다. 아군 표식에 남은 시간이 표시되며 레이더는 적의 공격 대상으로 등록되지 않는다. 이 탐지로 얻은 적 표적 정보는 분대에 공유한다. 일반 지형 시야와 E 아이템 레이더는 각자 기존 판정을 사용한다.
- R 도약은 랭크별 100/150/200/250m, MP40·기본 CD34초다. 같은 층의 맵 경계 안에서 평탄한 발판과 NavMesh 착지 지점을 확인한다. 최대 거리 밖은 실패 처리하며 Shift 명령 예약과 취소는 기존 큐를 사용한다. 수직 이동과 낙하 피해 정책은 별도로 남겼다. 군사훈련 3단계 B→E는 600m 이내 지점에 반경 200m 시야를 5초 동안 공개한다. MP20·기본 CD20초다. 4단계는 공통 특급전사 효과를 재사용한다.

Edit Mode `ClassSkillDataTests|SupportSkillDataTests|SkillTimingTests|FlareVisionTests|SquadVisionTests` 20/20. Play Mode `Map01ReconTests|Map01ClassSkillTests|Map01CombatPassiveTests|Map01SupportSkillTests|Map01SkillTests|PlacementChecksFootprintFloorSupportAndExistingMarkers` 17/17. 정찰병 은신·도약 사례를 추가 보강해 탐지 이탈, 사망·탈출, MP 고갈 및 MP 부족 시 무소모를 해당 케이스로 재검증했다.

별도 Windows x64 `Game/Builds/TFCORE04G/TaskForce.exe`에서 `-batchmode -nographics -tfCore04G -tfFarmSeed 3103 -logFile TFCORE04G-Windows.log`를 실행했다. Map01 편성·출격, 탐색 레이더 배치 MP30, 기존 E 아이템 레이더, 은신, 보조 쌍안경 슬롯, 도약 MP40·CD34초를 확인했고 종료 코드는 0이었다. 자동 실행에서는 쌍안경 슬롯 연결을 확인했으며 기존 쌍안경 범위 효과는 선별 Play Mode에서 검증했다. 실제 키·마우스 조작과 화면 표시는 잠긴 Windows 세션으로 미검증이다. 수동 확인은 정찰병을 편성하고 SP를 투자한 뒤, 1층 설치 허용 발판에서 W, 보조 B→W·B→E, 같은 층 유효 지점에서 R을 사용한다. 로그는 `Game/Logs/TFCORE04G-*`에 있다.


## TF-CORE-04H 비전투 설치물 기반

GDD v0.61 §6.4·§9.7과 AGENTS v24 기준. 기존 Map01 설치 가능 지형, 공통 스킬 준비·취소, 인벤토리 인스턴스, 파밍 정책과 분대 공유 시야를 사용했다. 설치물 상태는 `InstalledStructure.cs`, 배치·수리·충전·회수는 `Encounter.Installations.cs`, 배치 검사는 `MapFloorRules.cs`, 선택 상태와 조작은 `PrototypeHud.Installations.cs` 및 기존 입력에 연결했다.

- 공병 Q 바리케이드는 2초 준비 후 HP500/750/1000/1250, MP25 및 기본 CD15초를 적용한다. 공병마다 동시에 3개까지 유지하며 해체·파괴 후 자리가 복구된다. 아이템 바리케이드는 HP500, 설치 2초다. 같은 층·유효 지형과 지면 전체 발판·맵 경계·설치물 중복을 검사한다. 미확정 배치 거리는 추가하지 않았다. 설치 조준 중 R로 45°씩 회전하며, 방향과 배치 가능 여부를 표시한다. 이동 또는 Esc로 취소하면 준비 중인 스킬 자원과 아이템을 보존한다.
- 조명기구는 HP200, 설치 2초, MP300/300이다. ON은 초당 MP1 소모, OFF는 초당 1.5MP 회복이며 잔량 0에서 자동 OFF한다. 같은 층 전방 400m를 공유 시야에 합친다. 전체 부채꼴 각도 90°는 검증용 임시값이다.
- 발전기는 HP400, 설치 3초, 에너지100/250 및 초당 1.5 회복이다. 충전 명령을 받은 9m 안 대원에게 총 10MP/s를 균등 분배하고, 각 대원의 최대 MP와 발전기 잔량을 넘기지 않는다. 이동·취소·거리 이탈·잔량 고갈에서 충전이 종료된다. 기존 생성 가중치는 유지하며 고정 배치와 파밍을 합산해 경기 중 발전기를 최대 2개 생성한다.
- 설치물은 자연 HP1/s 회복이며 HP0에서 기능과 배치 점유를 해제한다. 아이템 설치물을 9m 이내에서 회수하는 데 2초가 필요하고 완료 시 HP가 절반 이상이어야 한다. 원래 아이템 인스턴스 및 현재 HP·MP를 보존한다. 공병 스킬 설치물 해체는 MP 반환 없이 끝난다. 독립형 설치물은 소유자가 사망하거나 탈출해도 유지된다.
- 공병 B→W 수리는 9m 내 아군 설치물에 HP50/s 및 MP1/s를 적용한다. 군사훈련 3단계는 공병이 신규 설치하는 설치물 최대 HP를 20% 높인다. 이미 회수한 아이템의 최대치와 현재치는 재설치할 때 보존한다. 대상 자동 탐색·수리와 전투 AI의 자동 시설물 표적 지정은 후속이다. 피해 및 파괴 처리는 게임 API와 테스트에서 검증했다.

Edit Mode `ClassSkillDataTests|FarmSessionTests|InventorySlotTests|SkillTimingTests` 18/18. Play Mode `Map01InstallationTests|PlacementChecksFootprintFloorSupportAndExistingMarkers|Map01FarmingTests|Map01InventoryTests|Map01ReconTests|Map01SkillTests` 대상 14개 검증을 마쳤다. 최종 실행에서 13개 통과 후 공병 쿨타임 비교에 부동소수점 허용오차만 적용해 해당 케이스를 1/1 재통과했다. 배치 실패·중복, 취소 후 자원 보존, 파괴와 슬롯 복구, 회수·재설치 HP 보존, 수리, 조명 자동 OFF·방향, 발전기 균등 충전 및 소유자 사망 뒤 유지를 확인했다.

Windows x64 `Game/Builds/TFCORE04H/TaskForce.exe`에서 `-batchmode -nographics -tfCore04H -tfFarmSeed 3103 -logFile TFCORE04H-Windows.log`를 실행했다. Map01 공병 편성, Q 준비와 바리케이드 설치, 설치물 HUD 조명 켜기와 정면 시야, HUD 발전기 충전으로 1초간 MP10 전달을 확인했다. 종료 코드 0. 실습 시 Map01 공병을 편성하고 Q에 SP를 투자한 뒤 설치 허용 발판을 조준한다. 파밍으로 획득한 설치 아이템은 해당 F 슬롯을 사용한다. 설치물을 클릭하면 조명, 충전, 회수와 취소 버튼을 확인할 수 있다. 실제 마우스·키 입력 및 회전 프리뷰 화면은 수동 검수하지 않았다. 로그는 로컬 `Game/Logs/TFCORE04H-*`에 있다.


## TF-CORE-04I 장전탄·재장전·게임 내 확률 고장

GDD v0.61 §5·§6.1·§9.1·§9.2와 AGENTS v24 기준. 기존 F6 예비 탄창, 장비 인스턴스, 일반 공격 판정, 공통 보조 입력, 선택 대원 HUD를 사용했다. `Combatant.Magazine.cs`에서 재장전·고장 해제의 진행 상태를 관리하며, 장전탄과 고장 여부는 장비 인스턴스가 유지한다.

- 시작 시 가상 장비별 탄창 1개를 가득 장전하고 F6 예비 탄창 8개를 지급한다. 게임 기본 공격은 명중 여부와 무관하게 장전탄 1개를 쓴다. 장전탄이 떨어졌을 때 예비가 있으면 자동으로 재장전한다. 장비 교체·드롭·양도는 같은 인스턴스의 장전 상태와 고장 여부를 보존한다.
- B→R 수동 재장전은 완료 시 예비 탄창 1개를 교체하며 잔탄은 버린다. 가득 찼거나 예비가 없거나 고장 상태면 시작하지 않는다. 같은 대원의 타이머는 한 번에 하나만 실행한다. 기본 재장전은 게임 데이터 기준 기본 소총 1.5초, 경량소총 1.3초, 기관총 3초, 저격총·샷건 2초다. 기관총병 W 단계별 시간 감소 10/20/30/40%를 시작 시점에 반영한다. 기존 확장 파츠는 장전 용량 +20을 적용하며, 탈착 시 기존 잔탄을 보존하되 용량을 넘는 분량은 제한한다. 기존 AP 숙련과 통신 효과는 스킬 쿨타임에 적용된다. 별도의 확정 재장전 시간 파츠는 현재 게임 데이터에 없다.
- 공격 시 가상 고장 확률은 3%다. 고장 상태에서는 피해가 발생하지 않으며 B→X 또는 고장 해제 버튼으로 2초 게임 타이머를 진행한다. 내구도나 정비 묘사는 없다.
- 프로토타입 세부 정책은 고장으로 중단된 공격에서 장전탄을 보존하고, 재장전 교체와 예비 차감을 완료 시점에만 수행하는 방식이다. 새 명령·취소·장비 교체·중상·사망·탈출로 미완료 작업이 취소되며 탄을 그대로 보존한다. 일시정지에서는 타이머가 멈춘다. 점사·연사 전환 및 별도 자동 전투는 후속이다.

Edit Mode `InventorySlotTests|InventoryLogisticsTests|SkillTimingTests` 16/16. 관련 Play Mode `Map01CombatPassiveTests|Map01ReconTests|Map01InventoryTests|Map01LogisticsTests|Map01SkillTests|Map01InstallationTests` 16/16 및 `Map01MagazineTests` 4/4. 신규 테스트는 명중 실패 시 탄소모, 3% 경계, 고장 차단·해제, 일시정지, 자동 장전, 기관총병 W 4단계 1.8초, 장전 전후 취소·부족·가득 찼을 때·동시 요청, 장비 교체·예비 인출·중상·사망·탈출을 확인했다.

별도 Windows x64 `Game/Builds/TFCORE04I/TaskForce.exe`에서 `-batchmode -nographics -tfCore04I -tfFarmSeed 3103 -logFile TFCORE04I-Windows.log`를 실행했다. Map01 기관총병 편성·출격, 시작 HUD 100/100 및 예비 8, 장전탄 소모, B→R 재장전 2.70초, 취소 후 자원 보존, 재실행 완료 후 100/100 및 예비 7, 고장 차단과 버튼 해제 2.00초를 확인했다. 장전 및 해제 완료는 실제 게임 시간 진행으로 검증했고 종료 코드는 0이었다. 수동 실행은 기관총병을 편성해 W에 SP를 투자하고, 기본 공격 후 B→R, 게임 중 고장 시 B→X를 사용한다. Windows 세션이 잠겨 실제 키·마우스 및 HUD 화면은 수동 검수하지 않았다. 로그는 `Game/Logs/TFCORE04I-*`에 있다.


## TF-CORE-04J 대장 오라

기획실 GDD v0.61 §3.1·§6.1과 AGENTS v25를 기준으로 작업했다. Map01 편성에서 지정한 대장 한 명을 기존 분대 상태에 연결한다. 판정은 현재 3D 월드 거리 200m 이하이며, 범위를 벗어나거나 대장·수혜 대원이 사망 또는 탈출하면 해제된다. 대장 소생 후 범위 안에서 다시 적용한다. 새 대장 선출 정책은 추가하지 않았으며, 자기 적용이 미확정이어서 검증판에서는 대장 자신을 수혜 대원에서 제외했다. 판정은 분대 인원 상한에 의존하지 않는다. Map01 기존 편성 상한은 4명이다.

- 소총수 일반 공격력 +20%, 의무병 HP 자연회복 +1.5/s, 스나이퍼 치명타 확률 +5%p·치명타 피해 +20%p, 정찰병 시야 +50m, 진압병 방어 +5를 실제 해당 계산에 적용했다. 재블린 스킬 피해 +20%는 정의와 조회 경로를 추가했다. 현재 재블린 공격 스킬은 구현되어 있지 않아 실제 스킬 피해에는 아직 적용할 실행 경로가 없다.
- 통신병 스킬 CD −5%와 기관총병 재장전 시간 −10%는 각 타이머를 시작할 때 반영한다. 범위 출입과 사망은 이미 진행 중인 타이머를 변경하지 않는다. 화력 강화·통신망·기관총병 W·방어 강화처럼 같은 수치에 대한 효과는 가장 높은 값만 적용한다. AP·장비의 기존 상시 능력치와 서로 다른 효과는 기존 계산에서 유지한다.
- 공병 대장 범위의 아군 설치물은 기존 공학 숙련을 포함한 기본 최대 HP를 기준으로 최대 HP +10%를 받는다. 진입 순간 현재 HP는 증가하지 않는다. 범위 이탈 시 기본 최대치로 제한하고 아이템 회수·재설치에는 기본 최대 HP 및 이를 넘지 않는 현재 HP만 보존한다. 오라 출입이나 회수 반복으로 최대치를 중복 얻을 수 없다.
- 기존 스킬 HUD에 대장 오라 제공·수혜 상태를 표시하고 공병 오라는 설치물 선택 HUD에 표시한다. `LeaderAura.cs`, `Encounter.LeaderAura.cs`, `Combatant`의 기존 능력치 경로, `InstalledStructure.cs`를 사용한다. 재블린을 기존 Map01 편성에 연결했다.

Edit Mode `LeaderAuraTests|SupportSkillDataTests|SkillTimingTests|InventorySlotTests|CombatDamageTests|SquadVisionTests` 19/19. Play Mode `Map01LeaderAuraTests|Map01SupportSkillTests|Map01CombatPassiveTests|Map01ReconTests|Map01InstallationTests|Map01MagazineTests|Map01RevivalTests` 대상 24개를 검증했다. 설치물의 기존 규칙 테스트는 공병 오라와 분리하도록 대장을 변경했고, 통신망 시간 판정에 허용오차를 적용했다. 해당 회귀 필터 4/4 통과. 새 오라 테스트는 편성 지정, 200m·201m, 소생·사망·탈출, 피해와 방어의 최고 효과, 치명·회복·시야 수치, CD·재장전 스냅샷, 설치물 회수 시 임시 HP 제외를 확인했다.

Windows x64 `Game/Builds/TFCORE04J/TaskForce.exe`에서 `-batchmode -nographics -tfCore04J -tfFarmSeed 3103 -logFile TFCORE04J-Windows.log` 자동 실행을 확인했다. Map01 기관총병 대장·소총수 편성과 출격, 오라 HUD, 200m 안의 재장전 1.35초, 201m에서 오라 해제와 시작한 타이머 유지, 예비 탄창 차감, 대장 사망 후 비활성 및 소생 후 재적용을 확인했다. 종료 코드 0. Windows 세션이 잠겨 키·마우스와 HUD 화면은 수동 검수하지 않았다. 로그는 `Game/Logs/TFCORE04J-*`에 있다.


## TF-CORE-04K 공통 특성 및 저장 분리

기획실 GDD v0.63·AGENTS v26 원문을 동기화했다. §4의 공통 특성 6종은 불변 정의와 안정 ID를 공유하고, 대원별 장착·발동·쿨타임은 각 경기 상태로 보관한다. 편성의 특성 화면과 기존 분대 프리셋을 재사용했다. 해금 XP 잔액·구매는 별도 버전의 로컬 계정 기록이며, 프리셋은 대원당 최대 두 개의 장착 ID를 저장한다. 중복 및 미해금 선택을 검사하고 기존 특성 없는 프리셋도 읽는다. 경기 XP와 영구 해금 XP는 분리한다. 경기 종료 시 해금 XP 지급은 후속 회차 개입 지점으로 남겼으며, 자동 검증에서는 저장을 건드리지 않는 임시 계정 잔액을 사용했다.

- 구사일생은 치명적 HP 피해에서 HP1을 한 경기 한 번 보장한다. 소생해도 사용 이력을 유지한다. 기존 중상 타이머 만료의 사망 판정은 유지한다.
- 위기탈출은 HP 20% 이하에 진입했을 때, 중상 상태가 아니고 스태미나가 부족하면 100%로 회복한다. CD120초다. 지속 저체력 상태에 머물 때의 재발동은 경계를 다시 넘은 경우로 제한한 임시 검증 정책이다.
- 재빠른 손은 유효한 재장전을 즉시 완료하고 CD60초가 시작된다. 가득 찼거나 예비 탄창이 모자란 경우에는 발동하지 않는다. 이후에는 기존 장전 타이머를 사용한다.
- 에너지 순환은 다음에 실제 MP를 쓰는 성공한 스킬의 MP를 절반으로 적용하고 CD60초가 시작된다. 홀수 MP는 올림을 사용한다. 취소·효과 불가·MP 비용 0 요청은 발동을 소비하지 않는다.
- 생존 본능은 실제 적용 가능한 상태이상 한 번을 차단하고 CD90초가 시작된다. 이미 적용된 상태이상의 잔여 시간과 피해는 기존 로직이 처리한다.
- 자원 회수는 새 탄창박스를 처음 인벤토리에 받는 대원에게 탄창 2개를 박스 안에 추가한다. 박스 상한 15를 유지하며, 같은 개체를 양도하거나 주웠을 때 또 지급하지 않는다. F6으로 꺼내기 전까지 예비 수량은 그대로다.

통신병 W의 승인된 설치형 통신타워 지속 오라 전환과 R의 가상 효과는 문서에 반영했다. W의 타워 HP·설치 거리·시전 시간·동시 설치 수·만료 시 외형과 R의 사용 거리·효과 간격·범위 중복 판정·연출은 후속 확인 항목이다. v26의 병과 슬롯과 공용 스킬 정의 자산 분리는 향후 기능 단위로 적용하며, 이번 구현에서는 공통 특성 정의와 개별 런 상태 분리에 적용했다.

Edit Mode `CommonTraitTests|SquadFormationTests|AutoGrowthTests|InventorySlotTests|SkillTimingTests` 21/21. Play Mode `Map01TraitTests|Map01MagazineTests|Map01InjuryTests|Map01InventoryTests|Map01SkillTests|Map01AutoGrowthTests|FormationFlowTests` 19/19 및 피해 시점의 HP 경계를 보강한 `Map01TraitTests|Map01InjuryTests` 재검증 5/5. 동일 정의를 장착한 별도 대원의 쿨타임 독립, 기존 프리셋 호환, 해금과 장착 검증, 사용 취소·중상·소생, 쿨타임 경계, 중복 탄창박스 차단을 확인했다.

별도 Windows x64 `Game/Builds/TFCORE04K/TaskForce.exe`에서 `-batchmode -nographics -tfCore04K -tfFarmSeed 3103 -logFile TFCORE04K-Windows.log`를 실행했다. 임시 계정으로 편성에서 재빠른 손과 에너지 순환을 해금·장착하여 출격했고, HUD 표시, 즉시 재장전 뒤 예비 7, 자가 응급치료 MP20→10 및 두 특성의 CD60초를 확인했다. 종료 코드 0. Windows 세션이 잠겨 실제 키·마우스 입력과 화면 가독성은 수동 검수하지 않았다. 로그는 `Game/Logs/TFCORE04K-*`에 있다.


## TF-CORE-04L 공용 스킬 정의와 병과 슬롯 자산

GDD v0.63 §1.3과 AGENTS v26 기준. 자가 응급치료를 `Resources/Skills/SelfAid.asset`으로 옮겼다. 안정 ID `self-aid`, 효과 유형, MP·CD·충전·랭크 및 회복량, 현지화 키와 선택적 아이콘 참조를 정의에 보관한다. 실제 치료와 상태이상 해제는 기존 게임 효과 함수를 사용한다.

`RoleSkillLoadouts.asset`에서 9개 병과의 QWER/B 슬롯이 안정 ID를 참조하고, 슬롯별 투자 항목과 필요 단계를 지정한다. 자가 응급치료를 제외한 기존 효과 정의는 기존 코드에 유지해 레지스트리에 등록했다. 정찰병·스나이퍼·재블린의 쌍안경은 안정 ID와 효과를 공유하면서 군사훈련 해금 단계를 각 바인딩에서 유지한다. B→R 재장전과 기존 전역 입력도 기존 경로를 사용한다.

레지스트리는 예상 병과가 누락되거나, 정의 ID·병과·슬롯이 중복되거나, 슬롯이 존재하지 않는 정의 또는 잘못된 입력을 참조하면 구성을 거부한다. Play Mode에서는 기존 B→Q로 소총수와 정찰병이 같은 자가 응급치료를 실행했다. Edit Mode의 테스트 전용 배정으로 별도 슬롯·해금 단계에서도 같은 효과를 사용할 수 있는지 검증했다. 런타임 해금·충전·쿨타임·목표·명령 예약은 기존 대원별 상태를 유지한다. 프리셋의 역할 ID 및 슬롯 성장·특성 저장 형식 변경은 없다.

Edit Mode `SkillRegistryTests|SupportSkillDataTests|ClassSkillDataTests|SkillTimingTests|AutoGrowthTests` 27/27. Play Mode `Map01SharedSkillAssetTests|Map01SkillTests|Map01SupportSkillTests|Map01TraitTests|Map01CombatPassiveTests|Map01ReconTests|Map01RevivalTests|Map01InstallationTests|Map01ClassSkillTests` 대상 27개를 검증했다. 최초 선별 실행의 기존 정찰병 재은신 1초 경계 실패를 기한 비교로 수정하고 `Map01ReconTests|Map01SharedSkillAssetTests`를 재실행해 4/4 통과했다.

Windows x64 `Game/Builds/TFCORE04L/TaskForce.exe`에서 `-batchmode -nographics -tfCore04L -tfFarmSeed 3103 -logFile TFCORE04L-Windows.log` 자동 실행으로 Map01 소총수·정찰병 편성 및 출격, 공용 ID·정의 공유, 각 대원의 해금과 충전 독립, 양쪽 HP25 회복 및 CD30초를 확인했다. 종료 코드 0. Windows 세션이 잠겨 실제 키·마우스 입력과 화면 가독성은 수동 검수하지 않았다. 로그는 `Game/Logs/TFCORE04L-*`에 있다.


## TF-CORE-04M 병과 전용 특성

런타임은 GDD v0.63 §4.1의 승인값으로 검증했다. 병과별 Hell 클리어 조건을 기존 로컬 특성 프로필과 편성에 연결했다. 역할·난이도·클리어 결과를 검증하는 정산 인터페이스를 마련했다. 실제 Hell 경기 정산은 후속이며, 현재 일반 출격이나 다른 난이도의 결과로는 전용 특성을 해금하지 않는다. 검증은 메모리의 시험 정산 결과를 사용한다. 전용 특성도 공통 특성과 같은 대원당 2칸을 사용한다. 기존 안정 ID·저장 형식, 중복 금지와 병과 호환 검사 및 대원별 런타임 분리를 유지한다.

- 소총수 전투 본능은 자신의 유효 처치마다 일반 공격 피해 +1%를 최대 +50%까지 올린다. 유효 처치에서 전체 중첩의 60초 기한을 갱신하고 만료·사망 시 해제한다. 기존 동일 공격력 효과와는 높은 값만 사용한다. 이 갱신 방식은 공통 버프 갱신 규칙을 따르는 검증 처리다.
- 의무장교의 기존 HP 회복 스킬은 최대 2충전이다. 기관총병 탄띠 장착은 예비 과적 기준 +5와 게임 탄창 용량 +50을 적용한다. 같은 과적 완화 보정과는 높은 값만 사용한다. 해당 특성을 장착한 기관총병의 기본 시작 장전탄은 150, 과적 없는 예비 한도는 20이다.
- 진압병의 일반 공격 명중은 생존 적 몬스터에게 0.5초 스턴을 준다. 그동안 적은 공격·이동 명령 진행을 멈추며 사망이나 풀 재사용 시 초기화된다. 재블린의 기존 가상 스킬 실행에는 MP −20, 기본 CD −10초를 반영한다. MP 하한은 0이며, 쿨타임은 기존 최소치와 퍼센트 보정 순서를 따른다.
- 정찰병은 아이템 레이더의 MP 소모가 절반이다. 공병은 자신의 스킬 설치물이 피해로 파괴될 때 해당 스킬의 남은 쿨타임을 절반으로 줄인다. 아이템 설치물·수동 회수·해체에서는 적용되지 않고, 이미 지난 시간은 되돌리지 않는다. 쿨타임 절반의 기준은 이번 검증판에서 파괴 시 남은 시간이다.
- 스나이퍼 집중사격 처치 후 다음 충전 −10초와 통신병 지원 스킬의 아군 MP15 회복은 정의와 편성 상태에 반영했다. 집중사격 실행 경로와 통신 지원 범위·대상은 후속이다.

기획실 GDD v0.64와 AGENTS v27을 문서에 동기화했다. 새 공통 명중률·야간 보정·치명 수치와 소총수·정찰병·통신병 공용 Q 및 스나이퍼 Q 밸런스의 구현·검증은 TF-CORE-04N 항목이다. 04M Windows 빌드와 검증은 기존 전투 밸런스를 사용했다.

Edit Mode `RoleTraitTests|CommonTraitTests|InventorySlotTests|InventoryLogisticsTests|SkillRegistryTests|SkillTimingTests` 31/31. Play Mode `Map01RoleTraitTests|Map01TraitTests|Map01ClassSkillTests|Map01MagazineTests|Map01ReconTests|Map01InstallationTests|Map01CombatPassiveTests` 23/23. Windows x64 `Game/Builds/TFCORE04M/TaskForce.exe`에서 `-batchmode -nographics -tfCore04M -tfFarmSeed 3103 -logFile TFCORE04M-Windows.log` 자동 실행을 확인했다. 메모리의 Hell 시험 정산 결과로 두 전용 특성을 장착해 Map01에 출격했고, HUD와 시작 장전탄 150·예비 한도 20, 정찰병 아이템 레이더 2초당 MP1 소모를 확인했다. 종료 코드 0. Windows 세션이 잠겨 실제 키·마우스 조작 및 화면 수동 검수는 진행하지 못했다. 로그는 `Game/Logs/TFCORE04M-*`에 있다.

## TF-CORE-04N 명중과 치명타 밸런스

GDD v0.64 및 AGENTS v27 기준. Map01 대원의 기본 명중 90%, 치명타율 5%, 치명타 피해 150%를 전투 판정에 적용했다. 야간 명중은 5%p 차감하며 AP·기존 장비·부상·버프·오라 및 확률 상한 계산과 함께 적용한다. 몬스터의 개별 공격 정의는 유지한다. 현재 월드에 주야 시계가 없어 Map01은 주간으로 시작하며, 야간 판정은 경기 상태 입력 `PlayerCombatAtNight`에서 검증했다. 사격 모드와 날씨 보정은 런타임에 아직 연결되어 있지 않다.

- 소총수·정찰병·통신병 Q는 같은 사격술 훈련 자산을 공유한다. 1~4단계 명중 +0/5/5/10%p, 치명타율 +5/10/15/20%p, 치명타 피해 합계 350/550/750/950%.
- 스나이퍼 Q는 별도 저격훈련 자산을 사용한다. 1~4단계 명중 +5/10/15/20%p, 치명타율 +5/10/15/20%p, 치명타 피해 합계 450/750/1050/1350%. 각 합계는 기본값과 해당 Q만 적용한 값이다.
- 기존 스나이퍼 ID는 그대로 사용한다. 정찰병 및 통신병의 기존 스킬 ID는 공용 사격술 ID의 별칭이다. 프리셋의 Q 슬롯과 대원별 투자 상태는 유지한다. Q 슬롯 포인터 또는 포커스에서 한·영 패시브 보너스를 표시하고 스킬 패널에 현재 전투 판정 수치를 표시한다.

Edit Mode `GrowthInvestmentTests|ClassSkillDataTests|SupportSkillDataTests|SkillRegistryTests|SkillTimingTests|CombatDamageTests` 31/31 통과. Play Mode `Map01CombatBalanceTests|Map01CombatDamageTests|Map01ClassSkillTests|Map01CombatPassiveTests|Map01SupportSkillTests|Map01ReconTests|Map01LeaderAuraTests|Map01SharedSkillAssetTests|Map01AutoGrowthTests`에서 20개 중 18개가 첫 실행에 통과했다. 통신병의 기대값과 HUD 테스트의 표시 대기 및 확률 경계 픽스처를 수정한 뒤 `Map01SupportSkillTests` 3/3 및 `Map01CombatBalanceTests` 1/1을 선별 재실행해 20개 모두의 통과를 확인했다.

Windows x64 `Game/Builds/TFCORE04N/TaskForce.exe`를 `-batchmode -nographics -tfCore04N -tfFarmSeed 3103 -logFile TFCORE04N-Windows.log`로 실행했다. 편성 화면에서 소총수와 정찰병으로 Map01 출격, 주간 90%/5%/150%, 야간 명중 85%, 소총수 Q 4단계 후 야간 95%/25%/950%, 다른 대원의 독립 상태와 HUD 수치를 확인했다. 종료 코드 0. 로그·테스트 기록은 `Game/Logs/TFCORE04N-*`에 있다. 수동 재현은 새 빌드에서 소총수와 정찰병을 편성하고, 출격 후 선택 대원의 Q 슬롯에 포인터를 올려 툴팁과 전투 수치를 확인한다. Windows 잠금 상태로 실제 키보드·마우스 조작 및 한글 글리프·화면 배치는 수동 확인하지 못했다.

## TF-CORE-05A Map01 월드 주야 시계

GDD v0.68 §8.3·§8.4, AGENTS v27. Map01에서 경기 시작 시 시드로 0~600초 사이의 시작 시각을 선택한다. 낮 180초·밤 420초를 반복한다. 파밍 시드 입력을 재사용하고 시계의 난수 스트림을 파밍과 분리했다. 월드 시각은 웨이브 및 파밍 경과의 기준으로 사용되지 않는다. 시뮬레이션의 시간 배율이 0이거나 탈출 완료, 또는 생존·미탈출 대원이 없으면 시계가 정지한다. 경기 HUD는 현재 주야, 주기 내 시각, 다음 전환까지 남은 시간을 한·영으로 표시한다.

야간에는 대원 명중 −5%p, 기본 시야 200→150m가 실제 판정에 적용된다. 층당 +50m, 정찰병 대장 오라, 뇌진탕 고정 시야 50m, 층간 차폐, 조명과 레이더 공개 규칙은 기존 계산을 사용한다. 월드 시계의 버전·시각·영구 야간 플래그를 직렬화하고 직접 복원할 수 있다. 영구 야간 프리셋과 전체 경기 저장/불러오기 UI는 후속이다. 환경 렌더링과 날씨는 이번 검증 범위 밖이다.

GDD 소총수 W/E/R 최신 기획은 문서에 동기화했다. 실제 스킬 밸런스와 효과는 별도 검토 항목이다.

Edit Mode `WorldClockTests|SquadVisionTests|FlareVisionTests` 12/12. Play Mode `Map01WorldClockTests|Map01CombatBalanceTests|Map01CombatDamageTests|SharedSightRespectsFloorAndSightZonesUntilAFlareRevealsThem|Map01InjuryTests|HealthSightCriticalDefenseAndSkillDamageAurasUseLiveStats|Map01FarmingTests|SharedVisionGatesDirectTargetingAndDamage|ConfiguredFloorsExtendVisionOnTheSameTestLane|TestFlareButtonRevealsGroundAndExpiryStopsDirectFire`에서 10/11 통과했다. 주간 부상의 기존 명중 기대값을 45%로 맞추고, 야간 40%와 양쪽 뇌진탕 시야 50m를 추가 검증했다. `Map01InjuryTests` 선별 재실행 2/2와 합쳐 중복을 제외한 11개 모두 통과했다.

Windows x64 `Game/Builds/TFCORE05A/TaskForce.exe`를 `-batchmode -nographics -tfCore05A -tfFarmSeed 3103 -logFile TFCORE05A-Windows.log`로 실행했다. 기본 분대 편성부터 Map01 출격, 시드 기준 시작 시각 약 191.36초, 일시정지와 재개, 야간 명중 85%, 175m 표적의 주야 시야 차이, 조명 공개, 600초 순환과 HUD를 확인했다. 종료 코드 0. 기록은 `Game/Logs/TFCORE05A-*`에 있다. 수동 재현은 빌드 실행 → 기본 분대 출격 → 좌상단 월드 시각과 전환까지 남은 시간 확인 순서다. Windows 잠금 상태로 마우스·키보드 조작 및 실제 한글 글리프와 화면 배치는 검수하지 못했다.

## TF-CORE-05B Map01 전역 기상

GDD v0.70 §8.5 및 AGENTS v27. Map01 기준 보통 난이도로 시작하며, 맵 설정에서 5개 난이도와 고정 기상 종류·강도를 지정할 수 있다. 기상은 경기 시작과 경기 시뮬레이션 시간 600초 간격으로 결정한다. 효과가 끝나면 다음 발동까지 공백이 있다. 각 가중치 행은 7종 합계 100을 검증하며 시드는 파밍·주야와 독립된 난수 흐름을 사용한다. 상태에는 경과·시드·난이도와 고정 설정이 들어가며 직렬화 후 같은 발동을 복원한다. 일시정지와 탈출 완료 또는 생존·미탈출 대원이 없는 상태에서는 기상 시간이 정지한다.

- 맑음 시야 +100m·300초, 안개 −50m·300초. 주야·층·오라와 합성하며 뇌진탕 시야 50m 및 조명 공개는 기존 규칙을 따른다.
- 눈은 300초 동안 대원 HP를 초당 0.5 직접 감소시키고 이동 스탯 −0.1을 적용한다. 뇌우는 180초 동안 MP 초당 −1과 명중 −20%p를 적용한다. 기존 자연재생·부상 계산과 함께 작동한다. 환경 피해는 방어·쉴드와 피격 상태 추첨 경로를 거치지 않는다.
- 토네이도·지진·돌풍은 180초·LV1~4 스케줄과 HUD를 지원한다. 토네이도와 지진은 맵의 지역 ID를 지정하며 실제 지역 효과와 경보는 05C 후속이다. 돌풍의 실제 게임 효과, 난이도·고정 기상 선택 UI, 전체 경기 저장 UI도 후속이다.
- 기획실 원문에서 GDD v0.70 의무장교 변경을 동기화했다. 의무장교와 소총수의 최근 스킬 수치·효과는 후속 개발 목록이다.

Edit Mode `WeatherCycleTests|WorldClockTests|SquadVisionTests` 14/14. Play Mode `Map01WeatherTests|Map01WorldClockTests|Map01CombatBalanceTests|Map01CombatDamageTests|Map01InjuryTests|HealthSightCriticalDefenseAndSkillDamageAurasUseLiveStats|SharedSightRespectsFloorAndSightZonesUntilAFlareRevealsThem|Map01FarmingTests` 9/9. 같은 시드의 순서·복원, 5개 가중치 행, 만료와 600초 경계, 일시정지·탈출, 주야·시야·조명, 눈 HP 직접 피해와 이동, 뇌우 MP와 명중 조합을 확인했다.

Windows x64 `Game/Builds/TFCORE05B/TaskForce.exe`에서 `-batchmode -nographics -tfCore05B -tfFarmSeed 3103 -logFile TFCORE05B-Windows.log` 자동 실행. 기본 분대 출격, 첫 맑음, 맑음/안개/조명의 시야, 눈의 직접 HP 피해와 이동 변경·만료, 일시정지, 10분 경계의 뇌우, 야간 뇌우 명중 65%, HUD를 확인했고 종료 코드 0. 로그는 `Game/Logs/TFCORE05B-*`에 있다. 수동 경로는 새 빌드에서 기본 분대를 출격시킨 뒤 좌상단 기상 및 남은 시간을 확인한다. Windows 잠금 상태로 실제 조작, 한글 글리프와 화면 배치는 미검수다.

## TF-CORE-05C Map01 지역 기상과 미니맵 경보

GDD v0.74 §8.5 및 AGENTS v27. 05B의 기상 시드·가중치·10분 발동 주기에 지역 재난의 사전 경보를 연결했다. 최초 기상에서 지역 재난이 뽑히면 출격과 동시에 10초 경보를 시작하고, 이후에는 해당 발동 10초 전에 경보한다. 경보에는 지역 이름을 표시하며 활성 중에는 미니맵에 위험 경계와 토네이도 위치를 표시한다. 180초가 지나거나 경기가 종료되면 지역 위험 표시가 사라진다.

- 지역 판정은 Map01 등록 중심점의 500m 사각형을 월드 경계로 자른 프로토타입 구획을 사용한다. 토네이도는 LV1~4에 따라 1~4개가 구획 내부를 30m/s로 움직인다. 반경 15m 안 아군·몬스터에 초당 100 피해를 한 번 적용한다. 접촉은 게임 월드의 수평 좌표에서 최대 0.05초 간격으로 평가한다. 방어·피격 상태 추첨 없이 쉴드를 먼저 소모하고 초과분을 HP에 적용한다.
- 지진은 지역에 등록된 파괴 가능 설치물에 LV별 초당 50/100/150/200 HP 피해를 준다. 파괴 시 기존 설치 해제 경로로 점유와 수량을 반환한다. 현재 Map01의 일반 지형과 건물 골격에는 파괴 가능 등록이 없다.
- 지역, 강도, 토네이도 경로는 기상 시드와 경과 시간으로 재계산한다. 경보와 활성 시점을 복원할 수 있으며, 전체 경기 저장과 돌풍의 실제 효과는 후속이다.
- 기획실의 GDD v0.74를 동기화했다. 재검토된 병과 상세 수치, 쌍안경·집중사격 및 공통 설치 거리 규칙은 각 기능 후속 작업에 적용한다.

Edit Mode `RegionalWeatherTests|WeatherCycleTests|CombatDamageTests` 18/18. Play Mode `Map01RegionalWeatherTests|Map01WeatherTests|Map01WorldClockTests|ItemPlacementCancellationRecoveryAndDestructionPreserveResources` 5/5. 몬스터 접촉 피해 검증을 보강한 `Map01RegionalWeatherTests` 선별 재실행 2/2. 최초 및 정규 사전경보, 180초 경계, 지역·지도 경계, 시드 복원, 토네이도 피해 중첩 방지, 아군·몬스터 접촉과 쉴드·HP, 지진 설치물 파괴와 점유 해제, 일시정지를 검증했다.

Windows x64 `Game/Builds/TFCORE05C/TaskForce.exe`를 `-batchmode -nographics -tfCore05C -tfFarmSeed 3103 -logFile TFCORE05C-Windows.log`로 실행했다. 기본 분대 출격, 설치물 배치, 경보, 일시정지, 지진의 설치 해제, 움직이는 토네이도 네 개의 미니맵 표시와 종료 제거를 확인했다. 종료 코드 0. 기록은 `Game/Logs/TFCORE05C-*`에 있다. 수동 재현은 새 빌드에서 기본 분대로 출격하고 토네이도나 지진이 예고되면 좌상단 미니맵의 경계 및 이동 표식을 확인한다. Windows 잠금 상태로 키보드·마우스 조작과 실제 렌더·한글 화면 배치는 미검수다.

## TF-CORE-06A 몬스터 카탈로그와 인스턴스 생성

GDD v0.77 §7.1·§7.1.1, AGENTS v27. Unity `MonsterCatalog.asset`의 독립 개체 정의와 등급 행을 읽어 Map01의 지정 ID 생성에 연결했다. 지상 15종의 HP, 가상 공격 최소·최대, 이동 스탯, 일반방어, 치명타방어와 등급별 공격 간격·명중·치명타·XP·피격상태 확률을 실제 전투에서 사용한다. 공격거리는 Map01에 이미 작성된 근접 거리 설정을 이 경로의 월드 단위 기본값으로 사용한다.

개체 ID, 등급, 크기, 방어 유형 및 지상·공중을 독립 필드로 관리한다. 기존 승인 예시의 다섯 지상 개체에 크기·방어 ID를 기록했고, 나머지 분류는 미정으로 둔다. 유형 배율은 기존 상성 조회를 사용하며 미지정 배율은 1.0이다. 개체 ID와 등급을 한·영 전장 표식과 처치 XP 메타데이터에서 읽는다.

지정 생성은 기존 풀과 처치 이벤트를 사용한다. 재사용할 때 새 정의에 맞춰 HP·방어·공격·이동을 초기화하고 표적·둔화·쉴드 등 이전 생애 상태를 정리한다. 환경 사망도 기존 처치 XP·중복 방지 경로를 탄다. LV5 추가는 확장 테스트 데이터로 검증했다.

공중 4종은 승인된 HP·이동·등급을 자산에 등록했고, 공중 전투 수치와 행동 확정 후 활성화할 수 있다. 장갑 감염체의 쉴드 수치, 독성 감염체의 특수 감염 및 나머지 개체 고유 능력, 정규 웨이브의 종류별 구성은 후속이다. GDD v0.77의 병과 재검토 사항은 문서에 동기화했다.

Edit Mode `MonsterCatalogTests|CombatDamageTests|InjuryRulesTests` 47/47. Play Mode `Map01MonsterCatalogTests|Map01CombatDamageTests|Map01CoreTests|SuppressionRequiresHitPreservesStrongestAndExpiresOrClearsOnPooling|TornadoContactUsesShieldThenHpAndStopsOutside` 6/6. 승인 표 대조, LV5 데이터 추가, 잘못된 ID·등급 참조 거부, 지상 15종 실제 스폰, 공중 4종 보류, 재사용, LV4 피격 상태, 환경 사망 XP와 중복 방지를 확인했다.

Windows x64 `Game/Builds/TFCORE06A/TaskForce.exe`를 `-batchmode -nographics -tfCore06A -tfFarmSeed 3103 -logFile TFCORE06A-Windows.log`로 자동 실행했다. 기본 분대에서 출격한 뒤 지상 15종(LV1~4), 같은 풀 객체의 초기화, 공중 4종 비활성, 기존 스폰 복귀, 단독 대원 LV2·잔여 XP44.5를 확인했다. 종료 코드 0. 기록은 `Game/Logs/TFCORE06A-*`에 있다. 이번 정의 카탈로그의 ID별 생성은 위 자동 검증 경로에서 재현한다. Windows 잠금 상태로 직접 조작과 실제 한글 표식의 글리프·배치는 미검수다.

## TF-CORE-06B Map01 정규 생존 웨이브

GDD v0.78 §7.3·§7.4·§8.1 및 AGENTS v27. 기본 분대 출격 시 웨이브 시계를 시작한다. Map01 자산에 승인된 5~50분 10개 웨이브를 적용했다. 예정 합계 10,699개체(LV1 8,900, LV2 1,655, LV3 99, LV4 45)이며, 마지막 웨이브는 LV1 2,500개체다. 인원과 난이도는 수량 계산 입력에서 제외된다.

등록된 20개 후보의 NavMesh 위치와 중복을 검증한다. 정규 웨이브는 시드로 후보 5개를 중복 없이 고르고, 최종 웨이브는 20개 전체를 사용한다. 기존 몬스터 정의와 풀을 재사용하고 직전 웨이브 생존 몬스터를 유지한다. 생성 분산 시간 75초와 프레임당 최대 32개는 설정 가능한 프로토타입 값이다. 종별 비율 검수 전에는 해당 등급의 승인된 지상 정의를 균등 순환한다. 공중 대체는 등급별 할당 계약을 마련했으며 실제 활성화는 공중 전투와 비율 확정 이후다.

HUD에 다음 웨이브와 등급별 누적 예정·생성·생존·처치를 표시한다. 일시정지 중에는 시계가 정지하고, 경기 종료 또는 생존·미탈출 대원이 없으면 생성이 중단된다. 스케줄 스냅샷은 시드, 경과, 처리 중인 웨이브·생성 커서, 등급별 집계와 정지 상태를 저장하고 검증해 복원할 수 있다. 전체 경기 저장에서 생존 개체를 복원하고 집계에 다시 연결하는 작업은 후속이다.

2분 배회 스폰, 미처치 패널티, 최종 탈출은 별도 단계다. 기관총병 등 병과 재검토 내용은 GDD 동기화 및 후속 개발 항목으로 기록한다.

Edit Mode `SurvivalWaveRunTests|WaveScheduleTests|MonsterCatalogTests` 24/24. 가상 시계와 가상 생성 수신기로 1~8인 테스트 구성을 순회하고, 10개 예정표·정규 5지점·최종 20지점·커서 복원을 검증했다. Play Mode `Map01SurvivalWaveTests|WaveDemoTests|SurvivalPresetTests|Map01PreviewTests` 4/4. 실제 Map01 후보 검증과 소량 생성·풀 재사용·집계·일시정지 및 기존 웨이브 진입 경로를 확인했다.

Windows x64 `Game/Builds/TFCORE06B/TaskForce.exe`를 `-batchmode -nographics -tfCore06B -tfFarmSeed 3103 -logFile TFCORE06B-Windows.log`로 실행했다. 기본 분대 출격 후 자동 시간 전진으로 실제 후보 20곳 검증, 첫 웨이브에서 서로 다른 5곳의 5개체 생성, 처치 1회·일시정지·HUD를 확인했다. 종료 코드 0. 기록은 `Game/Logs/TFCORE06B-*`에 있다. 전체 50분과 2,500개체 실부하, Windows 잠금 상태에서 직접 조작 및 한글 화면 배치는 미검수다.

## TF-CORE-05D 기상 통신과 사전 예고

GDD v0.81 §8.5, AGENTS v27. Map01의 첫 기상은 지역 재난을 포함해 출격과 동시에 시작한다. 현재 기상 통신을 한 번 표시한다. 최초 지역 재난은 출격 전 10초가 없으므로 위험 구역을 즉시 표시한다. 이후 10분 주기의 기상은 60초 전부터 통신으로 예고하며, 예고 중 지역 재난은 발생 10초 전 기존 미니맵 경보도 함께 표시한다. 통신에는 기상 종류와 해당되는 강도·지역, 남은 시간을 표시한다.

기존 난이도 가중치와 고정 기상으로 선택한 다음 기상 계획을 통신과 실제 발동이 함께 사용한다. 저장 계약 v2는 현재·다음 계획의 종류·강도·지역·경로 시드를 포함한다. 복원은 저장된 예고를 이어서 표시하며, 새 기상 추첨이나 통신 재생을 하지 않는다. 60초 창을 통째로 건너뛰어 이미 시작된 기상에 도착하면 최신 활성 기상만 현재 안내로 한 번 표시하며, 이미 끝난 예고는 표시하지 않는다. 현재 안내의 8초 표시는 프로토타입 UI 값이다. 일시정지 중 안내 시간은 멈추고 경기 종료 시 통신을 닫는다. 기존 판본 상태의 복원은 기존 시드·시간·설정을 새 판정에 사용한다. 주야·웨이브 시계는 별도로 진행한다.

기관총병 등 최신 병과 검토는 GDD 문서에 동기화했고 실제 스킬 연동은 후속이다.

Edit Mode `WeatherRadioTests|RegionalWeatherTests|WeatherCycleTests` 20/20. Play Mode `Map01WeatherRadioTests|Map01RegionalWeatherTests|Map01WeatherTests|Map01WorldClockTests` 5/5. 최초 즉시 발동과 한·영 현재 안내, 60초·10초 경계, 전역·지역·고정 기상, 예정 데이터 저장 및 가중치 변경 후 복원, 시간 건너뛰기, 일시정지, 실제 발동·만료를 검증했다.

Windows x64 `Game/Builds/TFCORE05D/TaskForce.exe`에서 `-batchmode -nographics -tfCore05D -tfFarmSeed 3103 -logFile TFCORE05D-Windows.log`로 자동 실행했다. 기본 분대 출격, 최초 안내, 일시정지, 두 언어 메시지 텍스트, 60초 예고와 10초 지역 경보, 복원 뒤 동일 종류·강도·지역·경로 시드 발동 및 예고 제거를 확인했다. 종료 코드 0. 로그는 `Game/Logs/TFCORE05D-*`에 있다. Windows 잠금 상태로 직접 조작과 한글 화면 배치는 미검수다.

## TF-CORE-06C Map01 배회 몬스터

GDD v0.82 §7.5 및 AGENTS v28. 정규 Map01은 출격 시 LV1 300, 이후 120초마다 100개체를 예정하며 50분 경계까지 예정 합계는 2,800이다. 등급과 종은 검증된 지상 LV1 카탈로그에서 선택한다. 전진기지 0%, 산림·검문소 15%, 군사시설 20%, 연구시설 15%, 도심·병원 25%, 산업·물류 15%, 항구 10%를 시드로 추첨한다. 지역별 종 가중치와 15분 이후 LV2의 실제 비율은 후속 확정 사항이다.

생성 후보는 지역·월드 경계, 지형 및 NavMesh 접근성, 충돌, 생존 대원과의 거리, 분대 공유 시야·조명·탐지를 검사한다. 근접 제외 반경 **30m**와 지역 중심 기준 구획 **500m**, 프레임당 최대 8개 슬롯 및 슬롯당 8개 후보는 조정 가능한 프로토타입 값이다. 유효 위치를 찾지 못한 슬롯은 다른 지역에 재배정하지 않으며, 마지막 거부 원인을 지형·충돌·접근 불가·근접·시야·지역 범위로 구분해 실패 수에 집계한다. 게임에서 살아 있는 배회 몬스터는 기존 추적 AI와 지역 안의 NavMesh 배회 경로를 사용한다.

배회 및 웨이브는 시간 상태·예정·생성·처치·생존 집계를 따로 유지하며 HUD에서 구분한다. 같은 풀 객체를 재사용할 때 배회 경로와 출처 태그를 초기화한다. 상태 계약은 경과·시드·생성 커서·집계·실패 원인·정지를 복원할 수 있다. 전체 런 저장에서 생존 개체 및 배회 경로를 재연결하는 작업은 후속이다. 일시정지와 경기 종료 시 새로운 생성은 정지한다.

GDD v0.82와 AGENTS v28을 동기화했다. 쌍안경 슬롯과 최신 병과 변경의 런타임 구현은 개별 기능 단계에서 반영한다.

Edit Mode `RoamingRunTests|SurvivalWaveRunTests|MonsterCatalogTests` 22/22. 가상 시계로 시작 300, 이후 매 120초 100, 50분까지 2,800, 10분 동시 경계, 지역 가중치·시드·복원·실패 집계를 검증했다. Play Mode `Map01RoamingTests|Map01SurvivalWaveTests|Map01FarmingTests|Map01MonsterCatalogTests|Map01CoreTests` 6/6. 실제 Map01에서 근접·조명 시야·지역 밖 후보의 거부, 웨이브와 배회 집계 분리, 처치 후 풀 객체의 배회 태그 해제를 확인했다.

Windows x64 `Game/Builds/TFCORE06C/TaskForce.exe`에서 `-batchmode -nographics -tfCore06C -tfFarmSeed 3103 -logFile TFCORE06C-Windows.log`로 기본 분대부터 자동 실행했다. 시작 300개체가 6개 유효 지역에서 생성됐고 실패는 0이었다. 실제 지역 배회 경로, 일시정지, 독립 처치 집계, 120초 시뮬레이션 경계의 예정 합계 400과 첫 처리 8개체, HUD를 확인했다. 종료 코드 0. 로그는 `Game/Logs/TFCORE06C-*`에 있다. 50분 연속 실플레이·최대 부하는 미측정이며, Windows 잠금 상태로 직접 조작과 한글 화면 배치는 미검수다.

## TF-CORE-07A Map01 50분 생존 구조선과 탈출

GDD v0.86 §5.0·§8.1과 AGENTS v29를 동기화했다. Map01 출격 시 NavMesh 도달성이 확인된 구조선 후보에서 경기 시드로 한 곳을 선택한다. 45분에 위치를 공개하고, 50분에 구조선이 도착하며, 55분에 탑승을 마감한다. 50분 최종 웨이브는 기존 스케줄에서만 발생한다. 예정 수량은 20개 지점 LV1 2,500마리다.

HUD의 **위치 보기**로 카메라를 구조 지점에 맞춘다. 선택한 대원은 도착 후 구조선 표식을 우클릭하면 접근하여 개별 탑승한다. 탑승 범위는 기존 탈출 데모의 4m 프로토타입 값을 재사용하고, 같은 층에서 NavMesh 직접 접근을 확인한다. 중상 대원은 기존 행동 불가 규칙을 따른다. 탑승 대원은 선택·피해·경험치 공유에서 제외되며 기존 성장·소지품을 보존한다. 전원 탑승, 더 이상 생존 미탑승자가 없는 경우 또는 마감 시 결과를 한 번 확정한다. 결과에는 탈출·사망·미탈출 대원을 별도 분류하며 마지막 경기 XP와 레벨을 기록한다. 종료 시 이동·교전·기상·웨이브·배회·파밍 진행을 닫는다.

- Edit Mode `MapEvacuationTests|ExtractionProgressTests|SurvivalWaveRunTests` 13/13. 45·50·55분 경계, 마감 및 정산 중복 방지, 후보 없음, 전원/부분/실패, 20개 지점 최종 웨이브 예정량을 검사했다.
- Play Mode `Map01EvacuationTests|ExtractionDemoTests|Map01SurvivalWaveTests|Map01RevivalTests` 9/9. 실제 Map01에서 구조선 우클릭, 접근 취소와 재요청, 개별 탑승·선택 해제, 기존 소생·웨이브, 전멸 확정과 종료 뒤 피해 차단을 확인했다.
- Windows x64 `Game/Builds/TFCORE07A/TaskForce.exe`. 기본 편성으로 출격한 뒤 `-batchmode -nographics -tfCore07A -tfRescueOutcome all|partial|failed -tfFarmSeed 3103`에서 각 시나리오를 개별로 실행했다. 단축 타임라인에서 위치 안내와 카메라 이동, 도착 전 차단, 일시정지, 우클릭 접근 후 탑승, 결과 HUD를 확인했다. 네 명 기준 전원 4명, 부분 1명·미탈출 3명, 실패 0명·미탈출 4명으로 세 실행 모두 종료 코드 0. 로그는 `Game/Logs/TFCORE07A-*`에 있다.

Windows 잠금 상태로 수동 키·마우스와 한글 화면 배치는 미검수다. 실제 50분 동안의 플레이와 2,500개체 동시 부하는 측정하지 않았다. 영구 XP 정산, 장시간 경기 저장과 미처치 패널티는 후속이다.

## TF-CORE-07B Map01 종료 결과와 영구 해금 XP

GDD v0.86 §4.1·§8.1·§10.2·§10.3과 AGENTS v29를 적용했다. 독립 생존의 단일 종료 결과에서 런 ID와 종료 시각, Map01·생존·게임 버전·난이도, 시뮬레이션 경과, 도달 웨이브, 정규 및 배회 몬스터 생성·처치, 대원별 병과·최종 레벨·탈출·사망·미탈출 상태를 기록한다. 결과 화면에서 한/영 XP 내역과 대원 기록을 표시하고 **편성으로 돌아가기** 후 **경기 이력**에서 다시 열 수 있다.

시간 2 XP/분, 탈출 대원당 10 XP, 전원 성공 100 XP 또는 부분 성공 50 XP를 합산하고 난이도별 0.8/1/1.25/1.5/2배를 적용한다. 실패는 생존 시간분만 지급한다. 시간은 밀리초 단위로 내리고 분수 XP를 고정 소수 단위로 보존하는 구현 기준을 사용했다. UI는 소수 여섯 자리까지 표시하고 특성 구매에는 보유 정수 XP를 사용한다. 서브미션은 완료 ID와 확정 보상을 별도 항목으로 전달하는 데이터 계약으로 남기며 현재 지급하지 않는다.

기존 로컬 특성 프로필에 정산·잔액·신규 해금·런 ID·이력을 함께 저장한다. v1 잔액과 해금을 보존하고 v2로 저장한다. 런 ID가 이미 기록됐다면 동일 기록을 반환한다. 샌드박스·단축 타임라인·에디터·디버그·자동 실행은 일반 프로필 지급에서 제외한다. Windows 자동 실행은 고유 임시 프로필 키를 사용하고 재실행 검증이 통과하면 해당 키만 지운다.

50분 최종 웨이브 전원 탈출 기록을 기준으로 어려움→Hell, Hell→Impossible 해금과 해당 Hell 탈출 대원의 병과 특성 평가를 연결했다. 부분 성공과 개인 탈출 예외의 해금 조건이 확정되기 전에는 해금하지 않는다. 현재 실제 Map01은 보통 기준이다. 기상 난이도는 전투 난이도와 분리되어 있으며 라이브 Hard/Hell/Impossible 선택·전투 배율은 후속이다. 상세 대원별 피해·회복·처치·소생·설치물 및 임무 기록은 TF-CORE-07C에서 다룬다.

- Edit Mode `SurvivalSettlementTests|RoleTraitTests|CommonTraitTests|MapEvacuationTests` 18/18. 보통 50분 8인 전원 탈출 280 XP, 다섯 배율, 부분·실패, 소수 보존, 기존 프로필·특성 구매, 중복 정산, 해금 조건, 한/영 문구를 확인.
- Play Mode `Map01SettlementTests|Map01EvacuationTests|ExtractionDemoTests|Map01SurvivalWaveTests` 7/7. Map01 종료→XP 정산→편성 복귀→이력 재열람과 에디터 일반 프로필 보호를 확인.
- Windows x64 `Game/Builds/TFCORE07B/TaskForce.exe`. `-batchmode -nographics -tfCore07B -tfFarmSeed 3103 -tfRescueOutcome <all|partial|failed> -tfSettlementFixture <고유 GUID N 형식>`으로 단축 정산하고, 같은 임시 ID로 `-tfSettlementReplay`를 추가해 별도 프로세스에서 재열람했다. 전원 약 140.032033 XP, 부분 약 60.133333 XP, 실패 약 0.133333 XP였다. 정산 및 재실행 여섯 건 모두 종료 코드 0, 일반 프로필 값 유지, 재열람·중복 요청 후 이력 한 건을 확인했다. 로그는 `Game/Logs/TFCORE07B-*`에 있다.

Windows 잠금으로 수동 조작과 한글 화면 배치를 검수하지 못했다. 실제 50분 정주행, 라이브 어려움·Hell·Impossible 클리어, 서브미션과 온라인 정산은 미검증이다.

## TF-CORE-07C Map01 경기 상세 통계

GDD v0.86 §10.2·§10.3 및 AGENTS v29 기준. 경기 종료 화면과 편성의 **경기 이력**에서 **상세 통계**를 연다. 팀 합계에서 대원별 기록으로 이동할 수 있다. 기존 TF-CORE-07B 이력과 정산을 사용하며, 이전 경기에는 상세 통계가 저장되지 않았다는 안내를 표시한다. 끝난 경기의 상세 수치는 스냅샷으로 고정하고, 동일 런 재열람과 다시 실행에서 중복 지급하지 않는다.

- 몬스터 LV1~4별 및 전체에 실제 감소 HP·쉴드·처치를 합산하고 직접/설치물 소유 대원 기여를 각각 남긴다. 마지막 유효 HP 감소 타격에만 처치를 부여하고 초과 피해는 제외한다. 아군 피해와 중립 환경의 몬스터 피해·처치, 대원이 받은 환경·상태 지속 피해를 별도 집계한다.
- 실제 HP·MP 회복은 자기·아군·받은 회복과 자연 회복으로 구분한다. 상태 해제, 소생, 사망 전후 생존 구간, 경기 XP, 만렙 이후 XP를 기록한다. 기존 설치물 배치·수리 HP·발전기 MP 공급, 확정된 스킬 사용, 실제 소비된 아이템과 탄창은 안정된 ID로 집계한다.
- 공격 설치물이 만들어내는 피해는 아직 라이브 콘텐츠에 연결되지 않았다. 현재 피해 판정에서 소유권을 전달하는 검증 픽스처로 귀속을 확인했다. PMC·미구현 스킬 및 AI 실적, 서브미션·고급 CSV는 후속이다.

Edit Mode `MatchStatisticsTests|SurvivalSettlementTests|CombatDamageTests` 14/14. Play Mode `Map01MatchStatisticsTests|Map01SettlementTests|Map01MonsterCatalogTests|Map01RevivalTests|Map01InventoryTests` 11/11. 직접 검증 사례는 LV3 실제 HP 1,800을 두 대원에 100과 1,700으로 나눠 집계하고 마지막 타격 대원에게만 1처치, LV4는 직접 HP 100과 설치물 HP 6,900 및 설치물 1처치, 환경 처치 별도, 아군 쉴드와 치료·소생을 포함한다.

Windows x64 `Game/Builds/TFCORE07C/TaskForce.exe`. `-batchmode -nographics -tfCore07C -tfRescueOutcome <all|partial> -tfFarmSeed 3103 -tfSettlementFixture <고유 GUID N 형식>`으로 임시 계정의 결과 화면을 검증하고, 같은 임시 ID와 `-tfSettlementReplay`로 재실행하여 상세 기록과 중복 지급 방지를 확인했다. 전원·부분 탈출 각각 정산 및 재열람 네 실행 모두 종료 코드 0. 일반 프로필은 변경되지 않았다. 로그는 `Game/Logs/TFCORE07C-*`에 있다. Windows 잠금으로 수동 조작 및 한글 화면 배치는 미검수다.

## TF-CORE-08A Map01 개발용 경기 체크포인트

GDD v0.86 §10.4 및 AGENTS v29 기준. 정식 경기 이어하기와 분리된 `diagnostic-partial` 체크포인트 v1이다. 기본 저장 위치는 앱 로컬 데이터의 `MatchSlots/Development`이며, 자동 검증은 고유 임시 경로와 격리 프로필만 사용한다. 슬롯 목록에는 맵·난이도·경과 시간·남은 생존 인원·저장 시각과 상태가 표시될 데이터가 있다. 이전 형식, 규칙·게임 버전 불일치, 데이터 손상, 잘못된 슬롯 ID와 종료된 런을 별도 상태로 반환한다.

런 ID·맵·모드·난이도·모디파이어·규칙 버전·시드, 경기 경과, 독립 주야 시계, 현재·예정 날씨 및 예고, 지역 재난 경로 시드, 정규·배회 웨이브의 진행·생성·처치·난수 재현 상태, 구조선 위치·공개·도착 시간, 저장 시점 통계를 담는다. 읽은 시스템은 별도 검증 인스턴스에서 기존 복원 로직으로 복구한다. 이 경로에는 라이브 개체 생성과 전투·보상 콜백이 연결되어 있지 않다. 기존 경기 통계 기록은 캡처 후에도 계속 누적된다.

슬롯마다 무결성 확인값을 저장한다. 동일 디렉터리에서 임시 파일 쓰기와 디스크 반영이 끝난 뒤 원본을 교체해 직전 정상본을 백업한다. 파일을 교체할 수 없거나 기존 슬롯이 손상·비호환 상태이면 원본을 보존한다. 기존 개인 프로필, 편성 프리셋, 경기 이력과 설정 저장 방식을 그대로 사용한다.

- Edit Mode `MatchCheckpointStoreTests|MatchStatisticsTests|SurvivalWaveRunTests|RoamingRunTests|WeatherCycleTests|WorldClockTests|MapEvacuationTests|SurvivalSettlementTests` 33/33. 파일 교체·백업, 잠금 상태 쓰기 실패, 데이터 손상과 버전 거부, 부적절한 슬롯과 종료된 런 검증.
- Play Mode `Map01CheckpointTests|Map01EvacuationTests|Map01SettlementTests|Map01MatchStatisticsTests|Map01WeatherRadioTests` 7/7. 실제 Map01에서 별도 복원 인스턴스의 592초 기상 예고, 600초 지역 재난·구조선 전환, 다음 정규·배회 생성 선택, 통계 독립성과 같은 런 ID 중복 정산 방지 확인.
- Windows x64 `Game/Builds/TFCORE08A/TaskForce.exe`. `-batchmode -nographics -tfCore08A -tfFarmSeed 3103 -tfCheckpointSlot <고유 GUID N 형식>`으로 기본 편성 출격 후 임시 슬롯을 작성했다. 같은 임시 ID와 `-tfCheckpointReplay`로 새 프로세스에서 파일을 재열람했다. 두 실행 종료 코드 0. 일반 프로필 값 유지와 임시 파일 정리를 확인했다. 로그는 `Game/Logs/TFCORE08A-*`에 있다.

유닛, 적, 설치물, 인벤토리, 개인 상태와 명령 큐의 전체 복원 및 일반 수동·자동 저장 UI는 후속이다. 이번 진단 슬롯은 정식 이어하기 목록에 제공하지 않는다. 단축 검증을 사용했으며 Windows 잠금으로 수동 조작과 화면을 검수하지 못했다.

## TF-CORE-08B1 Map01 대원과 인벤토리 체크포인트

GDD v0.86 §6·§9·§10.4와 AGENTS v29 기준. 08A 진단 슬롯에 버전이 있는 대원 페이로드를 추가했다. 이전 08A 슬롯은 계속 읽을 수 있다. 런·대원·병과·아이템 ID, 팀명·대장·현재 선택, 대원 이름·위치·층·방향, 생존·시체·탈출 상태 및 세대, HP·MP·쉴드·스태미나, 부상·감염과 남은 시간, XP·레벨·SP/AP·투자 단계·성장 계획 및 소비 여부를 기록한다. 특성의 기존 사용 상태·쿨다운, 스킬 정의 ID별 충전·쿨다운과 토글·효과도 포함한다. 8슬롯, 스택, 장비·파츠·상자 내부 아이템, 게임 장전 상태와 아이템 쉴드 시간은 동일 인스턴스 ID로 보존한다.

복원 검증은 별도 대원 데이터와 인벤토리·성장·스킬 충전·특성·부상·쉴드 인스턴스를 만든다. 새 장비 지급, 상자 초기 내용물 삽입, 스킬 재시전 및 경기 정산을 호출하지 않는다. 잘못된 대원 또는 아이템 ID, 상자 내부까지 이어지는 중복 ID, 잘못된 슬롯·장비·파츠를 검사한다. 보류 중인 이동·스킬·장전·아이템 작업과 월드 대상은 저장 데이터로 유지하고 실행은 보류한다. 현재 게임에 별도 번호 선택 그룹 시스템은 없으며 현재 선택만 저장한다.

- Edit Mode `SquadCheckpointInventoryTests|MatchCheckpointStoreTests|AutoGrowthTests|GrowthInvestmentTests|InfectionStateTests|SkillTimingTests|RoleTraitTests` 20/20. 구버전 저장 호환, 복원 시 초기 장비 재지급 방지, 상자와 장착 파츠 ID, 손상·중복 ID 및 백업 보호를 확인했다.
- Play Mode `Map01SquadCheckpointTests|Map01CheckpointTests|Map01RevivalTests|Map01InventoryTests` 9/9. Map01에서 다른 HP·쉴드·부상과 공용 스킬 충전, 시체 및 탈출 상태, 시체에서 옮긴 상자의 보유자와 ID, 실패 시 원본 보존을 확인했다. 3층 위치와 층 번호는 기존 `Map01Floors` 검증 씬에서 따로 확인했다.
- Windows x64 `Game/Builds/TFCORE08B1/TaskForce.exe`. `-batchmode -nographics -tfCore08B1 -tfFarmSeed 3103 -tfCheckpointSlot <고유 GUID N 형식>`과 동일 임시 ID의 `-tfCheckpointReplay`로 저장과 별도 프로세스 복원을 검증했다. 두 실행 모두 종료 코드 0. 일반 프로필은 변경 없이 임시 진단 파일을 정리했다.

실제 플레이 재개, 명령 큐·월드 대상 연결, 몬스터·설치물·드롭 아이템 복원과 일반 저장 UI는 후속이다. Windows 잠금으로 수동 검수는 하지 못했다.

## TF-CORE-08B2 Map01 개발용 월드 체크포인트

GDD v0.86 §7·§8·§9·§10.4와 AGENTS v29 기준. 08A·08B1 체크포인트 뒤에 버전이 있는 월드 데이터를 추가했다. 기존 슬롯은 계속 열 수 있다. 살아 있는 몬스터만 정의 ID·개체 ID·풀 세대·등급·위치·층·HP/쉴드·상태 타이머·AI 목적지·웨이브 또는 배회 분류와 함께 보존한다. 풀 객체가 재사용되면 새 생명 ID를 받는다. 정규·배회 생존 수를 저장된 생성·처치 기록과 대조한다.

고정·무작위 보급과 대원이 떨어뜨린 아이템은 원본 ID·수량·장착 부품·잔여 상태를 보존한다. 대원·시체·바닥·설치물 및 상자 내부까지 ID 중복을 검사한다. 설치물은 소유 대원, 배치 면적, 회전, HP/MP와 활성 상태를 기록하고, 조명탄·정찰 레이더는 위치와 공개 범위 및 남은 시간을 복원한다. 파괴·습득·소멸된 개체는 저장에서 제외한다. 파밍 카운터 및 정규·배회·보급 난수 진행을 읽을 수 있다.

복원은 저장에 포함된 개체로 격리 검증 모델을 구성한다. 현재 씬에 추가 생성하거나 피해·정산 이벤트를 발행하지 않는다. 일반 Map01에는 설치물 배치 진입점이 없어, 자동 검증에서만 기존 지형·점유 판정을 연결해 실제 설치물 생성·파괴 경로를 이용했다. 현행 몬스터는 사망 즉시 풀로 반납되므로 별도의 사망 후 소멸 타이머는 없다. 일반 이어하기, AI 행동 재개, 명령 큐·대상 연결은 후속이다.

- Edit Mode `CheckpointRandomTests|MatchCheckpointStoreTests|FarmSessionTests|RoamingRunTests|SurvivalWaveRunTests|SquadCheckpointInventoryTests` 16/16. 기존 시드와 난수 연속성, 이전 형식 및 정상 파일 보호를 확인했다.
- Play Mode `Map01WorldCheckpointTests|Map01SquadCheckpointTests|Map01CheckpointTests|Map01FarmingTests|Map01InstallationTests|Map01MonsterCatalogTests|Map01FloorTests` 13/13. 풀 재사용과 LV3·LV4 HP, 정규·배회, 고정·랜덤 보급과 양도 후 드롭, 습득·파괴 제외, 조명 ON/OFF, 발전기 및 레이더, 중복 ID 거부를 확인했다.
- Windows x64 `Game/Builds/TFCORE08B2/TaskForce.exe`. `-batchmode -nographics -tfCore08B2 -tfFarmSeed 3103 -tfCheckpointSlot <고유 GUID N 형식>`으로 임시 슬롯을 작성하고, 같은 ID에 `-tfCheckpointReplay`를 추가해 별도 프로세스에서 복원했다. 두 실행 모두 종료 코드 0으로 일반 프로필을 유지했다. 로그는 `Game/Logs/TFCORE08B2-*`에 있다.

Windows 잠금으로 수동 조작과 화면은 미검수다.

## TF-CORE-08B3 Map01 경기 재개 및 명령 복원

GDD v0.86 §5.0/§10.4 및 AGENTS v29. Map01 편성 화면에서 격리 개발 모드로 진입한다. 저장 데이터 검사와 대원·월드 개체·명령 연결을 한 번에 수행한 뒤 게임 시계를 이전 일시정지 상태에 맞춰 재개한다. 기존 경기 ID·개체 ID·결과 정산 ID를 보존한다. 새 경기용 초기 적·아이템 생성과 초기 성장 투자는 건너뛴다. 이전 진단 파일은 미리보기로 읽을 수 있으며 명령 복원 버전 정보가 없는 파일은 재개 요청 시 호환 오류를 반환한다.

`Encounter.Resume.cs`와 `UnitCommand.Resume.cs`가 08A~08B2 검증 모델을 실제 Map01에 적용한다. 대원과 적의 이동 목적지, 활성/예약 스킬의 준비·효과·충전 시간, 바닥 물자·시체·구조선 접근을 기존 주문 실행 경로로 연결한다. 소멸하거나 생명 세대·물자 개정 번호가 달라진 대상의 명령만 취소하고 사유를 기록한다. 이미 적용된 스킬 효과와 소비를 중복 실행하지 않으며 통계의 생존 시간을 재집계한다. 워크트리의 그 밖의 변경은 체크포인트 세부 적용 코드·개발용 검증 및 빌드 진입점이다.

개발 전용 제한: 설치/회수/수리 자체가 진행 중인 체크포인트는 진단 저장·미리보기만 지원한다. 지원하지 않는 복원은 재개 성공으로 표시하지 않는다. 실패한 재개 시도는 해당 개발 세션을 계속 진행하지 않으며 저장 슬롯과 프로필을 수정하지 않는다. 계속하기 UI, 일반 저장 메뉴 및 자동 저장은 08C에서 다룬다. 테스트는 49분 전후 및 첫 탑승 후의 시간을 가상으로 전진한다. 정규 웨이브 누적 요청은 대역으로 처리하고 실제 Map01에서는 최종 웨이브 첫 개체 1회 생성과 기존 일부 개체를 검증한다. 수동 키·마우스, 실제 50분 연속 플레이, 최대 개체 부하는 이 검증 범위에 포함되지 않는다.

- Edit Mode `SkillTimingTests|MatchCheckpointStoreTests|SquadCheckpointInventoryTests|AutoGrowthTests` 14/14. 지속 스킬 재개 시 지난 틱을 반복하지 않으며 슬롯과 이전 저장을 보호한다.
- Play Mode `Map01ResumeTests` 5/5 및 `Map01WorldCheckpointTests|Map01SquadCheckpointTests|Map01CheckpointTests` 4/4. 진행 중 이동과 예약 자가치료를 순서대로 실행하고 MP와 통계가 한 번만 반영되는 것을 확인했다. 사라진 물자 명령을 건너뛴 뒤 후속 이동을 수행하며 전원·부분 탈출과 실패 정산이 동일하다.
- Windows x64 `Game/Builds/TFCORE08B3/TaskForce.exe`. `-batchmode -nographics -tfCore08B3 -tfFarmSeed 3103 -tfCheckpointSlot <새 GUID N 형식> -tfResumeOutcome <All|Partial|Failed>`로 저장 및 기준 결과를 생성한다. 같은 인수와 슬롯에 `-tfCheckpointReplay`를 추가해 별도 프로세스로 재개한다. 세 결과 각각 두 프로세스 모두 종료 코드 0. 실제 종료 날짜를 제외한 두 결과·XP·통계가 일치하며 일반 프로필은 변경되지 않았다. 로그 `Game/Logs/TFCORE08B3-*`.

## TF-CORE-08C Map01 저장·이어하기

GDD v0.86 §10.4와 AGENTS v29. 일반 Map01 50분 생존에서 일시정지 메뉴로 이름을 지정해 저장하고, 저장 후 편성 화면으로 돌아가거나 확인 후 경기를 포기할 수 있다. 편성의 저장한 경기 메뉴에는 수동·웨이브·복구 저장을 분리해 표시한다. 정상 슬롯의 지도·난이도·경과 시간·생존 인원·저장 날짜를 확인할 수 있다. 삭제는 선택한 슬롯과 백업에만 적용된다. 문제가 있는 원본은 기록을 보존하고 검증된 이전 백업이 있을 때 사용 버튼을 표시한다. 이미 정산되거나 포기한 런을 다시 시작할 수 없다.

웨이브 시작 자동 저장과 별개로 복구용 자동 저장은 기본 3분이며 1·3·5분을 선택할 수 있다. 시간은 경기 시계 기준이다. 설치·회수·수리가 진행 중이면 수동 저장은 사유를 표시하고 자동 저장은 활성 경기 시간으로 1초 이후 다시 시도한다. 기존 파일과 진행 중 작업은 유지된다. 정상 정산 후 해당 경기의 복구본만 정리한다. 수동·웨이브 저장과 기존 결과 이력은 별도다.

플레이어 저장은 `MatchSlots/Survival`의 하위 폴더를 사용하며 이전 개발 진단 저장, 프로필, 프리셋과 분리된다. 플레이어 저장 및 UI는 `PlayerMatchSaves.cs`와 `FormationPanel.Saves.cs`에 연결했다. 08B3 런 복원, 원자적 파일 replacement 및 백업, 기존 런 단위 XP 정산을 재사용한다. 진행 중 설치·회수·수리 복원, Steam/온라인 및 다른 모드 저장은 후속이다.

- Edit Mode `MatchCheckpointStoreTests|SurvivalSettlementTests` 14/14. 직전 정상 백업, 손상·구버전·종료 상태, 선택한 슬롯 삭제, 저장 주기·재시도와 정산 중복을 확인했다.
- Play Mode `Map01PlayerSaveTests|Map01ResumeTests|Map01MovementPickupTests` 13/13. ESC 처리 경로가 진행 중 설치를 취소하지 않는지, 수동 저장→편성→이어하기, 실제 웨이브·복구 자동 저장과 다른 런의 보호를 확인했다. 물자 표식 회귀 테스트에는 안개를 명시해 랜덤 시야 보정이 기대값에 섞이지 않게 했다.
- Windows x64 `Game/Builds/TFCORE08C/TaskForce.exe`. `-batchmode -nographics -tfCore08C -tfFarmSeed 3103 -tfSaveFixture <새 GUID N 형식>`으로 UI를 통해 부분 탈출 전 체크포인트를 저장하고 기준 결과를 생성했다. 같은 인수에 `-tfCheckpointReplay`를 추가한 별도 프로세스에서 저장 목록→이어하기→부분 탈출로 진행했다. 두 프로세스 모두 종료 코드 0, 결과·통계·XP 동일 및 정산 1회. 격리 폴더를 사용했고 일반 프로필은 변경되지 않았다. 로그는 `Game/Logs/TFCORE08C-Windows-*`.
- 수동 키·마우스 및 한영 화면 배치 검수, 실제 50분 연속 플레이는 미검증이다.

## TF-CORE-09A 병과 기본 능력치와 공용 슬롯 정합화

GDD v0.86 및 AGENTS v29. 의무장교 HP280/MP250, 공병 및 재블린 HP320/MP250을 적용했다. 통신 숙련의 MP 자연회복 보너스는 +0.5/s다. 소총수 E의 단계별 MP는 80/90/100/110이며 의무장교 E는 기존 30 MP다.

정찰병·스나이퍼·재블린의 쌍안경은 B→E에서 공용 정의를 사용한다. 지정 거리600m, 시야반경100m, 5초, MP20/CD20. 정찰병 군사훈련 3단계와 스나이퍼·재블린 2단계 해금을 유지한다. 정찰병 B→W는 은신이며 스나이퍼·재블린 B→W는 비어 있다. 군사훈련 단계나 쿨타임은 대원별로 독립적이다.

기관총병 Q는 공용 사격술이고 기존 Q 둔화와 W 탄약관리 효과를 제거했다. E MP40/CD60과 기존 10초 버프를 적용했다. 군사훈련 2단계 베테랑의 재장전 시간은 −30%이며 이전 포복 치명타 피해 보정은 제거했다. 베테랑의 기초 탄약 +50은 의미 확정 후 적용한다. 기관총병 W 소이탄, 재블린 Q 폭발물 훈련 및 E 광역 로켓은 슬롯과 미구현 상태만 제공한다. 기존 실행 레지스트리에는 재블린 Q/E 정의가 없어 이 작업에서 새 안정 ID를 부여했다. 광역 로켓의 MP40/CD30을 정의에 기록하고 실제 피해·발동은 연결하지 않았다.

08C 저장본은 저장 당시 능력치 기준으로 검증한다. 이어하기 시 현재 HP/MP를 보존하며 새 최대치가 낮으면 그 상한까지 조정한다. 성장 투자·프리셋 슬롯 인덱스와 기존 ID를 유지하고 기관총병의 구 정의 ID는 별칭으로 읽는다. 동일 스킬 ID는 해당 병과의 해금 단계가 반영된 정의로 연결해 복원 시 다른 대원의 쿨타임이 생성되거나 초기화되지 않도록 했다. 다른 병과 기술 및 미확정 효과는 이후 분할 단계 대상이다.

- Edit Mode `SkillRegistryTests|ClassSkillDataTests|SupportSkillDataTests|MatchCoreTests|GrowthPresetTests` 49/49. 슬롯·해금·수치·한영 툴팁 및 프리셋 호환을 확인했다.
- Play Mode `Map01ClassBalanceRefreshTests|Map01CombatBalanceTests|Map01CoreTests|Map01CombatPassiveTests|Map01SupportSkillTests|Map01ClassSkillTests|Map01MagazineTests|Map01PlayerSaveTests` 20/20. Map01 실제 편성 및 시작 능력치, B→E 사용, 반경 경계, 베테랑 재장전, 미구현 기술 차단, 08C 형식 이어하기 및 대원별 쿨타임을 검증했다. 레이더 회귀는 시험용 날씨를 고정해 아이템 감지와 일반 시야를 구분했다.
- Windows x64 `Game/Builds/TFCORE09A/TaskForce.exe`. `-batchmode -nographics -tfCore09A -tfFarmSeed 3103`으로 편성 후 기관총병 E와 스나이퍼 B→E를 실행했다. 기관총병 E는 MP40/CD60, 실험 1단계 배율 1.10, 진압병 둔화 10%를 확인했다. 쌍안경은 실제 시전자 위치에서 590m 지점을 지정하고 공개 반경 안팎과 5초 종료를 확인했다. 종료 코드 0. 로그 `Game/Logs/TFCORE09A-Windows-verified.log`.
- 수동 키·마우스 조작과 한영 툴팁의 실제 화면 배치를 검수하지 못했다. 기존 사용자 프로필·빌드·그래픽 워크트리는 사용하지 않았다.

## TF-CORE-09B 의무장교 지원 스킬

GDD v0.86 및 AGENTS v29. Q 응급치료는 단계별 HP150/200/250/300과 중상을 포함한 비감염 부상을 치료한다. MP60/70/80/90, CD20초. 군사훈련 2단계의 직접 치유량 +20%는 기존 Q·집단 응급처치 등에서 유지한다. E와 군사훈련 4단계의 기존 정의 및 동작을 유지했다.

W 감염치료는 하급·상급 감염 해제와 단계별 초당 HP +2/3/4/5 및 60/70/80/90초 지속 효과를 적용한다. MP60/70/80/90, CD25초. 같은 강도를 재시전하면 해당 지속 시간이 갱신된다. 강도가 다른 경우 활성 효과 중 가장 높은 회복량만 적용된다. 강한 효과 이후에도 약한 효과의 독립 타이머가 남아 있으면 약한 회복을 적용한다. 재감염에 별도 면역을 추가하지 않았다. 상급 감염의 기존 자연 회복 차단이 우선하며 지속 효과의 타이머는 계속 흐른다. 별도의 재감염 상호작용을 확정하면 후속에서 반영한다.

R 소생은 기존 같은 층 1m 접근 및 선택 대원 수동 명령 경로를 사용한다. 시전4/3/2/1.5초, HP25/40/55/70%, MP80/90/100/110, CD180/160/120/90초. 시전 종료 전 취소 또는 유효성 실패 시 MP·CD를 사용하지 않는다. 완료 시 동일 대원 ID·기존 잔여 장비와 성장 상태를 유지하고 MP·쉴드는 0이다. 군사훈련 3단계 의료 지식의 MP 최대치 +100은 현재 MP를 채우지 않으며 기존 MP 자연재생 +0.5/s를 유지한다.

저장에는 W 강도별 잔여 시간 및 기존 공통 명령 큐의 R 준비 시간을 사용한다. 09A 이전 형식은 해당 저장 당시의 MP 상한으로 검증하고 새 상한을 적용한다. 기존의 저장 불가 작업 정책은 유지한다. 관련 구현은 `ClassSkills.cs`, `Combatant.ClassSkills.cs`, `Combatant.Checkpoint.cs` 및 기존 HUD·스킬 큐에 연결했다.

- Edit Mode `ClassSkillDataTests|SupportSkillDataTests|SkillTimingTests|SkillRegistryTests` 26/26. 새 단계별 수치, 기존 군사훈련·공용 스킬 규칙 및 시전 타이밍을 확인했다.
- Play Mode 의무장교·소생·지원·선행 저장 호환 관련 17개를 통과했다. 기존 회귀 15개와 `Map01MedicBalanceTests` 2개를 선별 실행했다. 새 테스트에서 재감염 시 회복 차단, 서로 다른 강도의 비중첩 갱신, 최대 MP 변경, 준비 중 취소, 저장·이어하기 후 W 잔여 시간 및 R 완료 1회를 확인했다.
- Windows x64 `Game/Builds/TFCORE09B/TaskForce.exe`. `-batchmode -nographics -tfFarmSeed 3103`에 `-tfCore09B`와 `-tfCore04C`를 각각 실행했다. 두 실행 종료 코드 0. Q 150HP·60MP·20초, W 감염 해제 및 즉시 HP 변화 없음, 0.952m 치료와 0.997m 시전 완료, 시전 중 미차감 및 소생 HP75·MP0·쉴드0을 확인했다. 로그 `Game/Logs/TFCORE09B-Windows-*`. 물리 키·마우스 조작과 한영 화면 배치는 미검증이다.

## TF-CORE-09C 정찰병 탐색 레이더·층간 도약

GDD v0.86 및 AGENTS v29. W 탐색 레이더는 기존 가상 공유 공개 영역과 공통 설치물 수명주기를 사용한다. 대원 직접 지정 1m, HP150, 대원별 동시 최대 2개, 공개 반경 300/400/500/600m, 지속 120/130/150/180초, MP30/CD60. 파괴 또는 만료 때 해당 공개 영역과 배치 점유를 제거한다. 새 레이더는 ID, 소유자, HP, 공개 반경 및 잔여 시간을 설치물에 함께 저장한다. 이전 저장의 영역형 레이더는 당시 반경과 잔여 시간으로 복원되며 HP가 있는 새 설치물로 바뀌지 않는다. E 아이템 레이더와 일반 시야는 기존 효과를 유지한다.

공통 직접 배치의 1m 규칙은 실게임 설치 스킬 및 설치 아이템에 적용한다. 기존 층·유효 지면·중복 검사 및 MP/아이템 소비 순서를 재사용한다. 원거리 배치 자동 접근은 보류했다. R은 지정 위치까지 위·아래로 50/60/70/80m, MP40/CD45. 목적지 자체의 유효 지면·층과 NavMesh 확인을 유지한다. 낙하 피해 및 새 이동 연출은 후속이다.

- Edit Mode `ClassSkillDataTests|FlareVisionTests|MatchCheckpointStoreTests` 18/18. 단계별 반경·시간·MP/CD, 공개 영역 및 저장 슬롯 규칙을 확인했다.
- Play Mode `Map01ReconTests|Map01ReconCheckpointTests|Map01InstallationTests|Map01WorldCheckpointTests|Map01ResumeTests|Map01PlayerSaveTests|Map01RegionalWeatherTests|Map01LeaderAuraTests|Map01RoleTraitTests` 27/27. 설치 거리·취소·중복, 개별 파괴 및 만료, 층간 상하 도약, 손상된 신규 레이더 및 이전 영역형 레이더와 기존 설치물의 저장·이어하기를 확인했다. 배치 시험은 캐릭터를 새 1m 규칙에 맞는 실제 NavMesh 지점으로 이동한 뒤 실행했다.
- Windows x64 `Game/Builds/TFCORE09C/TaskForce.exe`. `-batchmode -nographics -tfFarmSeed 3103`에 `-tfCore09C`와 `-tfCore09CFloors`를 각각 실행했다. 기본 Map01의 레이더 HP150·MP30 및 유효 평지 도약과, 층 검증 장면의 1층→2층→1층 도약을 확인했다. 두 실행 종료 코드 0. 로그 `Game/Logs/TFCORE09C-Windows-*-verified.log`. 물리 입력과 한영 화면 배치는 미검증이다.

## TF-CORE-09D 공병 바리케이드 및 방어 진지 강화

GDD v0.86 §6.4 · AGENTS v29. 공병 Q 바리케이드의 단계별 HP는 500/750/1000/1250, 대원별 활성 한도는 3개다. 같은 층의 1m 이내 유효 지면을 직접 지정한 후 1.5초 시전이 완료되면 MP40과 충전 1회를 사용한다. 기존 기본값인 최초 및 최대 충전 1회와 기본 충전 간격 15초를 유지한다. 기존 쿨타임 보정, 중복 배치 차단, 시전 취소·사망 시 미소비를 공용 스킬 경로에서 처리한다.

군사훈련 4단계 공병의 3차원 거리 60m 이내 아군 설치물은 받는 피해가 15% 줄어든다. 공병이 여럿이어도 가장 높은 효과만 적용한다. 공병이 죽거나 탈출하거나 범위를 벗어나면 즉시 다시 계산한다. 기존 대장 오라의 최대 HP와 별개 효과다. 지진은 여전히 구조물 HP에 직접 적용하며 실제 HP 감소량에 이 설치물 피해 감소를 적용한다. 선택한 설치물 HUD에 한·영으로 피해 감소를 표시한다. 저장 포맷을 변경하지 않았으며, 복원된 대원의 훈련 단계와 위치에서 효과를 다시 계산한다. 진행 중인 아이템 설치·회수·수리의 기존 저장 차단 정책을 유지한다.

- Edit Mode `ClassSkillDataTests.BarricadeRanksUseApprovedBuildTimeCostCooldownAndHealth` 1/1. 네 랭크 HP와 시전·비용·충전 설정을 확인했다.
- Play Mode `Map01InstallationTests|Map01RoleTraitTests.OnlyDestructionHalvesEngineerBarricadeRemainingCooldown|Map01PlayerSaveTests.UnsafeInstallationPreservesRecoveryAndStaysInProgress|Map01RegionalWeatherTests.EarthquakeWarnsDamagesOnlyInsideAndReleasesDestroyedPlacement` 8/8. 시전·충전 경계, 취소·사망, 활성 설치 한도, 60m 경계·비중첩·사망·탈출, 설치물 ID와 HP를 보존한 체크포인트 이어하기 및 직접 관련 회귀를 확인했다.
- Windows x64 `Game/Builds/TFCORE09D/TaskForce.exe`. `-batchmode -nographics -tfCore09D -tfFarmSeed 3103`으로 실제 Map01 편성·출격·Q 배치를 자동 검증했다. MP40, 충전 대기 15초, 피해 입력 100에 실제 HP 감소 85, 선택 HUD 표시를 확인했으며 종료 코드 0이다. 로그는 `Game/Logs/TFCORE09D-Windows-09D.log`. 직접 키보드·마우스 조작과 화면 배치는 미검증이다.

## TF-CORE-10A Map01 난이도 선택 및 저장·정산 연동

GDD v0.86 §8.2·§8.5·§10.3 및 AGENTS v29. Map01 싱글 편성에서 이지·보통·어려움을 선택할 수 있으며 초기값은 보통이다. 어려움 전원 탈출 클리어로 헬, 헬 전원 탈출 클리어로 임파서블이 열린다. 기존 07B의 50분·최종 웨이브 기준과 계정 이력, 경기 ID 중복 정산 방지를 사용한다. 잠금과 해금 조건을 한·영 UI에 표시하고 출격 명령에서도 잠금을 검사한다.

출격 시 선택한 난이도 ID를 런에 유지하고 기존 7종 날씨 가중치 및 결과 XP 배율 0.8/1/1.25/1.5/2에 연결한다. 결과·통계 이력 및 저장 목록에 동일 난이도를 사용한다. 기존 보통 저장 포맷을 유지하며, 난이도 ID와 기상 스냅샷의 난이도가 서로 다르면 저장을 거부한다. 고정 기상은 기존 우선순위를 유지한다. GDD의 난이도별 몬스터 HP·공격·이동·상태 발생 배율은 초기안이어서 보류했다. 기존 웨이브 시간·수량은 인원과 난이도에 따른 보정 없이 적용한다. 제품판 Map01 편성은 기존 4슬롯을 유지했다.

- Edit Mode `SurvivalSettlementTests|WeatherCycleTests|MatchCheckpointStoreTests|SurvivalWaveRunTests` 24/24.
- Play Mode 11개 통과. 직접 관련 회귀 9개는 `Map01PlayerSaveTests.PauseSavesAndReturnsToFormationThenRestoresTheSameRun|Map01SettlementTests|Map01ResumeTests|Map01SurvivalWaveTests`. `Map01DifficultyTests` 2개는 기존 4슬롯과 테스트 전용 8명 대형을 구분해 재실행했다. 어려움·헬 클리어와 이어하기, 중복 XP 방지, 보통 1명/8명 웨이브 동일성을 확인했다. 8인 비교에는 테스트 장면에만 대원 4명을 추가했다.
- Windows x64 `Game/Builds/TFCORE10A/TaskForce.exe`. `-batchmode -nographics -tfCore10A -tfFarmSeed 3112`에 이지용 `-tfDifficultyEasy`를 추가해 두 난이도를 실제 편성 화면에서 선택했다. 이지 맑음·168 XP, 어려움 안개·262.5 XP, 어려움 클리어의 헬 해금과 결과 HUD를 확인했고 두 실행 모두 종료 코드 0이다. 웨이브 전체 개체 생성 대신 일정만 전진시켰고 계정은 격리했다. 로그 `Game/Logs/TFCORE10A-Windows-{Easy,Hard}.log`. 수동 조작·화면 배치와 실시간 50분 플레이는 미검증이다.

## TF-CORE-10B Map01 1~8인 편성과 대원 HUD

GDD v0.86 §3·§4·§5 및 AGENTS v29. Map01 싱글 편성의 정원은 맵 설정 8슬롯이다. 팀명과 대장 1명이 필요하고, 빈 슬롯에 병과를 추가하거나 기존 대원을 제거할 수 있다. 소총수는 최대 4명, 나머지 병과는 각 2명까지 편성한다. 출격 시 필요한 배치 슬롯을 NavMesh에서 확인하고 기존 전투 진입점으로 바로 시작한다. 웨이브 일정과 수량은 그대로다.

기본 병과 4종을 제공하며, 기관총병 100 XP, 재블린 150 XP, 공병 250 XP, 진압병 300 XP, 스나이퍼 400 XP를 기존 계정 XP에서 차감해 해금한다. 기존 특성·난이도 및 성장 프리셋을 재사용한다. 영어 기본 이름과 싱글 이름 편집을 제공하고 프리셋·경기 저장·결과에 이름을 보존한다. 이전 저장과 계정 데이터의 신규 필드는 선택적으로 읽는다. Map01 플레이 HUD 카드의 장식은 임시 병과·이름 표식이며 별도 초상화 자산을 추가하지 않았다. 카드의 대장·체력·상태를 보고 개별 또는 전체 선택할 수 있다. Ctrl+1~0으로 부대를 저장하고 1~0 또는 번호 버튼으로 선택한다. 부대는 안정적인 대원 ID로 저장하며 카드는 표시하거나 접을 수 있다.

- Edit Mode `SquadFormationTests|AutoGrowthTests|SurvivalSettlementTests|MatchCheckpointStoreTests` 26/26. 역할 한도, 구매·중복 차감 방지, 프로필과 이름 있는 프리셋 복원을 확인했다.
- Play Mode `Map01PlayerSaveTests|Map01DifficultyTests|Map01ClassBalanceRefreshTests|Map01SettlementTests|Map01ResumeTests`에서 직접 영향 15개 통과. 8인 저장·이어하기 테스트는 HUD가 다시 활성화된 프레임을 기다리도록 수정 후 재실행했다. 실제 편성, 잠긴 공병, 1/8인 출격, 8인 저장·이어하기의 대원 ID·이름·대장·선택 부대, 동일 웨이브와 결과 XP를 확인했다.
- Windows x64 `Game/Builds/TFCORE10B/TaskForce.exe`. `-tfCore10B -tfFarmSeed 3112`, 1인 검증에는 `-tfRosterSolo` 추가. 실제 UI로 편성·출격·선택·저장·결과까지 실행해 전원 탈출 시 1명 210 XP, 8명 280 XP를 격리 프로필에서 확인했다. 웨이브 일정만 테스트 시간으로 앞당겼다.
- RX 570 Direct3D 실행에서 960×720, 1280×720, 1920×1080, 2560×1440의 8인 편성과 HUD 패널이 화면 경계 안에 있음을 확인했다. 네 실행 모두 종료 코드 0. 캡처 PNG가 생성되지 않아 글꼴·텍스트 잘림과 실제 화면의 시각 검수 및 수동 입력은 미검증이다. 로그 `Game/Logs/TFCORE10B-verified-*.log` 및 `Game/Logs/TFCORE10B-Windows-verified-Solo.log`.

## TF-CORE-10C Map01 8인 성장 프리셋 및 이어하기 검증

GDD v0.86 §6.3 · AGENTS v29. TF-CORE-01C의 대원별 Lv1~20 AP/SP 계획, 자동 투자 기본 OFF, 병과 템플릿, 공격대 프리셋과 경기 중 편집을 재사용했다. 편성 계획에 대원 이름과 병과를 함께 표시해 같은 병과를 구분할 수 있게 했고, 전투 성장 창을 대원 선택 HUD 위로 옮겼다. 수동 투자는 버튼을 누르면 즉시 적용된다.

자동 투자는 AP/SP 각각 낮은 레벨부터 처리한다. 궁극기 해금 조건이나 4단계 한도에 걸리면 해당 종류의 포인트를 보류한다. 이어하기에서 기존 포인트와 투자한 칸을 복원하고 보류 사유만 재계산한다. 복원 자체는 자동 투자를 실행하지 않으며 저장 포맷, 스킬 ID, 랭크·해금 조건은 유지한다.

- Edit Mode `AutoGrowthTests|GrowthInvestmentTests|SquadFormationTests|MatchCheckpointStoreTests` 22/22. 한도·해금·수동 투자·중복 방지, 복원 시 투자 함수 미호출 및 기존 프리셋 형식을 확인했다.
- Play Mode `Map01AutoGrowthTests|Map01GrowthTests|Map01PlayerSaveTests.EightMemberGrowthPlansRestoreSpentAndHeldStepsWithoutChargingAgain|Map01PlayerSaveTests.EightMemberRosterNamesLeaderAndSelectionGroupsSurviveContinue` 5/5. 실제 8인 편성에서 같은 병과 두 대원의 별도 계획을 저장했다. 이어하기 직후 이미 사용한 AP와 보류 중인 SP를 확인했고, 레벨 조건 충족 시 SP가 계획 순서대로 한 번씩 적용됐다.
- Windows x64 `Game/Builds/TFCORE10C/TaskForce.exe`. `-batchmode -tfCore10C -tfFarmSeed 3112`로 960×720, 1920×1080, 2560×1440을 각각 실행했다. 8인 프리셋 저장·로드, 출격, 자동 전환, 레벨업, 즉시 수동 투자, 수동 저장 UI 및 성장 창의 화면 경계를 확인했다. 세 실행 종료 코드 0. 로그 `Game/Logs/TFCORE10C-Windows-*.log`. XP는 검증용으로 직접 부여했고, 이어하기는 Play Mode에서 확인했다. 수동 조작과 한·영 글자 잘림의 육안 확인은 미검증이다.

## TF-CORE-10D Map01 자동 의료 지원

GDD v0.86 §5·§6.4 · AGENTS v29. 대원 상세 HUD에서 응급치료·감염치료·자가 응급치료를 개별 전환하며 초기값은 모두 수동이다. MP 보존은 미설정 또는 0/25/50/75%를 선택한다. 보존율을 지정한 경우 시전 후 MP가 기준 이하가 되면 자동 치료를 보류한다. 수동 치료에는 기존 MP 판정을 적용한다.

응급치료는 같은 층의 실제 접촉 가능 거리 1m 안에서 중상, 다른 비감염 부상, 낮은 HP 비율 순으로 선택한다. 감염치료는 현재 감염된 대원에게만 사용한다. 자가 응급치료는 기존 훈련을 배운 대원이 HP 70% 이하이거나 치료 가능한 부상이 있을 때 사용한다. 기존 스킬 해금·시전 조건·MP·쿨타임·치료 효과를 재사용한다. 여러 의무장교는 같은 자동 검사에서 동일 대상에 일반 치료를 중복 시전하지 않고, 수동 예약 대상과 실제 치료 직전 상태를 검사한다.

자동 지원은 현재 위치의 즉시 치료에 한정한다. 수동 조준·이동·스킬·Shift 예약 및 진행 중인 아이템·설치 행동을 우선한다. 대원별 자동 설정과 MP 보존율을 기존 경기 체크포인트에 보관한다. 이전 저장의 누락 필드는 수동과 미설정으로 읽으며 수동 명령 큐의 저장 형식은 유지한다.

- Edit Mode `AutoMedicineTests|MatchCheckpointStoreTests` 7/7. 우선순위, MP 보존 경계, 기존 저장 검증.
- Play Mode `Map01AutoMedicineTests|Map01MedicBalanceTests|Map01PlayerSaveTests.EightMemberRosterNamesLeaderAndSelectionGroupsSurviveContinue` 6/6. 실제 Map01 8인 출격, 두 의무장교의 치료 중복 방지, 감염 분리, 1m 경계, MP 보존과 수동 조준·이동·Shift 예약 우선, 기존 재감염·소생 규칙 및 설정의 저장·이어하기를 확인했다. 층 제한은 수동 치료와 같은 검증 경로를 사용한다.
- Windows x64 `Game/Builds/TFCORE10D/TaskForce.exe`. 숨김 `-batchmode -nographics -tfCore10D -tfFarmSeed 3112`로 8인, `-tfAutoMedicSolo` 추가로 1인 검증. 실제 편성 및 HUD 버튼으로 1인 자가 응급치료와 8인 일반·감염 치료 및 수동 우선을 확인했다. 둘 다 종료 코드 0. 로그 `Game/Logs/TFCORE10D-Windows-{Solo,Eight}.log`. 실제 키·마우스 입력과 화면·포커스 검증은 보류했다.

### 이후 Windows 검증 방식
소유자 지시에 따라 이 작업의 Unity 테스트, 빌드, 실행은 `Start-Process -WindowStyle Hidden`, `-batchmode -nographics`로만 수행했다. 사용자 게임·활성 창에는 접근하지 않았다. 후속 작업도 같은 방식을 따르며, 숨김 실행에서 창이 나타나는 방식은 보류한다.

## TF-CORE-11A Map01 아군 구출 및 연구 자료 회수

GDD v0.86 §1.2·§10.2·§10.3. Map01 생존에서 세계 시각 5~35분 사이에 알파팀 구출과 연구 자료 회수 임무가 각각 한 번 활성화된다. 임무 위치와 시각은 맵 데이터 및 경기 시드에서 정한다. 현재 지정 지점은 산림·검문소와 연구시설의 초기 배치다. 맵 레이아웃 Inspector의 SideObjectives 레이어와 Validate side objectives에서 위치·층·경로를 확인할 수 있다. 기존 고정 물자 배치 검증과 접촉 거리를 재사용한다.

선택한 대원이 같은 층의 도달 가능한 지점에서 표식이나 목표 HUD와 상호작용해 완료한다. 미니맵은 시야에 들어온 표식을 표시한다. 완료 ID를 경기 저장에 보관하고 결과 이력에 반영한다. 구출은 기본 해금 XP +30, 자료 회수는 +40과 연구 회수 업적을 지급한다. 자료 회수 시 생존 대원의 추상 공격력 배율 +10%가 경기 종료까지 적용된다. 계정 XP는 기존 결과 정산에서 난이도 배율을 적용하고, 탈출에 실패해도 완료한 임무는 정산한다. 같은 경기 ID의 중복 정산을 차단한다.

다음 맵 해금은 계정 이력에 세 임무의 완료 ID가 모두 있는지를 평가한다. 세 임무를 한 경기에서 완료한 경우의 +50 XP 규칙도 보상 모델에 포함했다. 이번 범위는 두 임무까지이며, 세 번째 시설 목표와 Map02 콘텐츠 및 임시 합류 대원의 스킬·배치는 후속이다. 두 임무만 완료하면 다음 맵은 잠긴 상태를 유지한다.

- Edit Mode `SurvivalObjectiveTests|SurvivalSettlementTests|MatchCheckpointStoreTests` 17/17. 시작 시각·중복·저장 ID 유효성, 실패 결과의 난이도 배율·정산 1회, 업적 및 누적 해금 조건을 검증했다.
- Play Mode `Map01PlayerSaveTests.SideObjectivesUseWorldContactAndPersistThroughContinue|Map01SettlementTests|Map01ResumeTests` 8개 통과. 8인 임무 검증은 이어하기에서 수동 저장 탭을 명시하도록 보완해 다시 실행했다. 월드 구출 표식과 HUD 자료 회수, 350 XP, 이어하기 후 완료 보존, 종료 후 공격력 보너스 종료를 확인했다.
- Windows x64 `Game/Builds/TFCORE11A/TaskForce.exe`. `-batchmode -nographics -tfCore11A -tfFarmSeed 3112`, 1인 확인에는 `-tfObjectiveSolo` 추가. 실제 편성 UI로 1인·8인 출격, 두 임무, 저장 상태에 포함된 완료 ID 및 결과 HUD를 검증했다. 보통 전원 탈출 정산은 1인 280 XP, 8인 350 XP이며 두 실행 모두 종료 코드 0이다. 로그 `Game/Logs/TFCORE11A-Windows-{Solo,Eight}.log`. 임무 시각은 검증 중 전진시켰다. 실제 전체 경기 시간, 화면, 수동 입력은 미검증이다.
- 빌드와 자동 검증을 모두 숨김 배치 모드로 실행했다. 사용자 게임과 활성 창은 건드리지 않았다.
## TF-CORE-11B Map01 표시 옵션 및 HD·FHD·QHD

GDD v0.86 §1.2·§1.3, AGENTS.md v29. 출격 전 **표시 설정**, 전장 **≡ 메뉴 → 표시 설정**에서 분대 카드, 전장 이름·HP바·레벨·진영 식별·중상 타이머, 배치 범위, 카메라 조작 안내, 기상 통신, 미니맵 임무·기상·분대 표식을 개별 전환한다. 색각 보조는 파랑·호박색과 원·마름모를 함께 사용한다. 이름과 레벨 표식은 화면 중첩을 줄이기 위해 기본 OFF다. UI 80~120%는 작은 창에서 패널이 넘치지 않도록 적용 배율을 제한한다. 표시 옵션은 기존 분대 카드 설정을 이어받고 세이브·프로필과 별도로 보관한다.

게임 창에서 1280×720, 1920×1080, 2560×1440, 현재 해상도 및 창·테두리 없는 전체화면을 선택한 뒤 **적용**을 누른다. 일반 Windows 플레이어에서만 Unity 화면 변경 API를 호출한다. 표시 메뉴가 열린 동안 게임을 멈추고 월드 명령을 차단한다. ESC는 표시 설정에서 일시정지 메뉴로, 다시 누르면 게임으로 돌아간다. 미니맵 필터와 표식 토글은 화면에만 영향을 준다.

- Edit Mode `GameDisplayOptionTests|SquadFormationTests|AutoGrowthTests|MatchCheckpointStoreTests` 23/23. 새 옵션 검증 5개와 편성·성장·저장 회귀 18개.
- Play Mode `Map01DisplayOptionsTests|Map01DifficultyTests|Map01AutoGrowthTests|Map01PlayerSaveTests.PauseSavesAndReturnsToFormationThenRestoresTheSameRun` 5/5. 실제 편성 메뉴, 8인 출격·카드, 모달 입력 차단·재개, 난이도·성장·저장과 이어하기 확인.
- Windows x64 `Game/Builds/TFCORE11B/TaskForce.exe`. `-batchmode -nographics -tfCore11B -tfFarmSeed 3112`로 8인, `-tfDisplaySolo` 추가로 1인. 실제 UI 버튼 경로와 960×720·FHD·QHD 가상 뷰포트의 설정 패널 경계, 게임 내 출력 크기 선택, 기존 화면 크기 유지와 모달 차단을 확인. 두 실행 종료 코드 0. 로그 `Game/Logs/TFCORE11B-Windows-{Solo,Eight}.log`.
- 모든 실행은 숨김·비그래픽 모드를 사용했다. 실제 화면 모드 전환, 글립·텍스트 잘림과 렌더링, 카메라·마우스 실입력 및 FHD 60FPS 실측은 미검증이다. 피해 숫자, 진동·번쩍임 강도, 별도 이탈 강조 및 그래픽·오디오 품질 옵션은 후속 표시 작업 범위다.
## TF-CORE-11C Map01 웨이브 통신 및 미니맵

GDD v0.86 §8.1·§8.5·§10.1·§10.4, AGENTS.md v29. 정규·최종 웨이브 시작 30초 전부터 한·영 통신 문구가 남은 초를 표시한다. 웨이브 시작 시 통신 안내를 내리고 기존 웨이브 패널에 진행 상태를 표시한다. 경기 시간과 웨이브 상태로 안내를 계산하므로 저장·이어하기에서 안내 시간이 남아 있으면 그 시점부터 표시하고, 지난 안내는 표시하지 않는다. 경기 저장 형식과 웨이브 수량표는 기존과 같다.

구조선 위치는 기존 45분 공개부터 임무용 미니맵에 표시된다. 50분 도착과 55분 마감은 기존 탈출 HUD를 사용한다. 구출·자료 회수 표식은 기존 시야 규칙을 따른다. 표시 설정에 웨이브 통신을 추가했고, 기존 미니맵 임무 토글은 구조선 표식에도 적용한다. 표시 설정 v1에서 웨이브 통신을 기본 ON으로 추가한다. 선택적 통신이 겹치면 지역 재난의 사전 경보가 우선이며, 나머지에는 첫 기상 안내, 웨이브 예고, 일반 기상 예고 순으로 공간을 사용한다. 재난 경계 필터가 꺼져 있어도 10초 경고 문구는 남는다. 웨이브 타이머·탈출 단계는 표식과 통신 토글에 관계없이 확인할 수 있다.

- Edit Mode `SurvivalWaveRunTests|WeatherRadioTests|MapEvacuationTests|GameDisplayOptionTests` 20/20.
- Play Mode 6/6. `Map01WeatherRadioTests|Map01EvacuationTests|Map01DisplayOptionsTests|Map01PlayerSaveTests.SideObjectivesUseWorldContactAndPersistThroughContinue` 5개 통과. `Map01PlayerSaveTests.ContinueProjectsTheSameWaveNoticeWithoutRevealingTheRescueSiteEarly`는 정규 타임라인으로 픽스처를 수정하여 별도로 실행했다. 실제 저장 메뉴에서 웨이브 예고 중 저장 후 이어하기, 구조선 후보 유지 및 공개 이후 표식, 필터를 검증했다.
- Windows x64 `Game/Builds/TFCORE11C/TaskForce.exe`. `-batchmode -nographics -tfCore11C -tfFarmSeed 3112`로 8인, `-tfAlertSolo`를 추가해 1인. 경기 시간을 전진시켜 실제 편성/표시 메뉴, 웨이브 통신→진행 상태, 지역 재난 우선, 구조선 표식 및 필터를 확인. 두 실행 종료 코드 0. 로그 `Game/Logs/TFCORE11C-Windows-{Solo,Eight}.log`.
- 모든 실행은 숨김·비그래픽 모드였다. 실제 화면 가독성·한글 글립·수동 입력·FPS·50분 연속 플레이는 미검증이다. 새 경고음 및 미확정 알림 시간은 적용하지 않았다.
## TF-CORE-12A Map01 50분 생존 준비 상태

기준 GDD v0.86, AGENTS.md v29. 아래 판정은 Windows 싱글 Map01 기준이다.

| 영역 | 확인된 내용 | 남은 검증 또는 작업 |
| --- | --- | --- |
| 편성·난이도·대원 | 10A~10D에서 1~8인 출격, 대장, 난이도 ID·기상·XP, 성장 계획·이어하기, 자동 의료 및 수동 명령 우선 검증 | 실제 키·마우스와 한·영 UI 가독성 검수. 일부 병과 스킬·설치물·소모품 미구현. 난이도별 추가 능력치와 일부 배치·효과 수치 미확정 |
| 웨이브·배회·기상 | 05B~05D, 06A~06C, 11C에서 일정·가중치·예고·대표 생성 검증. 12A에서 5~50분 10개 웨이브 일정, 0분·2분 간격 배회, 60초 기상 예고와 10분 주기 발생 검증 | 실체 수, 배회 위치 거절률, 누적 개체가 있는 상태의 최종 웨이브 부하 미검증. 공중 대체 비율과 배회 LV2 비율 미확정. 돌풍 실제 효과 보류 |
| 탈출·정산 | 07A/07B와 08B3에서 45/50/55분 경계, 전원·부분·실패 및 경계 전/첫 탑승 뒤 복원 검증. 12A에서 55분 마감과 실패 정산 1회 확인 | 사용자가 50분 동안 조작해서 탈출하는 연속 플레이와 최대 부하 미검증 |
| 저장·이어하기 | 08B3/08C에서 실제 런 복원, 수동·자동·복구 슬롯 확인. 12A에서 3분 복구·첫 웨이브 자동, 첫 웨이브 수동 저장과 체크포인트 미리보기 및 정산한 런의 재개 거부 확인 | 12B에서 조명·바리케이드 설치·회수 복원 추가. 발전기 설치·회수 및 수리 진행 중에는 안전상 저장 제한. 장시간 복구와 실부하에서의 저장 지연 미측정 |
| 서브미션·HUD | 11A~11C에서 구출·자료 회수, HUD/미니맵/표시 필터·알림 우선순위 검증 | 3번째 서브미션 및 구출 후 추가 대원 합류 미구현. 합류 인원·스킬 등 세부 미확정. Map02 해금 조건 전체를 플레이로 달성할 수 없음 |

**남은 우선순위.** P0은 별도 시간에 1인과 8인 실제 조작으로 출격→최종 웨이브→탈출 또는 마감→정산을 검수하고, 같은 조건에서 프레임 시간·메모리·활성 개체를 별도로 기록하는 것이다. 그 결과가 전체 플레이와 성능 완료 여부를 가른다. P1은 3번째 서브미션과 구출 대원 합류의 확정 항목 및 저장 제한을 정리하는 것이다. P2는 보류된 병과·아이템·수치와 선택적 HUD 표현이다.

Windows x64 `Game/Builds/TFCORE12A/TaskForce.exe`. 숨김 실행, BelowNormal, `-batchmode -nographics -job-worker-count 2 -tfCore12A -tfFarmSeed 3112`. 실제 편성 UI의 8인 보통 출격에서 시작해 시각을 전진시키는 통합 검증 1회. 로그 `Game/Logs/TFCORE12A-Windows.log`. 별도 Edit/Play Mode 재실행 없이 기존 검증 결과를 위 표에 참조했다. 설치·회수 복원과 08B3의 재시작/정산 세 경우를 재실행하지 않았다.

웨이브 생성 요청 10,699건을 콜백에서 집계했다(등급별 8,900 / 1,655 / 99 / 45). 배회 계획 2,800건은 검증 콜백에서 모두 거부해 실체 생성 없이 처리했다. 이는 실제 배회 위치 거절률을 뜻하지 않는다. 기존 정규 웨이브 최종 행 2,500은 일정 수량이다. 55분 탑승자가 없는 보통 경기에서 110 XP를 격리한 프로필에 한 번 계산하고, 정산한 경기의 슬롯이 재개되지 않음을 확인했다. 수동 조작, 실제 화면과 렌더링, 50분 연속 플레이, 최종 웨이브 실체 및 FPS는 미검증이다.
## TF-CORE-12B Map01 조명·바리케이드 설치 및 회수 이어하기

기준 GDD v0.86 §9.7·§10.4, AGENTS.md v29. 진행 중인 조명과 바리케이드 설치·회수는 대원 ID, 아이템 또는 설치물 ID, 슬롯, 배치 위치·방향 및 남은 시간으로 저장한다. 배치·회수 작업은 복원 시 물품이나 MP를 차감하지 않는다. 대원과 인벤토리·설치물의 복원이 끝난 뒤 기존 작업 검사를 거쳐 남은 시간만 이어간다. 저장 당시 지점이 유효했어도 복원 또는 완료 시 참조·거리·층·지면·점유가 유효하지 않으면 취소한다. 여러 대원의 설치 지점이 겹치면 먼저 성공한 작업의 설치물만 남고 다른 대원의 물품은 보존된다. 회수는 기존 HP·공간 판정을 사용하고 성공하면 원래 아이템 ID를 한 번 돌려준다.

기존 체크포인트는 읽을 수 있다. 진행 설치 작업이 있는 파일에서만 재개 데이터 버전 2를 기록한다. 발전기 설치·회수와 진행 중 수리는 기존과 같이 안전상 저장을 제한하며, 거부 시 수동·복구 저장의 기존 파일을 보존한다. 이어하기 실패로 편성 화면이 다시 열리면 슬롯 저장소가 준비된 뒤 오류를 표시한다. 공병 Q의 준비·충전과 정찰 시야 스킬은 기존 스킬 저장 경로를 유지한다.

- Edit Mode `MatchCheckpointStoreTests` 6/6. 버전 및 잘못된 설치 데이터 검사, 기존 파일과 백업 보존.
- Play Mode 5/5. 설치·회수 8인 이어하기, 참조 유실 취소, 기존 저장 백업 보존, 기존 저장·이어하기, 공병 Q 준비 중 저장과 재개 후 MP·충전 1회 차감을 선별 검증했다.
- Windows x64 `Game/Builds/TFCORE12B/TaskForce.exe`. 숨김 BelowNormal에서 `-batchmode -nographics -job-worker-count 2 -tfCore12B -tfFarmSeed 3112`로 8인, `-tfInstallSolo`를 추가해 1인. 실제 저장 후 종료와 이어하기 버튼 경로에서 두 실행 모두 종료 코드 0. 로그 `Game/Logs/TFCORE12B-Windows-{Solo,Eight}.log`.
- 수동 입력과 실제 화면, 50분 연속 플레이, 대규모 부하는 미검증이다.
## TF-CORE-12C Map01 RTS 이동과 별관 병목

기준 GDD v0.86, AGENTS.md v29. 별관 2층 측면 통로 가장자리의 Shift+우클릭을 가상 입력으로 재현했을 때 기존에는 4명 중 2명만 이동했고 2명은 `NoPath`였다. 기존 예약 이동이 대형의 최초 후보만 사용해 통로 바깥 좌표를 예약하는 경우였다.

예약 이동을 일반 이동과 같은 목적지 후보·NavMesh 샘플·간격 검사에 연결했다. 유효한 대체 좌표를 선택하고 각 예약 경로는 실행 차례의 위치에서 계산한다. 적합한 대형 목적지가 없으면 기존 이동 상태 안내를 표시하며 먼저 예약한 명령은 보존한다. 일반 우클릭 명령의 예약 취소, 정지, 아이템 접근 및 자동 지원보다 수동 명령 우선은 유지한다. 가속 없는 이동과 기존 속도·회피 설정, 맵·NavMesh 자산 및 저장 형식은 그대로다.

- Edit Mode `RtsGeometryTests.FourUnitFormationHasSeparatedCenteredSlotsAndAlternatives|RtsGeometryTests.DragThresholdAndReverseRectangleIncludeEdges` 2/2.
- Play Mode 7/7. `Map01PassageTests`에서 같은 위치로 Shift+우클릭한 4명이 서로 다른 목적지를 받아 실제 경사로와 통로를 걸어 2층에 도달했다. 맵 바깥 예약 거부 후 기존 예약이 유지됐다. `Map01FloorTests.GroundOrdersTraverseBothRampsAndTheConnectingPassage`, `Map01MovementPickupTests`의 첫 프레임 속도·우클릭 습득·취소 3건, `Map01ResumeTests`의 이동 뒤 치료와 사라진 보급품 취소 2건을 함께 확인했다.
- Windows x64 `Game/Builds/TFCORE12C/TaskForce.exe`. 숨김 BelowNormal, `-batchmode -nographics -job-worker-count 2 -tfCore12C -tfFarmSeed 3112`로 8인, `-tfPassageSolo` 추가로 1인. 실제 Map01 편성·선택과 월드 우클릭 경로로 전진기지 출입구까지 보행, 예약·범위 밖 명령 거부·정지를 검증했다. 지역–구조선 35/35, 직선 교량 5/5를 baked NavMesh로 확인했다. 로그 `Game/Logs/TFCORE12C-Windows-{Solo,Eight}.log`.
- 별관 1~3층 교차는 복층 검증 씬에서 확인했다. 일반 Map01의 1·8인 출입구 검증과 별개이며, 수동 입력, 실제 화면의 가독성, 혼잡·대규모 부하와 50분 연속 플레이는 미검증이다.
## TF-CORE-13A Map01 도감

GDD v0.86 §4·§10.5, AGENTS.md v29. 출격 전 편성 화면과 전장 **≡ 메뉴 → 도감**에서 아이템·몬스터·병과·특성·스킨을 페이지로 열람한다. 아이템은 기본 지급 또는 실제 인벤토리 획득, 몬스터는 기존 분대 공유 시야 발견을 기록한다. 미발견 항목은 이름과 상세를 `?`로 가리며, 미배치 공중 콘텐츠는 준비 중으로 구분한다. 이미 발견한 아이템은 현재 분대 보유 여부를 따로 표시한다. 도감 발견은 계정별 별도 버전 데이터에 남고 기존 프로필 XP, 해금 상태, 경기 저장이나 보상에는 영향이 없다.

등록 데이터에서 병과 능력치·배정 스킬, 특성 효과·해금 XP/헬 조건, 몬스터 등급·기본 수치, 아이템 종류·효과·기본 지급/보급 및 등장 시각을 표시한다. 미구현 스킬은 준비 중으로 표시한다. 스킨은 등록·보유·해금 기능과 실제 외형이 준비 중이다. 확정되지 않은 스킨 해금값, 몬스터 고유 효과, 기타 상태·날씨의 별도 항목과 신규 보상은 이번 범위에 포함되지 않는다.

- Edit Mode `EncyclopediaKnowledgeTests|SurvivalSettlementTests` 11/11. 발견 기록 재열기, 이전 프로필과 XP 유지, 상위 버전 원본 보호, EN/KO 문자열.
- Play Mode `Map01EncyclopediaTests|Map01DisplayOptionsTests|Map01PlayerSaveTests.PauseSavesAndReturnsToFormationThenRestoresTheSameRun` 3/3. 편성·일시정지에서 도감에 진입, 실제 보급품 획득·분대 시야 발견, 페이지 이동·스킨 준비 상태, 기존 메뉴·이어하기와 월드 입력 차단 확인.
- Windows x64 `Game/Builds/TFCORE13A/TaskForce.exe`. 숨김 BelowNormal, `-batchmode -nographics -job-worker-count 2 -tfCore13A -tfFarmSeed 3112`로 8인, `-tfGuideSolo` 추가로 1인. 실제 두 메뉴, 발견 전후 항목, 960×720·QHD에 대한 패널 경계 및 입력 차단을 확인했다. 두 실행 종료 코드 0. 로그 `Game/Logs/TFCORE13A-Windows-{Solo,Eight}.log`.
- 실제 화면 렌더링·한글 글립과 수동 입력, 전체 50분 경기 및 대규모 부하는 미검증이다.
## TF-CORE-13B Map01 환경 대응 아이템

기준 GDD v0.86 §8.5·§9.7, AGENTS.md v29. 방한복과 야간 관측복을 대체하는 승인 규칙을 등록했다. 모닥불은 기타 슬롯에서 사용해 기존 1m·같은 층·유효 지면·점유 검증으로 설치한다. 별도 시전 시간이 확정되지 않아 정상 설치 처리 틱에 배치한다. 설치 후 180초 동안 자리를 점유하고 블리자드가 활성인 동안만 반경 100m 안의 아군 대원에게 회복률을 초당 1.5 높인다. 여러 모닥불이 겹쳐도 한 번 적용한다. 기존 눈 피해·감속, HP 상한, 상급 감염의 자연회복 차단을 유지한다. 모닥불의 HP·내구도·회수와 동시 설치 수치 규칙은 보류했다.

야간투시경은 F1~F5 기타 슬롯의 패시브 장비다. 밤에 시야 +100m, 주야간 치명타 확률 +10%p이며 여러 개를 보유해도 효과는 한 번 적용한다. 기존 층·차폐·공유 시야와 뇌진탕의 시야 고정 규칙을 유지한다. 두 품목의 아이템 LV 및 보급 배치·추첨 가중치는 미정이므로 일반 파밍 후보에서 제외했다. 획득 후 도감에서 효과와 획득 경로의 준비 상태를 확인할 수 있다.

- Edit Mode `EnvironmentKitTests|WeatherCycleTests` 10/10. 기존 파밍 후보와 날씨 회귀, 제한 시간 체크포인트 검증.
- Play Mode `Map01EnvironmentKitTests|Map01WeatherTests.LiveMapWeatherCombinesNightVisionMovementAndResources|Map01PlayerSaveTests.PendingInstallationsAndRecoveryResumeIndependentlyFromPlayerMenu` 4/4. 배치 거리·중복 점유·중첩 회복·상급 감염·HP 상한·만료, 야간 전환과 장비별 상태, 실제 저장 메뉴에서 남은 시간과 인벤토리 이어하기를 검증했다.
- Windows x64 `Game/Builds/TFCORE13B/TaskForce.exe`. 숨김 BelowNormal에서 `-batchmode -nographics -job-worker-count 2 -tfCore13B -tfFarmSeed 3112` 8인, `-tfKitSolo` 추가 1인. 격리 프로필의 기타 슬롯 설치 경로와 날씨 효과, 도감, 설치물 HUD, 만료 확인. 두 실행 종료 코드 0. 로그 `Game/Logs/TFCORE13B-Windows-{Solo,Eight}.log`.
- 품목의 일반 경기 획득 수량·가중치는 확정 대기 중이다. 실제 화면·수동 입력, 장시간·대규모 부하는 미검증이다.

## TF-CORE-13C Map01 통신병 보급지원

기준 GDD v0.86 §6.4·§8.5, AGENTS.md v29 및 이번 단계 승인. 통신병 군사훈련 4단계에서 B → E로 착지점을 지정한다. 5초 동안 착지점에 낙하산 표식과 남은 시간을 표시하고, 완료 시 게임 공통 탄창 8개·치료제 2개·감염치료제 2개를 기존 바닥 아이템 흐름으로 배치한다. 기존 B → R은 재장전 입력이다. 물품은 종류별로 표시하며 회수하지 않으면 남는다. 기본 소모량은 MP 50, 기본 재사용 대기시간은 120초다. 완료 전 수동 취소나 착지 실패는 비용을 차감하지 않는다. 기존 예약 순서와 일시정지 규칙을 따른다.

돌풍은 지정 시점에 경기 시드·기상 이벤트·경기 시간·지정 위치를 사용해 화면의 상하좌우 한 방향을 선택한다. 이번 보급지원에만 승인된 LV1~4 오프셋 5/10/15/20m를 적용한다. §8.5의 기존 15/30/45/60m 수치는 다른 효과에 적용하거나 수정하지 않았다. 기존 보급품 배치의 같은 층·유효 지면·도달 가능성 검사를 사용하며 지정점이나 오프셋 착지점이 유효하지 않으면 요청을 거절한다. 대기 중 저장은 결정된 착지점과 남은 시간을 기존 명령 큐에 저장하고 기상이 달라져도 다시 추첨하지 않는다. 완료된 미회수 물품은 기존 월드 아이템 저장 형식을 따른다. 별도 최대 지정 거리는 확정 대기 중이다.

- Edit Mode `SupplySupportTests` 5/5, `SkillRegistryTests` 12/12. 새 보조 슬롯과 기존 스킬 배정, 네 등급의 오프셋과 화면 축·결정론, 평상시 오프셋 없음, 군사훈련 해금 및 기본 MP·CD·대기시간을 확인했다.
- Play Mode `Map01SupplySupportTests` 1/1. 편성·출격, 보조 스킬 HUD 입력, 유효하지 않은 지정점·취소, 실제 일시정지 저장 및 이어하기, 바뀐 기상에서 착지점 유지, 완료 시 한 번만 생성 및 기본 MP·CD, 세 품목의 실제 인벤토리 수량과 회수 중복 방지를 검증했다.
- Windows x64 `Game/Builds/TFCORE13C/TaskForce.exe` 별도 빌드 성공. 숨김 BelowNormal, `-batchmode -nographics -job-worker-count 2 -tfCore13C -tfFarmSeed 3112`. Map01 편성에서 통신병 한 명을 출격시키고 B → E의 지정, LV4 20m 착지점, 4.99초에는 미지급, 5초 이후 1회 지급과 MP 차감을 확인했다. 종료 코드 0. 로그 `Game/Logs/TFCORE13C-Windows-Solo.log`.
- 실제 화면의 낙하산 표식과 한글 가독성, 키보드·마우스 수동 조작, 장시간·대규모 부하는 미검증이다.

## TF-CORE-13D 개인 작전 복귀 기록 카드

GDD v0.86의 12월 26일 야간 기획 012 및 AGENTS.md v29 기준. Map01 경기 결과 또는 편성의 경기 기록에서 **상세 → 다음 대원 → 복귀 기록**으로 열람한다. 카드에서 상세로 돌아가거나 같은 보기에서 대원을 넘길 수 있다. 날짜, 맵, 난이도, 팀 결과, 개인 탈출·사망·미귀환 상태, 이름과 저장된 대원 ID를 보여 준다. 대원별 상세 통계의 생존 시간과 아군 체력 회복을 최대 두 항목까지 재사용한다. 과거 기록에 상세 통계가 없으면 최종 레벨을 보여 주고, 저장된 대원 ID가 없으면 기존 대원 번호를 표시한다.

개별 캐릭터 대사 원본은 확인되지 않아 한·영 공통 결과 문구를 사용한다. 전원 탈출, 부분 탈출에서 귀환한 대원, 사망, 미귀환을 각각 구분한다. 카드는 기존 경기 결과를 읽기만 하며 별도 저장이나 XP 정산을 추가하지 않는다. 기존 상세 통계와 표시 설정을 사용한다.

- Edit Mode `OperationReturnCardTests` 7/7. 전원·부분·실패와 개인 상태 조합, 한·영 문구, 동일 이름·병과의 고유 ID, 날짜·난이도·통계 및 과거 기록 대체 표시를 확인했다.
- Play Mode `Map01OperationReturnTests` 1/1. 실제 편성 8인 출격 후 검증용 시간 전진으로 부분 탈출을 만들고, 대원별 카드 선택과 기존 상세 전환, 저장된 프로필에서 카드 재열람 및 정산 중복 없음, 일반 프로필 미변경을 확인했다.
- Windows x64 `Game/Builds/TFCORE13D/TaskForce.exe` 빌드 성공. 숨김 BelowNormal, `-batchmode -nographics -job-worker-count 2 -tfCore13D -tfFarmSeed 3112`, 1인은 `-tfReturnSolo` 추가. 1인 전원 탈출과 8인 부분 탈출에서 실제 결과 화면, 카드·상세 전환 및 편성 화면 복귀 후 저장 기록 재열람을 확인했다. 두 실행 종료 코드 0. 로그 `Game/Logs/TFCORE13D-Windows-{Solo,Eight}.log`.
- 실제 화면의 배치·한글 글립과 수동 입력, 50분 실시간 경기 및 대규모 부하는 미검증이다.

## TF-CORE-14A Map01 대사와 자막

기획실 CHARACTER_DIALOGUE_DESIGN.md v0.3 §5·6·8, GDD v0.86 및 AGENTS.md v29 기준. 기존 공격대장의 경기 시작·동료 중상·임무 완료·구조선 도착·전원 탈출·일부 탈출과 통신병·스나이퍼 선택의 승인된 한국어 원문 8종을 연결했다. 영어는 같은 의미를 전달하는 자막 번역으로 추가했다. 대사 정의는 병과 또는 공격대장 직책과 상황 키로 나뉜다. 표시 이름은 현재 공격대장 또는 선택 대원에서 가져오며 플레이어 사령관에게 별도 인물이나 목소리를 부여하지 않는다.

기상·웨이브·지역 경보가 통신창을 우선 사용하고 중요 대사는 순서대로 기다린다. 일반 선택 응답은 대표 대원 한 명만 쓰며 대기열에 넣지 않는다. 같은 대원의 2초 재생 간격과 같은 선택 대사 연속 방지를 적용했다. 표시 시간 4초는 초기 UI 값이다. 중요 자막과 대원 자막을 표시 옵션에서 각각 끌 수 있고 기존 옵션 저장을 유지한다. 이미 처리된 시작·중상·임무·도착과 복원된 선택은 이어하기 때 다시 재생하지 않는다. 진행 중이던 자막과 큐도 복원하지 않는다.

공격대장이 탈출한 경기에서는 전원·일부 탈출의 승인 문구를 결과 화면과 실제 탈출한 대원의 복귀 카드에 사용한다. 사망·미귀환 기록과 그 외 경우에는 기존 개인 카드 문구를 사용한다. 다른 선택·이동·치료 대사와 대사 변형, 음성·음악은 후속이다.

- Edit Mode `MissionDialogueTests` 3/3. 중요 통신 대기·순서·중복, 일반 선택의 제한과 표시 옵션, 한국어 원문 및 영어 문자열, 결과·복귀 카드의 적용 조건 확인.
- Play Mode 3/3. `Map01MissionDialogueTests`에서 실제 편성·표시 옵션·기상 경보 우선·동료 중상·임무 완료와 수동 저장/이어하기 시 중복 방지를 확인했다. `Map01DisplayOptionsTests` 및 `Map01OperationReturnTests`에서 표시 메뉴와 기존 상세·복귀 카드 회귀를 확인했다.
- Windows x64 `Game/Builds/TFCORE14A/TaskForce.exe` 빌드 성공. 숨김 BelowNormal, `-batchmode -nographics -noaudio -job-worker-count 2 -tfCore14A -tfFarmSeed 3112`. 실제 편성→기상 경보 우선→경기 시작→통신병 선택→구조선 도착→일부 탈출 자막을 확인했다. 종료 코드 0. 로그 `Game/Logs/TFCORE14A-Windows-Dialogue.log`.
- 실제 화면의 배치·한글 글립, 수동 입력, 실시간 50분 경기 및 대규모 부하는 미검증이다.

## TF-CORE-14B 로컬 계정 프로필과 개발 빌드 업데이트 내역

GDD v0.86 §2 및 12월 26일 승인 기준. Map01 편성에서 **계정 프로필**을 열면 기존 저장 데이터로 해금 XP 잔액, 병과·특성 해금 상태, 기록된 싱글플레이 경기 수와 맵01 난이도별 전원 탈출·일부 탈출·실패 기록을 확인할 수 있다. **경기 기록**은 기존 결과·상세 통계로 연결한다. 이전 프로필 저장 형식과 경기 ID 중복 처리 규칙을 유지하며 열람으로 보상이나 저장 항목을 추가하지 않는다. 계정 레벨과 별도 누적 XP 산정은 확정 대기 중이다.

**업데이트 내역**은 프로필 또는 경기 일시정지 메뉴에서 다시 열 수 있다. Unity의 `Application.version`을 사용해 **개발 빌드 0.1.0**으로 표기한다. 이 로드맵에서 확인한 내용만 신규 콘텐츠·기능 변경·밸런스·수정/개선 탭에 작업 번호와 함께 넣었다. 밸런스 탭은 TF-CORE-04B에서 09B로 변경된 의무장교 Q 기본 HP 회복량의 전후 값을 표시한다. 일반 파밍 배치 미확정은 개발 내역에서 구분해 표시하며 공개 출시나 상용 버전을 표기하지 않는다.

- Edit Mode `AccountProfileTests|SurvivalSettlementTests` 12/12. 난이도별 결과 구분, 결과 ID 중복 방지, 구버전 프로필의 잔액·해금 보존, 한·영 개발 버전 및 전후 수치 표시 확인.
- Play Mode `Map01AccountProfileTests|Map01DisplayOptionsTests|Map01SettlementTests` 4/4. 편성·일시정지 실제 메뉴, 버전·분류 탭 재열람, 로컬 프로필 및 경기 통계 연결, 배경 출격 차단과 일시정지 복귀, 960×720·1920×1080·2560×1440 레이아웃 경계를 확인했다.
- Windows x64 `Game/Builds/TFCORE14B/TaskForce.exe` 빌드 성공. 숨김 BelowNormal, `-batchmode -nographics -noaudio -job-worker-count 2 -tfCore14B -tfFarmSeed 3112`. 계정 개요·특성·업데이트 재열람, 기존 경기 상세 통계, 일시정지와 복귀를 검증했다. 종료 코드 0. 로그 `Game/Logs/TFCORE14B-Windows-Account.log`.
- 렌더링 기준 글자·스크롤 가독성, 한글 글립, 수동 입력 및 실시간 50분·대규모 부하는 미검증이다.

## TF-CORE-14C 맵01 고정 배치 편집과 검증

GDD v0.86·AGENTS.md v29. Unity에서 맵01 또는 복층 검증 씬의 `Map01Layout`을 선택하고 **Edit supplies and mission points**를 누른다. **Fixed Supplies**와 **Side Objectives** 레이어에서 항목을 직접 수정하거나 Scene 마커를 옮길 수 있다. 고정 아이템은 기존 설정의 종류 ID, 수량, 층·좌표를 사용하며 지역을 직접 지정하거나 기존 지역 범위에서 자동 판정한다. 이전 치료제·감염치료제 항목은 기존 1층 단일 수량 배치를 유지한다.

변경은 초안에만 적용한다. **Validate draft**에서 항목 번호·좌표·오류를 확인하고, **Validate, apply and save**로 통과한 배치만 기존 에셋에 저장한다. 이전에 읽은 에셋이 바뀌었으면 다시 불러오기 전 적용을 막는다. 적용은 Unity Undo 한 동작으로 되돌릴 수 있다. **Reload draft from assets**는 변경하지 않은 원본을 읽어 재검증한다. 편집 중 Inspector를 닫으면 저장하지 않은 초안은 소멸한다. 숨김 배치 실행에서는 `TaskForce.Rts.Editor.Map01PlacementAudit.Run`으로 현재 맵의 배치를 읽기 전용 검사할 수 있다.

검증 항목은 카탈로그 및 임무 ID, 지원 수량, 발전기 기존 한도, 맵 경계·지역 참조와 층, 물·장애물·지면, 동일 층의 작성 좌표 및 NavMesh 보정 좌표 중복, 출격 지점에서 완전한 경로다. 맵의 기존 지역 범위는 편집 검증에만 사용한다. 이번 변경에서 고정 배치 에셋과 두 임무의 ID·위치, 웨이브·구조선 지점, 랜덤 스폰의 수량·가중치를 변경하지 않았다.

- Edit Mode `Map01PlacementAuthoringTests` 4/4. 원본 7개 보급 지점·2개 임무 지점과 NavMesh, 잘못된 ID·수량·지역·층·좌표 및 동일 위치 충돌, 임시 에셋의 검증 차단·Undo·저장·재로드를 확인했다.
- Play Mode `Map01PlacementToolsTests|Map01FarmingTests|Map01MissionDialogueTests` 3/3. 실제 출격으로 고정 배치와 기존 초기 랜덤 생성, 복층 테스트 맵 물품 습득, 임무 상호작용 및 저장/이어하기 회귀를 확인했다.
- Windows x64 `Game/Builds/TFCORE14C/TaskForce.exe` 빌드 전 배치 검사 7/7·2/2 통과. 숨김 BelowNormal에서 `-batchmode -nographics -noaudio -job-worker-count 2 -tfCore14C -tfFarmSeed 3112`로 출격해 기존 고정·랜덤 보급 생성 및 첫 가상 임무의 HUD 상호작용을 확인했다. 종료 코드 0. 로그 `Game/Logs/TFCORE14C-Windows-Placement.log`.
- Unity Inspector·Scene 마커의 화면 표시와 수동 드래그, 장시간·대규모 부하 검사는 수행하지 않았다.

## TF-CORE-14D 맵01 비전투 단축키 설정

GDD v0.86 §2·§5 및 승인 범위. **편성 또는 일시정지 → 표시 옵션 → 단축키 설정**에서 현재 키를 확인하고, 항목을 누른 뒤 새 키를 등록한다. Esc로 입력을 취소한다. 예약 키와 다른 동작에서 사용 중인 키는 이유를 표시하고 이전 값을 유지한다. 기본값 복원, 사용자 프리셋 한 벌 저장·불러오기, 활성 설정의 재실행 복원을 기존 로컬 표시 설정 저장소에 연결했다. 이전 설정은 기존 UI 설정을 보존하고 현재 기본 바인딩을 사용한다.

범위는 카메라 이동 4방향과 줌, 선택 대원 순환, 숫자 부대 10개, 커서 지점 이동·상호작용, 선택 추가·이동 예약·수량 분할 보조키, 일시정지·재개, 인벤토리 패널 표시와 주변 보급품 획득이다. 기본 우클릭 이동은 키보드 단축키로 바꿀 수 있다. 인벤토리와 주변 획득 키는 기본 미지정이며 기존 자동 패널 표시와 UI 버튼을 유지한다. Ctrl+부대 키로 지정하는 방식, 좌클릭·드래그 선택, 휠 시야각, Esc의 메뉴 뒤로·진행 중 명령 취소 역할, QWER/B와 기타 전투 키 및 F1~F8 슬롯 사용 키는 기존과 같다. 카메라·이동 안내와 인벤토리·일시정지·획득 표시에는 현재 값을 사용한다. 마우스 버튼이나 키 조합을 새로 등록하는 방식은 이번 설정에서 지원하지 않는다.

- Edit Mode `ShortcutBindingTests|GameDisplayOptionTests` 9/9. 기본값·예약 키·확대/축소 보조 키 충돌, 저장 설정 이행, 활성 설정과 프리셋 분리 검증.
- Play Mode `Map01ShortcutTests|Map01PassageTests|Map01MovementPickupTests|Map01DisplayOptionsTests|Map01LogisticsTests` 8/8. 실제 표시 옵션에서 가상 키보드로 키 등록, 예약·충돌·키 조합 경고 및 취소, 바꾼 카메라 이동·부대 지정/선택·커서 지점 예약 이동·인벤토리 표시·획득·일시정지/재개, 기존 우클릭·물자 전송 및 UI 입력 차단을 확인했다.
- Windows x64 `Game/Builds/TFCORE14D/TaskForce.exe` 빌드 성공. 숨김 BelowNormal, `-batchmode -nographics -noaudio -job-worker-count 2 -tfCore14D`로 격리된 설정에서 가상 키 입력·프리셋 저장·기본 복원을 확인한 뒤 플레이어를 종료했다. 새 프로세스가 활성 키와 프리셋을 복원했고, 실제 편성·출격 후 바꾼 키로 일시정지와 재개를 확인했다. 두 실행 종료 코드 0. 로그 `Game/Logs/TFCORE14D-Windows-{Save,Reload}.log`.
- 실제 키보드·마우스 수동 입력, 렌더링된 글자·키 배치별 가독성, 장시간·대규모 부하는 미검증이다.

## TF-CORE-14E Map01 상황별 도움말과 도감 바로가기

GDD v0.86 §2·§10 및 야간 기획의 문맥형 도움말 규칙을 적용했다. 대원 선택, 습득 공간 부족, 과적, 미투자 SP/AP, 부상·감염, 구조선 탑승, 물자 발견에 따라 기존 알림 영역에 한 번에 한 가지 도움말을 표시한다. 기상·웨이브·지역 경보, 임무 자막, 선택 대원의 행동 불가 상태에 우선권을 준다. 이동·상호작용과 명령 예약 문구에는 현재 단축키를 사용한다.

표시 시간 6초와 습득 관련 조건 유지 시간 12초는 초기 UI 값이다. 화면에 표시된 도움말만 열람 기록에 넣는다. 경보에 가려져 한 번도 표시되지 않은 도움말은 이후에도 조건이 맞으면 나타난다. 이미 노출된 도움말은 닫거나 경보가 끼어들어도 반복하지 않는다. 열람 기록은 경기 저장 대신 로컬 표시 설정에 저장한다. 이어하기·새 경기·재실행에서 같은 설정을 사용한다. **표시 옵션 → 상황별 도움말**에서 켜기·끄기와 기록 초기화를 할 수 있다.

도움말의 도감 버튼은 기존 도감을 열고, 발견한 치료제·감염치료제·예비 물자만 관련 상세에 연결한다. 치료제와 의무장교, 예비 물자와 보급 상자의 알려진 항목을 왕복할 수 있다. 미발견 항목은 물음표 표시로 유지한다. 도감 복귀 후 닫기 동작은 같은 프레임의 월드 입력을 차단한다. 경기 시간은 도움말과 이 경로의 도감에서 계속 흐른다.

- Edit Mode `ContextHelpTests|ShortcutBindingTests|GameDisplayOptionTests` 12/12. 우선순위와 시간 경계, 한 번씩 표시, 끄기·초기화 및 v4 설정 마이그레이션, 재열람 방지와 기존 단축키 설정을 확인했다.
- Play Mode `Map01ContextHelpTests|Map01ShortcutTests|Map01EncyclopediaTests` 3/3. 실제 편성에서 출격해 경보 우선·실시간 단축키 갱신·한글 문자열·시간 흐름·미발견 표시·관련 항목 이동과 복귀·입력 지연 차단·성장/부상/구조선 안내를 확인했다.
- Windows x64 `Game/Builds/TFCORE14E/TaskForce.exe` 빌드 성공. 숨김 BelowNormal, `-batchmode -nographics -noaudio -job-worker-count 2 -tfCore14E -tfFarmSeed 3112`로 8인, `-tfHelpSolo` 추가로 1인을 확인했다. 출격, 도움말 설정, 경보 우선, 바뀐 키 표시, 960×720/FHD/QHD 레이아웃 모델, 도감 마스킹·이동·복귀, 일반 표시 설정 격리까지 두 실행 모두 종료 코드 0. 로그 `Game/Logs/TFCORE14E-Windows-{Solo,Eight}.log`.
- 수동 키보드·마우스, 실제 화면 렌더와 한글 글립, 실시간 50분 및 대규모 부하는 별도 확인이 필요하다.

## TF-CORE-15A Map01 성능 기록 준비

`-tfPerformance`로 활성화하는 개발용 기록기를 추가했다. 실제 경과와 경기 시계, 메인 스레드 CPU 시간 평균/p95/p99 및 유효 표본, Unity/Mono 메모리와 GC, 활성 대원·NPC·대기 풀, 예정 요청 및 실제 생성 수, 경보·저장·탈출·정산 시각을 CSV와 JSON으로 기록한다. 고정 시드·빌드 ID·격리 저장 폴더·중단 신호의 실행 방법은 [PERFORMANCE.md](PERFORMANCE.md)에 적었다.

- Edit Mode `PerformanceTraceTests` 2/2. 백분위·두 시계·결측 표본·CSV 인용부호·중단 후 부분 기록 보존·기존 파일 보호를 확인했다.
- Play Mode `Map01PerformanceTests|Map01PlayerSaveTests` 12/12. 실제 편성으로 시작해 가속 시계에서 경보·구조선·정산 기록을 확인했고, 별도 경기 저장/복원 경로를 검증했다.
- Windows x64 `Game/Builds/TFCORE15A/TaskForce.exe` 빌드 및 저부하 숨김 실행 성공. 1인 편성, 배회 300 예정/8 생성·활성, 실제 3.330초/게임 3.069초, CPU 유효 표본 1,980개. 격리 저장과 부분 기록 종료를 확인했다. GUI·GPU/FPS·실시간 50분·2,500개체 동시 부하는 별도 승인 후 검증한다.

## TF-CORE-15B 장비 외형 연결과 그래픽 팀 인계

Map01 대원은 장비 인벤토리가 할당될 때 `EquipmentAppearance`를 연결한다. 장착·교체·해제의 기존 `EquipmentChanged`를 읽고, 불러올 때 복원된 인벤토리에서 장착 ID를 읽는다. 결과는 대원별 `SkinId`·`ArmorId`·`HeldItemId`와 `AppearanceChanged`로 조회한다. 같은 정의 ID의 다른 아이템 인스턴스로 교체하거나 무관한 부착물이 바뀌면 모델과 외형 이벤트를 다시 적용하지 않는다. 아이템 인스턴스의 저장 형식은 기존 인벤토리가 소유한다.

그래픽 팀은 대원 루트의 `EquipmentAppearance`에 `EquipmentAppearanceCatalog`를 지정하고, 스킨·의상/방어구·들고 있는 장비의 앵커를 대원 하위 Transform에 연결한다. 카탈로그의 키는 **슬롯과 안정 ID**의 조합이다. 장착 슬롯은 기존 아이템 정의 ID를 사용하고 스킨은 프리팹 기본 ID 또는 선택 시스템이 전달하는 `SetSkinId`를 사용한다. `SetSkinId(null)`은 작성된 기본값으로 돌아간다. 장비 관리와 독립된 외형 인터페이스이며, 스킨 선택 UI와 프로필 저장 경로는 향후 선택 시스템이 소유한다.

현재 앵커는 단일 서브메시의 정적 Mesh와 Material을 받는다. 생성되는 자식에는 Transform·MeshFilter·MeshRenderer만 있다. 스킨의 대체 메시가 있을 때만 지정한 기본 외형 렌더러를 숨긴다. 의상/들고 있는 장비는 해당 슬롯의 덧붙이는 모델만 표시한다. 누락·중복 ID 또는 불완전한 데이터는 기본 외형으로 돌아간다. 카탈로그가 없는 현재 회색 폴리곤 대원에는 기존 두 방어구의 상체 색상만 임시로 구분한다. 공유 머티리얼 대신 대원별 속성 블록을 사용한다. 최종 캐릭터 리그, 스킨 선택 화면 및 프로덕션 에셋 적합성은 그래픽 작업에서 검수한다.

- Edit Mode `EquipmentAppearanceTests` 2/2. 슬롯별 ID 조회, 누락·중복 처리, 렌더러 전용 모델, 기본 렌더러 복구와 동일 ID 중복 억제를 확인했다.
- Play Mode 새 `Map01EquipmentAppearanceTests` 2/2, 기존 `Map01InventoryTests` 2/2. 실제 편성→출격→방어구 습득·교체·해제→수동 저장→편성 화면에서 불러오기를 실행했다. 1인과 8인의 대원 ID, 장비 인스턴스 ID, 색상 상태를 대조했다.
- Windows x64 `Game/Builds/TFCORE15B/TaskForce.exe` 빌드 성공. 숨김 BelowNormal, `-batchmode -nographics -noaudio -job-worker-count 2 -tfCore15B -tfFarmSeed 3112`에 1인 실행은 `-tfAppearanceSolo`를 추가했다. 두 실행 모두 종료 코드 0. 정규 프로필을 분리하고 실제 편성·장비·저장 메뉴에서 외형 상태 및 인스턴스 복원을 확인했다. 로그 `Game/Logs/TFCORE15B-Windows-Verified-{Solo,Eight}.log`.
- Edit/Play에서 머티리얼 속성 블록과 메시 바인딩을 확인했다. Null 그래픽 장치의 Windows 실행은 외형 상태와 되돌리기를 확인했다. 실제 화면의 색·모델 렌더링, 최종 캐릭터 아트 및 사용자 수동 조작은 미검증이다.

## TF-CORE-15C Map01 그래픽 프리셋과 프레임 설정

편성 화면 또는 경기 중 일시정지 메뉴의 **표시 옵션 → 그래픽**에서 프리셋, 그림자 표시 거리, FPS 제한, 수직 동기화를 설정한다. 낮음/보통/높음/최고의 기본 렌더링 배율은 각각 75/100/110/125%, 그림자 거리는 25/50/250/450m다. 프리셋 선택 후 그림자 거리를 끄거나 개별 등급으로 바꿀 수 있다. URP 활성 에셋의 런타임 사본에 배율과 거리를 적용하며, 기본값에서는 원래 에셋을 사용한다. 개별 파티클·이펙트 품질과 새 카메라 감도 조절은 후속이다.

FPS 제한은 30/60/120/무제한이다. 수직 동기화를 켜면 Unity가 표시 장치의 주사율에 맞추고, 저장한 제한은 수직 동기화를 끄면 다시 적용된다. 기본값 복원은 보통, 그림자 50m, 무제한, 수직 동기화 끄기로 되돌린다. 표시 설정 저장 형식 v6에는 그래픽 설정을 추가한다. 이전 저장 형식에는 그래픽 기본값을 적용하며 기존 해상도·창 모드·표시 설정을 읽는다. 그래픽 조작은 Unity 렌더링 설정에만 적용한다.

TF-CORE-15A의 `summary.json`에는 기록 시작·종료 시 선택 프리셋과 그림자 옵션, 저장 FPS 제한, Unity의 실제 렌더링 배율·그림자 거리·VSync·목표 FPS 설정을 추가했다. 목표 FPS는 엔진 설정값이다. 측정 GPU 시간과 FPS는 `N/A`로 기록한다.

- Edit Mode `GameGraphicsOptionsTests|GameDisplayOptionTests` 12/12. 네 프리셋·개별 그림자·VSync 및 FPS 우선순위, 이전 설정 마이그레이션, 손상된 그래픽 값의 기본 복원과 기존 표시값 보존을 확인했다.
- Play Mode `Map01GraphicsOptionsTests` 1/1. 편성·일시정지 메뉴 적용, 960×720/FHD/QHD 한·영 레이아웃, 원본 URP 에셋 복귀, 경기 일시정지·재개와 월드 입력 차단을 확인했다.
- Windows x64 `Game/Builds/TFCORE15C/TaskForce.exe` 빌드 성공. 숨김 BelowNormal, `-batchmode -nographics -noaudio -job-worker-count 2 -tfCore15C -tfGraphicsSession <임시-GUID>`로 격리 저장, 두 번째 프로세스에 `-tfGraphicsReopen`을 추가해 복원·한글 레이아웃·기본값을 확인했다. 두 실행 종료 코드 0. 로그 `Game/Logs/TFCORE15C-Windows-{Save,Reopen}.log`.
- 별도 저부하 진단에서 8개 NPC, 시드 3112, 3.341초 구간의 시작·종료 그래픽 설정을 `Game/Logs/TFCORE15C-Trace/smoke-3112/summary.json`에서 확인했다. 실제 픽셀 렌더링·화면 주사율·GPU/FPS·50분 및 대규모 부하는 미검증이다.

## TF-CORE-15D Map01 카메라 감도와 환경 조명

편성·일시정지 메뉴의 **표시 옵션 → 그래픽 → 카메라와 조명**에서 이동·회전·줌 감도를 각각 50~150% 범위의 10% 간격으로 조절한다. 기본 100%는 기존 반응을 사용한다. 이동 감도는 입력당 이동 속도에, 회전·줌 감도는 한 단계의 입력량과 보간 속도에 적용한다. 도움말에는 현재 이동·줌 키와 마우스 휠을 표시하며 설정은 같은 카메라 동작에 적용된다. 카메라 범위는 회전 50~90도, 줌 75~275, 초점 좌표 축별 ±1,500이다.

Map01의 기존 방향 조명 `Sun`을 환경 조명 밝기에 연결했다. 설정은 기준 밝기의 75/100/125%이며, 100%는 씬에 지정된 밝기 1.5를 사용한다. 이 옵션은 조명 밝기에만 적용한다. 부대 시야, 기상 판정, 기존 전장·미니맵 알림은 각 게임 규칙에서 관리한다. 실제 품질을 조절할 장식 안개나 파티클 계층이 현재 Map01에 없으므로 해당 품질 메뉴는 후속으로 남겼다.

표시 설정 v7은 카메라와 조명을 함께 저장하며 이전 저장 형식에는 기본값을 적용한다. **카메라·조명 기본값 복원**은 세 감도를 100%, 환경 조명을 보통으로 돌린다. TF-CORE-15A 진단 기록의 시작·종료 메타데이터에 각 감도, 선택한 조명 단계와 실제 방향 조명 밝기를 추가했다.

- Edit Mode `CameraSceneOptionsTests|GameGraphicsOptionsTests|GameDisplayOptionTests` 15/15. 축별 범위, 설정 마이그레이션과 재열기를 확인했다. Play Mode 3/3. 마우스 휠·재지정 줌 키, 카메라 범위, 환경 조명 밝기와 시야 판정 독립성, 기존 그래픽 및 카메라 조작을 검증했다.
- Windows x64 `Game/Builds/TFCORE15D/TaskForce.exe` 빌드 성공. 숨김 BelowNormal에서 `-batchmode -nographics -noaudio -job-worker-count 2 -tfCore15D -tfCameraSession <임시-GUID>`, 두 번째 프로세스에 `-tfCameraReopen`을 추가해 재실행·복원·기본값을 검증했다. 960×720/FHD/QHD 한·영 레이아웃을 확인했다. 로그 `Game/Logs/TFCORE15D-Windows-{Save,Reopen}.log`.
- 별도 8 NPC 저부하 진단의 시작·종료 카메라 값 100/100/100%와 조명 1.5는 `Game/Logs/TFCORE15D-Trace/smoke-3112/summary.json`에서 확인했다. 실제 화면 조명과 픽셀 렌더링은 미검증이다.

## TF-CORE-16A 실시간 Map01과 군중 부하

별도 Windows x64 `Game/Builds/TFCORE16A/TaskForce.exe`와 [진단 실행·결과](PERFORMANCE.md)를 보존했다. 숨김, Null 그래픽, 격리 프로필, 게임 속도 1배로 실행했다. 표준 8인 실시간 경기는 구조선 공개·접근 후 게임 46분 46.5초에 8명 사망으로 종료됐다. 정산 1회. 50분 도착·탑승과 55분 경계의 실시간 검증은 미완이다. 활성 NPC 최대 10,693개, CPU p95 62.354ms/p99 107.304ms.

별도의 300/500/1,000/2,500 단계는 모두 같은 수의 실제 비전투 렌더러와 NavMeshAgent 인스턴스를 확인했다. 2,500개 단계의 p95/p99는 16.678/16.855ms, 이동 요청 승인 2,493건, 비활성 풀 반환 2,500개다. 일반 몬스터 AI와 실제 렌더 부하는 각 검증 방식의 범위를 구분한다. 확인한 병목은 실시간 경기의 긴 메인 스레드 프레임 구간이며, 서브시스템별 기여와 GPU/FPS는 미검증이다.

- Edit Mode `PerformanceTraceTests` 2/2, Play Mode `Map01PerformanceTests` 1/1. Windows 실시간·군중 검증 프로세스는 각각 종료 코드 0으로 기록을 완결했다. 자세한 수치와 재현 명령은 PERFORMANCE.md에 있다.


## TF-CORE-16B Map01 대원 목록 HUD 텍스트 할당 절감

`PrototypeHud.Roster.cs`에서 그룹 인원·이름·대장 표식·상태·언어 변경 시 텍스트를 갱신한다. Windows x64 `Game/Builds/TFCORE16B/TaskForce.exe`를 빌드해 같은 8인 편성·실제 NPC 8개·시드 3112로 비교했다. HUD 갱신 512회당 Mono 사용 힙 증가량 중앙값 548,864 → 180,224바이트(67.2% 감소). 측정 방식, 양성 대조, 전체 로그와 실행 방법은 [PERFORMANCE.md](PERFORMANCE.md)를 참조한다.

- Play Mode `Map01RosterTextTests|Map01DisplayOptionsTests` 2/2. 실제 편성 진입, 숨김 중 그룹 인원 갱신, 다시 표시한 대원 이름·대장 표식·탈출 상태, 한영 변경과 표시 옵션·월드 입력 차단을 확인했다. 로컬 결과 `Game/Logs/TFCORE16B-PlayMode.xml`.
- Windows 숨김·BelowNormal 비교 두 번 모두 종료 코드 0. 수동 창 조작, GPU/FPS, 실제 50분 재실행, 2,500개 재측정은 이번 범위에서 미검증.


## TF-CORE-16C 비전투 캡슐 오프스크린 렌더 계측

16A의 300/500/1,000/2,500 단계와 성능 기록 형식을 재사용해, 빈 임시 씬의 캡슐을 URP 카메라와 RenderTexture로 그리는 개발용 Editor 배치 진단을 추가했다. Windows Radeon RX 570/D3D11에서 FHD·QHD별 모든 활성 캡슐의 중심 픽셀을 확인했다. 2,500개 CPU 렌더 요청 p95는 FHD 6.630ms, QHD 6.424ms다. 두 해상도에서 GPU 시간 표본이 없어 GPU/FPS는 N/A다. Null 대조에서 렌더 결과 미측정 표시도 확인했다. 게임 전체 프레임 시간과 50분 수동 플레이는 이번 범위 밖이다.

- Edit Mode `OffscreenCrowdValidationTests|PerformanceTraceTests` 8/8. Windows 숨김·BelowNormal Editor 배치 실제 진단 FHD/QHD/Null 3회 모두 종료 코드 0. 별도 플레이어 빌드 없이 Editor 전용 진입점을 검증했다.
- [PERFORMANCE.md](PERFORMANCE.md)의 전체 표, 장비와 계측 한계, 재현 인수 및 원본 경로 참조.


## TF-CORE-16D 백업 재개 후 자동 저장 복구

손상된 자동 저장 원본을 두고 **이전 저장으로 이어하기**를 선택하면 경기는 재개됐지만, 다음 자동 저장이 같은 손상 파일 때문에 `Corrupt`로 거절됐다. Windows Play Mode의 Map01 저장 메뉴에서 변경 전 실패를 재현했다.

백업에서 경기 복원이 성공해야 해당 자동 저장 유형과 슬롯에 대한 복구가 허용된다. 이후 저장할 때 정상 백업의 런 ID·저장 종류·저장 시각을 슬롯 잠금 안에서 다시 확인한다. 조건에 맞으면 새 임시 파일을 디스크에 플러시한 뒤 손상 원본을 원자적으로 교체한다. 정상 `.bak`는 유지하며 복구 권한은 저장 성공 후 소진한다. 공유 잠금 등으로 교체가 실패하면 원본과 정상 백업을 보존한다. 수동 슬롯, 저장 포맷과 정산 규칙은 기존 흐름을 사용한다.

- Play Mode 3/3. `ResumingRecoveryBackupAllowsFreshRecoveryAndKeepsLastGoodBytes`, `LargeDetachedMetadataCheckpointKeepsHealthyBackupThroughFailedAndSuccessfulRepair`, `CorruptRecoveryOffersBackupAndDeletingConfirmedSlotKeepsOtherSlots`. 실제 메뉴로 같은 런을 재개하고 새 원본·이전 백업을 각각 확인했다.
- 일반 시야 영역 메타데이터 10,693건을 실제 월드 개체 생성 없이 저장했다. 새 원본은 1,817,745바이트, 이전 정상 백업은 1,817,751바이트였다. 파일 공유 잠금으로 교체를 실패시킨 뒤 양쪽 파일의 보존과 임시 파일 정리를 확인했고, 잠금 해제 후 재시도 및 전체 ID 로드가 성공했다.
- Windows 11, Unity 6000.3.31f1 배치, `-batchmode -nographics -noaudio`, 숨김·BelowNormal, 테스트별 임시 슬롯. 단일 표본의 최초 쓰기 85ms, 복구 쓰기 175ms, 새 원본 읽기 92ms. 별도 ART31 작업과의 CPU·디스크 경합은 계측하지 않아 성능 비교 기준으로 사용하지 않는다. 실제 전원 차단, 50분 경기 재실행과 수동 화면 검수는 미실시.
- Edit Mode 8/8. `MatchCheckpointStoreTests|PartialAndFailedRewardsCarryFractionsThroughReloadAndPurchases`. 타 런·다른 백업 시각·호환 불가 원본 거부 및 프로필 재로드 후 동일 런 중복 정산 방지를 확인했다.
- Edit/Play 로그 `Game/Logs/TFCORE16D-{EditMode,PlayMode}.{log,xml}`. 변경 전 실패는 `Game/Logs/TFCORE16D-PlayMode-Before.xml`.


## TF-CORE-17A Map01 지형 구역 경계 편집

기존 Map01 Layout Inspector의 **Scene overlay → Terrain**에서 Scene 표식이나 **Terrain zone** 목록으로 구역 하나를 선택한다. ID와 층을 확인하고 **Minimum X / Z (m)** 및 **Maximum X / Z (m)**로 경계를 편집한다. Inspector에 새 면적이 표시되며, Map01 Scene 뷰에는 현재 경계와 유효한 초안 경계가 함께 표시된다. **Snap draft to 5 m grid**로 두 꼭짓점을 격자에 맞추고, **Reset bounds draft**로 현재 에셋에서 초안을 다시 불러온다.

**Apply terrain bounds**가 기존 레이아웃 검사를 통과하면 선택한 지형 구역의 사각형만 에셋에 반영한다. 범위 밖, 역전, 면적 0, 잘못된 좌표 또는 선택 이후 변경된 구역은 거부한다. 적용은 Unity Undo/Redo 한 단계이며 디스크 저장은 기존 **Save base layout**을 사용한다. 실제 이동 가능 여부는 기존 NavMesh Bake/Audit에서 별도로 확인한다.

- 숨김 Windows Unity Edit Mode `Map01TerrainBoundsDraftTests|Map01PlacementAuthoringTests` 10/10. 테스트용 복제본에서 격자·면적·경계 거부·오래된 초안·선택 구역만 적용·Undo/Redo를 확인했다. 기존 고정 아이템·임무 표식 검사 및 저장/재로딩 회귀도 통과했다.
- 실제 Inspector 클릭과 Scene 뷰 표시는 수동 미검증이다. Map01 원본 씬·레이아웃 에셋과 저장 형식은 변경되지 않았다. 테스트 로그 `Game/Logs/TFCORE17A-EditMode-Verified.{log,xml}`.


## TF-CORE-17B Map01 개별 건물 배치

Map01의 `Map01 | 6 x 6 sectors` 아래 지역별 schematic 그룹에 있는 기존 `Massing` 건물을 편집한다. Unity에서 대상 하나를 선택하고 **Task Force → Map01 → Place schematic building → Use selected scene object**를 사용하거나 도구의 **Building** 필드에 해당 대상을 지정한다. X/Z 위치와 방향을 조절하고 **Snap to 5 m / 15°**로 초안을 정렬한다. 유효한 초안은 Scene 뷰에 윤곽으로 표시된다.

**Apply building placement**는 회전한 건물의 전체 외곽이 맵 안에 있고 초안 작성 이후 대상이나 상위 Transform이 바뀌지 않았을 때 한 건물만 적용한다. 높이와 크기는 유지되고 Unity Undo/Redo 한 단계로 처리된다. Scene의 기존 Transform을 수정하므로 적용 후 저장은 일반 Scene 저장을 사용한다. 충돌체가 있는 오브젝트는 제외한다. 건물 간 겹침과 내비게이션은 이 도구의 검증 범위 밖이다.

- 숨김 Windows Unity Edit Mode `Map01BuildingPlacementTests|Map01TerrainBoundsDraftTests` 10/10. 임시 Preview Scene에서 스냅·회전 시 외곽 경계·오래된 초안 거부·Undo/Redo 및 다른 오브젝트의 위치 보존을 확인했다. 기존 Map01 씬의 대상 18개는 읽기 전용으로 식별했다.
- 실제 도구 창 조작과 Scene 뷰 미리보기는 수동 미검증이다. Map01 원본 씬·레이아웃 에셋·저장 스키마는 변경되지 않았다. 테스트 로그 `Game/Logs/TFCORE17B-EditMode-Verified.{log,xml}`.


## TF-CORE-17C 건물 배치 바닥 진단

**Task Force → Map01 → Place schematic building**의 **Ground samples**에서 현재 배치와 초안 아래의 이동 가능·이동 불가·맵 외부 표본 수를 나란히 비교한다. 바닥의 3×3 표본은 건물 위치와 방향을 따라 움직인다. 초안 표본이 기존 이동 가능 지형과 겹치면 참고 경고를 표시한다. 초안이 유효하지 않으면 기존 배치 오류를 표시한다.

진단은 `MapRoute.SectorSamples`와 `Map01Layout.GroundTraversable`을 재사용한다. 작성된 1층 지형을 표본으로 확인하는 읽기 전용 검사이며, 배치를 막거나 씬을 변경하지 않는다. 표본 사이, 실제 NavMesh 연결 및 건물끼리의 겹침은 이 검사에 포함되지 않는다. 경로 연결성은 기존 **Audit baked routes**에서 따로 확인한다.

- 숨김 Windows Edit Mode `Map01BuildingPlacementTests|Map01PlacementAuthoringTests` 10/10. 임시 지형에서 9/9 이동 가능 표본이 이동 후 3/9로 바뀌는 결과, 회전 반영, 상층 설정 분리, 원본 Transform과 레이아웃 미변경을 확인했다. 기존 고정 배치·목표 검증 회귀도 통과했다. 창 표시와 수동 조작은 미검증. 로그 `Game/Logs/TFCORE17C-EditMode.{log,xml}`.


## TF-CORE-18A Windows 내부 QA 후보

실행 파일은 [Game/Builds/TFCORE18A/TaskForce.exe](../Game/Builds/TFCORE18A/TaskForce.exe)다. 폴더 안에서 `TaskForce.exe`를 평소처럼 실행한다. 빌드 버전 0.1.0, Unity 6000.3.31f1, Windows x64, 기준 소스 `2f59c48`의 싱글 Map01이다. 빌드 재현 진입점은 `TaskForce.Rts.Editor.Map01SceneAuthoring.BuildInternalQaWindows`다.

QA 빌드의 제품 이름은 **Task Force Game QA**다. Windows에서 일반 개발 빌드와 별도 사용자 설정·계정·저장 슬롯을 사용하므로 첫 실행에서 기존 계정 기록이 비어 있어도 정상이다. QA 플레이어 로그는 `%USERPROFILE%\AppData\LocalLow\Task Force\Task Force Game QA\Player.log`에서 확인할 수 있다. 빌드 후 저장소의 원래 제품 이름과 ProjectSettings 파일은 그대로인 것을 확인했다.

### 5~10분 조작 체크리스트

1. **1인 출격** · 편성 화면에서 대원 한 명을 추가하고 팀명과 대장을 지정한다. **전투 시작**을 눌렀을 때 Map01이 열리고 하단에 대원 한 명과 선택 상태가 표시되는지 확인한다.
2. **이동과 물자** · 대원을 선택하고 빈 지면을 우클릭해 이동하는지 본다. 표시된 물자를 우클릭해 접근한 뒤 선택 대원의 인벤토리 수량이 바뀌는지 확인한다. 접근 중 `Esc`로 명령을 취소한 뒤 같은 물자를 다시 선택해 본다.
3. **입력과 화면** · 방향키로 카메라 이동, 마우스 휠로 각도 변경, `+`/`-`로 확대·축소를 확인한다. **≡ 메뉴 → 표시 설정**에서 창 모드와 FHD 또는 지원되는 QHD를 확인한다. 키보드 단축키 메뉴와 한영 전환 후 라벨이 맞는지, 설정 메뉴가 열린 동안 지면 우클릭이 이동으로 이어지지 않는지 본다.
4. **저장과 이어하기** · **≡ 메뉴 → 저장 후 편성 화면으로**에서 슬롯 이름을 입력한다. **저장한 경기 → 수동 저장 → 이어하기**로 돌아와 팀명·대원 수·인벤토리·경기 시간이 복원되는지 확인한다.
5. **8인 출격과 표시** · 저장 후 편성으로 돌아와 새 팀에 대원 여덟 명과 대장을 지정한다. 출격한 뒤 하단에 여덟 명이 보이는지, 개별 클릭과 분대 선택이 동작하는지 확인한다. 날씨 안내가 보이는지 확인하고 **계정 프로필**에서 경기 기록 메뉴를 연다. 구조선 표시는 공개 시점에 아래 장시간 기록표로 확인한다.

### 50분 수동 플레이 기록

별도 경기로 시작하고 실제 시계와 게임 타이머를 구분해 적는다. 50분 전에 끝나면 종료 결과와 종료 시간을 그대로 남긴다. 저장 후 재개한 경우 시각과 파일명을 적는다. 도달하지 못한 항목은 `미도달`로 기록한다.

| 기록 항목 | 남길 내용 |
|---|---|
| 실행 조건 | QA 버전, 시작 시각, 난이도, 편성 인원, 해상도와 창 모드 |
| 구조선 UI | 45분 위치 표시, 50분 도착 표시, 55분 탑승 마감 중 실제 도달한 시점과 화면 문구 |
| 종료·계정 | 게임 타이머와 실제 경과, 결과 문구, 탈출·사망·미탈출 인원, 계정 기록·XP 표시 |
| 재현 자료 | 시점, 직전 조작, 저장 슬롯명, 오류 문구 또는 화면, 해당 실행의 QA `Player.log` |

기존 [16A 실시간 기록](PERFORMANCE.md#6-tf-core-16a-실시간-경기와-군중-부하-검증)은 **게임 46분 46.482초에 8명 전원 탈락, 탈출 0명**이다. 실제 경과는 2,811.585초였다. 18A에서 새 50분 경기나 수동 화면 검수는 실행하지 않았다.

### 자동 검증과 미확인 사항

- Edit Mode 37/37. 입력 바인딩, 해상도·그래픽·카메라 설정, 날씨 통신, 저장 슬롯 보호, 결과 계산 및 프로필 중복 정산 방지를 선별 검증했다.
- Play Mode 11/11. 1인·8인 편성 흐름, 모의 우클릭 이동·획득과 취소, 옵션 메뉴의 월드 입력 차단, 960×720/FHD/QHD UI 레이아웃 계산, 수동 저장 복원 및 백업, 날씨·구조선 공개, 계정 결과 기록 메뉴를 검증했다. 종료 결과는 격리된 예시 기록으로 확인했다.
- 후보 플레이어 숨김 검증 5/5 통과. 1인 편성·계정/이력은 `-tfCore14B`, 8인 편성·날씨 및 구조선 표시는 `-tfCore11C`, Map01 8인 이동·35개 경로·5개 교량은 `-tfCore12C`, 그래픽 저장/재실행은 `-tfCore15C` 두 번이다. 실제 GPU·FPS, 창 크기와 물리 입력은 미검증이다.
- 추가로 실행한 기존 `-tfCore04D` 종합 진단은 Map01 후보에서 검증 실패 코드 2를 반환했다. 접근·획득·빈 물자 거부는 통과했으나, Map01Floors 빌드용 300m 및 그룹 속도 기준은 통과하지 않았다. 해당 기준을 후보 통과 건수에 넣지 않았다. 올바른 Map01 이동 진단과 Play Mode 모의 우클릭 테스트가 각각 통과해 이번에는 이동 규칙을 수정하지 않았다.
- 로그는 `Game/Logs/TFCORE18A-{Build,EditMode,PlayMode}.log`, `Game/Logs/TFCORE18A-Windows-*.log`에 있다. 모든 자동 실행은 숨김·BelowNormal 배치 및 격리된 프로필로 진행했다.


## TF-CORE-18B Map01 이동 진단 기준점 보정

18A의 속도 실패는 Map01 후보에서 Map01Floors용 이동 진단을 실행했을 때 발생했다. 같은 Windows 빌드로 두 씬을 따로 열어 재현했다. 시작 표식의 Y는 0m이지만 Map01의 해당 NavMesh 높이는 **0.250m**, Map01Floors는 **0.023m**였다. 기존 0.2m의 3차원 탐색은 Map01에서 실패했고, 진단은 기본 출격 위치에서 약 205m를 이동한 값을 300m 기준과 비교했다. 그룹 검사는 실패 결과의 좌표를 다시 사용해 무효 위치를 에이전트에 전달했다. 원래 Map01Floors 씬은 기존 진단 그대로 30.000m/s와 10.017초로 통과했다.

진단에서 시작·종점·그룹 출발 표식을 기존 경로 감사의 바닥 탐색으로 먼저 해석하고, 해당 에이전트의 NavMesh와 원래 수평 허용 범위 0.2m를 확인한다. 검사 실패 시 이동 명령이나 Warp를 실행하기 전에 중단한다. 기존 첫 이동 속도, 300m 시간, 그룹 분리 기준 및 실제 캐릭터 이동 설정은 그대로다.

| 수정 후 Windows 배치 | 첫 이동 스텝 | 이동 거리 | 게임 시간 | 2인 첫 이동 스텝 |
|---|---:|---:|---:|---:|
| Map01 | 30.000 m/s | 299.995 m | 10.017초 | 30.003 / 29.998 m/s |
| Map01Floors | 30.000 m/s | 299.995 m | 10.017초 | 30.003 / 29.998 m/s |

- 동일 시드 3112, 날씨 안개, 숨김 Null 그래픽·BelowNormal. 두 씬의 수정본 모두 정지, 그룹 목적지 분리, 물자 접근·획득·빈 상자 거부까지 통과했다. 첫 이동은 두 씬 모두 명령 이후 두 번째 시뮬레이션 프레임이며 표는 이동이 시작된 스텝의 속도다.
- Map01의 별도 `-tfCore12C` 진단은 1인과 8인 모두 이동 명령·도착·목적지 분리·예약·정지를 통과했다. 각각 경로 35/35, 교량 5/5를 확인했다. 수정본 플레이어 네 실행 모두 종료 코드 0.
- Play Mode 4/4. 진단 기준점, 그룹 첫 스텝, 1→2→3층과 하강 경로, 4인 2층 경사로·통로 우클릭 예약 이동을 확인했다. 로그 `Game/Logs/TFCORE18B-PlayMode.{log,xml}`.
- 별도 [Windows 진단 빌드](../Game/Builds/TFCORE18B/TaskForce.exe)는 `TaskForce.Rts.Editor.Map01SceneAuthoring.BuildMovementDiagnosticsWindows`로 생성한다. 숨김 배치에서 `-batchmode -nographics -noaudio -tfFarmSeed 3112 -tfCore04D`를 사용하고 Map01Floors는 `-tfMovementFloors`를 추가한다. 전후 로그는 `Game/Logs/TFCORE18B-{Before,Verified}-*.log`. 사용자의 18A 후보는 그대로 보존했다. 수동 입력·화면 및 50분 실시간 재검증은 미실시.

## TF-CORE-18C Map01 한·영 UI 오프스크린 검증

- 8인 공격대 편성, 편성 햄버거 메뉴의 표시 설정, 출격 후 대원 목록과 인벤토리를 960×720·FHD·QHD에서 각각 한·영으로 렌더했다. Windows Unity 6.3.31f1, Radeon RX 570, D3D11 배치에서 실제 씬 UI를 전용 카메라와 RenderTexture에 그렸다. 수정 전후 각 18장과 UI 텍스트 TSV를 남겼다. 한국어 캡처마다 사용한 맑은 고딕의 한글 글리프 조회에서 누락이 없었다(수정 전후 각 활성 텍스트 450행).
- 960×720에서 편성의 병과 추가 버튼이 정원 안내를 잘랐다. 영문 통신병 추가 버튼의 텍스트 요구 크기는 180.5×31.7이었고 영역은 123×30이었다. 병과 추가 버튼에 한해 명칭과 정원을 두 줄로 표시하고 글꼴 맞춤 범위를 10~13으로 제한했다. 같은 버튼의 영문 요구 크기는 115.2×29.0이 됐다. 수정 후 한·영 960×720 이미지에서 정원이 표시됨을 확인했다.
- 캡처 예시 · 한국어 편성 [수정 전](../Game/Logs/TFCORE18C/before/ko-formation-960x720.png) 및 [수정 후](../Game/Logs/TFCORE18C/after/ko-formation-960x720.png), [영어 편성](../Game/Logs/TFCORE18C/after/en-formation-960x720.png), [한국어 표시 설정](../Game/Logs/TFCORE18C/after/ko-display-1920x1080.png), [영어 대원 목록과 인벤토리](../Game/Logs/TFCORE18C/after/en-roster-inventory-2560x1440.png). 로그와 이미지는 로컬 `Game/Logs/TFCORE18C` 아래에 보관한다.
- 검증 · GPU Play Mode `Map01UiRenderTests` 수정 전후 각각 1/1, Null 그래픽 Play Mode `Map01RosterTextTests|Map01DisplayOptionsTests` 3/3. 재현 인자 `-batchmode -force-d3d11 -noaudio -job-worker-count 2 -tfFarmSeed 3112 -projectPath <Game> -runTests -testPlatform PlayMode -testFilter Map01UiRenderTests -tfUiCaptureOutput <새 절대 경로> -testResults <XML 경로> -logFile <로그 경로>`. Unity를 숨김 및 BelowNormal로 실행한다.
- 960×720 영어 대원 HUD에서 `Radio Operator` 표시가 일부 잘리는 현상은 남아 있다. 실제 창 조작 및 GPU 프레임 시간/FPS는 측정하지 않았다. 이번 캡처는 에디터 배치 테스트에서 생성했고 18A Windows QA 후보는 이전 빌드 그대로다.


## TF-CORE-18D 8인 대원 HUD 병과명 가독성 및 QA 후보

- 960×720 영어 캡처의 여덟 번째 카드에서 `Radio Operator`가 `Radio`까지만 표시됐다. 병과·상태 줄의 양쪽 여백만 합계 4 UI 단위 줄이고, 폭에 따라 기존 10pt에서 최소 8pt까지 맞추도록 했다. 해당 카드에 `Radio Operator` 전체가 한 줄로 표시된다. [수정 전](../Game/Logs/TFCORE18C/after/en-roster-inventory-960x720.png) · [수정 후](../Game/Logs/TFCORE18D/after/en-roster-inventory-960x720.png) · [한국어](../Game/Logs/TFCORE18D/after/ko-roster-inventory-960x720.png)
- Unity 6000.3.31f1, Radeon RX 570 D3D11 오프스크린 배치에서 편성·표시 설정·대원/인벤토리의 한·영 960×720/FHD/QHD PNG 18장과 TSV를 `Game/Logs/TFCORE18D/after`에 생성했다. 대원/인벤토리의 수정 대상 줄을 제외한 텍스트 위치·크기는 해당 여섯 캡처 모두 이전과 일치했고 샘플 한국어 텍스트 450행의 글리프 누락은 없었다. 18C와 같은 렌더 방법에서 `-tfUiCaptureOutput` 및 로그 경로만 새 경로로 지정한다.
- Play Mode `Map01RosterTextTests|Map01DisplayOptionsTests` 3/3, GPU Play Mode `Map01UiRenderTests` 1/1. 별도 Windows x64 [18D 내부 QA 후보](../Game/Builds/TFCORE18D/TaskForce.exe)를 `TaskForce.Rts.Editor.Map01SceneAuthoring.BuildRosterLegibilityWindows`로 생성했다. 숨김 Null 그래픽 배치에서 `-batchmode -nographics -noaudio -tfFarmSeed 3112 -tfCore11B`로 8인 편성·표시 설정·메뉴 입력 차단·카드 표시 복귀를 확인했다(종료 코드 0). 로그 `Game/Logs/TFCORE18D-{PlayMode-Final,Render,Build,Windows}.log`.
- 수동 QA는 18D 폴더에서 `TaskForce.exe`를 실행하고 영어로 8명을 편성한 뒤 통신병을 선택해 목록의 병과명과 인벤토리를 함께 확인한다. 일반 프로필 및 18A와 분리된 `Task Force Game QA 18D` 로컬 데이터를 사용하므로 첫 실행 시 초기 상태다. 18A 경로 그대로 보존. 실제 창 조작, GPU 프레임 시간 및 FPS는 미검증. 기존 960×720 우상단 메뉴와 카메라 안내 간 겹침은 남아 있다.


## TF-CORE-18E 메뉴와 카메라 안내 겹침 수정

- 우상단 일시정지 메뉴 버튼과 카메라 안내를 같은 HUD 캔버스에 배치했다. 메뉴는 오른쪽 모서리에 두고 카메라 안내와 초기화 버튼은 왼쪽에 나란히 뒀다. 메뉴 캡션은 버튼 안에서 크기를 조정하며, 기존 단축키 표기와 카메라 안내 표시 옵션을 사용한다.
- Radeon RX 570 D3D11 숨김 배치에서 한·영, 960×720/FHD/QHD, UI 배율 80/90/100/110/120%의 30조합을 실제 RenderTexture에 그렸다. 메뉴·안내·초기화 버튼의 화면 경계, 메뉴와 안내의 간격, 메뉴 및 초기화 버튼의 UI 레이캐스트 대상을 확인했다. 기존 캡처 18장도 함께 재생성했다. 로컬 저장 경로는 `Game/Logs/TFCORE18E/after`. [960×720 영어 수정 전](../Game/Logs/TFCORE18D/after/en-roster-inventory-960x720.png) · [영어 100% 수정 후](../Game/Logs/TFCORE18E/after/en-camera-menu-100-960x720.png) · [한국어 120% 수정 후](../Game/Logs/TFCORE18E/after/ko-camera-menu-120-960x720.png)
- Play Mode `Map01DisplayOptionsTests|Map01CameraSceneTests` 2/2, GPU Play Mode `Map01UiRenderTests` 1/1. 카메라 안내 숨기기·복원, 메뉴 표시, 일시정지 및 월드 이동 입력 차단을 확인했다. 18C 렌더 명령과 같은 플래그를 사용하고 새 로그·캡처 폴더를 지정한다. 관련 로그는 `Game/Logs/TFCORE18E-{PlayMode,Render,Build,Windows}.log`.
- Windows x64 [별도 내부 QA 후보](../Game/Builds/TFCORE18E/TaskForce.exe)는 `TaskForce.Rts.Editor.Map01SceneAuthoring.BuildCameraHelpLayoutWindows`로 빌드했다. `-batchmode -nographics -noaudio -tfFarmSeed 3112 -tfCore11B`로 8인 출격, 표시 옵션, 메뉴 입력 차단 및 목록 복귀를 확인했다. 수동 QA는 18E에서 출격 후 우상단 메뉴의 표시 설정에서 카메라 안내와 UI 배율을 바꿔 확인한다. 18E는 별도 로컬 프로필을 사용하고 18A·18D 빌드는 보존했다. 실제 창 조작, GPU 시간 및 FPS는 미검증이다.


## TF-CORE-19A 집단 응급처치 스킬 정의 분리

- 04L의 자가 응급치료는 이미 독립 자산이었다. 이번에는 집단 응급처치만 `Game/Assets/TaskForce/Resources/Skills/GroupFirstAid.asset`으로 옮겼다. 자산은 효과 유형과 랭크 수치를, `RoleSkillLoadouts.asset`은 병과별 슬롯과 해금 단계를 가진다. 기존 의무장교 B→W, 군사훈련 4단계, 반경 30m, 기본 회복 40, MP 60, 재사용 대기시간 90초와 기존 치료숙련·부상 처리 규칙을 유지한다.
- 테스트 전용 레지스트리에서 같은 asset을 정찰병 B→E, 군사훈련 2단계 슬롯으로 참조하고 기존 의무장교 배정과 동일한 효과를 사용함을 확인했다. 실제 정찰병 슬롯은 기존 그대로다. 대원별 충전·쿨다운·예약은 `UnitSkillOrders`가 관리한다. 다른 코드 기반 지원 정의는 개별 재사용 요구가 생길 때 같은 방식으로 옮길 수 있다.
- 숨김 Windows Unity 배치에서 Edit Mode 2/2 (`GroupFirstAidAssetCanUseAnotherRoleSlotWithoutChangingProductionBindings`, `SelfAidOnlyOccupiesTheTrainingSlotForApprovedRoles`), Play Mode 3건 통과. `SharedSelfAidUsesEachUsersRankChargeCooldownAndQueue`는 최초 실행에서 통과했고 `GroupAidHealsAtThirtyMetersAndClearsOnlyTheTwoApprovedInjuries`와 `GroupFirstAidKeepsItsStableIdAndRechargeAfterContinue`는 시나리오 준비를 바로잡은 뒤 재검증했다. Map01의 일시정지→저장 후 종료→이어하기에서 기존 `group-first-aid` ID, 충전 0/1, 남은 쿨다운, MP를 확인했다. 로그 및 XML은 `Game/Logs/TFCORE19A-{EditMode,PlayMode,PlayMode-Verified}.{log,xml}`.
- 저장 파일 버전은 기존 그대로다. 저장 호환 검증은 기존 직렬화 형식과 ID를 사용하는 격리 테스트 슬롯으로 진행했다. 이전 빌드의 사용자 저장 파일이나 수동 플레이는 검증에 사용하지 않았다. 별도 Windows 플레이어 빌드는 만들지 않았다.


## TF-CORE-19B 의무장교 응급치료 정의 분리

- 19A와 같은 자산 구조에 의무장교 응급치료 Q를 옮겼다. `MedicFirstAid.asset`은 단계별 게임 효과와 수치를, `RoleSkillLoadouts.asset`은 병과별 슬롯과 투자 조건을 관리한다. 기존 ID `medic-first-aid`, HP 회복 150/200/250/300, MP 60/70/80/90, 쿨다운 20초, 기본 충전 1, 동일 층 1m 접촉 규칙 및 기존 비감염 부상 해제를 유지했다. 치료 수행 함수와 자동 치료 정책을 재사용한다.
- 테스트 전용 레지스트리에서 정찰병 E가 같은 효과를 참조하면서 자체 E 투자 단계를 읽는지 네 단계 모두 확인했다. 실제 정찰병 배정은 기존 그대로다. HUD 설명은 스킬 ID로 찾고 기존과 같이 현재 랭크 데이터와 치료숙련 보정을 읽는다. 이후 지원 기능도 개별 필요에 따라 같은 구조를 사용할 수 있다.
- Windows Unity 숨김 배치 검증. Edit Mode `MedicFirstAidAssetSharesItsEffectAndFourRanksAcrossTestBindings|RankDataKeepsTreatmentAndStimulantSeparate|SelfAidOnlyOccupiesTheTrainingSlotForApprovedRoles` 3/3, Play Mode `Map01AutoMedicineTests|FirstAidKeepsItsStableIdAndRechargeAfterContinue` 5/5. 자동 치료의 우선순위 및 수동·예약 명령 보호, 0.99m와 1.1m 접촉 경계, Map01 저장 후 종료와 이어하기에서 두 응급처치의 기존 ID·충전·남은 쿨다운·MP 복원을 확인했다. 로그 및 XML은 `Game/Logs/TFCORE19B-{EditMode,PlayMode}.{log,xml}`.
- 저장 형식 버전은 기존과 같다. 격리 슬롯으로 검증했다. 실제 사용자 저장 파일, 수동 플레이 및 별도 Windows 플레이어 빌드는 검증 범위에 포함하지 않았다.


## TF-CORE-19C 의무장교 게임 감염치료·소생 정의 분리

- `MedicRecovery.asset`과 `MedicRevival.asset`이 W와 R의 효과 유형과 단계별 수치를 정의한다. 기존 ID `medic-infection-aid`와 `medic-resurrection`, 의무장교 슬롯과 투자 조건, 동일 층 1m 접촉 규칙을 유지했다. W는 감염 해제와 초당 HP 2/3/4/5 재생(60/70/80/90초, MP 60/70/80/90, 쿨다운 25초). R은 4/3/2/1.5초 시전(HP 25/40/55/70%, MP 80/90/100/110, 쿨다운 180/160/120/90초). 기존 게임 효과 실행과 HUD의 랭크 값, 수동·자동 명령 정책을 재사용한다.
- 테스트 전용 레지스트리의 정찰병 Q/E가 같은 W/R 정의를 참조한다. 실제 정찰병 배정은 유지했다. B/Q 등 다른 스킬은 이전 정의를 그대로 사용한다.
- Windows Unity 숨김 배치에서 Edit Mode `MedicRecoveryAndRevivalAssetsCanBeReferencedInOtherSlots|RevivalUsesOneWorldMeterAndTheApprovedUltimateRanks|RankDataKeepsTreatmentAndStimulantSeparate` 3/3, Play Mode `Map01MedicBalanceTests|OneMeterContactAndShiftApproachRespectCancellationAndCosts|SeparateFloorsAndUnnavigableCorpseNeverTriggerRemoteSkills|Map01AutoMedicineTests` 7/7. 재감염·강한 재생 우선, 1m·별도 층과 취소, 자동 지원보다 수동 명령 우선, 기존 게임 저장 ID와 W 타이머·R 진행 복원을 확인했다. Map01 체크포인트를 직렬화하고 새 씬에서 복원했을 때 R은 완료 전 MP를 소모하지 않았고, 완료 후 소생과 MP 차감이 한 번만 일어났다.
- 로그 및 XML `Game/Logs/TFCORE19C-{EditMode,PlayMode}.{log,xml}`. 테스트의 기존 재귀 인벤토리 JSON 복제에서 Unity 직렬화 깊이 경고가 기록됐으나 해당 복원과 재개 검증은 통과했다. 사용자 세이브·수동 입력 및 별도 Windows 플레이어 빌드는 검증 범위에 포함하지 않았다.


## TF-CORE-19D 치료제 도감과 아이템 정의 연결

- 치료제 도감은 씬 보급 설정의 값을 직접 읽던 대신 인벤토리와 사용 효과가 공유하는 아이템 정의에서 회복량을 읽는다. 한·영 설명에 기존 게임 효과인 중상을 제외한 비감염 부상 해제를 표시한다. Map01 치료제 HP 최대 150 회복, 기존 아이템 ID와 8칸 인벤토리, 생성 및 저장 형식은 유지했다.
- Edit Mode `SeparateSupplyAssetReusesTreatmentDefinitionAndRestoresById` 1/1. 독립된 테스트용 설정 자산에서 만든 치료제가 같은 정의 변환과 인벤토리 복원 경로를 재사용하고, 설정 변경 전 만든 정의의 회복량과 복원된 아이템 ID가 보존되는 것을 확인했다.
- Play Mode `TreatmentGuideMatchesTheItemAfterSavingAndContinuing|MapPickupHotkeyAndCancellationUseTheSameSlot` 2/2. Map01에서 치료제를 획득하고 도감 설명을 확인한 다음 격리 슬롯에 저장 후 종료했다. 이어하기로 같은 아이템을 사용했을 때 설명과 동일한 HP 회복, 경상 해제, 감염 유지 및 한 개 소모를 확인했다. 단축키 입력 포커스와 취소 시 아이템 보존도 확인했다.
- Unity Windows 숨김 배치 로그 및 XML은 `Game/Logs/TFCORE19D-{EditMode,PlayMode}.{log,xml}`. 별도 Windows 플레이어 빌드 및 실제 창 조작은 수행하지 않았다.


## TF-CORE-20A Map01 이어하기의 카메라 상태와 수동 검수 준비

기획실 최신 GAME_DESIGN.md v0.86 §5·§10.4 및 AGENTS.md v29를 로컬과 대조했다. 기존 12A 준비표를 아래 기준으로 갱신한다.

| 영역 | 구현과 검증 | 남은 작업 또는 미확정 |
|---|---|---|
| 편성·입력·HUD | 1~8인, 이동·줍기, 키 변경, 메뉴 입력 차단. 18B 이동 진단과 18C~18E 한·영 오프스크린 검증 완료 | 실제 창에서 키·마우스, 화면 크기와 언어 전환 검수 |
| 저장·이어하기 | 수동·웨이브·복구 슬롯과 동작 복원, 16D 백업 복구, 20A 시점 복원 | 발전기 설치·회수 및 수리 중 저장 제한. 사용자 지정 카메라 북마크는 미구현 |
| 일반 아이템·환경 | 13B 모닥불과 야간투시경, 19D 치료제 도감 및 사용·저장 일치 확인 | 일부 아이템의 일반 파밍 등록은 승인 가중치 확정 대기 |
| 임무·정산 | 기본 구출·자료 회수와 결과·계정 기록 검증. 45/50/55분 경계는 가속 검증 완료 | 세 번째 서브미션 미구현, 구출 대원 합류 인원·스킬 미확정. 16A 실제 속도에서는 46분 46.5초 전원 탈락으로 도착·탑승 미검증 |

이어하기에서 시점이 맵 기본 위치로 돌아가던 문제를 수정했다. 공통 체크포인트에 현재 보고 있는 위치·각도·줌을 저장하고, 런 복원에 성공한 뒤 기존 맵 경계 안에서 적용한다. 카메라 정보가 없는 이전 슬롯과 읽을 수 없는 시점 값은 맵 기본값으로 연다. 경기 저장 버전과 사용자 카메라 감도 설정은 기존 그대로다.

- Play Mode 고유 4건 통과. `CameraPoseSurvivesSaveAndContinue|ContinueWithoutCameraPoseUsesMapDefaults` 최종 2/2. 실제 **저장 후 편성으로 → 수동 저장 → 이어하기**와 복구 슬롯의 카메라 값, 이전 슬롯 기본값을 검증했다. 별도로 `Map01CameraSceneTests|RecoveryAndWaveAutosavesUseSeparateSlotsAndKeepOtherRuns` 통과. 로그/XML은 `Game/Logs/TFCORE20A-{PlayMode,CameraContinue}.{log,xml}`.
- 별도 Windows x64 [20A 내부 QA 후보](../Game/Builds/TFCORE20A/TaskForce.exe)는 `TaskForce.Rts.Editor.Map01SceneAuthoring.BuildCameraResumeWindows`로 생성했다. 8인·표시 설정·월드 입력 차단은 `-batchmode -nographics -noaudio -tfFarmSeed 3112 -tfCore11B`로 숨김 실행 확인. 수동 QA는 18A의 5~10분 체크리스트를 사용하고, 저장 직전 카메라 위치·각도·줌을 바꿔 **수동 저장**에서 이어한 뒤 그대로인지 확인한다. 20A는 별도 QA 프로필을 쓰며 이전 후보는 보존했다. 이번 작업에서 실제 창 조작이나 게임 전체 FPS를 측정하지 않았다.

남은 우선순위

1. 20A에서 1인과 8인 실제 조작으로 이동·획득·표시·저장/이어하기를 5~10분씩 검수한다.
2. 실시간 경기에서 45/50/55분 구조선 표시·탑승·정산을 실제 도달한 시점까지 확인하고, 실패·미도달 및 렌더 성능은 각기 기록한다.
3. 수리·발전기 작업 중 저장 제한을 재현해 복원 가능한 항목부터 좁힌다. 세 번째 서브미션과 구출 대원 합류는 세부 승인 후 진행한다.


## TF-CORE-20B 발전기 설치·충전·회수 이어하기

- 기존 체크포인트는 배치된 발전기의 게임 에너지와 충전 대원 ID를 저장했지만, 설치·회수 진행 중인 발전기는 저장 제한으로 분류했다. 발전기 설치·회수에 기존 설치물 체크포인트를 재사용해 대상 ID, 대원, 위치·회전과 남은 시간을 복원한다. 기존 완료 검증을 거쳐 설치와 회수를 한 번만 처리한다. 아이템 ID, 배치·충전·회수 수치와 체크포인트 형식은 유지했다.
- 1인·8인 Map01에서 각각 실제 저장 메뉴로 설치 중, 충전 중, 회수 중 세 번 저장 후 이어하기를 실행했다. 저장한 작업 완료 전후 경계, 같은 발전기·개별 아이템 ID, 1명 또는 2명 충전량, 저장된 에너지 보존 및 최종 수납 한 개를 확인했다. 8인에서는 발전기 에너지의 이전량이 대원 두 명에게 나뉘는 기존 규칙을 검증했다.
- 발전기 수리 중에는 기존 저장 제한을 유지한다. 저장 메뉴에 수리 완료 후 저장하라는 한·영 안내를 표시한다. 격리 테스트에서 수리 중 저장을 시도해 기존 복구 슬롯이 바이트 단위로 그대로였고 새 수동 슬롯이 생기지 않았으며 수리 명령이 남아 있음을 확인했다.
- Windows Unity 숨김 배치. `GeneratorPreservesPlacementChargeAndRecovery` 필터 2/2, `UnsafeGeneratorRepairPreservesRecoveryAndShowsTheSaveWarning` 및 `MissingItemReferenceCancelsInstallationWithoutConsumption` 통과. 별개의 기존 8인 조명·바리케이드 테스트 `PendingInstallationsAndRecoveryResumeIndependentlyFromPlayerMenu`는 저장 전 환경 준비에서 실패했다. 발전기 허용을 제거한 기존 저장 규칙에서도 같은 준비 실패를 재현했다. 로그/XML은 `Game/Logs/TFCORE20B-{PlayMode,Generator,PriorFixture}.{log,xml}`.
- 기존 사용자 데이터, 실창 입력, 별도 Windows 플레이어 빌드는 테스트하지 않았다.


## TF-CORE-20C 8인 환경 조명 저장 테스트 준비 시각 수정

- 20B의 준비 단계 실패를 일반 환경 조명만 사용해 재현했다. 유효한 지면과 슬롯에서 설치 요청은 접수됐지만, 회수용 조명이 아직 설치 중이었다. 사전 배치를 위해 현재 시각에서 설치 시간을 뺀 후 게임에서 다시 더하는 과정에서 완료 시각이 `0.1580571853741497`이 됐다. 테스트가 진행시킨 시각은 `0.15805718537414964`여서 기존 완료 조건을 만족하지 못했다. 좌표는 `(-1096, 0, -1159)`. 재현 로그 `Game/Logs/TFCORE20C-Deadline.log`.
- 검증용 준비 단계에서 실제 주문과 같은 시작 시각 + 설치 시간으로 진행한 뒤 회수를 시작한다. 동일한 설치 지점에서 기존 게임 판정을 사용하고, 경합·회수도 일반 환경 조명으로 구성한다. 맵, 시설 배치/회수 규칙, 게임 타이머와 저장 데이터는 그대로다.
- 숨김 Unity Windows Play Mode 3/3, 필터 `PendingInstallationsAndRecoveryResumeIndependentlyFromPlayerMenu|SoloPendingLightResumesFromPlayerMenu|MissingItemReferenceCancelsInstallationWithoutConsumption`. 실제 저장 후 종료 및 편성의 이어하기를 통해 1인 조명 설치, 8인 동일 칸 배치 경합과 별도 조명 회수, 누락된 참조의 안전 취소와 아이템 보존을 확인했다. 로그/XML `Game/Logs/TFCORE20C-PlayMode.{log,xml}`. 실제 사용자 화면 조작 및 별도 Windows 빌드는 수행하지 않았다.


## TF-CORE-20D 구조선 상태와 저장의 55분 실시간 진단

별도 Windows x64 [타이머 진단 빌드](../Game/Builds/TFCORE20D/TimerDiagnostic.exe)를 Windows 숨김·BelowNormal, Null 그래픽, 시드 3112, Time.timeScale=1로 실행했다. 빈 진단 씬에 실제 Map01 설정과 `MapEvacuation`·`WorldClock`만 사용한다. 게임 타이머는 Unity의 프레임 델타, 실제 경과는 단조 시계로 독립 기록했다. 화면 표시에서 읽는 상태(공개 위치, 탑승 가능, 남은 시간)와 종료를 승인하는 `TryFinish` 신호를 기록했다.

| 관측 | 실제 경과(초) | 경기 타이머(초) | 결과 |
| --- | ---: | ---: | --- |
| 첫 스냅샷 복원 | 1650.014579 | 1650.019171 | 숨김 상태 및 월드 시계 유지 |
| 구조선 공개 | 2700.005259 | 2700.020451 | rescue-03, 탑승 불가 |
| 두 번째 스냅샷 복원 | 2879.988871 | 2880.001575 | 같은 구조선 위치와 공개 상태 유지 |
| 구조선 도착 | 3000.026227 | 3000.041611 | 탑승 가능으로 변경 |
| 탑승 마감 | 3300.055452 | 3300.000000 | 탑승 불가로 변경 |
| 종료 신호 | 3300.056351 | 3300.000000 | 1회 |
| 진단 종료 | 3305.061223 | 3300.000000 | 종료 코드 0, 중복 없음 |

짧은 3/6/9초 예행 및 실제 55분 5.061초 실행 각 1/1. 디스크 스냅샷을 두 번 읽고 같은 프로세스에서 새 시간 서비스 인스턴스로 복원한 뒤 계속 구동했다. 원본은 [타임라인 TSV](../Game/Logs/TFCORE20D-RealTime/timeline.tsv), `Game/Logs/TFCORE20D-RealTime/checkpoint-{1,2}.json`, `finished.json`, `Game/Logs/TFCORE20D-{Build,Preflight,RealTime}.log`에 보존했다.

빌드 진입점은 `TaskForce.Rts.Editor.Map01SceneAuthoring.BuildRealTimeTimerDiagnosticWindows`. 새 절대 경로를 사용해 `-batchmode -nographics -noaudio -job-worker-count 2 -tfCore20DOutput <새 경로> -logFile <로그 파일>`로 실행한다. 예행은 `-tfCore20DPreflight`를 추가한다. 진단 출력 폴더에 `stop.request`를 만들면 부분 스냅샷과 로그를 보존하고 중단한다. 진단 빌드는 별도 제품명과 빈 씬을 사용하며 일반 사용자 저장이나 계정에는 연결되지 않는다.

이번 검증은 장시간 타이머 스냅샷과 종료 신호에 한정된다. NPC 없이 실행했고 실제 경기 저장 전체, 프로세스 재시작 뒤 복원, 실플레이 탑승·탈출 및 계정 XP 정산은 검증하지 않았다. 그래픽 작업이 병행돼 CPU/GPU/FPS 비교는 수행하지 않았다.

## TF-CORE-21A 보급품 화면 표식 투영 비용 개선

- 보급품 2,500개를 경로별 600회 비교한 숨김 EditMode에서 투영·화면 경계 계산 p95 0.9319 → 0.4588ms, p99 1.8335 → 0.8583ms. 기존과 같은 1,514개가 화면 경계 검사를 통과했다.
- EditMode 4개, Map01Floors 우클릭 습득 PlayMode 1개 통과. GPU/FPS 및 실제 50분 경기 프레임은 미측정. 측정 조건과 로그는 [PERFORMANCE.md](PERFORMANCE.md)의 TF-CORE-21A 참조.

## TF-CORE-21B 스킨 ID 해석과 기본 외형

- 외형 카탈로그는 슬롯과 정확히 일치하는 ID로 조회한다. 선택 스킨을 사용할 수 없으면 카탈로그의 `defaultSkinId`를 사용하고, 기본 스킨도 사용할 수 없으면 프리팹의 기본 렌더러를 되살린다. 요청한 `SkinId` 값은 유지하며 동일 ID를 다시 적용해도 표시 이벤트나 모델이 추가되지 않는다.
- `feature/graphics`의 원본 경로와 키를 읽기 전용으로 확인했다. `Game/Assets/TaskForce/Art/` 아래 ART35의 `TFART35/TFART35_Preview.unity`와 `TFART35/Meshes/Victor_Base_Near.asset`, ART41의 `TFART41/Meshes/Male_Light_Near.asset`·`Cap_Male_Near.asset`·`Satchel_Male_Near.asset`, ART43의 `TFART43/IconAtlas.png`, ART44의 `TFART44/PortraitAtlas.png`를 확인했다. 후속 데이터 매핑에는 예를 들어 게임의 병과 ID `medic`와 ART44 초상화 키 `Claire`를 명시적으로 연결할 수 있다. 플레이어가 변경할 수 있는 표시 이름이나 배열 순서는 식별자로 사용하지 않는다.
- 기존 카탈로그는 단일 서브메시와 재질을 받는다. ART41의 복합 의상·부착물과 ART44의 초상화 아틀라스는 승인 후 별도 표시 연결이 필요하다. 현재 저장 복원 범위는 인벤토리에 저장된 장착 아이템으로부터 외형을 재구성하는 부분이다. 사용자 스킨 선택 저장과 실제 아트 렌더링은 후속 범위다.
- Windows 숨김·BelowNormal 검증에서 `EquipmentAppearanceTests` EditMode 3개와 `Map01EquipmentAppearanceTests` PlayMode 2개 통과. 기본 카탈로그 스킨이 있는 경우의 EditMode 테스트는 수정 전 실패했다. Map01의 1인·8인 편성에서 외형 이벤트, 장착 아이템 ID 유지, 격리 슬롯의 수동 저장 UI와 이어하기를 확인했다. 로그는 `Game/Logs/TFCORE21B-{Before,EditMode,PlayMode}.{xml,log}`에 있다. 별도 플레이어 빌드 및 수동 화면 확인은 수행하지 않았다.

## TF-CORE-21C 사용자용 Map01 성능 요약

- 내부 Windows QA 빌드 `Game/Builds/TFCORE21C/TaskForce.exe`의 `-tfQaPerformance` 플래그로 기존 기록기를 시작한다. QA 실행과 일반 실행의 데이터가 분리되며 기본값은 OFF다. 종료하면 기존 `summary.json`과 `trace.csv`를 저장한다.
- 숨김 기본 OFF·명시적 활성화 검증, EditMode 4개와 Map01 PlayMode 1개 통과. 실제 화면의 FPS와 50분·2,500개 부하 확인은 수동 QA에 남겼다. [실행 방법과 기록 항목](PERFORMANCE.md)

## TF-CORE-22A 아침 Map01 QA

실행 파일은 [22A 내부 QA 후보](../Game/Builds/TFCORE22A/TaskForce.exe)다. Unity 6000.3.31f1, Windows x64 싱글 Map01이며 21C 후보도 기존 위치에 있다. 제품 이름은 **Task Force Game QA 22A**다. 첫 실행은 22A 전용 계정과 저장 슬롯으로 시작한다. 성능 기록이 필요할 때만 `-tfQaPerformance`를 붙인다. 이 플래그로 실행하면 일반 QA 슬롯과도 분리된 캡처용 슬롯을 사용한다. [성능 요약 항목](PERFORMANCE.md#10-tf-core-21c-사용자용-map01-성능-기록)

```powershell
& 'C:\Users\achie\git\task-force-game\Game\Builds\TFCORE22A\TaskForce.exe' -tfQaPerformance -screen-fullscreen 0 -screen-width 2560 -screen-height 1440
```

FHD로 실행하려면 해상도 인수에 `1920`, `1080`을 사용한다. 결과는 `%USERPROFILE%\AppData\LocalLow\Task Force\Task Force Game QA 22A\QA-Performance`의 실행별 폴더에 있으며, `summary.json`의 `build`는 플레이어 빌드 GUID다. 일반 플레이어 로그는 `Task Force Game QA 22A\Player.log`에 있다. 빌드 진입점은 `TaskForce.Rts.Editor.Map01SceneAuthoring.BuildRegressionQaWindows`다.

### 아침 5~10분 확인

1. 편성에서 1인을 추가하고 대원 이름과 팀명을 바꾼다. 대장을 지정한 뒤 출격하고 하단 선택 패널에서 이름을 확인한다.
2. 우클릭으로 지면을 이동한다. 보이는 물자를 우클릭하고 접근 중 Esc로 한 번 취소한 뒤 다시 클릭해 습득한다. 해당 대원의 인벤토리 수량을 확인한다.
3. 방향키 이동, 마우스 휠 각도, `+`/`-` 줌을 확인한다. **≡ → 표시 설정**에서 한영 전환과 현재 해상도에 맞는 가독성을 확인한다. 좁은 창에서 우상단 안내와 메뉴, 하단에서 긴 병과명이 겹치는지 본다. 설정 메뉴를 연 상태의 우클릭으로 대원이 이동하지 않는지 확인한다.
4. **≡ → 저장 후 편성 화면으로 → 슬롯 저장** 후 **저장한 경기 → 이어하기**로 돌아온다. 팀명·대장·물자·경기 시간·카메라 위치를 확인한다. 새 편성에서 8인으로 출격하고 개별 및 분대 선택, 계정 프로필의 기록과 도감 접근을 확인한다.
5. 장시간 시험은 별도 경기로 진행한다. 게임 시간과 실제 경과를 따로 적고, 45분 공개·50분 도착·55분 마감 중 도달한 항목만 기록한다. 조기 종료 시 결과와 시간을 그대로 적는다. 성능을 켠 실행의 최신 `summary.json` 및 `trace.csv`를 함께 확인한다. 재현에 필요한 해상도·난이도·인원·저장 슬롯명·직전 조작을 남긴다.

실제 50분 생존·탈출 완주는 사용자 확인이 남아 있다. 16A 실시간 경기는 게임 46분 46.482초에 전원 탈락했고, 20D는 45/50/55분 이벤트를 실시간으로 검증한 분리 타이머 진단이다. 이번 자동 회귀에서 실제 경기 재실행이나 화면 FPS 측정은 수행하지 않았다.

### 자동 회귀 결과

- Edit Mode **57/57**. 편성, 단축키, 화면·그래픽·카메라 설정, 백업·원자 교체, 치료 우선순위, 날씨·월드 시계, 도감·프로필, 외형과 표식, 로컬 기록을 확인했다.
- Play Mode **18/18**. 1인·8인 편성 및 이름·대장·그룹, 메뉴 입력 차단, 일반 이동·습득·취소, 카메라 복원과 이전 저장 기본값, 저장 손상·백업, 치료제·도감 일치, 웨이브 안내, 한영 편성·대원 표시, 계정 메뉴, 독립 시계와 정산 신호를 확인했다. 첫 묶음은 17/18로 첫 이동 속도가 44.889m/s여서 45±0.1m/s 기준을 벗어났다. 변경 전 단독 실행은 통과했다. 기존 Map01 이동 진단과 같이 해당 테스트에서만 Unity 시뮬레이션 간격을 1/60초로 고정하고 종료 시 복원했다. 게임 이동 코드와 허용 기준은 유지했다.
- Windows x64 후보 빌드 및 숨김 플레이어 2회 확인. 플래그 없는 실행에는 성능 폴더가 생기지 않았고, 명시적으로 켠 제한 실행은 약 3초간 활성 NPC 최대 8개를 기록한 뒤 요약과 CSV를 저장했다. 배치 모드는 GPU 시간과 FPS가 N/A였다. 실제 창의 글리프·해상도 및 전체 경기 부하는 사용자 수동 확인 범위다.
- 테스트 필터와 로그는 `Game/Logs/TFCORE22A-{Edit,Play,MovementIsolated,PlayFinal}.{log,xml}`에 있다. 빌드 및 플레이어 로그는 같은 폴더의 `TFCORE22A-{Build,DefaultOff,OptIn}.log`다. 테스트는 숨김·BelowNormal로 실행했다.

## TF-CORE-22B Map01 지역 배치 JSON

Unity에서 저장된 `Map01Layout.asset`을 선택하고 Inspector의 **Scene overlay → Regions → Export region placement JSON**을 누른다. 새 파일 경로를 선택한다. CLI에서는 Unity 6000.3.31f1을 숨김 BelowNormal로 실행하고, `Game` 프로젝트에 아래 인수를 붙인다. 배치 결과는 `Game/Logs/Map01RegionManifest-*.json`에 생성된다.

```text
-batchmode -nographics -noaudio -quit -executeMethod TaskForce.Rts.Editor.Map01RegionManifest.ExportBatch
```

- 스키마 1은 원본 ID로 정렬한 7개 지역 중심의 월드 X/Z 좌표, Map01 전체 3,000 × 3,000m 경계, 중심점이 속한 500m 구획 경계 및 0부터 시작하는 열·행 번호를 기록한다. Unity 단위 1은 1m다. 지역의 지리 경계는 별도로 정의되어 있지 않으며, 구획 경계는 배치 참고용이다.
- ART38의 300 × 300 축소 시안과 비교할 때만 내보낸 좌표를 10으로 나눈다. 내보내기는 레이아웃, 씬, 지형, 원본 아트의 데이터를 수정하지 않는다. 유효하지 않은 ID·중심 좌표·지역 수는 내보내기 전에 차단하며, 기존 JSON 파일을 덮어쓰지 않는다.
- 숨김 Windows Edit Mode에서 `Map01RegionManifestTests` 9개와 기존 구획·건물·배치 도구 회귀 16개를 통과했다. 실제 배치 진입점으로 저장된 레이아웃의 7개 중심점을 내보냈고, 원본 에셋 변경이 없음을 확인했다. 결과 예시는 `Game/Logs/Map01RegionManifest-20261228-190256-549.json`이다. Inspector 화면과 파일 선택 창은 수동으로 확인하지 않았다.

## TF-CORE-22C Map01 지역 배치 JSON 검증

저장한 `Map01Layout.asset`의 Inspector에서 **Scene overlay → Regions → Validate region placement JSON (read-only)**를 눌러 JSON 보고서를 검사한다. CLI에서는 Unity를 숨김 배치로 실행하고 아래처럼 파일의 절대 경로를 지정한다. 정상 파일은 성공을 기록하고, 불일치가 있으면 오류 목록과 함께 실패 코드로 종료한다.

```text
-batchmode -nographics -noaudio -quit -executeMethod TaskForce.Rts.Editor.Map01RegionManifestValidation.ValidateBatch
-tfRegionManifest "<JSON 파일 절대 경로>"
```

22B의 스키마 1을 그대로 읽는다. 필수 필드, Map01 ID·월드 경계, Unity 단위 1=1m, 6×6의 500m 구획과 7개 지역을 현재 저장된 레이아웃과 대조한다. 잘못된 지역 ID, 중복·누락, 맵 밖 중심점·경계, 이전 레이아웃의 좌표나 구획 차이를 보고한다. 지역 순서는 검증에 영향을 주지 않는다. 원본 에셋이나 후보 JSON을 수정하는 경로는 없으며, 구획 경계는 배치 참고값이다.

숨김 Windows Edit Mode 32개 통과. 22B 원본 JSON 배치 검증은 종료 코드 0, 단위·지역 ID·중심점을 바꾼 임시 JSON은 항목별 오류와 종료 코드 1을 반환했다. 두 실행 전후 Map01 레이아웃 파일이 동일했다. 로그는 `Game/Logs/TFCORE22C-Edit.{xml,log}`, `TFCORE22C-{Valid,Invalid}.log`에 있다. Inspector 및 파일 선택 창의 수동 확인은 남아 있다.

## TF-CORE-23A Map01 기상 예고와 이어하기 점검

GDD v0.86 §8.5의 최초 즉시 안내, 이후 60초 전 기상 통신, 별도 10초 전 지역 경보를 확인했다. 기존 60초 통신에는 지역 기상의 종류·등급·위치가 모두 표시됐지만, 10초 미니맵 경고에는 등급이 빠졌다. 두 알림이 같은 현상·등급·지역 표기를 사용하도록 수정했다. 기상 통신을 숨기고 미니맵 기상 범위를 끈 상태에서도 기존 10초 경고 문구는 등급과 함께 표시된다. 기상 주기, 발생 확률, 효과, 표시 설정과 저장 형식은 유지했다.

숨김 BelowNormal에서 Edit Mode `WeatherRadioTests;GameDisplayOptionTests` **12/12**, Play Mode **2/2**를 통과했다. Map01 1인·8인 편성과 격리 슬롯으로 최초 안내, 539.9초의 예고 미표시, 540초의 60초 예고, 590초의 한·영 경고와 표시 옵션을 확인했다. 실제 저장 메뉴에서 저장하고 편성 메뉴를 거쳐 이어하기한 뒤 같은 런, 예고 회차·지역·등급·예정 데이터와 경고 한 건을 확인했다. 테스트는 저장 가능한 상태로 경기·기상 시계를 건너뛰었고, 실시간 장시간 플레이와 사용자 화면은 검수하지 않았다. 결과는 `Game/Logs/TFCORE23A-{Before,Edit,PlaySave}.{xml,log}`에 있다.

## TF-CORE-23B 선택 임무 완료·미완료 결과 표시

11A에서 구현한 알파팀 구출과 연구 자료 회수는 활성화 전까지 진행 HUD에 표시되지 않고, 활성화된 뒤 상호작용 상태를 표시한다. 정산 및 계정 이력의 기존 공통 문구에는 완료한 임무만 나와, 남겨 둔 임무의 결과를 확인할 수 없었다. 두 화면에서 두 임무의 기존 이름과 완료·미완료를 함께 표시한다. 임무 데이터가 없는 이전 기록은 그대로 표시하며, 기존 XP와 해금 판정은 유지한다.

다음 맵 해금은 기존 계정 이력에 세 임무의 완료 ID가 모두 기록되는 조건이다. 현재 플레이 가능한 선택 임무는 2개다. 세 번째 목표, 구조 후 추가 대원, Map02 콘텐츠는 후속 승인 및 개발 범위다.

숨김 Windows Edit Mode 3/3, Play Mode 2/2 통과. 수정 전 1인·8인 모두 연구 자료 회수가 미완료일 때 결과에서 이름이 생략되는 것을 재현했다. 수정 후 알파팀 구출은 기존 HUD로 완료하고, 연구 자료 회수는 미완료로 남긴 채 수동 저장 슬롯에서 이어했다. 시계를 탑승 마감으로 이동해 기존 실패 판정 경로에서 정산했다. 결과·계정 이력에 두 상태가 동일하게 표시됐고, 임무 기본 XP +30과 다음 맵 잠금 유지, 같은 경기 재정산 시 잔액·기록 수 불변을 확인했다. 로그는 `Game/Logs/TFCORE23B-{BeforeResult,Edit,Play}.{xml,log}`에 있다. 실시간 전체 경기와 화면 가독성에 대한 수동 확인은 남아 있다.

## TF-CORE-23C 이어하기에서 사라진 물자 습득 안내

Map01에서 같은 물자를 두 번 예약한 뒤 실제로 한 번 습득하고 저장하면, 이어하기에서 이미 사라진 물자에 대한 두 예약이 기존 규칙으로 취소된다. 수정 전에는 이 상태가 내부 진단에만 남고 HUD는 준비 상태를 표시했다. 이제 이어하기가 완료되면 사용할 수 없는 물자 때문에 건너뛴 습득 예약을 한 번 안내한다. 정상 예약 실행, 물자 수량과 일반 슬롯 한도, 이동 경로, 우클릭 조작, 파밍·저장 형식은 그대로다.

숨김 BelowNormal Edit Mode 5/5, Play Mode 3/3 통과. Map01 1인·8인 격리 슬롯에서 동일한 치료제에 두 예약을 만든 뒤 한 개만 습득했고, 저장·이어하기 후 동일한 아이템 인스턴스 ID와 수량을 확인했다. 두 무효 예약은 안내 한 건으로 표시됐고 분대 이동을 계속할 수 있었다. 치료제 사용 중 Esc 취소는 수량을 보존했으며, 8칸 인벤토리에서 일반 물자가 들어갈 다섯 칸이 가득 찬 경우 추가 물자와 수량이 그대로였다. 기존 Map01Floors 모의 우클릭·Esc 회귀도 통과했다. 결과는 `Game/Logs/TFCORE23C-{BeforeNotice,Edit,Play}.{xml,log}`에 있다. 실제 사용자 입력과 화면은 확인하지 않았다.

## TF-CORE-23D 일반 이동 예약의 Esc 취소

GDD v0.86 §5의 이동 예약 및 Esc 취소를 대조했다. 1인·8인 경기에서 정상 저장으로 복원한 이동 예약 두 건이 남아 있을 때 기본 Esc가 일시정지를 먼저 열어 대기열이 그대로 남는 문제를 재현했다. 선택 대원의 대기열이 일반 이동으로만 구성된 경우 첫 Esc로 예약을 취소하고 HUD에 표시한다. 대기열이 비어 있으면 기존 Esc 일시정지를 사용하며, 물자 습득 등 다른 명령이 섞인 대기열은 기존 우선순위를 유지한다. 키 배정, 이동, 예약 실행·저장 규칙과 자원 비용은 그대로다.

숨김 BelowNormal Edit Mode 5/5, Play Mode 7/7 통과. 1인·8인 격리 수동 저장에서 두 이동 목적지의 대기 순서와 좌표를 복원했다. Esc 취소 후 선택 인원·MP·치료제 인스턴스가 그대로이고 HUD에 이동 예약 취소가 표시됐다. 빈 대기열의 Esc 일시정지와 이동·습득 혼합 대기열의 기존 일시정지 우선순위, 정지 명령의 예약 취소·물자 보존을 확인했다. 별관 Shift+우클릭, 기존 우클릭 습득과 Esc, 소멸 물자 이어하기, 키 재지정 회귀도 포함했다. 로그는 `Game/Logs/TFCORE23D-{Before,Edit,Play}.{xml,log}`에 있다. 수동 화면·물리 입력은 미확인이다.

## TF-CORE-24A 아침 검수용 Windows 후보

23A~D를 포함한 내부 QA 후보를 `Game/Builds/TFCORE24A/TaskForce.exe`에 빌드했다. 같은 폴더의 한국어 `README.md`에 5~10분 확인 절차와 장시간 결과 기록 방법이 있다. `01-Play.cmd`는 일반 실행, `02-Play-Record.cmd`는 `-tfQaPerformance`로 실행한다. 24A 일반 설정과 저장은 별도 제품 경로를 사용하고, 성능 기록 실행은 실행별 격리 저장에 `summary.json`과 `trace.csv`를 남긴다. 22A 실행 파일과 제품 식별 파일의 해시가 유지됐다. 재빌드는 Unity Windows 숨김 배치의 `TaskForce.Rts.Editor.Map01SceneAuthoring.BuildMorningQaWindows`를 사용한다. 기존 후보를 덮어쓰지 않는다.

`PerformanceTraceTests` Edit Mode 4/4, Windows x64 빌드 및 숨김 실행 3/3 통과. 기본 실행에는 기록 폴더가 생기지 않았다. 기록 실행 두 건은 시드 3112에서 실제 편성 버튼으로 1인·8인 출격, 개별·분대 선택 및 일시정지·재개를 확인했다. 격리 슬롯에 저장된 대원 수를 다시 읽었고, 정상 프로필·설정 값이 유지됐다. 검사한 일반 저장 경로에는 기존 파일이 없었으며 새 파일도 생기지 않았다. 진단은 시작 배회 생성 요청을 건너뛰어 실제 NPC 0개로 수행했다. 로그는 `Game/Logs/TFCORE24A-{Edit,Build,DefaultOff,OptIn-1,OptIn-8}.log`와 `TFCORE24A-Edit.xml`에 있다. 실행 도우미는 사용자 실행용이며 숨김 검증에는 같은 인자에 배치 플래그를 추가해 실행 파일을 직접 사용했다.

수동 키·마우스, 실제 창의 FHD/QHD 렌더링·FPS, 50분 생존·탈출은 이번 후보에서 미검증이다. 숨김 실행의 GPU/FPS는 `N/A`다. 16A 실시간 경기의 46분 46.5초 전원 탈락과 20D 분리 환경의 55분 타이머 통과는 각각 그대로 기록한다.

## TF-CORE-24B Map01 선택 대원의 층 표시

기존 층 버튼은 카메라에 표시할 층을 보여준다. 대원 HUD의 선택 수 옆에 현재 지형 층을 표시해, 수동으로 고른 표시 층과 대원의 실제 층을 각각 확인할 수 있도록 했다. 선택 대원이 서로 다른 층에 있으면 한·영으로 여러 층 상태를 표시한다. 현재 위치를 기존 MapFloorRules로 읽으며, 층간 이동·시야·F 점프·저장 형식은 그대로다.

숨김 BelowNormal Windows Play Mode **3/3**. Map01Floors 경사로와 통로를 걸어 1→2→3→1층을 이동하면서 HUD 변화를 확인했다. 표시 층을 1층에 고정했을 때 3층 대원과 두 층에 걸친 선택의 표시, 영어와 한글 글꼴이 사용 가능한 경우의 한국어 문구, 기존 한 줄 영역의 텍스트 경계를 검사했다. 실제 Map01에서는 8명 선택과 격리 슬롯 이어하기 후 1명 선택을 확인했다. 로그는 `Game/Logs/TFCORE24B-Play.log`와 `TFCORE24B-Play.xml`에 있다. 기존 24A QA 빌드를 보존했다. 실제 화면 렌더링과 수동 입력은 미검증이다.

## TF-CORE-24C 대원 이동 애니메이션 상태 연결

시각 리그에서 사용할 `LocomotionAppearance` 컴포넌트를 추가했다. 대원 루트에 붙인 뒤 `State`로 현재 값을 읽고 `StateChanged`를 구독할 수 있다. 상태 ID는 `Idle=0`, `Walk=1`, `Jog=2`다. 현재 경로와 실제 이동 속도, 기존 달리기 활성 상태를 읽으며 상태가 바뀔 때만 이벤트를 보낸다. 일시정지 중에는 직전 상태를 유지하고 이어하기에서는 복원된 이동을 다시 읽는다. 정지 명령 후 남은 속도 표본 때문에 걷기 상태가 한 번 더 나오는 현상은 종료된 이동 경로를 확인해 막았다. 이 컴포넌트는 기존 장비 외형 어댑터와 함께 사용할 수 있다. 현재 일반 F 점프를 관찰할 런타임 상태는 확인되지 않아 점프는 연결하지 않았다.

숨김 BelowNormal Windows Play Mode `Map01LocomotionAppearanceTests` **2/2**. 실제 Map01 메뉴로 1인·8인을 편성하고, NPC 없이 대기·걷기·달리기·정지, 일시정지, 반복 정지 이벤트, 대원별 상태 독립, 격리 체크포인트의 달리기 경로 복원을 검증했다. 결과는 `Game/Logs/TFCORE24C-PlayFinal.{xml,log}`에 있다. 생산 씬에는 어댑터나 모션 자산을 배치하지 않았으며 실제 클립 전환이나 사용자 화면은 미검증이다.

## TF-CORE-24D 일반 점프 입력 예약

GDD v0.86 §5.0에서 F 후 좌클릭, 수평 최대 9m, 재사용 대기시간 2.5초, 스태미나 소모 없음, 상층 상승 금지, 같은 층의 점프 가능 장애물 통과를 확인했다. 같은 절의 층 높이 기준은 3m이고 Map01 층 미리보기 자산의 실제 층 간격은 5m다. 일반 점프 실행·복원 상태와 점프 가능 장애물에 연결되는 런타임 판정은 아직 없다. 구현 전 확인할 사항은 낙하를 층 번호 차이로 세는지 실제 높이로 세는지, 낮은 장애물의 높이·태그 기준 및 통과 시간, 고층 낙하 피해의 방어·쉴드 처리, 다중 선택에서 일부만 유효할 때의 처리다. 기존 지형, 일반 이동 및 정찰병 R 도약은 유지했다.

Map01에서 대원 선택 후 F를 누르면 한·영 미지원 안내를 표시하고 다음 월드 좌클릭을 점프 입력으로 분리한다. Esc와 우클릭으로 이 상태를 취소한다. 실제 이동과 점프 자원·타이머·시각 상태는 적용하지 않는다. F는 신규 단축키 할당에서 예약하고, 이미 F를 할당한 설정이나 프리셋은 복원하여 기존 동작을 우선한다. 일반 점프 준비는 일시적인 입력 상태이며 경기 저장 데이터에는 포함하지 않았다.

숨김 BelowNormal Windows Edit Mode `ShortcutBindingTests` **4/4**, Play Mode `Map01ShortcutTests`의 F 전용 1인·8인 **2/2**. F와 Space 구분, 선택 없는 입력 무시, Esc와 우클릭, 다음 좌클릭 소비, 기존 선택·이동·스태미나 유지와 기존 단축키 호환을 확인했다. 로그는 `Game/Logs/TFCORE24D-{Edit,Play}.{xml,log}`에 있다. 사용자 화면과 수동 입력은 미검증이다.

## TF-CORE-25A 계정 프로필의 난이도 해금 안내

Map01 편성 화면에서만 보이던 잠긴 난이도의 조건을 계정 프로필 개요에도 표시한다. 헬에는 어려움 클리어, 임파서블에는 헬 클리어를 안내하고, 해금된 난이도의 조건은 자동으로 사라진다. 두 화면은 같은 한·영 문구와 현재 계정의 해금 상태를 사용한다. 기본 난이도는 이지·보통·어려움이다. GDD v0.86 §3의 기본 병과는 소총수·의무병·정찰병·통신병이며 현재 Map01 기본 제공 데이터와 일치한다. 통신병에 200 XP 요구를 추가할 근거는 없다. 기존 보상, 가격, 특성 조건, 저장 형식과 일반 점프는 유지했다.

숨김 BelowNormal Windows Edit Mode `AccountProfileTests;SurvivalSettlementTests` **12/12**, Play Mode **2/2**. 실제 편성 메뉴와 격리 계정에서 1인 어려움, 8인 헬을 시계 가속·구조선 탑승으로 정산했다. 계정 데이터를 재로드한 뒤 해금 조건이 순서대로 사라지고, XP 잔액과 기록 수가 맞으며 중복 정산이 차단되는 것을 확인했다. 영어와 한글 글꼴 사용 가능 시 한국어, 기존 960×720/FHD/QHD 경계 검사를 사용했다. 로그는 `Game/Logs/TFCORE25A-{Edit,Play}.{xml,log}`에 있다. 수동 입력·실제 화면·실시간 경기는 미검증이다.

## TF-CORE-25B 복귀 기록의 긴 대원 이름

현재 허용 길이인 24자의 한·영 혼용 이름으로 Map01 편성, 격리 저장과 이어하기, 결과 카드 열람을 재현했다. 기존 복귀 카드 제목은 긴 이름에서 두 줄이 되어 제목 영역의 높이를 넘겼다. 경기 통계와 복귀 카드가 공유하는 제목에 14~20pt 자동 맞춤을 적용해 이름과 대원 번호 전체가 제목 영역 안에 표시되도록 했다. 이름 제한, 기본 이름, 저장 형식, 대원 ID와 경기 규칙은 유지했다.

숨김 BelowNormal Play Mode `Map01OperationReturnTests` **3/3**. 1인과 8인 편성에서 대원별 이름과 ID가 저장·이어하기 및 경기 결과에 보존됐다. 8인 편성에서 같은 병과의 두 대원이 같은 혼용 이름을 써도 선택과 복귀 카드가 서로 다른 대원 ID를 가리켰다. 결과와 재로드한 계정 기록에서 제목 전체, 글리프, 한·영 문구(한글 글꼴 사용 가능 시), 960×720/FHD/QHD 카드 경계를 검사했다. 수정 전 제목 영역 초과 2/2 재현, 수정 후 통과. `Game/Logs/TFCORE25B-{Before2,Play}.{xml,log}`에 기록했다. 실제 사용자 화면과 수동 입력은 미검증이다.

## TF-CORE-25C 최신 Windows 내부 QA 후보

`d2e7605`의 게임 코드로 Windows x64 후보를 `Game/Builds/TFCORE25C/TaskForce.exe`에 만들었다. 24B~25B의 선택 대원 층 표시, F 일반 점프 예약, 난이도 해금 안내, 긴 대원 이름 제목 수정이 포함된다. 같은 폴더에 한국어 `README.md`, 일반 `01-Play.cmd`, 로컬 기록 `02-Play-Record.cmd`가 있다. 25C 전용 제품 경로로 설정·프로필·저장을 분리했다. 기존 24A 실행 파일과 제품 식별 파일은 해시가 동일하다. 다시 빌드할 때는 `TaskForce.Rts.Editor.Map01SceneAuthoring.BuildCurrentQaWindows`를 숨김 Unity 배치에서 실행한다.

숨김 BelowNormal Windows Play Mode 2/2. `DuplicateMixedNamesKeepSeparateCardsAfterContinue`와 `ContinueProjectsTheSameWaveNoticeWithoutRevealingTheRescueSiteEarly`로 8인 이름·카드와 1인 이어하기를 실제 메뉴에서 확인했다. Windows x64 빌드와 독립 실행 확인 4/4. 기본 실행에서 기록 파일이 생성되지 않았고, 기록 실행은 NPC 0개인 8인 출격에서 개별·분대 선택, 일시정지, 격리 저장과 읽기, `summary.json`·`trace.csv` 생성을 확인했다. 카메라 설정 및 재실행 두 건에서 설정 복원·초기화, 한·영 메뉴와 960×720/FHD/QHD 경계, 일반 설정 보존을 확인했다. 자동 검증은 실행 파일을 숨김 배치 인자로 직접 실행했다. 로그는 `Game/Logs/TFCORE25C-{Play,Build,DefaultOff,OptIn-8,CameraSetup,CameraReopen}.log`와 `TFCORE25C-Play.xml`에 있다.

실제 F 점프, 실시간 50분 생존·탈출, 수동 화면과 실제 FHD/QHD FPS는 미검증이다. 배치 그래픽 장치는 Null이며 GPU/FPS는 `N/A`다. 20D의 55분 통과는 분리 타이머 검증 결과다.

## TF-CORE-26A 경기 중 성장 계획 Esc 닫기

TF-CORE-01C·10C의 대원별 Lv1~20 AP/SP 계획, 기본 자동 투자 OFF, 수동 즉시 투자, 편성 프리셋과 경기 체크포인트의 저장 구조를 검토했다. 경기 중 성장 계획 편집창에서 Esc를 누르면 기존에는 편집창이 남은 채 경기 일시정지로 넘어갔다. 열린 성장 계획을 먼저 닫게 수정해 경기를 계속 진행하고 미적용 편집을 버릴 수 있다. 이미 적용한 투자, 대원 선택, 다른 Esc 취소 처리와 저장 형식은 그대로다.

숨김 Windows BelowNormal Play Mode **2/2**. 수정 전 1인·8인 모두에서 편집창이 남는 현상을 재현했다. 수정 후에는 편성 프리셋으로 저장한 Lv20 MP 계획과 기본 OFF를 확인하고, 경기 중 수동 HP 투자 직후 AP가 차감된 상태에서 Esc로 미적용 MP 편집을 버렸다. 격리 수동 저장과 이어하기로 동일 대원 ID·개별 계획·완료 칸을 확인했다. 복원 뒤 Lv2에서 자동 투자를 켜도 기존 HP가 다시 차감되지 않았고 미적용 MP에도 배정되지 않았다. `Game/Logs/TFCORE26A-{Before,Play}.{xml,log}`에 기록했다. 기존 25C QA 후보는 보존했으며 실제 수동 입력은 미검증이다.

## TF-CORE-26B Map01 지형 검증 오류에서 편집 위치 찾기

Map01 Layout Inspector에서 **Validate data**를 누르면 지형 구역에 연결된 오류 아래에 **Select terrain zone #…** 버튼이 표시된다. 버튼을 누르면 Terrain 오버레이와 경계 편집기가 해당 행을 선택한다. 지형 ID가 중복되거나 비어 있어도 검사가 해당 오류를 기록한 행으로 이동한다. 전체 레이아웃 오류는 기존 메시지만 표시한다.

다른 구역에 미적용 경계 초안이 있으면 해당 초안을 처리할 때까지 이동 버튼을 비활성화한다. 버튼을 누를 때 현재 오류를 다시 검사하므로 보고서 이후 Undo나 편집으로 오류 행이 바뀌었으면 갱신된 보고서를 보여준다. 선택은 에셋에 값을 기록하지 않으며 기존 적용·Undo·Redo 흐름을 유지한다.

숨김 BelowNormal Windows Edit Mode **24/24**. `Map01TerrainBoundsDraftTests` 8/8, `Map01RegionManifestTests` 16/16. 원본 복제본에서 중복 ID의 정확한 행 선택, 일반 오류 분리, 미적용 초안 보호, 오래된 보고서의 잘못된 행 이동 거부, 선택 전후 데이터 동일성을 확인했다. 로그는 `Game/Logs/TFCORE26B-Edit.{xml,log}`에 있다. 원본 Map01 씬·레이아웃과 25C QA 빌드를 보존했다. Inspector 클릭과 Scene 뷰 하이라이트는 수동 미검증이다.

## TF-CORE-26C Map01 지역 JSON 두 버전 비교

Map01 Layout Inspector의 **Scene overlay → Regions → Compare two region exports (read-only)**에서 이전 JSON과 이후 JSON을 순서대로 선택한다. Unity Console 보고서가 안정적인 지역 ID로 두 파일을 대조해 추가·제거·중심 좌표 이동·소속 구획·층 수·표시 이름 차이를 보여준다. 신규 내보내기는 기존 ID에서 만든 표시 이름과 레이아웃의 층 수를 선택 필드로 포함한다. 이전 v1 JSON도 읽으며 누락된 층 수는 미기록으로 표시한다. 가로·세로 크기는 기존 Map01 고정 지도·구획 규격이며 독립적인 지역 면적 데이터는 없다.

비교는 각 파일의 버전, 단위, 지도 범위, 7개 행, 중복 ID와 중심에 맞는 구획 값을 검사한다. 지역 수가 고정되어 있어 유효한 두 파일 사이의 ID 교체는 제거와 추가로 표시된다. 현재 저장된 레이아웃과 한 파일을 대조하는 기존 22C 버튼은 별도로 유지했다. 비교는 JSON 및 맵 에셋을 읽고 변경 사항을 자동 적용하지 않는다.

숨김 BelowNormal Windows Edit Mode `Map01RegionManifestTests` **24/24**. 임시 내보내기 파일로 순서만 다를 때 동일 판정, ID 변경 및 좌표·구획·층 수·표시 이름 차이, 이전 v1 호환, 양쪽 파일의 구버전·단위·중복 ID·구획·잘못된 JSON 거부, 입력 불변을 확인했다. `Game/Logs/TFCORE26C-Edit.{xml,log}`에 기록했다. 원본 Map01과 25C QA 빌드는 보존했고 실제 파일 선택 창은 수동 미검증이다.

## TF-CORE-26D 백업으로 이어하기 성공 안내

16D의 복구 동작과 20A의 이어하기 흐름을 확인했다. 저장 목록에는 기존 **백업 사용** 버튼이 있었지만 손상된 최신 저장을 건너뛰고 백업에서 복원한 뒤 HUD에는 일반 상태만 남았다. 복원이 성공한 뒤에만 기존 HUD 상태 영역에 한·영 백업 안내를 표시한다. 복원 중 습득 예약도 취소된 경우 한 줄에 두 사실을 함께 표시한다. 정상 저장은 기존 이어하기 상태를 유지하고, 복구할 수 없는 저장은 기존 손상 문구와 비활성화된 이어하기 버튼을 사용한다. 로드 단계는 원본이나 백업 파일을 덮어쓰지 않으며 16D의 후속 자동 저장 처리와 저장 형식은 그대로다.

숨김 BelowNormal Windows Play Mode **4/4**. Map01 격리 프로필·슬롯으로 정상 최신 저장, 최신 파일 손상 후 이전 백업 복원과 한·영 HUD, 양쪽 손상으로 경기 시작 차단, 기존 후속 저장 복구와 백업 바이트 보존을 확인했다. 수정 전 백업을 복원해도 ‘Ready’가 남는 것을 재현했다. 로그는 `Game/Logs/TFCORE26D-{Before,Play}.{xml,log}`에 있다. 25C QA 빌드는 보존했으며 화면과 수동 조작은 미검증이다.

## TF-CORE-27A 25C 성능 기록 요약 도구

기존 25C 폴더의 **03-Review-Recording.cmd**를 열면 최신 기록의 한글 요약을 바로 읽을 수 있다. PowerShell의 `Show-Map01QaRecording.ps1 -RunDirectory <기록 폴더>`로 다른 실행을 선택하고, `-Csv`를 붙이면 같은 필드를 CSV 텍스트로 출력한다. 이 텍스트만 복사하면 요약을 공유할 수 있다. 25C 실행 파일, 제품 식별 파일과 기존 기록은 그대로 두었고 새 요약 도구만 옆에 추가했다.

빌드 ID, 기록 유형, 실제 경과 시간, 시작 해상도, 프레임·CPU 표본 수, 메인 스레드 p50/p95/p99와 기록된 개체 수를 표시한다. 전체 활성 개체 정점은 같은 CSV 표본에서 대원과 NPC를 더한다. 기존 25C에 없는 CPU p50·화면에 보인 정점은 `N/A`다. GPU/FPS는 각 유효 표본과 실제 기록값이 있는 경우에만 표시한다. 손상·미완료 요약은 가능한 CSV 관측값과 구분하고, 마지막 CSV 시간은 관측 구간으로 표시한다.

격리 입력 7건 통과. 기록 없음, 정상 및 구형 요약, 비가시 기록, 손상 JSON, 미완료 파일, 미지원 형식을 확인했다. PowerShell 7과 Windows PowerShell에서 검증했다. 실제 기존 25C 숨김 기록의 한글 출력과 원본 파일 해시 불변, Unity 배치 컴파일을 확인했다. 로그는 `Game/Logs/TFCORE27A-{Fixtures,LocalQA,Compile}.log`에 있다. 실제 수동 화면·50분 생존·탈출·FHD/QHD FPS는 미검증이다.

## TF-CORE-27B QA 프레임 시간과 측정 출처

내부 QA 빌드를 `-tfQaPerformance`로 직접 실행하는 경우에만 기록한다. Unity 메인 스레드의 유효한 CPU 표본으로 p50/p95/p99를 계산한다. FPS는 전경의 정상 속도 플레이 중 연속된 Unity 프레임 업데이트의 실제 경과 시간으로 계산한다. 요약에는 간격 표본 수, 합계 초, 평균 간격, FPS와 측정 출처를 남긴다. 화면 표시 장치가 실제로 표시한 프레임 수는 별도 계측이 필요하다. 측정 중 해상도를 바꾸면 시작 해상도로 돌아올 때까지 프레임 간격을 집계하지 않으므로 FHD와 QHD는 각각 별도로 실행한다.

비가시 배치·Null 그래픽·자동 진단·가속/고정 시간 캡처와 포커스 상실·일시정지 구간은 프레임 간격 표본에서 제외한다. GPU는 Unity FrameTimingManager 기능이 활성이고 유효한 새 표본이 있을 때 평균 시간과 표본 수를 남긴다. v1 JSON을 계속 읽으며 측정 출처가 없는 기존 FPS/GPU는 갱신된 요약 도구에서 `N/A`다. 기록은 로컬에만 남는다.

숨김 BelowNormal Windows Edit Mode 11/11과 Map01 Play Mode 1/1. 요약 도구 입력 9종은 PowerShell 7과 Windows PowerShell 5.1에서 각각 통과했다. `Game/Logs/TFCORE27B-{Edit,Play}.{xml,log}`에 기록했다. 기존 25C 실행 파일과 도우미를 보존했다. 새 QA 패키지, 수동 FHD/QHD FPS, 지원 GPU의 실측, 50분 탈출은 이번 단계에서 확인하지 않았다.

## TF-CORE-27C 수동 검수용 Windows 후보

`Game/Builds/TFCORE27C`에 Windows x64 후보를 생성했다. **01-일반 실행.cmd**, **02-성능 기록 실행.cmd**, **03-기록 검토.cmd**와 한국어 빠른 확인 절차를 함께 제공한다. 26A 성장 화면 Esc와 26D 백업 복구 알림이 포함된 develop에서 빌드했다. 27B 성능 기록은 v2로 저장하며 요약 도구는 v1과 이전 기록도 읽는다. 새 제품 이름 **Task Force Game QA 27C**로 로컬 프로필을 분리했고 기존 세이브를 옮기지 않았다.

숨김 BelowNormal Windows 빌드 및 x64 헤더·포장 파일 확인 완료. 기본 실행은 Null 장치 시작 후 12초 관찰 중 캡처를 생성하지 않았고 검증용 프로세스만 종료했다. 기록 실행의 1인·8인 스모크는 선택·일시정지·격리 저장 읽기와 재개를 통과했다. 신규 v2 JSON·CSV의 FPS/GPU는 N/A였으며 패키지 검토 도구에서도 확인했다. PowerShell 7과 Windows PowerShell 5.1에서 요약 입력 각 9/9 통과. 25C 실행 파일과 제품 정보의 해시는 동일했다. `Game/Logs/TFCORE27C-{Build,DefaultOff,OptIn-1,OptIn-8,Viewer-PS51}.log` 참조.

수동 검수 전 재포장해야 할 결함은 이번 점검에서 확인되지 않았다. 일반 F 점프는 확정된 동작 조건을 기다린다. 우선 수동으로 한·영 화면과 키·마우스, FHD/QHD 및 이어하기를 확인한다. 그 후 별도 실제 경기에서 50분 생존·탈출과 성능을 기록한다. 16A 실시간 경기는 46분 46.5초에 전원 탈락했고 20D의 55분 검증은 분리 타이머였다.

## TF-CORE-28A 그래픽 후보 읽기 전용 호환성 검사

PowerShell 7에서 `./Game/Tools/Test-VisualIntegrationCatalog.ps1 -CatalogPath <VisualIntegrationCatalog.json>`을 실행한다. 특정 후보 누락도 확인하려면 `-ExpectedVisualId`에 후보 ID를 전달한다. 결과는 PowerShell 객체이며 `ConvertTo-Json -Depth 6`으로 보고서를 볼 수 있다. JSON 스키마와 중복 ID, 후보 종류·네임스페이스, 의존성·참조 인덱스, 경로 문자열 및 승인·라이선스 상태를 검토한다. 참조 경로는 문자열로만 검사한다. 자산과 연결 대상의 실재 여부는 후속 확인 사항이다.

`feature/graphics`의 카탈로그 커밋 `3793f9b` 기준 36개 후보, 고유 ID 65개, 인덱스 참조 393개. 검토 범위인 인물 외형·모션, 일반 환경, UI·초상·시각 효과 후보 28개에서 구조 오류 0건. 이 28개는 전부 제작 반영과 라이선스 승인 대기다. 생물 시각 후보 8개는 검토 범위에서 제외했다. 입력 파일의 검사 전후 해시가 일치했다. 합성 입력 3종(정상, 중복·미등록·미승인·경로 오류, 미지원 버전)을 통과했다.

21B 외형 카탈로그는 슬롯별 ID에서 단일 서브메시·재질을 찾고 누락 시 기본 외형을 표시한다. 다중 렌더러 리그와 초상 아틀라스의 연결 방식, `medic` 같은 실제 병과 ID와 `visual.ui.portrait.claire` 같은 후보 ID의 매핑은 승인 대기다. 24C의 `Idle/Walk/Jog`와 대응하는 후보 ID 3개는 존재한다. 점프·저자세·회전 후보는 별도 시각 미리보기이므로 기존 상태 계약으로 적용할 수 있는지 따로 정해야 한다. 7개 Map01 지역은 기존 안정 ID와 배치 manifest를 유지한다. 환경 후보를 어느 지역·좌표에 쓸지는 배치 승인과 별개로 검토한다. 최종 자산 선택, 크기·LOD와 기본 외형 기준, 릴리스 권리·출처 표시를 확정한 후 통합을 검토한다.

## TF-CORE-29A 일반 F 점프 낙하 기본 규칙

2026-12-29 08:27 KST 소유자 확정 내용을 GDD §5에 반영했다. 출발·착지를 명시적으로 연결한 논리 층 태그로 2→1층 페널티 없음, 3→1층 기본 HP 100·다리 골절 40%, 추가 한 층마다 +100·+20%p 및 확률 상한 100%를 계산한다. 경사 전환 표면은 고정 층 태그를 제공하지 않으며 연결이나 태그가 없으면 판정하지 않는다. 월드 높이·HUD 표시층을 입력으로 사용하지 않는다.

Windows 숨김 BelowNormal Edit Mode **10/10**과 Map01 F 준비·취소 Play Mode **2/2**. 3m·5m 간격과 경계 사례를 검증했고, 기존 Map01 입력의 1인 및 8인 선택을 확인했다. 로그 `Game/Logs/TFCORE29A-{EditMode,PlayMode}.{xml,log}`. 기존 28D는 보존했다. 실제 착지 상호작용, 장애물 허용, 방어·쉴드·보호대 적용 및 다중 대원 낙하 처리는 후속이다.

## TF-CORE-29B 일반 점프 착지 결과의 HP 직접 차감

GDD §5에 2026-12-29 08:33 KST 승인 규칙을 반영했다. 단일 대원의 명시적 하향 층 연결을 기반으로 생성한 착지 처리는 완료 시 한 번만 소비한다. 기존 환경 HP 경로를 사용해 방어력·쉴드를 우회하고, 생존한 대원에게 확정된 확률로 기존 다리 골절 상태 경로를 호출한다. 착지 결과로 바뀐 HP·쉴드·상태·통계는 기존 저장·이어하기로 복원하며 착지 처리를 재생하지 않는다.

숨김 BelowNormal Windows에서 일반 층수 Edit Mode 10/10, Map01 Play Mode 4/4. 3m·5m 간격에서 동일한 HP 손실과 쉴드·스태미나 보존, 한 층 낙하 시 무효과, 같은 착지 처리의 재호출 차단, 실제 저장 메뉴를 통한 이어하기 후 HP 손실 통계 1회와 골절 복원을 확인했다. 저장 테스트에서 배회 생성 요청은 지형 거부로 소비해 NPC 없이 유효한 스냅샷을 사용했다. 기존 F 준비·취소 테스트 2건도 통과했다. 로그 `Game/Logs/TFCORE29B-{EditMode,PlayMode}.{xml,log}`.

Map01에 일반 점프용으로 저작된 출발·착지 연결이 없어 실제 F 입력이나 물리 이동에는 연결하지 않았다. 9m 거리, 2.5초 재사용, 장애물, 보호대 보정과 다중 선택은 실제 연결 단계에서 검증한다. 기존 QA28D를 보존했다.

## TF-CORE-29C 명시적 연결의 단일 대원 하향 F 점프

맵 제작자는 출발·착지 바닥에 고정 논리 층 태그와 Ground 콜라이더를 지정하고, `GeneralJumpLink`에 두 바닥과 실제 표면의 끝점을 연결한 뒤 `MapFloorRules`의 목록에 등록한다. Inspector의 **Validate General Jump Link**와 Scene의 선택 표시로 하향 연결·바닥 지지·수평 9m 조건을 확인한다. 배치 에셋을 자동 수정하지 않는다.

단일 대원 F+좌클릭은 등록된 연결의 끝점에서만 실행된다. 런타임은 위치·태그·9m·NavMesh와 모델 크기만큼의 경로 여유를 검증한다. 성공 시 착지 위치로 즉시 이동하고 이전 이동·예약을 취소한 뒤 29B 낙하 결과를 한 번 적용한다. 스태미나 소모가 없으며 2.5초 재사용 대기시간은 경기 저장에 남는다. 이전 저장에서 필드가 없으면 0초로 복원된다. 장애물 넘기 규칙과 점프 연출·다중 대원·보호대 보정은 후속이다.

Windows 숨김 BelowNormal Edit Mode 10/10 및 Play Mode 6/6. 저장된 Map01 에셋의 고정 층 표면 태그 0개, Map01Floors 예제의 표면 태그 8개를 확인했다. 운영 씬과 NavMesh는 수정하지 않았다. 임시 바닥·NavMesh·연결을 주입한 Map01 테스트에서 F+클릭으로 2→1층과 3→1층 착지, 직접 HP 손실·쉴드·스태미나, 미연결·상향·범위 외·장애물·우클릭 취소, 쿨타임 및 저장·이어하기를 검증했다. 로그 `Game/Logs/TFCORE29C-{Edit,Play}.{xml,log}`. 실제 Map01에는 승인된 연결이 없어 하향 입력은 비활성이고 QA28D를 보존했다.

## TF-CORE-29D 같은 층의 일반 F 점프

08:48 KST 승인에 따라 단일 대원이 같은 논리 층에서 F 후 이동 가능한 지면을 클릭하면 착지하도록 연결했다. 수평 9m, 재사용 2.5초를 적용한다. 스태미나 소모, 낙하 HP 차감과 골절은 없다. 지면부터 기존 NavMesh까지의 보정, 직선 보행 가능 여부, 구간 전체의 동일 층 지지, 대원 크기에 따른 충돌 및 착지점 점유를 검증한다. Map01의 보행 표면은 클릭 콜라이더보다 0.25m 높게 구워진 구간이 있어 탐색 반경을 0.3m로 두되 층·지지 검사는 유지했다. 하향 착지는 기존 저작 연결을 사용하고 상향은 거부한다.

Windows 숨김 검증에서 Map01 실맵의 기존 이동 계측 시작점 부근 1→1층 F+클릭과 저장 메뉴의 이어하기를 통과했다. 2→2층 및 연결된 하향 점프는 임시 2층·하향 연결 fixture에서 확인했다. 차단 지점, 범위 외, 상향 거부, 우클릭 취소, 착지 후 쿨타임 및 저장 복원 회귀를 포함해 Play Mode 8/8, Edit Mode 10/10 통과. `Game/Logs/TFCORE29D-{Play,Edit}.{log,xml}` 참조. 지형·NavMesh·QA28D는 보존했다. 수동 렌더·입력과 점프 연출, 장애물 넘기, 다중 대원, 보호대 보정은 미검증 또는 후속이다.

## TF-CORE-30A 웨이브 몬스터의 이동 대상

09:19/09:21 KST 승인에 따라 정규 웨이브에서 생성·복원된 몬스터(`SpawnWave > 0`)의 일반 추적 이동만 변경했다. 일반 상태의 생존·미탈출 대원을 시야 거리 제한 없이 위치 기준으로 고른다. 기존 경로 갱신 간격(현 Map01 0.4초)에 가까운 대원과 목적지 갱신을 확인한다. 사망·탈출·탐지 상실 대상은 다음 상태 갱신에서 제외한다. 불완전하거나 실패한 경로의 대원은 잠시 보류한 뒤 다시 평가하고, 다른 유효 대원이 없으면 멈춘다. 은신 후보는 기존 탐지 반경을 가진 몬스터에 의해 시야 차단 없이 드러날 때만 유효하며, 대원별 프레임 단위로 판정을 공유한다. 일반 대원 탐색은 갱신 간격에만 제한해 모든 몬스터를 프레임마다 탐색하지 않는다.

시작·2분 주기 배회와 웨이브 생성 수·주기·종료 규칙은 유지했다. 생산 정의에 탐지 반경을 새로 부여하지 않았다. 검수에서는 기존 탐지 반경 설정을 가진 임시 NPC로 시야 차단·범위 이탈을 확인했다. 실제 첫 웨이브 생성 경로와 임시 이동 지형에서 Play Mode 3/3, 웨이브·배회 스케줄 Edit Mode 6/6 통과. `Game/Logs/TFCORE30A-{Play,Edit}.{log,xml}` 참조. 29E 패키지를 보존했다. 실제 장시간 경기, 대량 스트레스와 프레임 성능은 이번에 측정하지 않았다.

## TF-CORE-30B 부분 파괴형 건물 파츠의 환경 상태 기반

가상 환경의 벽·문·창문·지붕을 `EnvironmentPart`로 표현한다. 맵 제작자는 고유 GUID, 종류, 최대 내구도와 손상 임계값을 설정하고 정상·손상 상태별 자식 오브젝트에 외형, 콜라이더, `SightOccluder`, 선택적 carving `NavMeshObstacle`을 넣는다. 상태 이벤트로 가상 내구도를 변경하면 해당 파츠만 갱신된다. 제거 상태에서는 양쪽 오브젝트를 비활성화한다. 공개 맵용 내구도·손상 수치는 정하지 않았다.

기존 경기 체크포인트에 선택적 파츠 상태를 추가했다. ID 중복이나 현재 맵 정의와 맞지 않는 기록은 거부하며, 필드가 없는 이전 저장은 기본 파츠 상태로 해석한다. 정상 복원은 변경 이벤트를 재생하지 않는다.

Windows 숨김 BelowNormal Play Mode 2/2, Edit Mode 저장소 회귀 7/7 통과. Map01에 테스트 실행 중에만 생성한 벽·문 소품으로 정상/손상 외형 전환, NavMesh 장애물과 시야 차단 갱신, 파츠 독립성, 실제 저장 메뉴의 이어하기 및 잘못된 ID 거부를 확인했다. 로그 `Game/Logs/TFCORE30B-{Play,Edit}.{xml,log}`. 배포용 Map01 지형·NavMesh·QA29E는 보존했다. 실제 맵 파츠 배치, 개방된 경로 위 대원·진행 중 명령 복원, 저사양 파편 표현, 밸런스·게임 효과 연결 및 수동 화면 검수는 후속이다.

## TF-CORE-31A Map01 몬스터 설계 카탈로그

공식 GDD v0.96 §7.1·7.1.1·7.6과 `MONSTER_ART_DESIGN.md` v0.11을 반영했다. 기존 로컬 GDD의 29·30 단계 결정과 몬스터 이동·생성 규칙은 유지했다. 아트 문서의 초기 콜로서스 외피 단계와 멘탈리스 MP 교란은 같은 문서의 최신 수정에 따라 보류된 후보이며, 게임 설계는 최신 GDD가 기준이다.

`Map01MonsterDesignCatalog`에 LV1 9종, LV2 8종, LV3 7종, LV4 8종을 정의했다. 기존 ID 19개를 재사용하고 새 ID 13개를 추가했다. 개체별 가상 기본 수치, 크기·방어 유형, 지상·공중·지하와 정지형을 분리했다. 코스믹 호러 콘셉트 키는 아트 에셋 참조와 독립이다. 값이 미정인 항목은 비워 두었다. 어비스 웜의 HP 30,000은 초기 기준으로 표시하며 나머지 기본 수치와 동작은 미정이다.

이 단계에서는 새 수치와 신규 후보를 설계 조회용으로만 쓴다. 실제 Map01은 기존 카탈로그의 지상 15종을 사용하고 공중 4종은 출현하지 않는다. 저장 복원은 기존 개체 ID뿐 아니라 최대 HP를 검증하므로 라이브 수치 활성화 시 호환 처리가 필요하다. 나무 출현 확률·근접 범위, 신규 후보 출현 비율, 박쥐 방어·크기, 일부 보스의 개별 간격·상태 및 재발동 조건은 미정이다. 새 이동·고유 능력·아트 연결은 구현하지 않았다.

숨김 Windows Edit Mode 41/41 통과. 설계 수치 32건, 유형·미정값·콘셉트 키·기존 Resources 조회와 출현 제한·중복 ID 검증 3건, 정규/배회 스케줄 6건이다. `Game/Logs/TFCORE31A-Edit.{xml,log}` 참조. 실경기, 사용자 화면, 이전 경기 저장 파일의 실제 이어하기, 장시간·대량 부하 검증은 이번에 수행하지 않았다. QA29E는 기존 경로에 보존했다.

## TF-CORE-31B 기존 Map01 지상 몬스터 15종의 기본 수치 적용

기존 출현 목록의 지상 15종(LV1 5종, LV2 4종, LV3 3종, LV4 3종)이 31A 독립 정의에서 승인된 기본 HP·이동·방어·간격·크기 등의 값을 가져온다. Resources 목록은 등급과 기존 ID를 유지하며, 새 수치를 별도로 복제하지 않는다. 공중 4종과 새 후보 13종의 출현 여부, 웨이브·배회 규칙과 수량, 30A 이동 상태는 그대로다. 새 고유 능력과 미확정 값은 적용하지 않았다.

같은 ID의 현재 최대 HP 또는 알려진 이전 최대 HP만 저장 복원에 허용한다. 과거 최대 HP로 저장된 개체도 ID와 현재 HP를 그대로 복원하고, 새 최대 HP와 기본 수치를 적용한다. 다음 저장에는 새 최대 HP를 기록하며 이어하기만으로 원본 슬롯을 다시 쓰지 않는다. 알려지지 않은 최대 HP는 거부한다. 구버전 바이너리로의 역방향 복원은 미검증이다.

Windows 숨김 CLI/BelowNormal Edit Mode 57/57, Play Mode 1/1 통과. Play Mode의 실제 Map01 출격과 이어하기 메뉴에서 구버전 최대 HP를 재현한 격리 슬롯을 열어, ID 유지와 현재 HP 137 보존, 새 최대 HP 400, 불일치 최대 HP 거부 및 원본 슬롯 보존을 확인했다. `Game/Logs/TFCORE31B-{Edit,Play}.{xml,log}` 참조. 수동 플레이, 장시간 검증, 사용자 저장 파일은 이번 검증에 사용하지 않았다. 기존 QA29E는 보존했다.

## TF-CORE-31C 맵 제작용 나무 외형 변형과 이어하기

맵 제작자는 `TreeVariantSite`에 고정 GUID와 두 외형 렌더러를 등록하고, 맵 설정의 `enableTreeVariants`와 `infectedTreePercent`를 지정할 수 있다. 새 경기에서만 경기 시드와 별도 난수 스트림을 사용하며, 등록 ID 순서로 결정하므로 동일 맵·확률·시드에서 같은 결과가 나온다. 선택한 종류와 월드 좌표를 세계 체크포인트에 기록한다. 이어하기는 확률을 다시 적용하지 않으며, 이전 저장에 나무 기록이 없으면 씬에 지정된 기본 외형을 유지한다. 복원 전에는 중복 ID 및 기록 좌표와 현재 등록 위치의 일치 여부를 검사한다.

Map01 기본 배치와 확률은 지정하지 않았다. 나무 외형만 바뀌며 가상 몬스터 출현 목록, 판정, 지형, NavMesh와 생산 아트에는 영향을 주지 않는다. 새 빌드 없이 기존 QA29E를 보존했다.

Windows 숨김 BelowNormal Edit Mode 9/9, Play Mode 3/3 통과. 0%·100%·혼합 시드와 웨이브/배회 일정, Map01 기본 비활성 및 임시 나무 외형의 실제 저장·이어하기 메뉴 복원, 이전 몬스터 저장 복원을 검증했다. 복원 테스트에서 확률을 100%에서 0%로 바꿔도 기존 종류와 위치가 유지됐으며, 중복 ID와 이동된 좌표를 거부했다. `Game/Logs/TFCORE31C-{Edit,Play}.{xml,log}` 참조. 생산 맵 배치와 수동 화면은 이번에 검증하지 않았다.

## TF-CORE-31D Map01 나무 외형 확률 승인값

공식 GDD v0.97의 11:33 KST 확정에 따라 Map01 레이아웃에 등록 지점당 감염 외형 10%, 일반 외형 90%를 저장했다. 같은 경기 시드와 같은 등록 목록은 동일한 외형을 재현한다. 각 지점의 확률이며 고정 개수나 할당량이 아니다.

Map01 및 Map01Floors의 씬·참조 에셋에서 두 외형과 안정 ID를 가진 등록 지점을 찾지 못했다. Map01 로딩 검사에서도 등록 지점은 0개였다. 기능 스위치는 꺼 둔 상태이며, 실제 배치와 수동 화면 검수는 후속이다. 맵 지형·NavMesh·가상 몬스터 출현 목록 및 QA29E는 보존했다.

Windows 숨김 BelowNormal Edit Mode 10/10과 Play Mode 3/3 통과. 10% 기준으로 동일 시드 재현, 정규·배회 일정, 실제 Map01의 구성값과 미배치 상태를 검증했다. 임시 지점을 추가한 검수 경기에서 10%로 선택한 외형·ID·좌표가 확률을 반대 극값으로 바꾼 이어하기에서도 유지됐다. 나무 필드가 없는 저장 검사와 기존 몬스터 저장의 메뉴 복원도 통과했다. `Game/Logs/TFCORE31D-{Edit,Play}.{xml,log}` 참조.

## TF-CORE-31E Map01 숲 외곽 장식 나무 검증

실제 `Map01.unity`에 장식 나무 1개를 등록했다. 고정 ID `6347a4a4a7394a1f860bc7bd55e39530`, 월드 좌표 `(-1040, 0, 770)`이다. 숨김 Unity 편집 검증에서 Sector 1-5 지면 높이 0과 장식 볼륨의 기존 렌더러 겹침 0개를 확인했다. 결합된 배경 메시를 건드리지 않았다. 기존 프로토타입 소재와 기본 메시를 사용했으며, 나무에는 콜라이더나 NavMesh 장애물이 없다. Map01 레이아웃에서 등록 지점당 일반 90%, 감염 외형 10%를 활성화했다. Map01Floors에는 등록 지점이 없다.

Windows 숨김 BelowNormal Edit Mode 10/10, Play Mode 4/4 통과. 고정 시드 123과 10% 맵 설정의 외형 선택, 0%/100%를 강제한 실제 씬 외형 전환, 동일 시드 반복과 웨이브/배회 일정 회귀를 확인했다. 실제 경기 메뉴로 저장·이어하기한 뒤 등록 수 1개와 ID·좌표·외형이 유지됐고, 이전 몬스터 저장 검증도 통과했다. `Game/Logs/TFCORE31E-{Author.log,Edit.xml,Play.xml}` 참조. 수동 화면·렌더링 검수와 Windows 새 빌드는 수행하지 않았으며, QA29E와 그래픽 워크트리는 보존했다.

## TF-CORE-32A 일반 통로 문 상태와 이어하기

기존 `EnvironmentPart` 등록 및 체크포인트에 `PassageDoor` 유형을 추가했다. 기본은 열림이다. 닫힘 상태에서는 지정한 문 패널과 일반 이동 장애물을 사용한다. 문 영역에 활성 NavMeshAgent가 있으면 닫히지 않는다. 저장에는 같은 고정 ID의 열림·닫힘을 기록하고 복원 중 상태 변경 알림을 재생하지 않는다. 이전 저장에 파츠 기록이 없으면 제작 기본 상태를 사용한다.

현재 Map01 민간 건물은 외곽 블록 형태이며, 확인한 기존 지점에는 일반 문을 끼울 보행 개구부가 없었다. Map01 운영 씬에 문을 등록하지 않았다. 숨김 검증에서는 실제 Map01을 로드한 뒤 임시 독립 통로와 NavMesh를 추가했다. 열림 외형과 통행, 점유 중 닫힘 거부, 닫힘 외형 및 완전 경로 차단, 실제 저장 메뉴의 이어하기 후 닫힘 상태와 고정 ID 유지, 재개방 후 경로 복구, 중복 ID 거부를 확인했다. 운영 맵과 NavMesh 자산, QA29E 및 그래픽 워크트리는 보존했다.

Windows 숨김 BelowNormal Edit Mode 7/7, Play Mode 1/1 통과. `Game/Logs/TFCORE32A-{Edit,Play}.{log,xml}` 참조. 수동 화면과 사용자 조작 입력, 운영 맵 배치 및 새 Windows 빌드는 이번에 검증하지 않았다.

## TF-CORE-32B 임시 통로 우클릭 이동과 이어하기 회귀

운영 Map01을 불러온 검수 세션에서 32A 비전투 문과 임시 NavMesh 통로를 배치했다. 실제 입력 시스템의 가상 마우스로 한 대원에게 우클릭 이동을 요청했다. 닫힌 상태에서는 NavMesh 갱신을 기다린 뒤 기존 `NoCompletePath` 응답, 이동 목적지 미설정, 출발 위치 유지를 확인했다. 문을 연 뒤 이동이 시작되면 문을 통과하기 전에 경기 메뉴로 저장하고, 편성 화면에서 이어했다. 같은 대원 ID와 목적지가 복원됐고, 추가 이동 입력 없이 문을 넘어 목표에 도착했다.

Windows 숨김 BelowNormal Play Mode 2/2 통과. 새 우클릭 이동·저장 회귀 1건과 기존 32A 문 상태·복원 회귀 1건이다. `Game/Logs/TFCORE32B-Play.{xml,log}` 참조. 일반 이동·저장 런타임의 수정은 필요하지 않았다. 운영 맵 문 등록은 0곳이며 수동 화면·입력과 새 Windows 빌드는 이번에 검증하지 않았다. 기존 맵·QA29E·그래픽 워크트리를 보존했다.

## TF-CORE-32C 내부 Windows x64 QA 후보

`Game/Builds/TFCORE32C/TaskForce.exe`를 게임 소스 `1b4e4a49481bb2372944c40def0cc0b70592d29d`로 빌드했다. 패키지의 일반 실행, 선택 성능 기록, 기록 검토 CMD와 한국어 README는 `Docs/QA/TFCORE32C`에서 관리한다. 게임은 별도 Windows 제품 이름 `Task Force Game QA 32C`를 사용한다. QA29E 실행 파일과 제품 정보의 기존 SHA-256은 일치했다. 주요 실행 파일·씬·어셈블리·안내 파일 10개의 해시는 빌드 폴더의 `SHA256SUMS.txt`에 있다. Map01 씬 `level0` SHA-256은 `E3B0801FB01527A2DC860E2AA60AB488577D59D3E81778AA4D865E6DCAF283BF`다.

Map01의 등록된 장식 나무 1곳은 감염 외형 확률 10%를 사용한다. 일반 문은 운영 맵 등록 0곳이며 임시 통로에서 검증했다. 몬스터 32종은 설계 카탈로그이고, 실맵에는 기존 지상 15종의 승인 수치가 적용된다. 신규 13종과 기존 공중 4종은 출현하지 않는다. 별도 그래픽 브랜치 모델은 포함하지 않았다.

Windows 숨김 BelowNormal 후보 스모크 5/5. 기본 기록 OFF, 선택 기록과 격리 저장·읽기·재개, 카메라 설정 저장 및 별도 프로세스 복원, Map01의 대원 한 명 일반 이동 도착을 확인했다. 빌드에 든 기록 검토 스크립트로 실제 스모크 요약을 열었으며, 요약 테스트 자료 10/10도 통과했다. 로그 `Game/Logs/TFCORE32C-*.log`와 `Game/Logs/TFCORE32C-SmokeData` 참조. 화면을 여는 CMD는 직접 실행하지 않고 같은 진입 파일과 인자를 숨김으로 검증했다. 수동 입력·렌더링, 실제 FPS·GPU, 50분 생존 완료는 미검증이다.

## TF-CORE-33A Map01 가상 몬스터 이동 목적지 우선순위

GDD v0.107 §7.2에 따라 시야 내 바리케이드, 다른 유효 설치물, 유효 대원 순으로 이동 목적지를 고른다. 범주 내에서는 거리가 가까운 대상을 우선한다. 정규 웨이브는 시야 내 유효 목적지가 없으면 가장 가까운 시야 밖 유효 대원에게 이동하며, 배회 몬스터는 기존 지역 순찰을 이어간다. 기존 탐지와 이동 갱신 간격을 사용하고, 제거·비활성·경로 실패 시 다른 목적지를 찾는다. 설치물에는 구조물 중심 대신 인접한 완전 NavMesh 경로를 사용한다.

Map01의 `excludedNpcDestinationTypes`는 설치물 종류와 아이템 정의 ID를 대조한다. 초기 값 `mine`, `satchel`과 이후 편집 값은 같은 제외 경로를 사용한다. 설치물 선택은 이동 상태만 설정하며 기존 대원 대상 슬롯과 분리했다. 설치물 피격·타격 연동과 소모성 장치 동작은 이번 범위에 포함되지 않는다.

Windows 숨김 BelowNormal Edit Mode 6/6, Play Mode 6/6 통과. 실제 Map01 출격과 웨이브 생성 경로에서 임시 장식물 및 NavMesh를 사용해 범주/거리 우선, 장식물 데이터 제외, 비활성·제거·접근 불가 재선택, 인접 목적지로 실제 이동, 시야 밖 대원 이동, 순찰 복귀, 기존 은신 탐지와 생성 일정을 검증했다. `Game/Logs/TFCORE33A-{Edit,Play}.{log,xml}` 참조. 실제 장시간 플레이·대량 성능·수동 화면·이전 저장 메뉴는 이번에 미검증이며, 기존 QA32C와 사용자 저장·그래픽 작업은 보존했다.

## TF-CORE-34A 회복·지원 소모품과 이전 저장 중첩 호환

기획실 GDD v0.150 §9.6과 ITEM_DESIGN.md v0.1에서 승인된 회복·지원 소모품 6종만 적용했다. Map01 치료제 HP 200 및 기존 중상을 제외한 비감염 부상 해제, 감염치료제 하급·상급 감염 해제, 에너지 MP 150 회복은 최대 3개다. 스태미나 50 회복, 최대 HP +150, 이동 스탯 +0.2는 최대 2개다. 사용 시간은 모두 0.5초이며 체력·기동 강화는 90초다. 강화는 현재 HP를 올리지 않고 같은 효과를 다시 사용하면 지속시간만 갱신한다. 사용 완료 시 한 개를 소비하며 이동·취소로 중단됐을 때는 유지한다.

새 획득·양도·합치기·정렬은 정의별 상한을 적용한다. 이전 슬롯의 최대 5개 중첩은 개별 ID와 수량을 유지해 복원한다. 초과 슬롯은 더 채울 수 없으며, 사용하거나 빈 슬롯에 허용량만큼 분할할 수 있다. 전체 정렬이 새 상한에 맞게 배치할 수 없으면 원래 슬롯을 보존한다. 기존 방호 강화제 `guard-up`은 예전 저장에서 ID와 상태를 유지하고, 기존 파밍이 해당 항목을 뽑으면 이번 단계에서 새로 배치하지 않는다. 다른 가중치와 전체 신규 생성표는 그대로 두었다.

도감에 효과·사용 시간·중첩 상한을 표시하고, HUD는 현재 수량과 상한을 함께 보여 준다. 이어하기 직후 조작이 다시 열려도 인벤토리 패널이 숨은 채 남던 표시 문제를 수정했다. 실제 사용자 저장과 QA32C 및 그래픽 워크트리는 사용하지 않았다.

Windows 숨김 BelowNormal Edit Mode 9/9, Play Mode 3/3 통과. 실제 Map01 출격·도감·저장·이어하기, 합성 이전 슬롯 자료의 수량·개별 ID, 이동 중 취소, 0.5초 소비 경계, 최대치 제한과 버프 갱신을 확인했다. `Game/Logs/TFCORE34A-{Edit,Play}.{log,xml}` 참조. 검증은 선택한 회복·인벤토리 경로에 한정했다. 이전 실행 바이너리로의 역방향 호환, 전체 회귀, 수동 화면·입력 및 새 Windows 빌드는 미검증이다.

## TF-CORE-34B 비전투 지원 장비

기획실 GDD v0.150 §9.5 / ITEM_DESIGN.md v0.1의 배낭·에너지 팩·응급 의료 키트·전술 통신 장비를 반영했다. 배낭은 기존 과적 기준 +5와 비중첩을 유지한다. 에너지 팩은 최대 MP +100과 자연회복 +1.5/초를 적용한다. 새로 소지해 최대치가 올라가도 현재 MP는 유지하고, 소지 해제 후에는 기존 최대치 제한을 따른다. 통신 장비의 스킬 재사용 대기시간 −10%는 기존 계산 경로를 사용한다.

응급 의료 키트는 F1~F5에서 소모 없이 사용한다. HP 자연회복 +3/초 효과는 사용한 대원에게 60초간 적용하며, 180초 대기시간은 개별 장비에 속해 양도·저장·이어하기 시 유지된다. 효과 중첩을 막고 이전 아이템 ID를 읽는다. 아이템 도감과 HUD에 실제 정의·준비 상태를 표시한다. 기존 지원 아이템 공통 사용 동작(0.5초)을 사용하고, 의료 키트 전용 시전시간과 새 파밍 분류·생성표는 후속으로 남긴다.

Windows 숨김 BelowNormal에서 Edit Mode 10/10, Play Mode 3/3 통과. Map01 편성 → 인벤토리 HUD에서 사용·취소 → 도감 → 양도 → 메뉴 저장·이어하기를 검증했다. 의료 키트의 개별 ID·대기시간 및 시전자 회복 효과, 에너지 팩 양도 전후 MP·자연회복, 통신 장비 적용 후 응급치료 20초 → 18초, 합성 구버전 MP 상태와 CORE34A의 5개 스택 호환을 확인했다. 로그는 Game/Logs/TFCORE34B-Verified-{Edit,Play}.{log,xml}. 수동 키 입력, 화면 렌더 및 새 Windows 패키지는 이번 검증 범위에 포함하지 않았다.

## TF-CORE-34C 물자 보관함과 설치물 회수

기획실 GDD v0.150 / ITEM_DESIGN.md v0.1의 일반 물자 보관함을 기존 Map01 설치 작업과 연결했다. 슬롯당 1개, 기본 HP400, 같은 층 1m 이내 직접 설치 3초다. 완료 시 1개를 인벤토리에서 빼고, 취소한 경우 그대로 둔다. 선택한 아군 대원이 같은 층 9m 이내에서 보관함을 열면 HUD에서 한 번에 1개씩 8칸에 보관하거나 꺼낼 수 있다. 항목별 중첩 한도와 개별 아이템 상태를 유지하며, 제거 시 내용물을 보관함 위치의 기존 바닥 물자로 옮긴다. 보관함의 새 일반 파밍 등급·분류는 별도 승인까지 미지정이다.

일반 회수 가능 아이템 설치물의 기준은 최대 HP 90% 이상이다. 보관함은 빈 상태여야 하며, 회수 시간 2초 및 기존 남은 HP 보존 방식은 유지한다. 모닥불은 기존 소모형 회수 불가 경로를 사용한다. 보관함의 설치·회수 작업과 보관 내용물은 기존 체크포인트에 포함하며, 다른 설치물의 구형 저장은 내용물 필드 없이 읽는다.

Windows 숨김 BelowNormal Edit Mode 9/9, Play Mode 3/3 통과. Map01 편성·HUD의 보관함 열기/이동·메뉴 저장과 이어하기에서 1m 제한, 3초 설치/취소, 9m 근접 접근, 소모품 ID와 슬롯 복원, 90% 경계와 2초 회수/취소, 제거 시 내용물 한 번 드롭 및 다시 획득을 확인했다. 쿨다운은 합성 소모품으로 왕복 검증했다. 기존 발전기 및 지원 장비 저장 테스트도 통과했다. Game/Logs/TFCORE34C-Verified-{Edit,Play}.{log,xml}. GPU·실제 화면·수동 조작·별도 Windows 패키지는 미검증이다.

## TF-CORE-34D 환경 회복 설치물

기획실 GDD v0.150 / ITEM_DESIGN.md v0.1의 휴식 지점(HP200, 설치 2초, 슬롯당 1, 반경 10m 스태미나 +3/초), 야전 의무소(HP300, 설치 3초, 슬롯당 1, 반경 20m HP +2/초), 모닥불(HP150, 설치 2초, 슬롯당 2, 반경 100m HP +1.5/초)을 기존 Map01 설치·회복 경로에 연결했다. 모닥불의 회복은 기존 블리자드 상태 동안만 활성화되고, 설치 후 180초가 지나면 제거된다. 휴식 지점과 의무소는 제거·회수까지 유지한다.

같은 유형은 중첩되지 않고, 기존 자연회복 경로와 HP·스태미나 최대치 제한을 사용한다. 기존 1m 직접 배치, 완료 시 소비, 취소 시 보존, 설치물 HP 자연재생 +1/초를 유지한다. 휴식 지점과 의무소는 HP90% 이상일 때 2초 회수하고, 모닥불은 회수할 수 없다. 새 설치물 수명·배치·회수 상태를 기존 체크포인트에 포함했다. 이전의 HP0 모닥불 저장은 HP150으로 읽으며 기존 남은 수명을 보존한다. 새 표준 파밍 등록은 후속이다.

Windows 전체 CPU 사용률을 확인한 뒤 숨김 BelowNormal 배치의 Edit Mode 4/4, Play Mode 3/3 통과. 격리된 Map01 편성·HUD·저장/이어하기에서 설치 취소 및 소비, 반경 경계, 같은 종류 비중첩, 최대치 제한, 블리자드가 끝난 뒤 모닥불 유지와 회복 중단, 180초 만료, HP 자연재생 및 90% 회수 경계를 확인했다. HP0 구버전 모닥불은 합성 체크포인트로 검증했다. Game/Logs/TFCORE34D-Final-{Edit,Play}.{log,xml}. 수동 입력, 실제 화면 및 별도 Windows 패키지는 검증하지 않았다.

## TF-CORE-35A 고정 파밍 묶음 기반

운영 Map01의 기존 파밍 루프를 유지한 채 고정 묶음 일정, 카탈로그 계약, 추첨, 배치 결과 집계 및 버전 있는 저장 모델을 분리했다. 0:00부터 210초마다 115슬롯, 31:30부터 125슬롯을 예약한다. 50:00에는 15묶음 1,785슬롯, 55:00에는 16묶음 1,910슬롯이다. 기본 슬롯의 지역 배정은 기존 지역별 최소 수량 정책을 받을 수 있으며, 기존 Map01은 현재 위치 검증 및 미획득 보존 방식을 사용한다.

| 후보·배치 결과 | 슬롯의 처리 | 누적 상한 |
|---|---|---|
| 해당 등급에 유효 후보 있음 | 균등 선택 후 위치 배치 1회 | 성공한 수량만 기록 |
| 해당 등급 후보 없음 또는 상한 소진 | 같은 분류의 하위 등급부터 확인 | 선택한 후보가 성공한 경우에만 기록 |
| 하위 등급까지 비어 있음 | 후보 없음 | 변화 없음 |
| 유효 등급의 후보가 모두 상한 도달 | 상한 소진 슬롯 | 변화 없음 |
| 후보 선택 후 위치 실패 또는 미지원 | 위치 실패 / 미지원 개별 기록 | 변화 없음 |

신규 저장은 묶음 진행, 선택 RNG, 분류별 결과, LV3 정의 ID별 누적 성공 및 별도 발전기 누적 성공을 저장한다. 기존 운영 저장은 합산 LV3만 갖고 있어 신규 ID별 이력으로 환산할 수 없다. 구형 런은 현재 파밍 경로를 유지하며, 월드나 보유 수량에서 소급 계산하지 않는다. 향후 운영 연동 시 배치 결과와 신규 파밍 저장을 같은 체크포인트에 기록하고, 기존 위치 RNG도 함께 저장한다.

Windows 숨김 BelowNormal Edit Mode 8/8, Play Mode 1/1 통과. 합성 장식·회복 후보로 경계 시간, 추첨, 지역별 최소 슬롯, 분류 내 대체, 상한과 위치 실패, 버전 검증 및 재현 가능한 저장 재개를 확인했다. Map01Floors의 실제 지형 검증과 일반 아이템 줍기 경로를 사용한 분리 검수에서 유효 위치·맵 밖 거부·미획득 물자 유지 및 줍기 후 성공 집계 보존을 확인했다. 로그는 Game/Logs/TFCORE35A-{Edit,Play}.{log,xml}. 운영 출격, 실제 저장과의 연동, 실시간 50분·55분 수량 및 수동 입력은 이번 단계에서 검증하지 않았다.

## TF-CORE-36A 독립 바람 환경

기획실 GDD v0.154 승인에 따라 경기 시작 및 3분 경계에서 풍향·풍속·경보 등급을 갱신한다. 풍향은 불어오는 방향이다. 10분 기상과 파밍의 시드·스케줄은 그대로 사용한다. 기존 기상 HUD 아래에 바람 행을 추가했다.

일반 대원의 현재 이동 구간이 바람이 불어오는 방향에 놓일 때 해당 등급의 게임 이동 스탯을 차감하고, 기존 과적·부상·달리기 계산을 적용한다. 승인된 동서남북만 적용하며 대각선에는 차감하지 않는다. 가상 효과 위치 편차와 돌풍 중 최댓값 규칙은 GDD 기획표에만 기록했다.

바람 정보가 포함된 저장은 경기 시간 구간·풍향·풍속을 시드와 대조한다. 바람 정보가 없는 이전 저장은 기존 경기 시드와 저장된 경기 시간으로 시작할 구간을 계산한다. 사용자 저장을 별도 변환하지 않는다.

Windows 숨김 BelowNormal Edit Mode 16/16, Play Mode 1/1 통과. 풍속 경계와 네 방향, 결정적 3분 경계, 기존 기상 가중치, Map01의 북향 맞바람·남향 이동 및 HUD, 일시정지, 메뉴 저장과 이어하기 후 다음 경계를 검증했다. 구형 무풍 데이터는 합성 저장 미리보기에서 검증했다. 첫 이어하기 시험의 이동 측정 좌표(-1050, 0, -1190)는 대원 위치 복원에서 거부되어, 이어하기 검증에는 기존 저장 검증용 Map01 지점을 사용했다. Game/Logs/TFCORE36A-Final-{Edit,Play}.{log,xml}. 수동 입력과 실제 화면 렌더는 미검증이다.

## TF-CORE-36B 이동 계측 좌표와 이어하기 검증

격리 Map01에서 기존 계측 테스트처럼 대원을 (-1050, 0, -1190)에 직접 배치한 뒤 실제 저장과 이어하기를 재현했다. 해당 X/Z의 1층 NavMesh 표본은 (-1050, 0.25, -1190)이다. 두 점의 높이 차 0.25m가 이어하기의 기존 0.2m NavMesh 검색 반경을 벗어나서 복원이 거부됐다. 일반 이동은 NavMesh 표본을 사용하므로, 직접 배치한 진단 좌표와 구분해야 한다.

Map01 배치나 이어하기 허용치, 바람 및 파밍 로직은 기존 동작을 유지한다. 자동 검증에서는 보정 전 좌표의 이어하기 거부와 저장 바이트 보존, 같은 X/Z의 NavMesh 좌표 및 일반 편성 시작 좌표의 이어하기를 구분한다. 유효한 좌표는 대원 ID·위치·층·이동 목적지·바람 상태를 비교한다.

Windows 숨김 BelowNormal Play Mode 4/4 통과. 보정 전 좌표 거부 및 저장 보존, 보정한 계측 좌표와 일반 출격 좌표에서 이동 목적지를 포함한 재개, CORE36A 바람 회귀를 실제 저장·이어하기 메뉴로 검증했다. Game/Logs/TFCORE36B-Verified-Play.{log,xml}. 다른 맵·층 전체, 실제 사용자 저장, 수동 입력 및 화면은 검증 범위에 포함하지 않았다.

## TF-CORE-35B Map01 기본 물자·지원 설치물 파밍 검증

일반 Map01 파밍과 고정 배치는 유지하면서, 격리된 Windows 배치 QA에서만 CORE35A 스케줄을 실제 지형·바닥 물자 배치 경로에 연결했다. 210초마다 기본 물자 70슬롯과 설치물 5슬롯을 추첨한다. 기존 지역별 최소 5슬롯 배정과 접근 가능 지형·기존 물자와의 간격 검증을 사용한다.

| 기본 물자 정의 ID | 가중치 | 묶음 수량 |
|---|---:|---:|
| ammo.common | 25 | 2 |
| ammo.box | 20 | 1 |
| treatment | 20 | 2 |
| infection-cure | 15 | 2 |
| energy | 5 | 2 |
| health-up | 5 | 1 |
| mobility-up | 5 | 1 |
| stamina | 5 | 2 |

설치물은 바리케이드 25(2개), 조명 20(1개), 발전기·모닥불·휴식 지점·야전 의무소·물자 보관함 각 10(1개)을 사용한다. 명세의 상세 미승인 설치물 5는 추첨표에 예약된 채 해당 슬롯을 미지원으로 기록한다. 다른 물자로 치환하지 않는다. 발전기 누적 2개 상한에 도달하면 해당 후보를 제외한 가중치로 선택한다. 특수·장비·파츠·기타 장비는 QA에 등록되지 않아 승인 후보 없음으로 집계한다.

QA 저장은 기존 월드 스냅샷의 바닥 물자 ID와 별도로 신규 스케줄 버전, 다음 묶음 진행, 선택 및 위치 난수, 실제 생성 성공한 정의 ID별 개수를 저장한다. 줍기 후에도 성공 집계는 유지되며 QA 저장은 일반 파밍 모드에서 거부된다. 운영 활성화에는 네 미등록 분류의 유효 정의 승인과 예약 설치물 상세 결정이 남아 있다.

Windows 숨김 BelowNormal Edit Mode 8/8, Play Mode 2/2 통과. 시드 5의 실제 Map01에서 시작에 기본 70/70·설치 5/5, 03:30에 기본 70/70·설치 4/5를 배치했다. 누적 149묶음 중 발전기는 2개였고, 예약 설치물 미지원 1슬롯·위치 실패 0슬롯이었다. 일곱 지역의 최소 수량과 실제 접근 가능 좌표, 묶음별 아이템 및 상자 내용물 수량을 확인했다. 회복 물자 줍기 후 실제 메뉴 저장·이어하기에서 남은 묶음과 아이템 ID, 정의 ID별 실제 누적 수량, 210초 경계 및 같은 경계 반복 시 중복 방지를 검증했다. Log: Game/Logs/TFCORE35B-Final-{Edit,Play}.{log,xml}. 운영 활성화, 전체 장시간 일정과 수동 입력은 미검증이다.

## TF-CORE-35C 장비·파츠·기타 장비 파밍 후보 감사

ITEM_DESIGN §4·§6과 현재 레지스트리의 안정 ID·등급을 비교했다. 격리된 Map01 장비 감사 모드에서만 비전투 일반 장비 3종과 기타 장비 3종을 바닥에 생성한다. 장비 슬롯의 하위 분류 추첨은 기존 승인 60/40을 유지한다. 60% 분기는 후보 없음으로 기록하며, 40% 방어구 분기는 같은 하위 분류의 하위 등급까지만 대체한다. 기타 장비도 같은 분류 내 대체를 사용한다. 파츠와 특수 소모품은 이 QA에 배정한 유효 후보가 없다. 기존 Map01 운영 및 CORE35B 기본·설치물 전용 QA는 계속 각자 같은 경로를 사용한다.

| 범주 | 등록 ID와 내부 등급 | 이번 QA 자격과 남은 확인 |
|---|---|---|
| 방어구 | armor.basic(1), armor.light(1), armor.reinforced(2) | 기존 승인된 패시브 정의로 바닥 배치·저장 복원 가능 |
| 추가 방어구 | armor.special(2), armor.special-suit(3) | 전자는 액티브 방어 기능의 자격 검토 대상, 후자는 승인 정의와 내용이 달라 보류. 중갑과 신규 충격파 방어구는 등록 ID 없음 |
| 기타 장비 | gear.backpack(1), gear.energy(2), gear.communications(2) | 기존 승인 정의로 배치 가능. 이 분류에 이번 QA용 LV3 후보 없음 |
| 추가 기타 장비 | gear.medical(2), gear.night-vision(0), gear.vitals(3) | 의료 키트는 생성 그룹·가중치 미확정, 야간 투시경은 승인 LV2와 현재 등급 불일치, 강화 장비 모듈은 승인 정의와 현재 효과 불일치 |
| 파츠 | optic.basic(1), optic.scope(2), optic.advanced(3), grip.basic(1), magazine.extended(2), frame.light(2) | 기존 장착 경로의 정의만 존재하므로 이번 비전투 QA에서는 제외. 경량 프레임은 승인 LV3와 불일치. 고급 손잡이, 신속 장전 모듈, 탄환 파츠 4종은 등록 ID 없음 |
| 장비의 60% 분기 | primary.rifle, primary.rifle-light, primary.precision, primary.support, primary.close | 식별자만 확인. 출시용 분류·등급 후보는 후속 검토 |
| 특수 소모품 | flare, flare-tool, fuel | 등록 메타데이터만 확인. grenade, mine은 기존 파밍 참조만 있고 등록 정의는 없음. 이번 QA에서는 특수 그룹 활성화 없음 |

설치물의 예약 ID mounted는 GDD v0.156 / ITEM_DESIGN v0.2에서 HP300·설치 2.5초·슬롯당 1개·탑승 1인·기존 가중치 5%로 기본 설계가 확정됐다. 런타임 정의 등록은 후속이다. 해당 추첨 슬롯과 승인 가중치는 유지하며 아직 바닥에 배치하지 않는다.

Windows 숨김 BelowNormal Edit Mode 9/9, Play Mode 3/3 통과. 시드 5의 실제 Map01에서 시작 장비 4/10·기타 장비 5/5·파츠 0/5, 31:30 묶음 장비 2/15·기타 장비 5/5·파츠 0/10을 배치했다. 31:30까지 장비 누적 43/105, 기타 장비 50/50, 파츠 0/55였고 장비 후보 없음 62·위치 실패 0이었다. 31:30 기타 장비 하위 등급 대체 1회, 발전기 상한 2개, 실제 메뉴 이어하기 후 기존 묶음 ID와 성공 집계 및 경계 중복 방지를 확인했다. LV3 ID별 2개 상한과 파츠 하위 등급 대체는 합성 장식 후보로 검증했다. Game/Logs/TFCORE35C-{Edit,Play}.{log,xml}. 운영 활성화, 수동 입력 및 새 장비 기능 검증은 후속이다.

## TF-CORE-35D 탑승형 설치물의 일반 상태

기존 예약 ID mounted에 HP300·설치 2.5초·슬롯당 1개를 연결했다. 1m 이내 직접 배치하고 완료 시 1개 소비한다. 같은 층 1m 안에 있는 대원 한 명이 검증된 지점에서 탑승하며, 일반 이동을 멈추고 유효한 NavMesh 위치에서 하차한다. 대원이 탑승 중에는 회수할 수 없다. 빈 상태에서 최대 HP 90% 이상이면 2초에 회수하며 남은 HP·MP를 저장한다.

최초 MP300/300과 유휴 MP1/초 회복을 표시한다. 탑승 중 UI의 독립 MP 작동을 켜면 MP1/초를 소모하고, MP0에 도달하면 종료한다. 탑승자의 ID 및 이동 제한, 설치물 위치·HP·MP·작동 상태는 격리 저장과 이어하기에 포함된다. 기존 QA 기본·장비 모드를 유지하며 별도 설치물 QA 옵션에서만 기존 5% 예약 후보가 물자로 배치된다. 게임 공격 메타데이터의 런타임 연결과 운영 파밍은 후속이다.

Windows 숨김 BelowNormal Edit Mode 9/9, Play Mode 4/4 통과. 시드 8의 Map01에서 해당 5% 후보가 실제 바닥 물자 1묶음으로 나와 기존 줍기 경로로 획득했다. HUD에서 설치 위치·시간·수량, 1인 탑승과 이동 차단, MP 작동/고갈/회복, 저장·이어하기 후 동일 ID와 MP, 유효 지점 하차 및 90%·2초 회수/HP·MP 보존을 검증했다. 기존 CORE35B/C 격리 QA도 통과했다. 로그는 Game/Logs/TFCORE35D-Final-Edit.{log,xml} 및 Game/Logs/TFCORE35D-Verified-Play.{log,xml}. 수동 화면·입력 및 운영 배치는 미검증이다.

### CORE35E · 방어구 데이터와 기타 장비 파밍 검수

- 기존 기본·경량·강화·특수 방어구의 안정 ID와 승인 수치를 확인했다. 특수 강화복 일반방어는 40으로 정정했다. 중장갑을 장착·도감·저장 및 격리 파밍에 연결했고, 충격 방호복은 기본 정의만 추가했다. 특수 방어구의 기존 임시 쉴드와 함께 한·영 UI에 승인 수치를 사용한다.
- 기타 장비 LV2에 재사용형 응급 의료 키트를 등록했다. 별도 검수에서 장비·기타 장비를 배치하며, 일반 경기의 파밍 활성화와 미완성 파츠·장비 후보는 후속이다.
- Unity 저장 역직렬화가 생략된 QA 파밍 데이터를 빈 객체로 복원해 일반 Continue가 거부되던 문제를 수정했다. 모든 필드가 기본값인 객체만 저장 파일을 읽을 때 제거한다. 실제 기록이 있는 격리 QA 저장과 기존 파일 형식을 유지한다.
- Map01 파밍 검수(시드 5)는 시작에 장비 4/10, 기타 장비 5/5를 실제 배치했다. 31:30까지 누적 장비 43/105, 기타 장비 50/50, 파츠 0/55였다. 중장갑과 의료 키트가 실제 배치됐고, LV3 정의별 최대 2개와 발전기 최대 2개를 확인했다.
- Windows 숨김 배치 Edit Mode 15/15, Play Mode 3/3 통과. 일반 Map01 HUD 장착·해제와 임시 쉴드, 메뉴 저장·Continue 후 장착 ID, 의료 키트 물자 보관함·다른 대원 인출과 개별 쿨다운을 확인했다. 로그는 Game/Logs/TFCORE35E-Final-{Edit,Catalog-Play}.xml 및 Game/Logs/TFCORE35E-Verified-Hud-Play.xml. 수동 화면 검수와 새 Windows 실행 빌드는 이번에 수행하지 않았다.

### CORE35F · 주무기·파츠 카탈로그 및 파밍 검수

- 기획실 GDD v0.157 및 ITEM_DESIGN 최신본의 주무기 초기 19종·후속 반자동 5종, 파츠 초기 10종·후속 2종을 독립 카탈로그에 등록했다. 이름, 안정 ID, 단계, 분류, 병과 호환을 기록하고 기존 도감 발견 정책을 유지한다.
- 기존 주무기 ID 5개를 재사용한다. 신규 초기 주무기 14종과 후속 5종은 정의만 보존하며, 기존 주무기 5종도 신규 고정 파밍의 후보에서는 보류한다. 새 런타임 장비나 시작 장비 교체는 없다.
- 파츠는 기존 ID 6개를 재사용한다. 승인 정의와 일치하는 조준경, 배율 스코프, 확장 탄창만 격리 QA 파밍 후보로 추가한다. 고급 조준 장치·손잡이·경량 프레임은 기존 정의가 승인 데이터와 달라 보류하며, 나머지 신규 파츠와 후속 항목은 카탈로그 전용이다.
- 기존 세이브 정의와 경로를 유지한다. 격리 QA의 향후 파밍 회차는 새 적합 후보를 포함한다. 운영 파밍 활성화는 후속이다.
- Windows 숨김 배치 Edit 10/10, Play 1/1 통과. 격리 Map01 시드 5는 시작 파츠 5/5, 31:30 누적 파츠 55/55를 실제 배치했다. 세 종류 바닥 배치, 일반 습득과 도감 표시, 기존 메뉴의 저장·Continue 후 바닥과 소지품 ID 유지 확인. 로그는 Game/Logs/TFCORE35F-R3-{Edit,Catalog-Play}.xml. 수동 화면 및 새 Windows 실행 빌드는 이번 검수 범위 밖이다.

### CORE35G · 장비 도감 기획 수치와 기존 단축키 표기 정리

- 초기 주무기 19종의 승인 수치를 별도 게임 도감 데이터로 연결했다. 미구현 14종은 이름·등급·병과 호환과 구현 대기 상태를 함께 표시한다. 기존 5종의 도감에는 수치가 기획 기준임을 명시한다. 후속 장비, 실제 장비 동작 및 파밍은 기존 상태를 유지한다.
- 초기 게임의 입력과 HUD에는 조정간 동작이나 전용 G 바인딩이 구현되어 있지 않았다. GDD 단축키 표의 이전 안내를 제거했다. G를 부대 선택 등의 일반 단축키에 직접 배정한 설정은 계속 작동한다.
- Windows 숨김 배치 Edit 5/5, Play 3/3 통과. 일반 HUD·키 설정의 표시 및 G 부대 지정, 도감의 Vesper 기획 수치와 구현 대기 표시, 메뉴 Save/Continue 뒤 기존 F7 아이템 ID·인스턴스 ID와 HUD 표기를 확인했다. 로그는 Game/Logs/TFCORE35G-R2-{Edit,Catalog-Play}.xml. 과거 조정간 설정을 포함한 실제 사용자의 저장과 수동 화면은 검수하지 않았다.

### CORE35H · 미완성 장비의 QA 인벤토리 검수

- 신규 14종은 승인 카탈로그의 ID·이름·등급·병과 호환을 그대로 쓰는 QA 미리보기 아이템으로 등록했다. 격리 Map01에서 기타 칸 보관·습득·양도·드롭 및 해당 QA 저장 복원에 사용할 수 있다.
- F7 장착은 기존 장비 전용 런타임 정의를 요구한다. 신규 항목은 미리보기 상태로 보관하며 F7 장착·사용·효과와 랜덤 파밍 등록은 없다. 기존 5종 ID와 경량소총 정의, G 입력 상태, 후속 반자동 5종은 유지한다. 기존 시작 장비 조회는 의무장교와 정찰병에도 기본 소총을 선택한다. 기획서의 시작 경량소총과의 차이는 이번 QA 변경에서 수정하지 않았다.
- Windows 숨김 배치 Edit 6/6, Play 4/4 통과. 14종 병과 검증과 Map01 HUD 미리보기, 양도·드롭·메뉴 저장/Continue, 습득 및 저장 전후 인스턴스 ID를 확인했다. 로그는 Game/Logs/TFCORE35H-Verified-Edit.xml 및 Game/Logs/TFCORE35H-R2-Catalog-Play.xml.

### CORE35I · 의무장교·정찰병 시작 장비 수정

- 신규 출격 시 의무장교와 정찰병의 F7 시작 장비를 기존 LV1 경량소총 `primary.rifle-light`로 연결했다. 소총수·통신병을 포함한 나머지 병과의 초기 장비와 기존 장비 정의는 유지한다.
- 이어하기는 저장된 안정 아이템 ID와 인스턴스를 복원한다. 이전 기본 소총을 소지한 의무장교의 저장도 기존 아이템으로 복원하며, 새 시작 장비를 재지급하지 않는다.
- Windows 숨김 배치 Edit 10/10, Play 2/2 통과. 네 병과 편성·출격, HUD F7, 기존 8칸·예비 수량, 일반 저장/Continue 이후 네 대원의 개별 아이템 ID를 확인했다. 로그는 Game/Logs/TFCORE35I-{Edit,Catalog-Play}.xml.

### QA37A · Windows x64 내부 QA 후보

- `Game/Builds/TFQA37A/TaskForce.exe`에 Windows x64 후보를 생성했다. 게임 기준은 `0940f6cd2cef2d9923a8655e5d26fcef77285cfa`, QA 패키징과 검수 코드까지 포함한 실제 빌드 소스는 `a5828ed7b15a7e652136ab47dc8b687f8b67a2b1`이다. 제품 이름 `Task Force Game QA 37A`와 별도 프로필을 쓴다. 일반·성능 기록·기록 검토 CMD와 한국어 README를 함께 배치했다.
- Windows 숨김 BelowNormal 빌드 및 플레이어 스모크 4/4 통과. 실제 편성·일반 이동 도착, 의료 키트 보관·저장, 별도 프로세스 Continue 및 키트 인출, 가속된 180초 바람 경계와 복원, 기본 기록 OFF 및 선택 기록을 검증했다. 이동은 35/35 경로와 5/5 교량을 통과했다. 검토 도구로 최종 기록 1건을 다시 읽었다. 로그는 `Game/Logs/TFQA37A-*.log`, 기록은 `Game/Logs/TFQA37A-SmokeData`에 보존했다.
- 주요 파일 11개 SHA-256은 패키지의 `SHA256SUMS.txt`에 있다. QA32C 실행 파일과 제품 정보의 해시는 기존과 일치한다. 신규 부분 파밍 및 14종 도감 미리보기는 격리 QA 범위다. 실제 수동 화면·입력, 50분 생존·탈출 완주, 플레이 FPS·GPU는 미검증이다.

### CORE38A · Map01 운영 파밍 지원 설치물

- 기존 운영 파밍은 시작 100회, 이후 3:30마다 75회 기본 보급과 별도 확률 그룹을 사용한다. CORE35A 고정 묶음은 검수 전용이었다. 운영 목록에 빠져 있던 모닥불·휴식 장소·야전의료소·물자 보관함만 운영 Map01에 추가했다.
- 개시와 기존 3:30 구간마다 승인된 설치물 추첨 5회를 참고한다. 네 항목은 각각 원래 확률 10%로 성공한 경우 1개 묶음을 배치한다. 나머지 60%는 재추첨하거나 기존 파밍에 중복 추가하지 않는다. 기존 설치물 표, 발전기 상한, 기본 보급 수, 격리 QA 고정 파밍은 유지한다. 운영 경기에서 이 부분 연결은 회차당 0~5개이며 전체 115/125 묶음 규칙은 아직 적용하지 않았다.
- 기존 유효 지면과 간격 검사, 아이템 ID·수량, 저장 포맷을 재사용한다. 기존 세이브의 완료 회차는 재실행하지 않으며 다음 회차부터 새 후보가 적용된다. 도감에서 무등급 지원 설치물의 Map01 획득 방법을 표시한다.
- Windows 숨김 배치 Edit 16/16, Play 3/3 통과. 시드 123 정상 Map01에서 시작 2/5, 3:30에 1/5 보급이 실제 배치됐다. HUD에서 물자 보관함 획득, 저장/Continue 후 나머지 바닥 물자와 소지 ID 보존, 같은 시각 재호출 중복 없음, 격리 QA 및 보관함 사용 회귀를 확인했다. 로그는 Game/Logs/TFCORE38A-{Edit,Catalog-Play}.xml.

### CORE38B · 운영 기타 장비 등급 추첨

- 전술 배낭·에너지 팩·응급 의료 키트와 치료제·감염치료제·에너지·스태미나 회복제는 이미 일반 Map01 후보였다. 별도 생성 묶음을 추가하지 않고 기존 기타 장비 선택의 등급 판단을 수정했다.
- 기존 기타 장비 슬롯이 뽑힌 경우 15분 전 LV1, 15~30분 LV1/2 70/30, 30분 이후 LV1/2/3 20/50/30을 적용한다. 같은 등급 후보는 균등 추첨하며 기존 LV3 상한에 걸리면 사용 가능한 하위 등급으로 내린다. 기존 분류 가중치·보급 회차·CORE38A 지원 설치물·기존 아이템 ID는 유지한다.
- 기존 장비 모듈의 런타임 효과와 식별자는 보존한다. 미승인 효과 및 야간투시경의 새 파밍 정의는 보류한다. 전체 115/125개 고정 묶음과 기타 장비 5슬롯 규칙은 아직 운영에 적용하지 않았다.
- Windows 숨김 배치 Edit 24/24, Play 3/3 통과. 시드 123의 운영 Map01에서 15분 전 배낭 1개, 35:00까지 에너지 팩 2개·의료 키트 1개가 실제 배치됐다. 의료 키트 습득·비소모 사용·저장/Continue 이후 개별 쿨다운 유지와 보급 중복 방지 및 CORE38A 회귀를 확인했다. 로그는 Game/Logs/TFCORE38B-{Edit,Catalog-Play}.xml.

### CORE38C · Map01 지역별 고정 지원 보급

- 전진기지 치료제 1개는 기존 위치에 유지하고 등록된 기지 지점에 1개를 보충했다. 연구시설은 감염치료제 2·에너지 회복제 2, 도심·병원은 치료제 2·야전의료소 1, 산업·물류는 물자 보관함 1, 산림·검문소는 모닥불 1·설치 조명 1, 항구는 스태미나 회복제 2를 배치했다.
- 기존 1층 기준점을 사용하고, 야전의료소는 도심·병원의 등록 중심에서 동쪽 8m 지점에 별도 배치했다. 고정 보급 설정에만 반영했다. 기존 기지 감염치료제·탄창·방어구 등 기존 보급과 맵 형상은 보존했다. 항구 연료 2개는 아이템 사용 기능이 미구현이어서 고정 등록을 보류했다.
- 저장에 남은 고정 보급품은 같은 ID와 좌표로 복원된다. 이미 습득한 고정 보급품은 다시 생성되지 않는다. 기존 저장을 새 고정 위치 목록으로 갱신하지 않으며, 새 출격부터 적용한다.
- Windows 숨김 배치 Edit 4/4, Play 3/3 통과. 새 일반 Map01에서 고정 보급 장소 16곳과 추가한 지원 보급 9묶음(13개)의 실제 수량을 확인했다. HUD로 전진기지 치료제를 습득한 뒤 메뉴 저장·Continue 및 다음 일반 파밍 회차에서 해당 보급품이 재생성되지 않았고, 미획득 보급의 위치·ID가 유지됐다. 로그는 Game/Logs/TFCORE38C-R2-{Edit,Catalog-Play}.xml.

### CORE38D · 일반 Map01 기본 보급 70회 적용

- 새 일반 Map01 출격은 기존 파밍 주기 안에서 시작과 3:30마다 기본 보급을 70회 추첨한다. 승인된 여덟 항목의 가중치와 묶음 수량은 격리 QA와 같은 정의를 사용한다. 기존 아이템 ID와 보관함 수량을 유지한다.
- 7지역 최소 후보 5회 배정과 기존 도달성·충돌 검사를 유지한다. 고정 보급, 기타 장비·파츠·특수 분류의 표, CORE38A 지원 설치물 주기는 유지한다. 새 기본 추첨 횟수 때문에 같은 시드의 기존 전체 드롭 배열과는 달라질 수 있다.
- 저장에 기본 보급 규칙 버전을 기록한다. 기존 저장은 기존 100/75회 규칙과 생성된 물자를 유지한다. 새 저장은 완료한 회차와 미획득 물자를 복원하며 같은 회차를 반복하지 않는다. 전체 115/125 고정 묶음은 운영 적용 범위 밖이다.
- Windows 숨김 배치 Edit 25/25, Play 4/4 통과. 시드 123 일반 Map01에서 시작 70묶음/127개, 3:30에 70묶음/116개가 실제 배치됐다. 7지역 접근 가능 위치와 수량, 상자 내부 토큰 4개, 치료제 2개 습득과 이어하기 후 중복 배치 방지를 확인했다. 이전 규칙은 저장 계약의 합성 검수본으로 확인했다. 로그는 Game/Logs/TFCORE38D-{Edit,Catalog-Play}.xml.

### CORE38E · Map01 운영 설치물 추첨 통합

- 새 Map01 경기에서 기존 확률 설치물 그룹과 CORE38A의 부분 보급을 승인된 설치물 추첨 5회로 교체했다. 경기 시작과 3:30마다 같은 표를 사용한다. 바리케이드 25%는 묶음당 2개, 조명 20%·발전기 10%·모닥불·휴식 장소·야전의료소·물자 보관함 각 10%는 묶음당 1개다.
- 발전기는 고정 배치를 포함한 누적 성공 2개까지만 허용한다. 상한에 도달하면 발전기 당첨만 활성 후보로 재추첨한다. 미활성 탑승형 오브젝트의 원래 5% 당첨은 제외 횟수로 저장하며 물자로 대체하지 않는다.
- 이전 버전 저장은 기존 설치물 그룹과 CORE38A 부분 보급을 이어서 사용한다. 새 버전에는 완료 회차 및 실제 배치·제외 건수를 저장한다. CORE38C 고정 보급, CORE38D 기본 보급, 기존 기타 장비와 파츠 규칙은 유지한다. 전체 115/125 묶음은 아직 운영 적용 범위 밖이다.
- Windows 숨김 배치 Edit 26/26, Play 5/5 통과. 시드 123의 일반 Map01에서 시작 4/5, 3:30에 5/5, 7:00까지 누적 14/15를 실제 배치했다. 예약 제외 1회와 발전기 2개를 확인했다. 모닥불 습득, 저장·Continue 후 아이템 ID와 잔여 보급 유지, 같은 회차 중복 방지 및 기본·고정·격리 QA 회귀도 통과했다. 로그는 Game/Logs/TFCORE38E-{Edit,Catalog-Play}.xml.

### CORE38F · 신규 Map01 기타 장비 보급

- 신규 출격에서는 기존 확률 장비 표의 기타 장비 당첨을 건너뛰고, 같은 파밍 회차에 시작 및 3:30마다 별도 기타 장비 5회만 추첨한다. 무기·방어구의 기존 표 가중치, 기본·고정·설치물 배치는 유지한다. 기존 저장은 기존 확률 장비 표를 유지한다.
- 현재 후보는 LV1 전술 배낭, LV2 에너지 팩·응급 의료 키트·전술 통신 장비다. 시간별 등급표는 100/0/0, 70/30/0, 20/50/30을 유지한다. 현재 LV3 승인 후보가 없어 30분 이후 유효 등급 확률은 LV1 20%, LV2 80%이며 LV2 후보는 균등하다. 야간투시경과 강화 장비 모듈은 신규 후보에서 제외한다.
- 완료 회차와 성공 배치 수를 저장한다. 향후 승인 LV3 후보의 정의별 성공 배치 상한 2개는 별도 저장하며, 한도나 후보 부족 시 하위 티어를 사용한다. 전체 115/125 고정 파밍은 아직 일반 경기에서 사용하지 않는다.
- Windows 숨김 배치 Edit 27/27, Play 4/4 통과. 시드 123 일반 Map01에서 15분 전 배낭 25개, 24:30까지 40/40묶음이 실제 배치됐으며 묶음당 1개였다. 의료 키트 습득·비소모 사용·메뉴 이어하기의 개별 쿨다운 및 중복 배치 방지, 기존 규칙의 합성 저장 복원을 검증했다. 로그는 Game/Logs/TFCORE38F-{Edit,Play}.xml.

### CORE38G · Map01 조명 아이템 공유 시야

- 조명탄은 지도 지정점 반경 300m를 120초 동안 공유한다. 새 묶음의 슬롯 상한은 3개이며, 기존 저장의 최대 5개 묶음은 수량과 ID를 보존한다. 범위 밖 지정이나 취소는 소비하지 않는다.
- 조명총은 인벤토리에서 즉시 사용하며 대원 위치 중심 반경 200m를 60초 동안 공유한다. 아이템당 3회 사용하며 마지막 사용 후 인벤토리에서 제거한다. 두 아이템 모두 MP 소모와 재사용 대기시간이 없다. 공유 영역은 층과 대원 선택에 관계없으며, 겹친 영역은 각 반경의 합집합이다.
- 한영 도감에 반경과 지속시간을 표시한다. HUD는 조명총의 남은 횟수를 표시한다. 기존 보급 분류·추첨과 저장 형식을 유지한다.
- Windows 숨김 배치 Edit 14/14, Play 1/1 통과. 두 대원 Map01 인벤토리 버튼과 취소, 범위 밖 지정, 저장·이어하기 메뉴, 공유 영역 ID·위치·잔여시간 및 개별 아이템 충전을 확인했다. 경계·층간 합집합·만료와 이전 5개 묶음 저장은 분리 테스트로 검증했다. 로그는 Game/Logs/TFCORE38G-{Edit,Play}.xml. 실제 화면, 마우스 입력, 온라인 동기화는 미검증이다.

### CORE38H · Map01 조명총 지도 지점 지정

- 조명총 사용은 인벤토리에서 슬롯을 선택한 뒤 300m 이내의 유효한 지도 지점을 클릭해 완료한다. 지정 위치에 반경 200m의 공유 시야가 즉시 열리고 60초간 유지된다. 지점 선택 취소, 지면 선택 실패 또는 범위 초과는 충전을 소비하지 않는다.
- 기존 조명탄의 300m 반경·120초, 조명총의 3회 충전, 두 아이템의 층 무관 공유 영역 및 저장 형식을 유지한다.
- Windows 숨김 배치 Edit 14/14, Play 1/1 통과. 격리 프로필의 2인 Map01에서 실제 인벤토리 버튼과 지점 확인 처리로 300m 경계 성공, 301m·지면 없음·잘못된 좌표·취소 시 무소모, 메뉴 저장·이어하기 후 영역 ID·지정 좌표·잔여 충전 복원을 검증했다. 로그는 Game/Logs/TFCORE38H-{Edit,Play}.xml. 실제 화면·마우스 좌표 변환·온라인 동기화는 미검증이다.

### CORE38I · 신규 Map01 특수 소모품 추첨

- 신규 경기의 기존 파밍 회차에 시작 및 3:30마다 특수 보급을 20회 추첨한다. 25% 조명탄은 2개, 15% 조명총은 1개(3회 충전)씩 배치한다. 운영 인벤토리 정의가 없는 두 기존 표 항목(30%, 20%)과 연료 예약분(10%)은 미배치로 기록하고 재추첨하지 않는다.
- 회차와 배치 성공·운영 정의 없음·연료 예약·위치 실패를 저장한다. 이전 저장은 그 경기의 기존 방식으로 이어진다. 고정 보급과 다른 분류의 추첨 규칙을 유지한다.
- Windows 숨김 배치 Edit 28/28, Play 3/3 통과. 시드 123에서 시작 5/20, 3:30 누적 13/40묶음을 실제 배치했다. 누적 조명탄 10묶음(20개), 조명총 3묶음(3개), 운영 정의 없음 24회, 연료 예약 3회, 위치 실패 0회였다. 바닥 습득, 조명총 충전 사용, 저장·이어하기 후 ID·잔여 충전·배치 목록 유지와 회차 중복 방지를 확인했다. 로그는 Game/Logs/TFCORE38I-{Edit,Play}.xml. 전체 115/125 배치와 실제 화면 입력은 미검증이다.

### CORE38J · 신규 Map01 방어구 보급

- 기존 파밍 회차에 30분 미만 장비 10회, 31:30부터 15회를 적용했다. 방어구 40%는 LV1 기본/경량, LV2 강화/특수, LV3 특수 강화복/중장을 승인된 시간별 등급표로 추첨한다. LV3은 정의 ID별 실제 성공 2개가 상한이며, 선택 등급의 후보가 모두 소진되면 하위 방어구를 선택한다.
- 나머지 장비 60%는 승인된 운영 목록이 준비될 때까지 예약으로 집계한다. 충격 방어구는 미완성이라 운영 후보에 포함하지 않는다. 완료 회차, 배치·예약·위치 실패 및 LV3 누적을 저장하며 이전 저장의 파밍 규칙을 유지한다.
- Windows 숨김 배치 Edit 29/29, Play 3/3 통과. 시드 123에서 시작 7/10, 35:00 누적 50/120묶음(LV1 34, LV2 12, LV3 4)을 실제 배치했다. 예약 70회, 위치 실패 0회였다. 바닥 경량 방어구 습득과 기존 방어구 교체, F8 이름·쉴드 수치, 저장·이어하기 후 ID 및 배치 목록 유지와 회차 중복 방지를 검증했다. 로그는 Game/Logs/TFCORE38J-{Edit,Play}.xml. 실제 화면 조작과 모든 분류의 승인된 고정 수량 배치는 미검증이다.

### CORE38K · Map01 고정 파츠 예약 및 일시정지 집계

- 신규 경기에서 고정 파츠는 기존 보급 회차를 사용해 30분 미만 5회, 31:30부터 10회를 예약한다. 시간별 등급표로 뽑은 등급별 예약 수를 저장한다. 운영에 등록된 비전투 후보가 없어 고정 파츠 배치는 0개이며 LV3 성공 상한을 소모하지 않는다.
- 격리 검수에 쓰는 optic.basic, optic.scope, magazine.extended와 카탈로그 전용 후보는 고정 운영 후보에서 제외한다. 기존 파츠 보급·인벤토리·저장 복원을 보존하고, 일시정지 메뉴에는 고정 파츠 배치 수와 예약 수만 한·영으로 표시한다.
- Windows 숨김 배치 Edit 30/30, Play 3/3 통과. 시드 123에서 시작 고정 파츠 0/5, 31:30 누적 0/55를 기록했다. 예약은 LV1 42회, LV2 9회, LV3 4회였고 별도 기존 규칙으로 실제 바닥에 배치된 파츠는 47묶음이었다. 일반 조명 도구 습득, 일시정지 표시, 저장·이어하기 후 인벤토리 ID와 바닥 보급 목록 유지, 경계 중복 방지를 확인했다. 로그는 Game/Logs/TFCORE38K-{Edit,Play}.xml. 실제 화면 및 수동 입력은 미검증이다.

### CORE38L · Map01 6개 보급 분류 집계

- 일시정지 메뉴의 보급 상세에서 기본·특수·장비·파츠·기타 장비·설치물을 확인할 수 있다. 마지막 처리 회차의 승인 예정 115/125회와 누적 시도·배치 묶음·아이템 수·제외·위치 실패를 각각 표시한다. 묶음 안의 여러 아이템은 개별 수량으로 집계하며 아이템에 내장된 충전과 내용물은 별도 아이템으로 세지 않는다.
- 고정 보급과 기존 추가 보급은 6개 정규 분류에서 제외해 따로 표시한다. 수량은 실제 배치 시 기록하므로 이후 습득이나 아이템 교체로 줄어들지 않는다. 이전 저장의 상세 기록이 없는 회차와 고정 보급 수치는 알 수 없음으로 표시하며, 이어하기 이후 새로운 배치부터 집계한다.

| 검증 회차 | 예정·시도 | 실제 묶음 | 아이템 | 제외 | 위치 실패 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 0:00 | 115 | 91 | 151 | 24 | 0 |
| 3:30 | 115 | 94 | 155 | 21 | 0 |
| 31:30 | 125 | 95 | 162 | 30 | 0 |
| 31:30 누적 | 1,160 | 920 | 1,486 | 240 | 0 |

- 격리 Map01 시드 123의 31:30 누적에서 고정 보급은 16묶음·39개, 기존 추가 보급은 47묶음·47개였다. 기존 추가 보급의 제외는 28회, 위치 실패는 0회였다. 31:30 회차 순서(기본/특수/장비/파츠/기타 장비/설치물)의 실제 묶음은 각각 70/11/4/0/5/5였다.
- Windows 숨김 배치 Edit 31/31, Play 5/5 통과. 개별 합계와 실제 바닥 배치 비교, 정상 습득 후 누적 유지, 일시정지 메뉴의 열기·닫기, 저장·이어하기 후 스냅샷 일치 및 회차 중복 방지를 확인했다. 이전 기록 미상과 위치 실패는 합성 검증으로도 확인했다. 로그는 Game/Logs/TFCORE38L-{Edit,Play}.xml. 실제 화면 및 수동 입력은 미검증이다.

### QA39A · CORE38 보급·조명 Windows 내부 검수 후보

- Windows x64 실행 파일은 Game/Builds/TFQA39A/TaskForce.exe다. 게임 기준 4d1fd9c8ffbdac48a00acc496c4671e1244b7820, 실제 패키지 소스 63e14572afb6a116e7114e9b69c82ede6d283fcb. 제품 이름 Task Force Game QA 39A로 일반판과 QA37A의 저장·설정과 분리한다. 한국어 README와 일반·성능 기록·기록 검토 CMD를 제공한다.
- Windows 숨김 BelowNormal 빌드 성공. 패키지 실행 스모크 4/4 통과: 일반 이동(35/35 경로, 5/5 교량), 일반 물자 습득·보관·공유 조명·보급 상세·격리 저장, 별도 프로세스 Continue 및 같은 상태·집계 복원, 선택 성능 기록과 배포 검토 스크립트. 시드 123의 3:30 경계에서 정규 보급 230회 시도, 실제 185묶음·306개, 제외 45회, 위치 실패 0회를 저장과 복원에서 확인했다. 로그는 Game/Logs/TFQA39A-{Build,Move,Save,Continue,OptIn}.log다.
- 175개 파일의 SHA-256을 생성하고 재대조했다. 목록은 패키지 SHA256SUMS.txt에 있다. 실제 게임 DLL SHA-256은 0BE6180AD31B3BECEEFBFF4BA030E9CF205D99264B7E5535B4716670A72FE46A다.
- 미완 장비·파츠 고정 후보와 미배치 예약은 고정 슬롯의 실제 생성 수에 포함되지 않는다. 그래픽 브랜치 자산을 통합하기 전의 내부 후보다. 실제 화면·수동 입력·정상 50분 플레이/탈출을 확인하지 않았으며, 숨김 기록에서 화면 FPS와 GPU 수치는 N/A다.

### CORE40A · Map01 민간 건물 접근 검증

- Map01 도심·병원 그룹은 현재 3개의 외형용 매싱으로 구성되어 있으며 등록된 통로 문은 0곳이다. 신규 문이나 내부 경로를 배치하려면 별도 제작된 통로와 내부 보행 데이터를 먼저 확인해야 한다.
- 기존 Map01 Building 편집 창에서 제작 상태 접근 검사를 실행할 수 있다. 지역 ID, 활성·고유 ID 문 수, 기존 보급 지점의 층과 배치 시 사용하는 접근 판정을 보여준다. 배치 초안의 이동·회전은 제작 상태와 분리하며 검사에서 지도·지형·NavMesh·고정 보급을 수정하지 않는다.
- Windows 숨김 배치 Edit 7/7, Play 3/3 통과. 실제 Map01의 도심·병원 1층 치료제 (630, 0, 15)와 야전의료소 (638, 0, 15) 지점을 이동 가능한 것으로 확인했다. 두 지점 사이 외부 이동 명령을 저장·이어하기 후 같은 대원이 추가 명령 없이 완료했다. 임시 문에서는 닫힌 경로의 이동 거부, 재개방과 이동 중 이어하기를 해당 입력 처리 경로로 검증했다. 숨김 모드에서 가상 우클릭 장치 이벤트가 도착하지 않아 테스트는 같은 포인터 이동 처리 메서드를 호출한다. 실제 문 배치, 수동 화면·입력과 새 Windows 빌드는 미검증이다. 로그는 Game/Logs/TFCORE40A-{Edit,Play}.xml.

### CORE40B · 잘못된 이동 입력의 기존 경로 보존

- 지면 선택이나 경로 검증이 실패하면 기존 HUD 상태줄에 실패 사유를 즉시 표시한다. 잘못된 클릭이나 막힌 경로 때문에 진행 중인 이동과 예약이 취소되던 순서를 수정했다. 실제 이동 경로가 대원에게 적용될 때 그 대원의 이전 명령을 교체한다. 적용한 대원이 0명이면 경로 없음으로 안내한다.
- 기존 Esc 이동 예약 취소와 새 유효 지점 재지정을 사용한다. 운영 Map01 지형과 문 등록, 전역 NavMesh 허용치, 속도 값은 그대로 사용한다.
- Windows 숨김 배치 Edit 17/17, Play 4/4 통과. 실제 Map01에서 두 대원의 포인터 이동과 Shift 예약 후 범위 밖 클릭, 기존 목적지·예약 유지, Esc 취소와 새 목적지, 저장·이어하기 복원을 확인했다. 임시 문 폐쇄 시 HUD 경로 없음과 이동·예약 보존, 재개방 후 이동, Map01Floors 별관의 네 대원 2층 예약 이동도 확인했다. 로그는 Game/Logs/TFCORE40B-{Edit,Play}.xml. 실제 화면에서의 물리 마우스 입력과 수동 반응 속도는 미검증이다.

### CORE40C · 일반 물자 우클릭 습득 확인

- 일반 우클릭은 물자 묶음이 남아 있고 인벤토리에 묶음 전체가 들어갈 때만 습득 명령을 시작한다. 가득 찼거나 이미 사라진 물자는 기존 HUD에서 즉시 알리고 진행 중 이동과 예약을 보존한다. 용량 확인에 기존 슬롯·중첩 규칙을 재사용한다.
- Shift 우클릭은 예약 안내를 표시하고 실행 차례에 용량을 확인한다. 실제 습득은 기존대로 대상 ID·변경 이력, 층·거리, 보유 상태와 용량을 다시 확인한다. 물자 묶음 전체가 들어갈 때 한 번에 옮긴다.
- Windows 숨김 배치 Edit 8/8, Play 4/4 통과. 실제 Map01에서 인벤토리가 찬 상태의 우클릭과 사라진 물자에 대한 요청이 진행 경로·예약을 보존했다. Shift 예약과 슬롯을 비운 다음의 재시도, 메뉴 저장·이어하기로 원래 치료제 ID 2개를 한 번씩 얻는 것을 확인했다. 보관함, 고정 보급 및 이동 거부 회귀도 통과했다. 로그는 Game/Logs/TFCORE40C-{Edit,Play}.xml. 실제 화면과 수동 입력은 미검증이다.

### CORE40D · 수동 응급치료 예약 우선

- 의무장교의 수동 응급치료가 대원에게 예약되어 있으면 대상 대원의 자동 자가처치가 먼저 자원을 소모하지 않도록 했다. 예약이 해제되면 기존 자동 자가처치 조건을 다시 적용한다.
- 기존 중상·부상·HP 비율 순서, 독립 감염 치료, 1m 접촉과 수동 접근, 회복·자원 수치 및 저장 형식을 유지한다.
- Windows 숨김 배치 Edit 2/2, Play 5/5 통과. Map01 메뉴로 편성한 대원 3명에서 수동 이동·응급치료 예약과 자동 자가처치 설정을 저장·이어하기로 복원했다. 예약 중 자가처치 자원 차감이 없었고, 수동 정지로 예약을 취소하자 자가처치가 재개됐다. 감염 플래그는 유지됐다. 8인 중상 우선·부상 선택, 독립 감염 치료, 수동 접근 우선과 1m 접촉·자원 한도 회귀도 통과했다. 로그는 Game/Logs/TFCORE40D-{Edit,Play}.xml. 실제 화면·입력과 새 빌드는 미검증이다.

### CORE40E · 응급치료·부활 시각 연출 이벤트

- 대원 컴포넌트의 CurrentSupportAction과 SupportActionChanged로 일반 응급치료(Q) 및 부활(R)의 접근, 시전, 중단, 실제 발동 완료를 제공한다. 기록에는 동작 ID, 기술 ID, 시전자와 대상 ID, 시전 시간과 남은 시간이 포함된다. 성공 효과는 Completed에만 연결하고, 시전 중간 상태는 CurrentSupportAction에서 읽는다.
- 대상과 조건을 다시 확인하고 기존 게임 효과가 적용된 경우에만 완료 이벤트를 한 번 보낸다. 진행 중인 동작은 저장에 선택 필드로 기록한다. 이어하기는 상태와 남은 시간을 복원하며 이전 시작이나 완료 이벤트를 다시 내보내지 않는다. 그래픽 자산과 실제 연출 시간은 별도 작업이다.
- Windows 숨김 배치 Edit 2/2, Play 4/4 통과. 수동 응급치료 접근 중 취소는 중단 이벤트만 발행했다. 접근 중 저장·이어하기에서 기존 동작 ID를 되살리고 이동 후 실제 응급치료 완료를 한 번 발행했다. 완료 후 저장·이어하기는 이벤트를 재발행하지 않았다. 부활은 4초 시전의 남은 시간을 복원하고 시작 이벤트를 반복하지 않았으며, 남은 시간이 지난 뒤 완료를 한 번 발행했다. 수동 예약 우선과 감염 플래그 분리 회귀도 검증했다. 로그는 Game/Logs/TFCORE40E-{Edit,Play}.xml. 실제 애니메이션·화면·물리 입력과 새 빌드는 미검증이다.

### CORE40F — 지원 행동 HUD 피드백

- 기존 HUD 상태줄에 응급처치와 소생의 접근, 남은 시전 시간, 중단, 완료를 한영으로 표시한다. 여러 대원을 선택하면 진행 중인 행동 한 건을 대원 번호와 함께 표시한다.
- 중단·완료는 기존 자막 표시 시간만큼 잠시 보인다. 해당 대원을 선택에서 빼면 결과 표시가 즉시 지워진다. 저장·이어하기는 진행 중인 행동의 현재 상태를 읽고 완료 이력을 다시 표시하지 않는다.
- Windows 숨김 배치 Edit 3/3, Play 4/4 통과. Map01의 지원 입력 처리와 일시정지 저장·이어하기 메뉴로 단일·다중 선택, 한영 표시, 중단, 타이머 갱신, 완료 표시 해제 및 재표시 방지를 확인했다. 로그는 Game/Logs/TFCORE40F-{Edit,Play}.xml. 수동 입력과 화면 렌더는 미검증.

### CORE40G — 환경 지원 설치·회수 HUD 피드백

- 모닥불, 휴식처, 야전 의무소, 물자 보관함은 기존 HUD 상태줄에서 설치와 회수의 남은 시간을 표시한다. 진행 표시는 기존 작업 종료 시간을 읽으므로 이어하기에서도 같은 타이머를 사용한다. 모닥불은 기존처럼 회수할 수 없다.
- 배치와 아이템 소비, 또는 회수와 인벤토리 보관이 모두 성공한 경우에만 완료를 잠시 표시한다. 취소나 완료 시점의 유효성 검사 실패는 중단으로 표시한다. 설치 거리, 회수 내구도 기준과 저장 형식은 기존 규칙을 따른다.
- 기존 EnvironmentKitTests의 파밍 후보 기대값과 모닥불 내구도 체크포인트 기대값 2건은 변경 전 e05ea21에서도 같은 실패를 재현했다. 기준 로그는 Game/Logs/TFCORE40G-Baseline.xml.
- 숨김 Windows 배치 Edit 3/3, Play 4/4 통과. Map01 설치 지점 확인, 취소·회수 버튼, 두 차례의 저장·이어하기로 남은 시간, 내용물이 들어간 경우 회수 중단, 동일 아이템 ID·수량 및 결과 표시 해제를 검증했다. 로그는 Game/Logs/TFCORE40G-Verified-{Edit,Play}.xml. 실제 화면 렌더와 수동 입력은 미검증.

### CORE40H — 환경 지원 회귀 2건 확인

- CORE38B에서 레거시 기타 장비 선택이 등급별 전용 경로로 이동했다. 이전 테스트는 비어 있는 구 후보 목록을 읽고 있었다. 현재 레거시 후보 5종과 신규 경기용 승인 후보 4종을 각각 검사하고, 모닥불은 승인 설치물 표에만 포함되며 야간투시경은 두 신규 표에서 제외되는지 확인한다.
- CORE34D의 모닥불 내구도 저장 추가 이후, 체크포인트가 기본 최대 HP 1처럼 정상 생성에서 나올 수 없는 값도 받았다. 승인 기본 HP 150과 공병 훈련 적용 뒤 기본 HP 180만 허용하고, 별도 지휘 효과로 높아진 현재 최대 HP 및 기존 세 필드가 0인 호환 형식은 계속 지원한다.
- 변경 전 재현된 두 Edit 실패를 포함해 숨김 Windows 배치 Edit 5/5, Play 4/4 통과. Map01에서 설치·회수·취소 HUD와 실제 저장·이어하기를 재검증했다. 로그는 Game/Logs/TFCORE40H-{Edit,Play}.xml. 수동 입력과 실제 화면 렌더는 미검증.

### CORE40I — QA 기록의 현재 바닥 물자와 파밍 경계

- 성능 기록을 켠 경우에만 기존 바닥 물자 목록을 초당 약 1회와 파밍 라운드 직전·직후에 읽는다. CSV의 live_pickups는 내용물이 남은 묶음 수, live_pickup_units는 그 안의 아이템 개수다. 기존 NPC 합계도 같은 경계 행에 기록한다.
- farm_round_before와 farm_round_after는 예정 시각, 라운드 구분, 여섯 승인 그룹의 누적 시도·성공 묶음·아이템 수를 기록한다. 첫 125회 라운드 태그는 approved_125_first이며 기본 Map01에서는 scheduled_seconds=1890이다. 실제 경기 시계 열과 라운드 예정 초는 별도로 기록한다. 기록을 시작하기 전에 이미 지나간 경계는 재구성하지 않는다.
- 화면 마커는 기존 그리기에서 실제로 표시된 비어 있지 않은 물자 마커만 센다. 같은 프레임이나 직전 프레임의 값과 그 나이를 남기고, 숨김 배치 또는 최근 그리기가 없으면 -1(미측정)이다. CSV의 기존 열 순서와 JSON 스키마를 유지하고 새 필드만 추가한다.
- 숨김 Windows 배치 Edit 12/12, Play 2/2 통과. 시드 123의 가속 Map01에서 31:30 직전/직후 바닥 묶음·아이템 수는 880/1,402 → 983/1,572다. 승인 추첨 125회 중 실제 승인 배치는 95묶음/162개였으며, 별도 기존 배치 8묶음/8개도 바닥 합계에 포함됐다. 조명 도구 1개 획득 후 저장·이어하기에서 982묶음/1,571개와 경계 재실행 방지를 확인했다. 활성 NPC는 0, 마커는 미측정(-1). 로그는 Game/Logs/TFCORE40I-Verified-{Edit,Play}.xml. 실제 화면이나 새 실행 파일은 미검증.

### CORE40J — 바닥 물자 마커 좌표 재사용

- 직교 카메라와 뷰포트, 바닥 묶음 목록이 같을 때 화면 안으로 투영된 좌표만 재사용한다. 카메라 이동·회전·줌, 뷰포트 변경, 물자 추가 또는 새 경기에서는 다시 계산한다. 원근·스테레오 카메라는 매번 투영한다.
- 마커 그리기는 기존 파밍 물자, 시야·층·레이더 판정과 빈 보급 표시를 그대로 사용한다. 화면 좌표를 재사용하는 동안에도 수거·시야 변화는 바로 반영하고, 실제 우클릭 판정은 Unity 좌표를 계속 사용한다.
- 숨김 Windows 배치 Edit 5/5, Play 4/4 통과. 983묶음 투영 검수에서 기본 590개, 카메라 이동 후 359개, 뷰포트 변경 후 391개가 Unity 좌표 기준과 일치했다. 초기 계산 후 정지 카메라 24회에서 기존 경로의 23,592회 재투영이 0회였고, 캐시 확인의 현재 스레드 할당도 0바이트였다. Map01 우클릭, 시야·층·레이더, 획득 후 저장·이어하기 및 기존 QA 기록을 재검증했다. 로그는 Game/Logs/TFCORE40J-{Edit,Play}.xml. 화면 렌더, 전체 CPU 시간, FPS·GPU는 미측정.

### CORE40K — 지원 물품 외형 연결용 읽기 데이터

- 외형 연결 키는 기존 게임 정의 ID인 gear.medical, supply-storage, rest-site, placed-light, campfire, field-infirmary이다. 별도 저장 ID를 만들지 않는다. 온라인 조회나 에셋 검색 없이 현재 게임 상태에서만 읽는다.
- Encounter.ReadWorldSupportProps는 설치물과 공유 시야에서 직접 확인한 바닥 물자를 제공한다. 레이더에서만 보이는 물자는 기존 공통 마커를 사용한다. 월드 개체 ID, 대표 아이템 인스턴스 ID, 위치·층·회전과 현재 상태를 구분한다. Encounter.TryReadCarriedSupportProp는 대원 슬롯의 첫 아이템을 제공하며, 인벤토리 상태에는 월드 개체 ID가 없다.
- 등은 켜짐·꺼짐, 모닥불은 게임 기상에 따른 상태와 만료, 보관함은 비어 있음·내용물 있음으로 표시한다. 만료·회수로 월드에서 제거되면 다음 조회에 포함되지 않는다. 기존 바닥 마커, 인벤토리 이름, 설치 상자 외형을 기본 표시로 사용한다. 아트 파일 연결 및 임포트는 별도 작업이다.
- Windows 숨김 배치 Edit 5/5, Play 5/5 통과. 의료 키트의 바닥→슬롯→이어하기, 휴식처·의무소·등·모닥불과 보관함의 배치·상태·이어하기·회수, 레이더에만 보이는 물자의 공통 마커를 검증했다. 설치물은 기존 렌더러가 활성 상태임을 확인했다. 로그는 Game/Logs/TFCORE40K-Final-{Edit,Play}.xml. 실제 화면과 아트 연결은 미검증.

### QA41A — CORE40A–K Windows 내부 검수판

- 게임 기준 8e2f8f017a9040b78161ae77ebac92dfeebd195c, 빌드 소스 67c448e1ec4e74e62dcbd1d06d78ee15f8551c49. Game/Builds/TFQA41A/TaskForce.exe와 한글 일반·기록·검토 CMD를 별도 패키지로 생성했다. QA41A 제품명으로 로컬 저장 구역을 분리했다.
- 숨김 Windows x64 플레이어 Move, Save, Continue, OptIn 4/4 통과. 검토 스크립트에서 현재 QA41A와 이전 QA39A 기록 2/2를 읽었다. 추가 Unity Edit 5/5, Play 3/3 통과. 실제 입력 처리 경로의 이동·잘못된 명령·예약, 일반 픽업, 설치 취소, 지원 행동 HUD 중단 및 이동 중 지원 예약 복원, 보관함 렌더러 기본 표시를 확인했다.
- 시드 123 가속 기록의 31:30 경계에서 바닥 880묶음/1,402개가 983묶음/1,572개로 변했다. 그 시점까지 누적 승인 추첨 1,160회 중 실제 920묶음/1,486개가 배치됐다. 별도 이전 방식 배치는 누적 승인 수치와 구별한다. 화면 마커·FPS·GPU는 숨김 기록에서 미측정이다.
- PE AMD64와 175개 파일의 SHA-256을 확인했다. TaskForce.exe는 87D5C08B532F525632680BDF1306A28104094E106528EB793B9E5519167B28FF, TaskForce.Rts.dll은 7CB3D1025DAF0673A4C6EFE7C3489231D619BA3329BB3685049C691C9C9717A2이다. 기존 QA 패키지, 사용자 저장 및 그래픽 작업 공간은 보존했다. 수동 화면·입력, 실제 50분 생존·탈출 성공, 아트 임포트는 미검증이다.

### CORE41B — QA37A·QA39A 저장 호환 확인

- 이전 실행 파일에서 각각 새 격리 저장을 생성했다. QA39A → QA41A는 저장 원본을 그대로 유지하며 이어하기에 성공했다. 보관함과 보관 아이템 ID, 3:30의 승인 누적 230회 중 185묶음/306개, 다음 라운드 시점을 유지했다.
- QA37A의 장부 필드가 없는 저장은 Unity가 모든 값이 기본값인 장부 객체로 읽어 QA41A의 검증에서 거부했다. 이 기본 객체만 누락으로 처리한다. 기록된 값은 기존 검증을 유지하며, 과거 라운드와 고정 보급을 현재 바닥 물자에서 역산하지 않는다. QA 기록의 파밍 경계에는 전체·부분·미기록 구분과 기록 시작 라운드를 추가했다.
- 수정 소스의 Map01 이어하기 메뉴에서 실제 QA37A 격리 저장 복사본을 확인했다. 바닥 113묶음의 ID, 보관함과 보관 아이템 ID를 유지했고 지나간 라운드는 다시 실행되지 않았다. 누락한 이전 한 라운드는 미기록으로 남았고 원본과 복사본 저장 바이트도 유지됐다.
- 숨김 Unity Edit 2/2, Play 6/6 통과. Play에는 실제 QA37A 임시 검증, 구형 지원 요청, 예약 픽업, 보관, 장부 회귀가 포함된다. 로그는 Game/Logs/TFCORE41B-Verified-{Edit,Play}.xml과 Game/Logs/TFCORE41B-39A-continue.log. 기존 QA37A·QA39A·QA41A 실행 파일은 보존했으며, QA37A 호환 수정은 현재 소스에만 있다.

### QA41C — QA37A 저장 호환 수정 Windows 패키지

- 게임 기준 049cd0d63479fb9eac88f8d7df8be83cc4507a98, 빌드 소스 0cec8506bac3dc1455c9112eef9d248a6f1b75e7. Game/Builds/TFQA41C에 Windows x64 실행 파일과 한글 일반·기록·검토 CMD를 만들었다. QA41C 제품명은 기존 저장 구역과 분리된다.
- 새로 생성한 격리 저장으로 실제 Windows 이어하기 2/2 통과. QA37A의 바닥 물자 113묶음, 보관함·아이템 ID를 보존했고 과거 장부를 미기록으로 남겼다. QA39A의 바닥 물자 209묶음과 당시 누적 230회 중 185묶음/306개 장부를 보존했다. 양쪽 모두 지나간 라운드를 재실행하지 않았고, 원본 저장 해시는 전후 동일했다.
- 숨김 Windows x64의 이동·신규 저장·이어하기·선택 기록 4/4, 신구 기록 검토 2/2 통과. 일반 경기에는 기록이 기본 꺼짐이고, 선택 기록의 31분 30초 경계와 장부 범위 필드도 확인했다. 기존 QA37A·QA39A·QA41A, 사용자 저장 및 그래픽 작업 공간은 보존했다.
- 175개 파일의 SHA-256을 다시 검사했다. TaskForce.Rts.dll은 34F3F394AFD128FD1B68B8E982C72DAA4C5920EA0F073CF9DD574A2C7DBEB3CC, SHA256SUMS.txt는 44D3D2E611CCA67B3ECCCC05878E93DE529340820DBA438FD05D151DA10B3DE5이다. 로그는 Game/Logs/TFQA41C-*.log. 수동 입력·실제 화면 FPS/GPU·50분 생존/탈출·아트 통합은 미검증이다.

### CORE42A — 우클릭으로 선택 임무 접근 및 완료

- Map01의 알파팀 연락 지점과 연구자료 표식을 우클릭하면 활성 대원 한 명이 기존 접촉 경로를 따라 이동하고, 도착 시 기존 상호작용을 실행한다. Shift 예약과 수동 취소를 지원한다. 기존 목표 카드와 상태 표시줄에 접근·완료·취소 또는 경로 실패를 표시한다.
- 접근 중 저장·이어하기는 목표 ID와 좌표를 기록한다. 목표가 이미 완료됐거나 유효하지 않으면 예약을 실행하지 않는다. 같은 목표를 두 번 예약해도 완료는 한 번만 기록한다. 기존 목표 등장 시간, 보상 및 정산 규칙을 유지한다.
- Windows 숨김 Unity 배치에서 Edit 4/4, Play 4/4 통과. Map01 메뉴에서 출격해 연구자료 우클릭 입력 처리, 취소, 중복 예약, 접근 중 저장·이어하기 및 추가 클릭 없는 완료를 확인했다. 두 목표의 기존 직접 상호작용과 저장, 임무 안내, 일반 줍기 회귀도 통과했다. 로그는 Game/Logs/TFCORE42A-Verified-{Edit,Play}.xml에 있다. 실물 마우스·화면 렌더와 실제 50분 완주는 미검증이다. 제3 임무와 추가 구출 대원은 별도 기획이 필요하다.

### CORE42B — 구조선 탑승 가능 여부와 접근 인원 표시

- 구조선 공개 후 도착 전까지 표식을 우클릭하면 도착 후 탑승 가능하다는 안내를 표시하고 기존 이동 명령을 유지한다. 도착 후 탑승 가능한 대원을 선택하지 않았거나 명령 즉시 경로가 거부되면 상태 표시줄에 이유를 표시한다.
- 탑승을 위해 이동하는 동안 기존 구조선 HUD에 탑승 인원과 접근 인원을 함께 표시한다. 탑승 예약을 취소하면 접근 인원이 사라지고, 저장·이어하기로 탑승 이동을 복원하면 현재 명령에서 다시 계산한다. 구조선 공개 45분, 도착 50분, 탑승 마감 55분 및 정산 규칙은 그대로다.
- Windows 숨김 Unity 배치 Edit 5/5, Play 4/4 통과. Map01의 구조선 시계만 전진시켜 도착 전 이동 유지, 취소, 접근 중 저장·이어하기, 첫 탑승 후 저장·이어하기, 전원 및 일부 탈출 결과와 중복 방지를 확인했다. 선택 임무 접근과 구조선 공개 전 저장 회귀도 통과했다. 로그는 Game/Logs/TFCORE42B-Verified-{Edit,Play}.xml이다. 실제 50분 생존, 수동 마우스 및 화면 렌더는 미검증이다.

### CORE42C — 경기 결과 및 계정 기록 통계 요약

- Map01 결과와 계정의 경기 기록에서 통계를 열면 먼저 경기 시간, 탈출 결과, 전체 및 LV3·LV4별 누적 피해, HP 회복을 표시한다. 대원 화면에는 해당 대원의 생존 시간과 탈출 상태를 표시한다. 상세 버튼에서 기존 직접·설치물 구분, MP·상태 회복, 사용 기록을 확인할 수 있다.
- 요약은 이미 저장된 경기별 공격대·대원 수치와 경기 결과를 읽는다. 동명이인은 기존 대원 ID로 분리한다. 상세 통계가 없는 구버전 경기에는 기존 결과와 기록된 경기 시간만 표시하고 통계는 미기록으로 표시한다. 저장 형식, XP 및 보상은 그대로다.
- Windows 숨김 Unity 배치 Edit 5/5, Play 4/4 통과. 합성 수치 전체 185/14/1, LV3 120/10/0, LV4 60/4/1(HP/쉴드/처치)을 Map01 저장·이어하기, 실제 결과 메뉴, 계정 기록 재열람에서 비교했다. 동명 대원, 구버전 미기록, 전원·일부 구조선 탈출 회귀도 확인했다. 로그는 Game/Logs/TFCORE42C-Final-{Edit,Play}.xml이다. 수동 입력, 화면 렌더링, 실시간 50분 완주는 미검증이다.

### CORE42D — 편성 메뉴의 샌드박스 시간 미리보기

- 편성 화면에서 별도 샌드박스 메뉴를 열어 Map01 구조선 시간표를 확인한다. 실제 맵 설정으로 시간 범위를 정하고, 슬라이더 또는 공개 45분·도착 50분·마감 55분 버튼으로 해당 단계와 남은 시간을 미리 본다. 초기화, 뒤로, Esc를 지원한다.
- 시간 미리보기는 임시 상태만 사용한다. 실제 경기, 월드 배치, XP, 정산 및 저장에는 연결되지 않는다. 장비·물자·기상 조정과 실제 월드 샌드박스는 후속 범위다.
- Windows 숨김 Unity 배치 Edit 5/5, Play 3/3 통과. 편성 메뉴 진입, 경계 직전·정각, 시간 초기화, Esc와 뒤로, 이전 일반 경기 이어하기를 확인했다. 격리 계정 직렬화 결과와 기존 저장 파일의 바이트가 같았다. 결과 통계와 구조선 공개 전 저장 회귀도 통과했다. 로그는 Game/Logs/TFCORE42D-{Edit,Play}.xml이다. 실제 화면 렌더링과 수동 슬라이더 입력은 미검증이다.

### CORE42E — 샌드박스 Map01 둘러보기

- 편성 → 샌드박스 모드 → Map01 둘러보기에서 임시 대원 한 명으로 기존 Map01 지형과 NavMesh를 사용한다. 기존 우클릭 또는 설정된 이동 키 및 카메라 이동·회전·확대를 지원한다. 종료 버튼과 Esc로 샌드박스 메뉴와 이전 카메라 위치로 돌아간다.
- 미리보기에는 별도 ID를 가진 이동용 대원만 만들며 생존 경기, 웨이브, 몬스터, 인벤토리, XP와 정산은 시작하지 않는다. 임시 대원은 종료할 때 제거한다. 물자 설치, 아이템 사용 및 실제 월드 날씨 설정은 후속 범위다.
- Windows 숨김 Unity 배치 Edit 5/5, Play 3/3 통과. 실제 메뉴에서 임시 대원의 화면 좌표 우클릭 처리와 약 8m 이동, 종료 후 원래 편성·카메라 복원, 격리 일반 저장 이어하기를 확인했다. 격리 계정 직렬화와 일반 저장 파일 바이트도 동일했다. 로그는 Game/Logs/TFCORE42E-{Edit,Play}.xml이다. 실제 화면 렌더링 및 수동 입력은 미검증이다.

### CORE42F — 샌드박스 회복 물자 배치와 줍기

- Map01 둘러보기에서 기존 치료제·감염치료제·에너지 회복제·스태미나 회복제 중 하나를 선택해 대원이 서 있는 검증된 지면에 한 개를 놓는다. 표식 우클릭이나 줍기 버튼은 기존 물자 거리와 인벤토리 검사를 사용한다. 남은 바닥 물자는 배치 취소로 제거할 수 있다.
- 기존 일반 슬롯 5개와 각 아이템의 중첩 상한을 사용하는 임시 인벤토리를 표시한다. 종료하면 인벤토리와 남은 물자가 사라진다. 회복 효과 사용과 설치물 작동은 일반 대원 상태 및 경기 시스템과 분리하는 별도 작업이 필요하다.
- Windows 숨김 Unity 배치 Edit 5/5, Play 3/3 통과. 실제 Map01 샌드박스 메뉴에서 물자 배치, 거리 초과 차단, 배치 취소, 표식 우클릭 줍기, 중복 방지 및 상한 이후 다음 슬롯 사용을 확인했다. 잔여 물자를 두고 종료한 뒤 격리 일반 경기 이어하기에 성공했고, 계정 직렬화와 저장 파일 바이트를 대조했다. 로그는 Game/Logs/TFCORE42F-Verified-{Edit,Play}.xml이다. 실제 렌더, 수동 입력 및 FPS는 미검증이다.

### CORE42G — 샌드박스 회복 아이템 사용 검수

- Map01 둘러보기에서 검수용 상태를 설정한 뒤 임시 인벤토리의 치료제·감염치료제·에너지 회복제·스태미나 회복제를 슬롯으로 사용한다. 일반 인벤토리와 같은 사용 시작·완료 시간 처리 및 취소를 사용한다. 적용 전이나 취소 시에는 수량이 줄지 않으며, 수치에 변화가 있을 때만 한 개를 소비한다.
- 검수용 HP·MP·스태미나와 상태 플래그는 기존 상한과 아이템 정의를 사용하는 임시 수치다. 전투 대원, 실제 이동 스태미나, 일반 경기와 계정 데이터를 건드리지 않는다. 종료하면 임시 상태와 사용 대기열을 폐기한다.
- Windows 숨김 Unity 배치 Edit 7/7, Play 3/3 통과. 실제 샌드박스 메뉴에서 네 아이템의 효과와 한 개씩 소비, 사용 전 수량 보존, 수동 취소, HP 상한, 변화가 없는 사용 거부를 확인했다. 종료 후 기존 일반 경기로 이어갔으며 격리 계정 직렬화와 저장 파일 바이트는 동일했다. 로그는 Game/Logs/TFCORE42G-{Edit,Play}.xml이다. 실제 렌더링·수동 입력·FPS는 미검증이다.

### CORE42H — 샌드박스 물자 보관함

- Map01 둘러보기에서 검수용 물자 보관함을 받아 지면을 클릭해 설치한다. 기존 정의 ID와 설치 시간, HP 및 배치 검사(같은 층, 1m)를 사용한다. 배치 승인 전 취소하거나 이동하면 아이템을 사용하지 않는다.
- 설치 완료 후 일반 보관함 인벤토리로 물자를 하나씩 보관하거나 꺼낼 수 있다. 회수는 기존 같은 층·거리·빈 보관함·HP 조건을 충족할 때 시작하고, 타이머 완료 시 원래 아이템과 HP를 임시 인벤토리에 돌려준다. 종료하면 보관함과 위치 예약을 해제한다. 다른 설치물과 일반 경기 저장·정산에는 연결하지 않는다.
- Windows 숨김 Unity 배치 Edit 9/9 및 Play 유효 시나리오 3/3 통과. 샌드박스 입장, 보관함 지급·설치·취소, 입출고, 내용물이 있는 경우 회수 차단, 회수 취소, 동일 아이템 및 HP 복원, 종료 후 지면 예약 해제를 확인했다. 일반 보관함과 저장 안내 회귀도 통과했다. 격리 계정과 일반 저장 파일 바이트는 동일했다. 로그는 Game/Logs/TFCORE42H-Final-{Edit,Play}.xml의 일반 회귀 및 Game/Logs/TFCORE42H-Storage-Play.xml의 최종 샌드박스 검사다. 수동 입력 및 실제 렌더링은 미검증이다.

### QA43A — CORE42A–H Windows 통합 검수 패키지

- 게임플레이 `0264bf869ac4301077a2a157b753748c70ea7f1b`, 빌드 소스 `df7f20f2b74e943d3fa78dac11e020822006ce6d`. 별도 제품명 Task Force Game QA 43A와 Game/Builds/TFQA43A/TaskForce.exe, 한국어 README 및 일반·성능 기록·기록 검토 CMD를 제공한다.
- 숨김 Windows x64 플레이어에서 통합, 이동, 저장, 이어하기, 성능 기록 5/5 통과. 통합은 샌드박스 45/50/55분 미리보기, 이동, 회복 아이템 완료·취소, 보관함 설치·취소·입출고·회수, 연구자료 우클릭 접근, 가속 구조선 탑승과 결과 요약을 확인했다. 일반 이동은 8인, 지도 경로 35/35와 교량 5/5를 확인했다. 자동 검수는 격리 프로필과 저장을 사용했다.
- 성능 기록을 선택한 테스트의 31:30 경계 이후 바닥 물자 983묶음/1,572개를 관측했다. 115/125는 예정 추첨 횟수이며 미지원 항목은 실제 배치에서 빠진다. QA43A와 QA41C 요약 검토 2/2 통과. Null Graphics에서 FPS·GPU·화면 표시 개수는 미측정이다.
- PE x64와 175개 패키지 파일의 SHA-256을 검증했다. 관리 DLL은 `7F4DCE137171FE867F96C2815B31C43837D36AEB31DA60E81319C4B93E428287`, 목록은 `11CC510770F65963C03A138C9268C1F4F49C8DAB726238E1B2C11FCF4A880D13`. QA41C 주요 파일 해시는 이전 기록과 일치했다. 실제 수동 UI·50분 완주·게임 FPS/GPU·생산 아트 통합은 미검증이다. 로그는 Game/Logs/TFQA43A-*.log에 있다.

### CORE43B — 동일한 샌드박스 시작 상태로 초기화

- Map01 둘러보기의 **샌드박스 초기화**는 입장 시 위치·방향·카메라와 검수용 HP·MP·스태미나·상태 플래그를 복원한다. 기존 회복 아이템 선택 목록과 시간표 미리보기 선택값을 유지한다.
- 미리보기 아바타를 유지하면서 이동과 아이템 사용을 멈추고, 설치·회수 예약 및 임시 보관함·지면 점유·바닥 물자·인벤토리를 정리한다. 현재 시작 인벤토리는 비어 있다. 시작 지점으로 복귀할 수 없으면 진행 중 상태를 유지하고 안내한다.
- 현재는 맵 입장 상태만 초기화 기준으로 사용한다. 샌드박스 이름 저장·복제, 설정 내보내기 또는 기록 재현은 후속 범위다. 기존 QA43A 패키지는 그대로다.
- 반복 초기화, 취소된 타이머의 재실행 방지, 일반 저장 이어하기를 기존 격리 Play 테스트에 추가했다. 게임 실행과 높은 PC 부하가 관측돼 Unity 컴파일·실행은 보류했다. 변경된 C# 5개 파일의 Roslyn 구문 분석과 Git diff 검사는 통과했다.

### TF-CORE-43C · Map01 카메라 기본 확대, 저각도와 가장자리 이동

- QA43A 사용자 피드백을 기준으로 Map01과 Map01Floors의 신규/초기화 기본 줌 170 → 65, 최근접 75 → 12, 키 줌 단위 24 → 12. 최대 줌아웃 275, 초기 각도 60°와 최대 90° 유지. 1.8m 수직 기준 60°에서 기본 화면 투영 높이는 약 2.62배, 최근접은 FHD 40.5px / QHD 54px 계산값. 이전 저장의 기록된 줌·각도를 복원하며 이전 파일에 좌우 회전값이 없으면 맵 기본 35°를 사용한다.
- 휠 및 Home/End로 상하 각도 범위 8–90°, Delete/Page Down으로 좌우 연속 회전. 각각 기존 각도 감도 사용. 저각도에서는 줌에 맞춰 카메라를 지면 가까이 옮기고 지면/장애물 여유를 확인한다. 낮은 각도와 최대 확대 조합은 가까운 시점의 정사영 카메라다. 이미 사용자가 배정한 단축키와 프리셋은 우선 유지하며 충돌한 새 기능은 재지정할 수 있다.
- 화면 가장자리는 짧은 변의 2% (12–28픽셀)로 설정했다. 키보드 이동이 우선하며 대각선은 속도를 정규화한다. 기존 지도 경계, 카메라 이동 감도와 방향을 사용한다. 마우스가 뷰포트 밖이거나 포커스 손실, 정지/모달, 입력 필드, 조작 중인 화면 UI나 선택/배치 제스처에서는 가장자리 입력을 받지 않는다.
- 정적 검증 단계. Unity 테스트와 신규 Windows 빌드는 기존 QA43A 수동 검수 중 보류했다. 저각도 지형/건물 옆 카메라 위치와 지면 클릭, 창 모드 가장자리/포커스, 키 홀드, FHD/QHD 가독성은 다음 실제 실행에서 확인한다.

### TF-CORE-43E · Esc 취소와 F10 일시정지 분리

- 일반 경기에서 F10은 일시정지 메뉴를 열고 닫는다. 선택, 배치 미리보기, 진행 중인 지원, 예약 명령을 변경하지 않는다. 메뉴 하위 화면의 Esc는 한 단계 돌아가며, 일시정지 첫 화면에서는 게임을 재개하지 않는다. 텍스트 입력과 단축키 캡처 중에는 게임 단축키를 실행하지 않는다.
- Esc는 현재 선택/배치 제스처, 인벤토리 사용·설치, 진행 중인 상호작용, 예약 순서로 취소한다. 진행 중인 상호작용만 취소할 경우 이후 예약은 남는다. 샌드박스에서는 진행 중인 설치·회수나 회복만 취소하고, 미리보기는 종료 버튼으로 나간다.
- 기존 일시정지 Esc 매핑은 F10으로 갱신한다. 다른 사용자 지정 일시정지 키는 추가 키로 유지한다. 현재 설정과 프리셋에서 F10을 쓰던 다른 동작은 빈 기본 키 또는 미지정으로 옮긴다. 나머지 매핑은 유지한다.
- 사용자 QA43A 검수 중 소스와 정적 검사만 수행했다. 통합 Play/Edit 실행과 신규 빌드는 보류했다. 실제 창 포커스, 메뉴·텍스트 입력, 진행 중인 지원과 샌드박스 취소 검증은 다음 실행에 포함한다.

### TF-CORE-43D · 평상시 Map01 미니맵

- Map01 경기 중 우하단에 북쪽 기준 개략도가 표시된다. 기존 제작 데이터의 지형 구역, 강, 외곽 순환로, 교량, 지역 위치를 사용한다. 표시 설정의 미니맵 본체와 분대·임무/구조선·기상 레이어를 각각 제어한다. 이전 표시 설정에서 새 미니맵 본체는 기본 켜짐으로 업그레이드하고 기존 옵션 값은 유지한다. 긴급 기상 문구와 기존 임무 버튼은 지도 본체와 독립적으로 유지한다.
- 생존한 분대원의 위치, 공개된 임무·구조선, 기존 기상 범위와 위치를 표시한다. 카메라 중심과 평면으로 투영한 화면 영역의 외접 사각형을 보여주며, 18° 미만 또는 평면 투영이 유효하지 않을 때는 중심만 표시한다. 좌클릭은 유효한 지도 영역에서 카메라 중심만 이동한다.
- 사용자 QA43A 검수 중 Unity 실행, 실제 창에서 클릭·가장자리 이동·렌더와 새 패키지는 보류했다. 테스트 소스는 표시 설정 이전·해상도별 경계와 좌표, 평상시 표시·카메라 클릭·일시정지·낮은 시점·레이어 토글을 확인한다.

### TF-CORE-43F · QA에서 기존 9개 병과 편성

- TF_INTERNAL_QA Windows 빌드의 명시적 인자 -tfQaAllRoles에서만 Map01 병과 선택과 출격의 소유 검사를 건너뛴다. 분대·병과별 인원 제한, 리더 조건, 스킬 투자와 일반 게임 해금 규칙은 유지한다.
- 이 실행에서는 기존 -tf 격리 경로를 사용해 계정 XP·해금·업적·경기 저장을 기록하지 않으며 성장 프리셋 읽기/쓰기도 차단한다. 별도 TFQA43F 패키징 소스와 04 실행 CMD, 병과별 슬롯·기존 비전투 검증·비활성 현황은 Docs/QA/TFQA43F/README.md에 있다. 이전 QA43A 패키지는 그대로다.
- PC 검수 중 소스와 정적 검사만 했다. Unity 컴파일, 테스트 및 QA43F 바이너리 생성은 검수 종료 후 진행한다.

### TF-CORE-43G · 의무장교 E 지원 진행 및 재개 표시

- 기획실 GDD v0.159와 기존 코드를 대조했다. 자신 또는 유효 아군 1명, 동일 층 1m 접근, E 투자, MP 30, 기본 재사용 45초, 기존 이동 보정 및 7초 지속은 이미 연결돼 있다.
- 의무장교 E의 기존 효과 완료 결과를 지원 HUD에 연결했다. 접근 중 취소 및 저장/이어하기에 동일한 지원 동작 ID를 사용하고, 기존 저장에 이 ID가 없어도 유효하게 읽는다. 화력·공격 수치 계산, 지원 효과의 수치와 준비시간은 바꾸지 않았다.
- 정적 검사만 수행했다. 다음 통합 검증에서 E 입력의 자신/아군 흐름, 취소 시 자원 보존, 접근 중 저장/이어하기 후 완료 이벤트 1회와 실제 HUD를 확인한다.

### TF-CORE-43H · 통신병 W 설치형 지원 표식과 이어하기

- 기획실 GDD v0.159에 맞춰 시전 순간의 지원 스냅샷을 배치 지점에 남는 지원 표식으로 바꿨다. 기존 1m 동일 층·지형·중복 검사를 사용하며, 범위에 들어오고 나갈 때 일반 스킬 재사용 보정이 적용·해제된다. 같은 효과는 겹쳐도 최고치만 적용한다. 반경 60/90/120/150m, 지속 30/40/50/60초, MP 30, 기본 재사용 60초다. 이미 진행 중인 재사용은 다시 계산하지 않는다.
- 새 저장은 위치·층·소유자·랭크·남은 시간과 표식 ID를 보존한다. 기존 저장의 대원별 스냅샷은 남은 시간만 복원한다. 설치물 공통 점유를 재사용한다. 이 표식에는 물리 충돌이나 내구도가 없고 오라 종료와 함께 임시 표시만 정리한다. 정식 타워 HP·별도 설치 시전시간·동시 설치 한도·최종 만료 후 외형은 기획 확정 후 적용한다.
- Unity 컴파일·실행·빌드 없이 정적 검사만 수행했다. 실제 배치/취소, 영역 출입, 저장·이어하기와 만료 테스트의 실행은 다음 통합 QA로 남겼다.

### TF-CORE-43I · 샌드박스 이름 있는 프리셋

- GDD v0.159 §10.5의 지원 범위로 현재 상태를 이름 저장, 새 이름으로 복제, 불러오기, 확인 후 삭제를 연결했다. 불러온 프리셋이 반복 초기화 기준이 되며 세션 기본 상태로 돌아가는 조작도 있다. 빈 이름이나 중복 이름, 잘못된 데이터, 적용 실패를 한영 UI에 표시한다.
- Map01 샌드박스 아바타 위치·방향, 카메라, 임시 HP/MP/스태미나·상태 및 현재 회복 소모품 슬롯의 종류·수량만 저장한다. 불러오면 임시 바닥 물자·보관함·진행 중인 동작을 지운다. 미구현 설정은 작업 범위에서 보류한다.
- 저장 위치는 전용 PlayerPrefs 키 taskforce.sandbox-presets.v1이다. 격리 QA 실행에서는 메모리에서만 유지한다. 일반 경기·계정·성장 프리셋 경로를 사용하지 않는다. Unity 테스트와 새 빌드는 PC 검수 종료 후 통합 QA로 남겼다.

### TF-CORE-43J · QA 편성 스킬 등록 상태

- 9병과 QA 실행의 편성 화면에서만 읽기 전용 QA 스킬 상태 화면을 연다. 기존 스킬 등록부에서 병과 QWER·군사훈련 QWE의 미배정, 명시적 비활성, 정의 연결을 구분한다. 연결된 항목에는 투자 단계·해당 레벨 제한·패시브/직접 사용을 표시한다. 실행 검증은 별도이며 일반 편성·게임 HUD나 스킬 로직은 그대로다.
- 합성 스킬 정의의 세 상태를 구분하는 Edit Mode 테스트 소스를 추가했다. 현재는 Windows 소스의 정적 검사만 했으며 화면 레이아웃, 실제 QA 런처에서 진입 및 43B–I 통합 테스트는 다음 빌드 검수에서 확인한다.

### TF-CORE-43K · QA43F 통합 소스 사전 검토

- 43B–J의 01/04 실행 분리, 로컬 계정·저장 경로, 카메라/미니맵과 월드 입력 차단, Esc/F10, 샌드박스 프리셋 및 지원 상태를 소스에서 검토했다. QA43F README에 일반/격리 실행 순서와 설정·지원·저장 통합 검수 기준을 정리했다.
- 이전 F10이 줌에 배정되었을 때, 기본 키로 돌아오는 과정에서 다른 동작에 합법적으로 지정된 숫자패드 별칭을 놓치면 단축키 묶음이 초기화될 수 있었다. 같은 충돌 검사를 사용하여 해당 줌 슬롯만 미지정하고 다른 설정·프리셋을 보존하도록 변경했다.
- 소스 정적 검사만 실행했다. QA43F Windows 빌드 및 실제 Unity 통합 테스트는 보류 상태다.

### CORE43L · O 스킬 투자와 QA43F 통합 후보

- 유효한 대원 한 명이 선택된 일반 경기에서 기본 O로 기존 성장 창의 SP 탭을 열고 닫는다. AP 탭과 투자 조건은 기존 경로를 사용한다. 설정이나 프리셋에서 O를 이미 다른 동작에 썼다면 그 배정을 보존하고 스킬 투자 단축키는 미지정으로 둔다.
- 통신병 지원물을 이어하기 직후 다시 저장할 때 남은 시간의 부동소수점 오차가 저장 검증 실패를 일으켰다. 직전 남은 시간으로 상한을 잡아 기존 만료 시점과 저장 검증을 유지했다.
- 소스 b756b2e000e8f39f21f72061e6f07333cbd32648로 별도 Windows x64 후보 Game/Builds/TFQA43F를 생성했다. 일반·기록·검토·9병과 QA CMD와 한국어 README를 제공한다. 패키지 176개 파일의 SHA-256을 재검증했다. 해시 목록 SHA-256은 DF7B02E87295275BAC5A88B9286E53E605957A6E379DA8BF446404948B74DF3B, 게임 DLL은 C3D5791C014C82D369AEE048F3358F098C184375B49C6DE5E553277DBEA29163이다. QA43A 기존 해시 목록과 게임 DLL 해시는 유지됐다.
- 숨김 Edit Mode 31/31, Play Mode 11/11, 패키지 스모크 6/6을 통과했다. Play Mode 검수 범위는 카메라 투영·낮은 각도·구형 카메라 저장·미니맵 카메라 이동, O·Esc·F10, 샌드박스 초기화·이름 프리셋 및 의무장교·통신병 지원 이어하기다. 패키지 일반 편성은 잠금 표시를 유지했고 04 QA 경로는 계정·세이브 저장소 없이 9개 스킬 상태 패널을 열었다. 통합, 저장, Continue 및 선택 기록의 패키지 로그는 Game/Logs/TFQA43F-Player-*.log에 있다.
- 31:30 가속 기록에서 실제 남아있는 물자 983묶음과 1,572개 수량 단위를 보고했다. 기록 검토 스크립트가 로컬 파일을 읽었고 null graphics의 FPS/GPU는 N/A다. 실제 창의 마우스 포커스와 가장자리·미니맵 동시 조작, 물리 키 입력, 화면 렌더, 실제 게임 FPS/GPU와 50분 생존·탈출은 수동 검수 대기다.

### CORE44A · 샌드박스 휴식처와 야전 의료소

- Map01 샌드박스 하단에서 보관함·휴식처·야전 의료소 중 하나를 골라 임시 인벤토리에 받고, 1m 안의 설치 가능한 지면을 좌클릭한다. 같은 설치 작업 경로에서 한 번에 하나를 사용하며 설치 성공 시에만 키트 1개가 소비된다. 유효한 상호작용 거리와 상태에서 회수하면 같은 아이템이 돌아온다.
- 기존 정의를 재사용한다. 휴식처는 HP 200, 설치 2초, 반경 10m에서 임시 스태미나 +3/초. 야전 의료소는 HP 300, 설치 3초, 반경 20m에서 임시 HP +2/초. 두 키트는 슬롯당 1개이며 설치물을 유지하는 동안 범위 내에서만 해당 값이 최대치까지 회복된다. 공통 90% HP 회수 기준과 2초 회수 시간이 적용된다.
- 설치물, 키트, 진행 중 작업과 점유 지점은 샌드박스 임시 상태다. 초기화·프리셋 불러오기·종료 시 정리되며 설치물과 키트 자체는 이름 있는 프리셋에 저장하지 않는다. 일반 Map01 저장과 계정에는 반영되지 않는다. 모닥불과 조명은 이 샌드박스 설치 목록에 연결되지 않았다.
- 숨김 Unity 검증은 Edit Mode 5/5, Play Mode 4/4 통과. 두 설치물의 설정값, 거리·범위, 설치와 회수 취소, 아이템 보존, 초기화·프리셋·종료 정리와 기존 격리 저장의 바이트 일치를 확인했다. 보관함 회귀 테스트는 물자를 돌려받을 때 기존 스택에 합쳐질 수 있어 실제 치료제 슬롯을 찾아 사용하도록 수정했다. 플레이어 패키지와 수동 화면 검수는 이번 범위 밖이다.

### CORE44B · Map01 민간 클리닉 출입구

- 도심·병원 그룹의 서쪽 외형 블록 하나를 지붕 없는 1층 클리닉으로 바꿨다. 기존 블록의 외곽과 기존 월드 지면을 사용한다. 출입문은 기본 열림이며, 대원 한 명을 선택하고 같은 층 9m 안에서 입구 옆 표지판을 우클릭해 여닫는다. 통로에 유닛이 있으면 닫기가 거부된다. 열린 통로 안쪽의 바닥을 우클릭하면 일반 이동으로 들어간다.
- 벽과 닫힌 문은 현재 NavMesh를 런타임에 가린다. 지도 레이아웃 데이터, 고정 보급, 구조선, 구워진 NavMesh 에셋과 별도 층 검수 씬을 유지했다. 기존 저장에서 출입문 상태 항목이 없으면 기본 열림으로 시작한다.
- 실제 Map01의 격리 저장으로 닫힌 문 복원, 다시 열기, 입구를 통과하는 이동 명령을 이어하기 후 같은 대원이 완료하는 흐름을 확인했다. 닫힌 상태에서도 지역·구조선 조합 35개가 에이전트 경로 계획을 통과했고, 교량 5개의 직선 통과 경로를 확인했다. 문 UI의 수동 화면·마우스 검수, 최종 외형, 새 Windows 패키지는 후속 범위다.
- 숨김 Windows Unity 검증은 Edit Mode 7/7, Play Mode 4/4 통과. 기존 병원 외부 고정 보급 지점 사이의 이동과 임시 통로 회귀도 통과했다. 자동 테스트는 기존 우클릭 포인터 처리 메서드를 호출했다. 로그는 Game/Logs/TFCORE44B-{EditMode,PlayMode}.xml에 있다.

### CORE44C · 샌드박스 눈보라와 모닥불

- 샌드박스 상단에서 평상·눈보라를 즉시 선택할 수 있다. 선택은 현재 샌드박스의 가상 회복 조건에만 쓰이며 기본값은 평상이다. 초기화·이름 있는 프리셋 불러오기·종료 시 평상으로 돌아간다. 프리셋 형식과 기존 저장은 유지한다.
- 기존 모닥불 정의를 사용한다. 키트는 최대 2개, HP 150, 설치 2초, 수명 180 게임초, 회수 불가다. 눈보라일 때만 반경 100m 내 검수용 HP가 초당 1.5만큼 최대치까지 회복된다. 평상 전환이나 범위 이탈은 회복만 중단한다. 수명은 계속 흐르며 만료 시 점유 지점이 해제된다. 기존 샌드박스의 동시 설치물 1개 제한으로 회복이 중첩되지 않는다.
- 일반 경기의 기상 시계, 회복 규칙, 진척 및 계정에는 반영하지 않는다. 눈보라 렌더와 새 Windows 패키지는 이 단계에서 검수하지 않았다.
- 숨김 Windows Unity Edit Mode 24/24, Play Mode 5/5 통과. 실제 샌드박스 UI를 통한 키트 지급과 설치 취소·설치, 범위와 기상에 따른 회복, 중복 설치 거부, 초기화·프리셋·종료 정리 및 격리된 일반 저장 바이트 일치를 확인했다. 180초 만료 경계는 같은 갱신 메서드에 검수 시각을 넣어 확인했다. 로그는 Game/Logs/TFCORE44C-{EditMode,PlayMode}.xml에 있다.

### CORE44D · Map01 응급 의료 키트 지속시간 표시

- 기획실 GDD v0.160 및 ITEM_DESIGN v0.3과 운영 목록을 대조했다. LV1 전술 배낭과 LV2 에너지 팩·전술 통신 장비·응급 의료 키트는 기존 기타 장비 후보를 사용한다. 키트 활성화 시간은 후속 확정이며, 기존 사용 절차와 효과 수치, 추첨 정책, 115/125회 예정 기록을 유지했다.
- 일반 인벤토리에서 선택 대원에게 적용 중인 의료 키트 회복의 남은 시간을 표시한다. 장비 슬롯에는 개별 키트 재사용 대기시간을 표시한다. 양도 뒤에도 회복 표시와 타이머는 처음 사용한 대원에게 남고, 대기시간은 양도받은 키트와 함께 이동한다. 이어하기에서도 기존 두 저장 상태를 그대로 읽는다.
- 수동 화면·입력 확인과 새 Windows 패키지는 별도 범위다.
- 숨김 Windows Unity Edit Mode 11/11, Play Mode 2/2 통과. 실제 인벤토리 버튼 사용과 취소, 중복 효과 차단, 키트 양도 시 보유 대원과 효과 적용 대원의 표시 분리, 이어하기와 만료 표시 정리를 확인했다. 시드 123 일반 Map01에서는 기타 장비 40/40개 실제 배치 및 운영 보급에서 의료 키트 1개를 습득했고 이어하기 후 재사용 차단 및 중복 배치 없음도 확인했다.

### CORE44E · 샌드박스 조명기구

- Map01 샌드박스에서 조명기구를 선택해 기존 설치·취소·회수 절차로 검수한다. 기존 운영 정의인 HP 200과 설치 2초, MP 최대 300을 사용한다. 켜면 초당 MP 1을 쓰고, 끄면 초당 1.5를 회복한다. MP가 0이면 자동으로 꺼진다. 별도 만료 시간은 없으며 회수할 때 HP·MP가 같은 아이템에 남는다. 다시 설치하면 기존 규칙대로 꺼진 상태에서 시작한다.
- 임시 조명 표시와 HP·MP·켜짐 상태 UI는 샌드박스에만 적용된다. 초기화·이름 있는 프리셋 불러오기·종료 시 표시와 배치 상태를 정리한다. 임시 설치물은 기존 프리셋 형식에 추가하지 않았다.
- GDD v0.160 및 ITEM_DESIGN v0.3에는 조명기구 슬롯당 최대 2개가 적혀 있으나 현재 운영 정의는 1개다. 이번에는 기존 정의 1개를 재사용했다. 이 차이는 운영 데이터와 이전 저장 영향 검토가 필요한 별도 항목이다. 발전기 등 추가 설치물은 이번에 연결하지 않았다.
- 숨김 Windows Unity Edit Mode 6/6, Play Mode 7/7 통과. 샌드박스 UI의 설치·취소·토글, Unity 조명 컴포넌트 상태, MP 자동 꺼짐과 재충전, 회수·재설치 상태, 초기화·프리셋·종료 정리, 기존 설치물과 구형 격리 일반 저장을 확인했다. MP 바닥과 최대치 경계는 게임 갱신에 검수 시간을 넣어 검사했다. 실제 화면의 밝기·렌더와 새 패키지는 미검증이다.

### CORE44F · 조명기구 슬롯당 최대 2개

- 2026-12-29 14:26 KST 사용자 확정 및 GDD v0.160 / ITEM_DESIGN v0.3에 맞춰 운영 조명기구의 슬롯당 상한을 1개에서 2개로 갱신했다. 정상 Map01과 샌드박스가 같은 정의를 사용한다. 슬롯 수, 샌드박스 동시 설치물 1개, HP 200, 설치 2초 및 보급 정책은 유지했다.
- 한 슬롯 안에서도 각 조명기구의 기존 아이템 ID, HP와 MP를 개별 항목으로 보존한다. 상태가 같거나 달라도 같은 슬롯에 담을 수 있다. 세 번째 기구는 기존 빈 슬롯 규칙을 따르며 이미 두 개가 든 슬롯으로 옮길 수 없다. 기존 1개 저장은 같은 형식으로 복원된다. 설치 중 저장의 켜짐 상태와 회수 아이템의 HP·MP는 기존 데이터에서 복원된다. 회수 후 다시 설치할 때는 기존대로 꺼진 상태에서 시작한다.
- 기존 QA43F는 유지했다. 새 빌드에서 2개를 한 슬롯에 저장한 기록을 구형 실행 파일에서 여는 방향은 이번 검증 범위에 포함하지 않았다.
- 숨김 Windows Unity Edit Mode 3/3, Play Mode 3/3 통과. 구형 1개 슬롯, 동일·상이한 상태의 2개 저장, 3개 초과 방지, 실제 고정 조명기구 습득, 양도·설치 취소·설치·켜짐 저장 복원·회수·2개 슬롯 이어하기, 샌드박스 회수와 초기화를 확인했다. 비교용 회수 조명은 격리 테스트 데이터다.

### QA44G · CORE44A–F Windows x64 통합 내부 검수판

- 게임 기준 소스 2885c1b3cd968edd87675c279d8d2cebae3077cc, 실제 빌드 소스 234dd99e7fd927a5ab41ad2f5e70a797122740eb. 별도 제품명 Task Force Game QA 44G로 Game/Builds/TFQA44G에 생성했다. 01 일반·02 성능 기록·03 기록 검토·04 QA 9병과 CMD와 한국어 README는 Docs/QA/TFQA44G에도 있다. 04는 계정·XP·회차 저장소를 사용하지 않는다.
- 숨김 Windows Unity Edit Mode 42/42, Play Mode 16/16 통과. O·Esc·F10, 카메라·미니맵, 격리 샌드박스 휴식처·야전 의료소·날씨·모닥불·조명, 실제 클리닉 출입·이동 이어하기, 의료 키트 회복/대기시간과 양도, 조명기구 상태가 다른 2개 스택 및 구형 1개 데이터 복원을 확인했다. 설치된 문을 닫은 상태에서 35개 에이전트 경로와 5개 직선 교량 통과를 재확인했다. 4926c8d는 JSON MP 왕복 검사의 부동소수점 오차 처리만 바꾼 테스트 수정이다.
- 실제 패키지 숨김 스모크 7/7 통과. 일반 잠금 표시, QA 9병과 상태 패널, 신규 기능 통합, 기존 샌드박스·목표·가속 탑승, 격리 저장, 이어하기, 선택 기록을 확인했다. 31:30 가속 기록을 검토 스크립트에서 읽어 월드에 남은 983묶음·1,572개 수량을 확인했다. 일반 스모크는 기록 기본 OFF를 확인했다.
- PE x64와 176개 파일의 SHA-256을 재검증했다. 목록 해시는 002FC511B4E13380BB97A9AD08460FF5DE2061DF250AA8316EB6B01401A888A6, 게임 DLL은 7423D3450F5FF2F11D7ACC987F91739B6122AF38D841CB9ABA1F57A224AF63A9이다. QA43F의 176개 파일도 기존 목록과 일치했다. 바이너리는 Git에 추가하지 않았다.
- 수동 화면·키·마우스, 실제 FPS/GPU, 실시간 50분 생존·탈출, 새 2개 스택을 구형 실행 파일에서 여는 방향은 미검증이다. 숨김 실행의 FPS/GPU는 N/A다. 로그는 Game/Logs/TFQA44G-*.log 및 XML에 있다.

### CORE45A — Map01 카메라 북마크

- 일반 싱글 경기에서 F10 또는 메뉴 버튼을 누른 뒤 **카메라 북마크**를 연다. 현재 카메라 위치·좌우 방향·상하 각도·줌을 이름과 함께 최대 5개 저장할 수 있다. 목록에서 위치를 선택하면 이름 변경, 현재 위치로 갱신, 삭제, **이동 후 재개**를 할 수 있다. 이름은 최대 24자이며 빈 이름과 대소문자만 다른 중복 이름은 거부한다.
- 북마크는 현재 경기 저장에 포함된다. 새 경기와 북마크 필드가 없는 구형 저장은 빈 목록으로 시작한다. 복원 위치에는 기존 맵·회전·줌 경계를 적용한다. 대원 선택과 이미 발행한 이동 명령은 유지된다. 기존 O/F10과 카메라 단축키를 그대로 사용한다.
- 숨김 Unity Edit Mode 16/16, Play Mode 9/9 통과. 격리 저장 및 이어하기, 북마크 제한과 변경·삭제, 경계 클램프, 기존 대원 이동 명령 및 Esc/F10/O, 미니맵과 화면 가장자리 카메라 입력 회귀를 확인했다. 자동 검증 로그는 `Game/Logs/TFCORE45A-EditMode.xml`, `Game/Logs/TFCORE45A-PlayMode.xml`에 있다. 실제 화면과 마우스·키보드 조작은 수동 검수 대상으로 남는다.

### CORE45B — Map01 물류 창고 일반 출입구

- `industry-logistics`의 기존 `Massing 1`을 같은 위치의 보행 가능한 창고로 바꿨다. 지상 1층과 클리닉의 문·벽 규격 및 우클릭 조작을 재사용한다. 문은 기본 열림이며 점유 중에는 닫히지 않는다. 클리닉과 창고의 문은 각자의 고유 ID로 저장된다.
- 창고 등록 이전의 클리닉 단독 상태를 격리 저장으로 재현했다. 이어하기에서 기존 클리닉 상태를 유지하고 창고 문은 기본 열림으로 시작한다. 창고가 생기기 전 저장 중 새 벽과 정확히 겹치는 좌표의 복원은 확인하지 않았다.
- 숨김 Unity Edit Mode 10/10, Play Mode 6/6. 출입구 조작·점유 차단, 닫힌 상태의 경로 불가, 문 다시 열기, 이동 중 저장·이어하기 후 목적지 도달, 고정 물자 및 구조선 접근을 확인했다. 닫힌 문 상태에서 지역→구조선 경로 35/35와 교량 5/5가 통과했다. 레이아웃 데이터·고정 물자 설정·베이크된 NavMesh는 그대로이며 문 상태는 기존 동적 경로 차단을 사용한다.
- 로그는 `Game/Logs/TFCORE45B-EditMode.xml`, `Game/Logs/TFCORE45B-PlayMode.xml`에 있다. 사용자 저장과 기존 QA44G 패키지를 사용하지 않았으며, 새 패키지와 실제 화면·수동 입력 검증은 별도다.

### CORE45C — 군사훈련 MP 효과와 성장 창 표시

- 기존 정상 Map01은 3단계부터 의료 지식(의무장교 최대 MP +100, 자연회복 +0.5/초)과 통신 숙련(통신병 자연회복 +0.5/초)을 적용하고 있었다. 성장 창의 SP 탭에 다음 훈련 또는 적용 중 상태를 표시하고 AP 탭의 MP 줄은 실제 최대치와 장비·훈련을 포함한 자연회복률을 사용하도록 맞췄다.
- 훈련 투자와 에너지 팩 습득 시 현재 MP가 즉시 늘지 않으며, 같은 에너지 팩 두 개를 소지해도 효과는 한 개분이다. 격리 Map01에서 다른 의무장교의 상태, 최대치에서의 회복 정지, 정상 저장·이어하기 후 훈련·MP·장비 ID를 확인했다.
- 숨김 Unity Edit Mode 4/4, Play Mode 2/2 통과. 검증 로그는 `Game/Logs/TFCORE45C-EditMode.xml`, `Game/Logs/TFCORE45C-PlayMode.xml`에 있다. 실제 사용자 파일, 화면·수동 입력, 새 패키지는 이번 검증에 사용하지 않았다.

### CORE45D — 특급전사와 성장 창 기동력

- 기존 특급전사는 소총수·기관총병·재블린·진압병 3단계, 정찰병 4단계에 최대 스태미나 +20과 이동 스탯 +0.1(기본 보행 환산 +1 m/s)을 적용한다. 성장 SP 탭에 다음 단계와 적용 상태를, AP 기동력 줄에 현재/다음 보행속도와 현재/최대 스태미나를 표시했다.
- 격리 Map01에서 소총수·정찰병의 활성화 단계, 투자 직후 스태미나 유지, 소총수 4단계에서 보너스 미중복, 경량 방어구 보정, 일반 달리기·보행, 대원별 독립 상태와 움직이는 중 저장·이어하기를 확인했다. 첫 이동 프레임 회귀는 경기 바람을 반영해 예상 속도를 계산하도록 검증 코드만 갱신했다.
- 숨김 Unity Edit Mode 14/14, Play Mode 3/3 통과. 로그는 `Game/Logs/TFCORE45D-EditMode.xml`, `Game/Logs/TFCORE45D-PlayMode.xml`에 있다. 실제 화면·수동 조작 및 새 패키지는 별도다.

### CORE45E — 정찰병 W 탐색 설치물 상태

- 정찰병 W 스킬 도움말에 선택한 대원의 활성 탐색 설치물 수(최대 2)와 가장 먼저 만료될 설치물의 남은 시간을 표시한다. 설치 가능 판정과 같은 소유자·만료 기준을 사용한다. 도움말에는 기존 HP·설치 거리·탐색 반경·지속시간·MP·쿨타임도 표시된다.
- W 설치물과 E 아이템 레이더는 기존 별개 기능이다. E의 일반 물자 탐색 마커와 줍기, 층 필터는 기존 경로를 사용한다. W의 기존 시야·탐색 효과나 아이템 표시 규칙은 바꾸지 않았다.
- 격리 Map01에서 메뉴로 편성한 두 정찰병으로 1m 밖 설치 거부, Esc 취소, 활성 2개 제한, 독립 상태, 저장·이어하기와 가속한 만료 경계, 물자 우클릭 줍기를 확인했다. 숨김 Unity Edit Mode 1/1, Play Mode 2/2 통과. 로그는 `Game/Logs/TFCORE45E-EditMode.xml`, `Game/Logs/TFCORE45E-PlayMode.xml`에 있다. 실제 화면·수동 입력 검수와 새 패키지 제작은 별도다.

### CORE45F — 공병 Q 설치와 충전 상태

- 공병 Q 도움말에 실제 MP 비용, 현재/최대 충전 수와 다음 충전까지의 시간, 활성 스킬 설치물 수와 3개 상한 도달 여부를 표시한다. 활성 수는 배치 가능 판정과 같은 기준으로 계산하며 인벤토리에서 배치한 일반 오브젝트는 이 스킬의 개수에 포함하지 않는다.
- 기존 1m 배치, 1.5초 설치, 40 MP, 15초당 1충전, 기본 HP 500/750/1000/1250은 유지했다. 격리 Map01에서 Esc 취소 시 MP·충전 보존, 정확한 설치·충전 경계, 충전이 남아도 네 번째 설치 거부, 설치물 HP·ID 및 충전 잔여시간 저장·이어하기를 확인했다.
- 숨김 Unity Edit Mode 1/1, Play Mode 3/3 통과. 기존 설치 준비 상태의 이어하기와 정찰병 W 도움말도 재검증했다. 로그는 `Game/Logs/TFCORE45F-EditMode.xml`, `Game/Logs/TFCORE45F-PlayMode.xml`에 있다. 실제 화면·수동 조작과 새 패키지는 별도다.

### CORE45G — 샌드박스 개체 시각 미리보기

- 샌드박스 세션의 **개체 미리보기**에서 기존 LV1~4 설계 카탈로그 32종을 볼 수 있다. 이름·ID·등급·형태·크기와 기획 HP·이동 수치를 표시하고, 미정 항목과 잠정 HP를 구분한다.
- 한 번에 임시 기본 도형 한 개를 배치한다. 지도에서 검증된 빈 지면을 클릭하면 좌표와 층을 표시한다. 배치 취소, 목록에서 제거, 샌드박스 초기화·프리셋 불러오기·종료에서 정리를 지원한다. 크기는 카탈로그 분류이며 기본 도형은 완성 모델이나 실제 크기 기준이 아니다.
- 미리보기에는 AI·충돌·피격·대상 지정·보상·웨이브가 없다. 출현 데이터·정상 경기 및 계정 저장·XP·기록·샌드박스 프리셋을 바꾸지 않는다. 격리 테스트는 정상 저장과 계정 데이터의 동일성 및 복귀 후 이어하기를 확인했다. 숨김 Unity Edit Mode 5/5, Play Mode 3/3 및 위치 라벨 조정 후 해당 Play 테스트 1/1 통과. 로그는 `Game/Logs/TFCORE45G-Final-*.xml` 및 `Game/Logs/TFCORE45G-Preview-PlayMode.xml`에 있다. 실제 화면 렌더와 수동 마우스, 새 패키지는 별도다.

### QA45H — CORE45A~G Windows x64 독립 검수판

- 게임 기준 소스 `4dada7ec56b9d3afd664d6623935fb3ad811eb08`, 실제 빌드 소스 `923d2cf8e739fc7c392e4b1ac2e91c44f4acce61`. 제품명 `Task Force Game QA 45H`, 실행 경로 `Game/Builds/TFQA45H`. 한국어 README와 01 일반·02 성능 기록·03 기록 검토·04 QA 9병과 선택 CMD는 `Docs/QA/TFQA45H` 원본과 바이트가 같다. 02 및 04는 임시 프로필을 사용하고 04는 계정·XP·경기 저장을 기록하지 않는다.
- 숨김 Unity Edit Mode 41/41, Play Mode 21/21 통과. 카메라 북마크, 클리닉·창고 문과 저장·이어하기, MP·스태미나 패시브, 정찰병 설치 상태·일반 줍기, 공병 설치 취소·충전, 샌드박스의 비전투 개체 카탈로그·제거·리셋·프리셋 격리와 이전 조명 2개 스택·카메라·미니맵·O/Esc/F10을 검증했다.
- 패키지 실행 스모크 8/8 통과. 일반 편성과 QA 9병과, 새 카메라 북마크·두 독립 문·창고 보행·지역 경로 35/35와 교량 5/5·미리보기 32종, 이전 QA44G 회귀, 비전투 목표·지원, 저장·이어하기 및 선택 기록을 확인했다. 기록 검토 도구로 가속 31:30에서 바닥 보급 983묶음·1,572개, 새로 생성된 배회 NPC 0개, FPS/GPU N/A를 확인했다.
- QA45H의 176개 파일을 SHA-256 목록과 대조했다. 목록 SHA-256 `68C95297B3DC8A7748D3714C1FDE42B68D46ECAFF55327E8E22B3E0EFC59F58A`, 게임 DLL `0E88383FD69330EAF994CFCC09E073D837AE4D91A3D5EB76D2F6FA5C471DA712`. 기존 QA44G와 QA43F의 176개 파일씩도 각각 원래 목록과 일치했다. 빌드 바이너리는 Git에 추가하지 않았다.
- 로그는 `Game/Logs/TFQA45H-*.log` 및 XML에 있다. 사용자 화면·물리 입력·실제 FPS/GPU, 실시간 50분 생존·탈출, 구형 저장 좌표가 새 창고 벽과 정확히 겹치는 경우는 미검증이다.

### CORE46C — Map01 알파팀 구출 목표 위치 표시

활성 목표 카드는 수색 지역을 먼저 표시하고, 기존 가시성 규칙으로 표식이 확인되면 층을 함께 표시한다. 목표 카드에서 수색 지역 또는 확인된 연락 지점으로 카메라를 이동할 때 지도 좌표 두 축을 올바르게 적용한다. 알파팀 연락 완료 후 기존 완료 상태를 유지한다. 임무 지점, 발동 시각, 접촉 규칙, 보상과 저장 형식은 기존과 같다.

숨김 Unity Edit Mode 4/4, Play Mode 4/4 통과. 1인·8인에서 목표 카드의 수색·접촉·완료 표시, 저장·이어하기, 정산과 계정 기록을 검증했다. 별도 테스트에서 접근 명령 취소·복원과 연락 완료 1회를 확인했다. 실시간 전체 경기와 화면 가독성은 수동 미검증이다.

### CORE46D — Map01 바닥 지원 아이템 미리보기

일반 경기에서 시야 안의 치료·회복·강화 소모품과 배낭·응급 의료 키트·에너지 팩의 바닥 표식에 커서를 올리면, 묶음 수량, 활성 대원의 보유량, 슬롯당 한도, 기존 효과와 인벤토리 수용 여부를 표시한다. 수용 여부는 기존 묶음 수령 검사를 재사용한다. 탐색 전용 표식과 화면 UI 위에서는 미리보기를 열지 않는다. 장비 교체나 픽업 규칙은 기존과 같다.

숨김 Unity Edit Mode 4/4, Play Mode 1/1 통과. 보유 총량과 슬롯당 한도를 구분하고, 가득 찬 인벤토리에서 수령을 거절한 뒤 빈 슬롯을 확보해 재시도했다. 저장·이어하기 후 동일 아이템 2개가 한 번만 들어오고 빈 묶음의 미리보기가 사라지는 것을 확인했다. 실제 화면의 툴팁 가독성과 물리 마우스 동작은 수동 미검증이다.

### CORE46E — Map01 구조선 탑승 진행 표시

구조선 카드에 탑승 인원과 기존 대원 번호, 탑승 대기 중인 생존 대원, 현재 접근 중인 생존 대원을 함께 표시한다. 대기와 접근 인원은 중복 집계하지 않으며, 저장을 이어할 때 복원된 대원과 접근 명령으로 다시 계산한다. 45분 공개, 50분 도착, 55분 마감과 기존 정산 규칙은 유지한다.

숨김 Unity Edit Mode 5/5 및 Play Mode 3/3 통과. 격리 저장으로 1인 전원, 2인 전원·부분 탑승, 접근 취소, 접근 중과 첫 탑승 후 이어하기, 귀환 결과와 계정 기록 1회를 확인했다. 시간 경계는 가속 테스트로 확인했다. 실시간 경기, FPS 및 실제 화면 조작은 수동 미검증이다.

### QA46F — CORE46A~E Windows x64 내부 검수판

- 게임 기능 기준 `400ef3cbed69fb3cf83066300c2f943b531272e4`, 실제 빌드 소스 `0c3ac60f0bbd325cd16ed12548f7e6aff6612647`. 빌드는 `Game/Builds/TFQA46F`에 있고 제품명은 `Task Force Game QA 46F`다. 네 가지 CMD와 한국어 README는 `Docs/QA/TFQA46F`에도 있다. 04는 9병과 편성·슬롯 확인용이며 계정·XP·해금·경기 저장을 기록하지 않는다.
- 숨김 Unity Edit Mode 38/38, Play Mode 14/14 통과. 기상 프리셋과 구형 기본값, 샌드박스 발전기, 알파팀 연락 표시·이어하기, 지원 물자 미리보기·인벤토리 수용, 1·2인 구조선 탑승·귀환 1회 정산, O·Esc·F10 및 카메라·미니맵을 확인했다.
- Windows x64 패키지 실행 스모크 8/8 통과. 일반 및 9병과 편성, 기존 카메라·민간 건물·샌드박스 회귀, 통합 목표 접근·탑승 결과, 저장·이어하기, 선택 기록과 리뷰를 확인했다. 격리 기록 `qa46f-41f503c0`의 가속 경계는 바닥 983묶음과 1,572개, 활성 NPC 0을 기록했다. FPS와 GPU는 N/A로 표시했다.
- 패키지 176개 파일을 대조했다. 목록 SHA-256 `A629D19522CE38503A3A6BB7D69F03E9DA0F94D04FB2F6DD545F359E0FC333CF`, 실행 파일 `87D5C08B532F525632680BDF1306A28104094E106528EB793B9E5519167B28FF`, 게임 DLL `D9ED0B975F3631C3BB0487D8FF5EE0732A6A2CE9124ECCDE069CDC319D9D083D`. QA45H·QA44G·QA43F도 기존 목록과 각각 176개 파일이 일치했다.
- 검증 로그와 XML은 `Game/Logs/TFQA46F-*`에 있다. 실시간 50분 생존·탈출, 실제 FPS/GPU, 물리 키보드·마우스 및 화면 가독성은 수동 미검증이다. 패키지 바이너리는 Git에 포함하지 않았다.

### CORE47A — Map01 물자 보관함 수용 상태

간이 휴식 지점·야전 의료소·물자 보관함은 일반 경기 생성표에 등록돼 있으며, 휴식과 의료소의 회복은 기존 경기 효과와 연결돼 있다. 보관함 화면에 사용 중인 슬롯 수를 표시하고, 받는 쪽이 아이템을 수용할 수 있을 때만 개별 입고·출고 버튼을 활성화한다. UI와 실제 이동은 같은 검사 경로를 사용한다. 기존 8슬롯, 9m, 아이템별 한도, 빈 상태 및 HP 90% 이상 회수 조건을 유지한다.

숨김 Unity Edit Mode 2/2, Play Mode 1/1 통과. 정상 Map01 격리 프로필에서 설치 및 회수 취소, 범위 밖 거절, 저장·이어하기 후 3/8 표시, 가방 포화와 공간 확보 후 출고, 아이템 ID·쿨다운과 빈 보관함 회수를 확인했다. 실제 화면과 수동 입력은 미검증이다.

### CORE47B — Map01 독립 바람 갱신 시각

일반 경기 HUD에서 풍향·풍속·단계와 함께 다음 3분 바람 갱신까지 남은 시간을 표시한다. 경기 마감 전 다음 갱신이 없으면 현재 바람이 유지된다고 표시한다. 동일한 경기 시계로 계산하므로 일시정지와 이어하기에서 시간이 유지된다. 기존 10분 기상, 시작 즉시 안내와 60초 전 예고, 풍향·풍속 분포와 이동 수치는 유지한다.

숨김 Unity Edit Mode 20/20, Play Mode 1/1 통과. 고정 시드 123의 격리 Map01에서 강풍·평상 이동 수치, 예정 시각 직전·전환, 중간 저장·이어하기, 마감 전 마지막 구간을 확인했다. 실제 화면 가독성과 수동 입력은 미검증이다.

### CORE47C — 복층 보행 목적지 안내

Map01 기획과 배치를 대조했다. 민간 클리닉과 물류 창고는 1층 출입구만 등록돼 있고, 기존 2·3층 경사로는 별도 `Map01Floors` 검증 씬의 별관에 있다. 층별 보행 연결을 추가하려면 일반 Map01의 대상 민간 건물과 2층 배치가 먼저 확정돼야 한다.

기존 복층 씬에서 요청 지점에 보행 바닥이 없거나 샘플링 결과가 요청한 층과 맞지 않으면 전용 안내를 표시한다. 경로가 끊긴 경우는 기존 경로 없음 안내를 유지한다. 실패한 목적지로 기존 이동 명령을 덮지 않는다.

숨김 Unity Edit Mode 3/3 및 Play Mode 5/5 통과. 복층 검증 씬에서 포인터 이동으로 1→2→1층 보행, 같은 층 보행, 불가한 층 안내와 기존 명령 보존, 3층 대원 위치 체크포인트 직렬화를 확인했다. 일반 Map01에서는 클리닉·창고 문과 1층 출입·저장·이어하기, 고정 물자 유효성, 경로 35/35와 교량 5/5를 재검증했다. 일반 Map01의 다층 보행 및 실제 화면·물리 입력은 미검증이다.

### CORE47D — 자가 응급치료 사용 상태 표시

Map01의 기존 B→Q 자가 응급치료 슬롯에서 해금·사용 가능 여부, 회복 불필요, MP 부족, 행동 불가, 재사용 남은 시간을 구분한다. 상세에는 기존 기본 HP25, 하급 출혈·경상 해제, MP20과 기본 재사용 30초를 등록된 정의에서 읽어 표시한다. 훈련 투자 조건, 저장 형식과 실제 효과는 유지한다.

숨김 Unity Edit Mode 11/11 및 Play Mode 2/2 통과. 9병과의 기존 B→Q 바인딩과 기본 수치를 확인했다. 격리된 일반 Map01 소총병에서 O 성장창 투자 전후, 사용 제한, 가상 HP 상한, MP 1회 차감, 중복 사용 거절과 저장·이어하기 후 남은 재사용 표시를 검증했다. 나머지 8병과의 개별 플레이와 실제 화면·물리 입력은 수동 미검증이다.

### CORE47E — Map01 미니맵 선택 대원 구분

하단 우측 미니맵의 기존 아군 위치 표식에서 활성 대원과 함께 선택된 대원, 선택되지 않은 대원을 크기와 색으로 구분한다. 이어하기 후에는 복원된 부대 선택에 맞춰 표식을 다시 표시한다. 기존 지도 데이터, 공개 목표, 정보 표시 범위와 카메라 입력은 유지한다.

숨김 Unity Edit Mode 5/5 및 Play Mode 5/5 통과. 960×720과 HD·FHD·QHD에서 최대 표식이 지도 영역에 들어오고 미니맵이 대원 HUD와 분리되는지 확인했다. 격리 Map01에서 다중 선택, 활성 대원 전환, 아군 표식 숨김, 카메라만 이동하는 미니맵 클릭, 카메라·부대 지정 저장 및 이어하기 후 그룹 재선택을 검증했다. 화살표 이동과 UI·텍스트 포커스 입력 회귀도 통과했다. 실제 화면 가독성과 물리 입력은 미검증이다.

### CORE47F — 일반 Map01 편성부터 귀환까지 통합 검증

- 격리 프로필과 고정 시드 123을 사용했다. 1인·8인 편성으로 시작해 첫 기상·풍향 표시, 우클릭 지면 이동과 실제 고정 치료제 수령, 성장창의 군사훈련 SP 차감, 가상 치료제 사용 및 HP 상한을 같은 경기에서 확인했다. 알파팀 연락 지점은 기존 접촉 반경에 테스트 대원을 배치해 목표 카드로 완료했고, 재실행이 거절됐다.
- 구조선은 44:59에 숨김, 45:00에 공개, 49:59에 탑승 명령 거절, 50:00에 탑승 접근 명령 수락을 확인했다. 탑승에 접근 중 F10 메뉴 경로로 저장하고 이어했다. 경기·대원 ID, 훈련 투자, 알파팀 완료, 구조선 좌표와 접근이 복원됐고, 이미 소모된 물자는 다시 생기지 않았다. 추가 명령 없이 탑승했다.
- 1인은 게임 시각 50:00.55에 1/1 전원 탑승으로 완료했다. 8인은 54:59까지 정산되지 않았고 55:00부터 추가 탑승이 거절되며 1명 탑승·7명 미탑승으로 부분 정산됐다. 두 경우 모두 결과 화면에서 편성으로 돌아가 계정 기록이 한 건이고 재정산해도 XP가 중복되지 않음을 확인했다.
- Unity 숨김 Play Mode 2/2 통과. 실행 인자는 `-batchmode -nographics -noaudio -job-worker-count 2 -projectPath Game -tfFarmSeed 123 -runTests -testPlatform PlayMode -testFilter "SoloMap01SessionRunsFromFormationThroughReturn|EightMemberMap01SessionRunsFromFormationThroughReturn" -testResults Game/Logs/TFCORE47F-PlayMode.xml -logFile Game/Logs/TFCORE47F-PlayMode.log`였다. 각 파일의 경로는 저장소 기준이다.
- 이동·탑승 시 NavMesh 이동은 실행했다. 먼 구출·탑승 구간의 시작 위치만 테스트로 지정했고, 45·50·55분은 구조선 경기 시계를 앞당겨 검사했다. 이 흐름에서 운영 코드 결함은 재현되지 않았다. 실제 화면·물리 입력, 실시간 50분 생존·탈출 및 FPS는 미검증이다. 새 빌드는 생성하지 않았고 QA46F 원본 176개 파일은 기존 목록과 일치했다.

### CORE47G — 실시간 비전투 Map01 구조선 진단

- 숨김 Unity Play Mode에서 `-batchmode -nographics -noaudio -job-worker-count 2 -tfFarmSeed 123 -runTests -testPlatform PlayMode -testFilter TaskForce.Rts.Tests.Map01PlayerSaveTests.SoloMap01RealTimeDiagnostic -tfCore47GOutput <새 절대 경로>`로 실행했다. `-tfCore47GPreflight`를 추가한 별도 실행은 빠른 가속 사전 점검이다. 전용 옵션이 없는 일반 실행에서는 장기 진단을 실행하지 않는다.
- 격리 1인 편성과 실제 Map01의 일반 우클릭 보행·고정 치료제 수령, 성장과 가상 회복, 보관함 설치·보관, 알파팀 목표 완료를 연결했다. 먼 두 구간의 접근 시작점은 시험용으로 정했다. 경기 업데이트를 정지해 적 생성과 전투가 실행되지 않도록 했고, 구조선 시계와 일반 보관함 설치에 필요한 기존 처리만 시험이 직접 진행했다. 실행 프레임은 `timeScale=1`이며 메뉴 저장·복원 구간은 활성 경기 시간에서 제외했다.
- 실제 1인 전원 탑승은 도착 이후 즉시 정산되는 기존 규칙을 사용한다. 정산 뒤에는 함께 시작한 별도 미탑승 타이머로 55분 마감과 종료 신호를 확인했다. 계정 경기 기록은 격리 메모리 프로필에서 한 건이어야 한다.
- 일시와 벽시계·경기 시각은 `timeline.tsv`에 남긴다. 중단 요청은 출력 디렉터리의 `stop.request`로 받고, 미완료는 `incomplete.txt` 및 Unity 결과에 남긴다. 외부 감시 타이머는 시작한 Unity 프로세스만 65분에서 중지하고 별도 중단 로그를 남긴다.

실시간 진단 1/1, 가속 사전 점검 1/1, 기존 1인·8인 가속 통합 회귀 2/2가 통과했다. QA46F 파일 176개는 기존 체크섬과 일치했다. 2026-12-30 03:13:33 KST에 숨김 Unity PID 20544 (BelowNormal)를 시작했고, 진단 구간은 03:13:46.905~04:08:48.207 KST로 총 55분 1.301초였다.

| 이벤트 | 벽시계 경과 | 경기/진단 시계 |
| --- | ---: | ---: |
| 구조선 공개 1회 | 45:00.286 | 45:00.075 |
| 구조선 도착 1회 | 50:00.286 | 50:00.075 |
| 메뉴 이어하기 완료 | 50:00.988 | 50:00.075 |
| 추가 클릭 없이 1/1 탑승·정산 | 50:01.411 | 50:00.590 |
| 별도 마감 타이머 종료 신호 1회 | 55:00.820 | 55:00.000 |

이어하기에서 경기·대원·보관함·보관 아이템 ID, 알파팀 완료 및 탑승 접근 명령을 확인했다. 정산 결과와 XP는 마감 및 재정산 시 중복되지 않았다. 마감 전 56개 정기 기록에서 벽시계와 별도 타이머의 최대 차이는 0.729초였다. 로그와 Unity XML의 로컬 경로 접두사는 `Game/Logs/TFCORE47G-realtime-20261229T181333544Z`다. 실제 수동 입력·전투 포함 생존·FPS/GPU는 미검증이며 새 패키지를 만들지 않았다.

### CORE48A — 일반 지원 설치물 회수 예정

정상 Map01에서 조명기구·발전기·물자 보관함·간이 휴식 지점·야전 의료소를 선택하면 상세의 "회수 예정"을 개별 체크할 수 있다. 인벤토리의 "아군 물자"에서 설치물 목록을 열고 "회수 예정만"을 선택한다. 목록 항목을 누르면 카메라가 해당 위치를 비추고 상세가 열린다. 대원 이동과 실제 회수는 기존 명령으로 한다.

체크는 설치물의 기존 ID로 저장된다. 구형 저장은 체크 해제 상태로 열리고 회수를 취소하면 체크가 유지된다. 실제 회수 시 설치물과 체크가 목록에서 제거된다. 기존 회수 가능 거리·내구도 90%·보관함 비우기 조건을 적용한다.

숨김 Unity Edit Mode 3/3, Play Mode 3/3 통과. 격리 Map01에서 보관함·휴식 지점의 독립 체크, 목록 필터 및 카메라 이동, 저장·이어하기, 범위·내구도·보관함 내용물에 따른 회수 제한, 취소 및 실제 회수를 검증했다. 기존 보관함과 1인 귀환 통합 시험도 통과했다. QA46F 파일 176개 체크섬 일치. 수동 화면과 마우스 입력은 미검증이다.

### CORE48B — 미투자 SP 문맥 도움말

정상 Map01에서 구조선 공개 전, 기존 성장 창을 열 수 있는 대원 한 명이 선택됐고 남은 SP가 있으면 기존 문맥 도움말로 안내한다. SP 탭을 이미 열었으면 안내를 숨긴다. 기본 O 또는 사용자가 지정한 키를 실시간으로 반영하고, 키가 없으면 상세 → 성장 → SP 탭을 안내한다. 기존 도움말 설정과 확인 이력을 재사용한다.

긴급 기상·임무 안내가 우선이며 구조선 위치 공개 후에는 SP 안내를 표시하지 않는다. 기존 도움말 표시 시간과 전체 끄기·초기화가 적용되며 안내 자체는 경기 시계를 멈추지 않는다. 성장 규칙과 설정 버전은 유지한다.

숨김 Unity Edit Mode 12/12, Play Mode 3/3 검증. 격리 경기와 합성 설정에서 시작 기상 우선, 실제 O 성장 창, 키 재지정·미지정, 초기화·끄기, 저장·이어하기 후 중복 억제, 구조선 공개 우선순위를 확인했다. QA46F 파일 176개 체크섬 일치. 실제 화면과 물리 키 입력은 미검증이다.

### CORE48C — 저시력 선택 강조 프리셋

표시 설정의 "저시력 선택 강조"에서 프리셋을 적용한다. 선택 대원 지면 테두리를 두 배로 표시하고, 기상·구조 안내 문구는 흰 글자와 어두운 외곽선을 사용한다. 구조선과 공개 목표 아이콘에도 외곽선을 적용한다. 미니맵의 기존 아군 색과 좌표를 유지하며 활성 대원은 십자, 다른 선택 대원은 마름모, 미선택 아군은 기존 사각형으로 구분한다.

기본은 꺼짐이다. 세 항목을 각각 조정할 수 있고, 기존 UI 크기와 아군 대비 옵션은 그대로 사용한다. 설정은 사용자 표시 설정으로 저장되며 기존 설정과 호환된다. 새 지도 정보 공개나 게임 상태 변경 없이 표시만 바뀐다.

숨김 Unity Edit Mode 12/12, Play Mode 3/3 통과. HD/FHD/QHD 설정 메뉴와 표식 경계는 레이아웃 좌표로 확인했다. 격리 Map01에서 일괄 적용과 개별 해제, 활성 대원 전환, 저장·이어하기 후 복원, 미니맵 카메라 입력과 표식 좌표·기존 공개 범위를 검증했다. QA46F 파일 176개 체크섬 일치. 실제 화면 캡처, 어두운 밤·안개에서의 체감 가독성 및 물리 입력은 미검증이다.

### QA48D — CORE47A~F·48A~C Windows x64 내부 검수판

- 별도 제품명 `Task Force Game QA 48D`, 경로 `Game/Builds/TFQA48D`. 게임 기준 소스 `955614f531120f63f34b927ab959fbed5f312f7f`, 실제 빌드 소스 `22d7f49b688e222f8f24534b58aaa54744a09ff5`. 네 CMD와 한국어 검수 안내는 `Docs/QA/TFQA48D`에도 있으며, 빌드에는 AGENTS.md v30을 동봉했다. 04는 검수용 9병과 선택이며 일반 계정·XP·해금·경기 저장을 기록하지 않는다.
- 숨김 Unity Edit Mode 53/53, Play Mode 14/14 통과. 일반 보관함의 수용과 회수 예정, 풍향 갱신과 이어하기, 복층 검증 씬 이동 실패 안내, 가상 자가 회복과 O 투자·문맥 도움말, 미니맵과 저시력 설정, Esc 취소·F10 일시정지, 47F 1인·8인 비전투 가속 통합을 확인했다.
- Windows x64 패키지 스모크 6/6 통과. 일반·QA 9병과 편성, 일반 물자 보관과 바람 상태의 저장·이어하기, 샌드박스·목표 접근·탑승·정산, 선택 성능 기록이 포함됐다. Windows PowerShell로 기록 검토도 통과했다. `qa48d-a17927da`의 합성 경계 기록은 바닥 983묶음·1,572개, 활성 NPC 0이며, 숨김 환경의 FPS/GPU는 N/A로 표시됐다.
- 47G의 실제 55분 1.301초는 이전 격리 비전투 진단 결과다. 이번 빌드에서는 재실행하지 않았다. 전투 포함 실시간 생존, 실제 FPS/GPU, 물리 키보드·마우스 및 실화면 가독성은 미검증이다.
- SHA-256 목록으로 QA48D 파일 177개를 검증했다. 목록 `57F8E08E9D830C41695AA88C3AC3C4397414BDCFCAF41A254216DBA82115F5E4`, 실행 파일 `87D5C08B532F525632680BDF1306A28104094E106528EB793B9E5519167B28FF`, 게임 DLL `73B7D9AFC28286B85A32938AA4031703CDA394C68E7BE80B819AE74A2276AC8D`. 기존 QA46F·45H·44G·43F 파일도 각각 176개씩 기존 목록과 일치했다. 로그와 XML은 `Game/Logs/TFQA48D-*`에 있으며 바이너리는 Git에 추가하지 않았다.

### CORE49A — 일반 지원 물자 자동 습득

정상 Map01의 인벤토리에서 "자동 습득"을 열어 회복제·강화제와 일반 지원 설치물 중 원하는 아이템을 고르고 기능을 켠다. 기본은 꺼짐이며 초기 선택 목록은 비어 있다. 선택한 대원이 기존 지면 이동 경로를 따라갈 때 같은 층에서 보이고 직접 닿을 수 있는 6m 이내의 선택 물자만 습득한다. 자동으로 이동 목적지나 경로를 바꾸지 않는다. 수동 줍기 거리, 장비 장착과 인벤토리의 기존 스택 규칙을 유지한다.

수동으로 예약된 물자는 자동 습득이 건드리지 않는다. 대상 묶음이 가방에 들어가지 않으면 물자를 바닥에 남기고 그 경로의 자동 습득만 종료한다. Esc 또는 정지는 기존 수동 취소 규칙을 우선 적용한다. 설정은 표시 설정에 저장되고, 경기 저장은 이동 목적지와 경로의 자동 습득 상태를 복원한다. 구형 저장과 설정은 자동 습득을 시작하지 않는다.

숨김 Unity Edit Mode 16/16과 Play Mode 5/5 통과. 격리 Map01에서 기본 OFF, 6m 경계, 항목 필터, 수동 줍기와 Esc·정지, 가방 포화, 이어하기와 개별 아이템 ID·중복 방지, 아군 물자 목록 회귀를 확인했다. QA48D와 QA46F·45H·44G·43F의 기존 체크섬이 일치했다. 실제 화면과 물리 입력은 미검증이다.

### CORE49B — 대원별 일반 회복제 자동 사용

정상 Map01에서 대원 한 명을 선택하고 상세 → 회복제 자동 사용을 열어 HP·MP·스태미나의 기준(25/50/75%)과 ON/OFF를 따로 정한다. 기본은 OFF이고 미설정 기준은 사용하지 않는다. 가방에 있는 해당 회복제만 기존 사용시간·효과·소비 경로로 처리한다.

수동 이동·아이템 사용과 Esc 취소가 우선이며 행동 불가·수동 예약·다른 사용이 진행 중이면 자동 사용을 보류한다. 한 번 기준 이하로 내려간 동안 자동 사용은 한 차례만 시작한다. 취소 및 완료 후 해당 수치가 기준을 다시 넘거나 설정을 바꾸면 다시 검사한다. 대원별 설정, 중복 억제 상태, 진행 중인 사용시간은 저장·이어하기로 복원한다.

숨김 Unity Edit Mode 15/15와 Play Mode 5/5 통과. 격리 Map01에서 기본 OFF, 기준별 거절·발동, 대원별 분리, 보유품 제한, 수동 우선·Esc 무소비, 가상 HP·MP·스태미나 회복, 행동 불가 차단, 타이머 이어하기 및 단일 소비를 검증했다. QA48D와 이전 네 검수판의 체크섬이 일치했다. 실제 화면과 물리 입력은 미검증이다.

### CORE49C — 같은 병과 대원의 회복제 설정 복사

정상 Map01에서 대원 한 명을 선택한 뒤 상세 → 회복제 자동 사용 → 회복제 설정 복사를 연다. 같은 병과의 다른 생존·미탑승 대원을 고르고 적용을 눌러 HP·MP·스태미나의 ON/OFF와 25/50/75% 기준을 복사한다. 적용 전 뒤로 가거나 선택 대원을 바꾸면 취소된다. 복사 이후 각 대원의 설정은 독립적으로 바꿀 수 있고, 기존 경기 저장과 이어하기로 복원된다. 복사 시 대상의 자원, 인벤토리, 진행 중인 사용 및 재발동 대기 상태를 그대로 유지한다.

숨김 Unity Edit Mode 5/5, Play Mode 3/3 통과. 격리 Map01에서 같은 병과 선택·적용, 다른 병과 및 본인 거절, 취소와 선택 변경, 수동 아이템 사용 유지, 대원별 설정의 변경 및 저장·이어하기를 확인했다. QA48D 파일 177개와 QA46F·45H·44G·43F 각 176개의 체크섬이 일치했다. 실제 화면 및 물리 입력은 미검증이다.

### CORE49D — 편성 프리셋에 대원별 회복제 설정 저장

정상 Map01 편성에서 대원 행의 "회복제"를 열어 HP·MP·스태미나별 ON/OFF와 25/50/75% 기준을 선택하고, 기존 편성 프리셋 저장·불러오기를 사용한다. 프리셋 v2는 대원 ID에 설정을 저장하므로 같은 병과와 같은 표시 이름의 대원도 독립적으로 복원된다. 구형 v1 프리셋은 기존 편성을 읽고 회복제 설정은 기본 OFF로 시작한다.

새 경기에는 설정값만 전달된다. 경기 중 수정이나 사용 상태는 기존 경기 저장·이어하기로 따로 복원되며 편성 프리셋을 덮어쓰지 않는다. 기존 수동 명령 우선 규칙을 유지한다.

숨김 Unity Edit Mode 23/23 및 Play Mode 5/5 통과. 1인·복수 동일 병과, 구형 프리셋, 중복 ID·잘못된 기준 거절, 같은 이름의 대원별 편성 저장·수정·불러오기, 새 경기 전달 및 일반 경기 저장·이어하기를 검증했다. QA48D 177개와 QA46F·45H·44G·43F 각 176개의 체크섬이 일치했다. 실제 화면과 물리 입력은 미검증이다.

### CORE49E — 가방이 찬 대원의 예약 습득 우회 방지

Map01의 이동·습득 대기열에서 물자 예약이 실행 차례에 오면, 접근을 시작하기 전에 기존 가방 수용 규칙으로 해당 묶음을 확인한다. 가방에 들어갈 수 없으면 기존 가방 포화 안내를 표시하고 그 예약만 건너뛴다. 접근 가능한 물자는 실제 습득 때 거리·대상·수용 조건을 다시 검사한다.

격리 Map01에서 이동 중 물자 두 건과 다음 이동을 예약하고, 다른 대원이 먼저 습득한 물자와 가방에 안 들어가는 물자를 저장·이어하기 뒤 건너뛰는 것을 확인했다. 수정 전에는 포화된 물자를 향해 불필요한 접근을 시작했다. 수정 후에는 해당 접근 없이 다음 목적지에 도착했다. 대원별 인벤토리, 중복 방지, 수동 예약 뒤 회복제 자동 사용, Esc 처리 경로 및 정지도 확인했다.

숨김 Unity Edit Mode 10/10, Play Mode 6/7 통과. 합성 Shift+우클릭 이동 검증을 포함했다. 기존 `ActualRightClickAndEscapeWorkOnlyForActiveMember` 1건은 변경 전후 모두 합성 Esc 이후 남은 예약이 1개여서 같은 단언에서 실패했다. 새 통합 테스트의 취소 처리 호출은 통과했다. 실제 화면과 물리 입력은 미검증이다. QA48D 177개와 QA46F·45H·44G·43F 각 176개의 체크섬이 일치했다.

### CORE49F — 숨김 배치 Esc 입력 검증 수정

49E의 기존 Play 실패를 진단한 결과, 합성 Esc가 현재 키보드에 도달한 프레임에 `Application.isFocused=false`였다. 제품 단축키 처리부는 포커스 없는 입력을 의도대로 무시했다. 기존 테스트는 그 상태에서 취소되어 예약이 0개일 것으로 기대했으나, 실제로는 1개가 유지됐다.

테스트는 합성 키 입력이 현재 장치에 도달했는지 확인한다. 숨김 실행에서 포커스가 없으면 예약이 유지되는지 먼저 검증하고, 같은 입력을 포커스 있는 경우로 기존 단축키 처리부에 전달한다. 이후 기존 취소·미획득·재시도 단언과 Esc 비일시정지를 검증한다. 제품 입력 코드와 O/Esc/F10 규칙은 변경하지 않았다.

숨김 Unity Edit Mode 4/4, Play Mode 8/8 통과. 기존 실패 케이스, 혼합 물자 예약과 취소, 합성 Shift+우클릭 이동, 1인·8인 저장 복원 후 Esc, 가상 회복 취소, O 성장 창과 F10 일시정지 회귀를 포함했다. QA48D 177개와 QA46F·45H·44G·43F 각 176개의 체크섬이 일치했다. 실제 화면과 물리 입력은 미검증이다.

### QA49G — CORE49A~F Windows x64 내부 검수판

- 별도 제품명 `Task Force Game QA 49G`, 경로 `Game/Builds/TFQA49G`. 게임 기준 소스 `86b43fb6bee6daffda14df8d701dae30a89c75ce`, 실제 빌드 소스 `9cab7d583cf4f55fc7a4ca0b444dfee1b98be8cf`. `Docs/QA/TFQA49G`에 네 CMD와 한국어 안내를 보관한다. 04는 검수용 임시 9병과 선택이며 일반 계정·XP·해금·경기 저장을 기록하지 않는다.
- 숨김 Unity Edit Mode 47/47, Play Mode 17/17 통과. 일반 자동 습득 기본 OFF와 필터·이어하기, 대원별 회복제·수동 우선, 같은 병과 복사, 동명이인·구형 편성 프리셋, 포화·소멸 예약 건너뛰기, 49F Esc 포커스 재검증, Shift 이동, O/Esc/F10, 카메라·미니맵, 풍향 및 회수 예정 기능을 확인했다.
- 패키지 스모크 7/7 통과. 일반·임시 9병과 편성, 비전투 저장·이어하기, 샌드박스·목표 접근·탑승·정산, 편성 회복제 설정·실행·복사와 자동 습득 표시, 선택 성능 기록이 포함됐다. Windows PowerShell 기록 검토와 네 CMD 실행 인자 확인도 통과했다. `qa49g-94062452`의 합성 경계 기록은 바닥 983묶음·1,572개, 활성 NPC 0이며 숨김 FPS/GPU는 N/A였다.
- 47G의 실제 55분 1.301초는 이전 격리 비전투 진단 결과다. 장기 진단 재실행, 전투 포함 실시간 생존, 실제 화면·물리 입력·FPS/GPU는 이번 검증 범위에 포함되지 않았다.
- 패키지 177개 파일의 SHA-256을 확인했다. 목록 `8C807D303952808CAF961EE0F8CA0866AAD70E449E91FADE431C8A09A90E1E84`, 실행 파일 `87D5C08B532F525632680BDF1306A28104094E106528EB793B9E5519167B28FF`, 게임 DLL `A09973194A9D96B60859F2B3394C26531679CEFC2FCA960B4236072FDE4F7AAB`. QA48D 177개 및 QA46F·45H·44G·43F 각 176개 파일도 기존 체크섬과 일치했다. 로그와 XML은 `Game/Logs/TFQA49G-*`에 있다.

### CORE50A — 도감 기본 안내와 관련 항목 바로가기

일반 Map01에서 F10 → 도감 → 기본 안내 → 회복과 자원을 연다. 이미 발견한 HP·MP·스태미나 회복제, 성장, 단축키까지 최대 다섯 항목을 연결했다. 회복제의 명칭·수치는 기존 아이템 도감에서, 조작 문구는 현재 단축키 설정에서 읽는다. 뒤로 가면 이전 탭·페이지·선택 항목으로 돌아간다. 없는 대상과 미발견 항목으로의 이동은 거부한다.

숨김 Unity Edit Mode 6/6, Play Mode 6/6 통과. 격리 Map01에서 합성 F10 진입, 발견 전후의 링크, 두 단계 뒤로가기, 잘못된 대상, 한영 표시, 960×720·FHD·QHD 레이아웃 경계, 일시정지 시각·대원 선택 유지, O/Esc/F10 및 저시력 설정을 확인했다. QA49G와 이전 다섯 검수판의 체크섬이 일치했다. 실제 화면과 물리 입력은 미검증이다.

### CORE50B — Map01 그룹 구성 확인과 재지정·삭제

분대 바의 **그룹 관리**에서 1~0 슬롯의 등록 인원과 현재 선택 가능한 인원을 확인한다. 이름이 같은 대원은 분대 번호와 병과로 구분하고 활성·선택·비활성 상태를 표시한다. 슬롯을 고른 뒤 현재 선택으로 재지정하거나 그룹을 삭제할 수 있다. 기존 번호 버튼으로 그룹을 선택하며 여러 그룹에 같은 대원을 넣을 수 있다. 기존 경기 체크포인트의 대원 ID로 구성을 복원한다.

숨김 Unity Edit Mode 30/30과 최종 Play Mode 6/6 통과. 격리 1인·8인 Map01에서 동일 병과·동명이인, 겹치는 그룹, 비활성 후 소속 유지, 선택·재지정·삭제, 이어하기, 패널 위 합성 우클릭의 월드 명령 차단 및 HD/FHD/QHD 레이아웃 경계를 확인했다. 미니맵·카메라와 저시력 표시 회귀도 통과했다. 별도 숨김 합성 숫자키 및 단축키 재지정 시도는 통과 확인을 얻지 못했다. 숫자키 배정과 기존 입력 처리는 유지했다. 기획에 있는 그룹 연속 입력 카메라 이동은 기존 소스에서 구현을 확인하지 못했다. 실제 화면·물리 입력은 미검증이다. QA49G와 이전 다섯 검수판의 체크섬이 일치했다.

### CORE50C — 그룹 키 두 번과 초상화 더블클릭 카메라 이동

일반 Map01에서 그룹 키 첫 입력은 기존 방식으로 대원을 선택한다. 같은 키의 두 번째 유효 입력은 선택할 수 있는 그룹 대원의 평균 위치로 카메라만 옮긴다. 시간 창은 Unity Input System의 기존 다중 탭 설정을 사용한다. 재지정 키를 따르며 다른 번호, 빈 그룹, Ctrl 저장, 텍스트 입력과 포커스 상실을 구분한다. 분대 초상화 왼쪽 더블클릭은 Unity UI 클릭 횟수를 사용해 해당 선택 가능 대원으로 카메라만 이동한다. 기존 이동 명령, 월드 상태, 카메라 각도와 줌, 그룹 저장 형식은 유지된다.

50B의 합성 Ctrl+0 실패는 분리한 변경 전 재현에서 발생하지 않았다. 로그에서 포커스 없는 상태의 합성 키 입력이 기존 그룹 처리에 도달해 저장되는 것을 확인했다. 기존 재지정 검증은 숨김 창에서 포커스 가드 때문에 초기 키 등록 단계에서 실패했다. 49F처럼 같은 키 입력을 테스트에서 포커스 있는 처리 경로로 전달하고 기존 단언을 모두 유지해 통과시켰다.

숨김 Unity Edit Mode 34/34, 최종 Play Mode 10/10 통과. 그룹 연속 입력·초상화, 빈 그룹·만료·Ctrl·텍스트·비포커스·재지정, 기존 키 재지정, 1인·8인 그룹 UI와 저장 복원, 카메라·미니맵, O/Esc/F10을 확인했다. QA49G와 이전 다섯 검수판의 체크섬이 일치했다. 실제 화면과 물리 입력은 미검증이다.

### CORE50D — 대원 상세의 강화제 활성 효과

정상 Map01에서 대원 상세를 열면 활성화된 체력 강화제와 기동 촉진제의 남은 시간, 비중첩 상태, 현재 최대 HP 또는 현재 기본 보행 속도가 표시된다. 경기 타이머와 대원별 효과를 읽어 표시하며, 만료되면 해당 줄이 사라진다.

기존 수치를 유지했다. 체력 강화제는 최대 HP +150을 90초 적용하며 즉시 회복하지 않는다. 기동 촉진제는 이동 능력치 +0.2를 90초 적용한다. 두 아이템은 사용 0.5초, 스택당 최대 2개이며, 같은 효과를 다시 사용하면 시간이 갱신된다.

숨김 Unity Edit Mode 12/12, Play Mode 4/4 통과. 격리 Map01에서 취소 미소비, 즉시 HP 회복 없음, 시간 갱신·비중첩, 대원별 상태, 표시 갱신, 저장·이어하기 및 개별 만료 후 원래 값 복귀를 확인했다. 만료 경계는 테스트 시계로 진행했다. QA49G와 이전 다섯 검수판의 체크섬이 일치했다. 실제 화면과 물리 입력은 미검증이다.

### CORE50E — 물자 보관함의 회복제 중첩 한도 표시

정상 Map01 보관함의 수납·인출 목록에서 HP·MP·스태미나 회복제, 감염치료제와 두 강화제에 슬롯별 현재 수량과 한도를 함께 표시한다. 한도는 기존 아이템 정의에서 읽고, 실제 수납 가능 여부와 한 칸씩 옮기는 규칙은 기존 처리 경로를 따른다.

숨김 Unity Edit Mode 21/21, Play Mode 4/4 통과. 고정 시드 123의 일반 Map01에서 생성된 보관함과 스태미나 회복제를 줍고, 같은 회복제를 다시 주워도 중복 획득되지 않는지 확인했다. 회복제를 2/2로 수납한 뒤 저장·이어하기에서 동일 아이템 ID와 표시를 복원했고, 한 개 인출 시 1/2를 확인했다. 3분 30초 전에는 새 회차가 없었고 해당 경계에서만 진행됐다. 일반 지원 장비의 등급 구간 및 선택 관련 데이터 회귀를 Edit Mode에서 확인했다. 전체 품목과 총 생성 수량은 이 검증의 범위에 포함되지 않았다. QA49G와 이전 다섯 검수판의 체크섬이 일치했다. 실제 화면과 물리 입력은 미검증이다.

### QA50F — CORE50A~E Windows x64 내부 검수판

- 별도 제품명 `Task Force Game QA 50F`, 경로 `Game/Builds/TFQA50F`. 게임 기준 소스 `be7873714ef49e71583c7caff82235f4f77014e5`, 실제 빌드 소스 `5883b2998bfd3f54fc76b2a70223724c9f2d07ff`. `Docs/QA/TFQA50F`에 네 CMD와 한국어 안내를 보관한다. 04는 임시 9병과 선택이며 일반 계정·XP·해금·경기 저장을 기록하지 않는다.
- 숨김 Unity Edit Mode 69/69, Play Mode 22/22 통과. 도감 관계·뒤로가기, 그룹 관리·저장 복원·합성 숫자키 포커스·초상화 카메라, 가상 강화 효과와 보관함 수량, O/Esc/F10, 49A~D 선택 회귀를 확인했다. 테스트 실행 소스는 `68b2343`이며 최종 소스의 추가 변경은 패키지 점검에서 열린 대원 상세를 확인하고 필요 시 여는 부분이다.
- 최종 패키지 실행 7/7 통과. 일반·임시 9병과 편성, 관련 비전투 저장·이어하기, 샌드박스·목표 접근·탑승·정산, 도감·그룹·초상화·강화 표시·보관함, 선택 성능 기록을 확인했다. 첫 패키지 점검은 그룹 선택 뒤 닫힌 상세 화면을 전제로 표시를 검사해 실패했고, 점검 절차를 고친 뒤 최종 실행에서 통과했다. Windows PowerShell 기록 검토와 네 CMD 실행 인자도 확인했다.
- `qa50f-95627d97`의 합성 경계 기록은 바닥 983묶음·1,572개, 활성 NPC 0이며 숨김 FPS/GPU는 N/A였다. 47G의 실제 55분 1.301초 비전투 진단은 과거 결과로만 기록했다. 실제 화면 가독성·물리 입력·FPS/GPU·전투 포함 실시간 생존과 전체 품목은 미검증이다.
- 패키지 177개 파일의 SHA-256을 확인했다. 목록 `D969CCD8A83B66B4C564983CC601FD34F6202B859E05A70208950FC8A994A63D`, 실행 파일 `87D5C08B532F525632680BDF1306A28104094E106528EB793B9E5519167B28FF`, 게임 DLL `199A29EDFED13769F948B9F7A19AADBED75408B48A71E1FA948C274FAB856104`. QA49G·48D 각 177개 및 QA46F·45H·44G·43F 각 176개 파일도 기존 체크섬과 일치했다. 로그와 XML은 `Game/Logs/TFQA50F-*`에 있다.

### CORE51A — 회복·지원 물자 양도 대상 확인

일반 Map01 인벤토리의 양도 버튼에 편성 번호와 대원 이름을 함께 표시한다. Shift+드래그로 나눠 줄 수량을 확인하는 동안 받는 대원을 고정하고, 그 대원이 이미 가진 같은 아이템 수량을 보여 준다. 확정 때 기존 9m 거리와 가방·중첩 규칙에 더해 기존 지도 층 판정을 사용하며, 층이 다르면 해당 안내를 표시한다.

고정 시드 123의 격리 Map01에서 1인 편성, 8인 편성의 같은 병과·동명이인, 분할 취소, 거리 이탈, 다른 대원의 선점으로 원본 슬롯이 달라진 경우, 중복 확정 및 저장·이어하기의 아이템 ID 보존을 검사했다. 수용량과 정확히 9m인 경계는 Edit Mode에서, 같은 층 조건은 등록 층을 갖춘 별도 Map01Floors 씬에서 검사했다. QA50F·49G·48D·46F·45H·44G·43F의 파일 체크섬은 기존 목록과 일치했다. 수동 화면 가독성과 물리 입력은 미검증이다.

### CORE51B — Map01 장식 나무의 시드·이어하기 검증

GDD §7.1과 실제 Map01 레이아웃에서 기존 등록 지점당 일반 90%·감염 외형 10%를 확인했다. 실제 씬에는 장식 지점 1곳이 있으며, 안정 ID는 `6347a4a4a7394a1f860bc7bd55e39530`, 좌표는 `(-1040, 0, 770)`이다. 기존 생성 및 외형 복원 경로가 정상 동작해 운영 코드는 유지했다.

숨김 Unity Edit Mode 4/4, Play Mode 8/8(기본 4건, 동일 시드 재실행 2건, 다른 시드 2건). 시드 123의 두 실행은 일반 외형, 시드 15는 감염 외형을 선택했다. 실제 메뉴에서 저장·이어하기 후 같은 ID·좌표 및 렌더러 표시가 유지됐고, 나무 기록이 없는 합성 저장은 이어하기 후에도 제작 기본 외형을 사용했다. 등록 지점을 가로지르는 NavMesh 경로도 새 경기와 이어하기에서 기존 경로와 같았다. QA50F의 177개 파일이 기존 SHA-256 목록과 일치했다. 프레임의 최종 외형과 실제 몬스터 공격은 미검증이다.

### CORE51C — 조명기구 상태 표시

일반 Map01 조명기구 상세의 기존 HP·MP 줄에 켜짐, 꺼짐, 충전 중 상태를 표시한다. MP가 0이면 자동으로 꺼지고 켜기 버튼을 사용할 수 없다. 기존 충전으로 MP가 돌아오면 버튼이 다시 활성화된다. 상태 표시는 설치물 자체에서 읽으며, 기존 회수 조건과 조명의 게임 효과, 저장 형식을 유지했다.

숨김 Unity Edit Mode 2/2, Play Mode 1/1 통과. 격리 Map01에서 대원 2명이 각각 설치한 조명기구의 개별 ID와 상태, 켜기, 고갈·자동 꺼짐, 충전 후 조작 가능 상태, 실제 메뉴 저장·이어하기 및 한 기구의 회수와 아이템 ID 보존을 확인했다. 시간 경계는 테스트에서만 가속했다. QA50F 177개 파일의 기존 SHA-256을 확인했다. 수동 조작과 실제 화면 렌더링은 미검증이다.

### CORE51D — 귀환 보고서의 선택형 추모 페이지

부분 탈출·실패 결과와 계정의 해당 경기 이력에서 추모 페이지를 선택해 열 수 있다. 기존 개인 기록 카드의 번호·저장 ID·이름·병과와 해당 경기의 기록을 사용한다. 미탈출과 기록상 사망을 구분하며, 이전 기록에 값이 없으면 기존 기록 카드의 대체 표기를 사용한다. 전원 귀환에는 진입 버튼이 나타나지 않는다. 표시 옵션에서 버튼을 숨길 수 있으며, 기존 계정·정산·대원 상태나 경기 저장 형식은 그대로다.

숨김 Unity Edit Mode 9/9, Play Mode 5/5 통과. 합성 기록의 사망·미탈출 구분, 1인 실패 및 8인 동명이인 부분 귀환, 메뉴 저장·이어하기, 전원 귀환, 선택 열람, 설정 저장과 중복 정산 방지를 확인했다. HD·FHD·QHD는 캔버스 및 컨트롤 경계를 계산해 확인했다. QA50F 177개 파일 SHA-256 일치. 실제 사망·공격 시뮬레이션과 수동 화면·입력은 미검증이다.

### CORE51E — 계정 경기 이력 비교

경기 이력에서 비교를 눌러 현재 기록을 A로 지정하고, 다른 기록으로 이동해 B를 선택한다. 두 열에 경기 생존 시간, 탈출 인원·비율, 아군 HP 회복량 전체·편성 대원당 값을 표시한다. 회복량은 기존 팀 기록을 사용하며 자료가 없으면 미확인으로 표시한다. 두 기록의 맵·모드·난이도·버전이 다르면 비교 주의를 표시하고, 같은 경기의 중복 선택은 거절한다. 비교 화면은 결과 및 계정 정산을 변경하지 않는다.

기존 앱 버전은 여러 변경에 걸쳐 동일하므로 밸런스 버전으로 간주하지 않는다. 새 Map01 생존 경기는 독립 밸런스 버전 `map01-balance-1`을 기록하고 동일 버전에서의 이어하기에 유지한다. 버전 정보가 빠졌거나 현재 밸런스와 다른 저장을 이어한 경기에는 동일 조건 판정을 부여하지 않는다. 실제 밸런스가 변경되는 개발 단계에서 이 버전을 갱신한다.

숨김 Unity Edit Mode 10/10, Play Mode 3/3 통과. 격리된 1인·8인 정상 경기 기록의 복원과 비교, 동일 기록 거절, 난이도·버전 차이와 구형 기록 경고, 대원당 회복량, 프로필 바이트 보존, 추모 페이지 회귀를 확인했다. HD·FHD·QHD 화면 경계는 계산해 확인했다. QA50F 177개 파일의 기존 SHA-256을 검증했다. 실제 화면과 물리 입력은 미검증이다.

### CORE51F — 계정 해금 목표 즐겨찾기

메인 메뉴 도감의 공개 병과 및 특성 상세에서 목표를 최대 3개 지정한다. 프로필 개요에 등록한 목표와 현재 영구 XP·필요 XP·남은 XP, 또는 기존 병과별 헬 난이도 클리어 조건을 표시한다. XP 충족 상태와 실제 해금 완료 상태를 구분하고, 완료된 목표도 사용자가 직접 해제할 때까지 유지한다. 목표를 지정해도 XP, 구매, 해금, 보상, 경기 이력은 그대로다. 등록된 해금 스킨은 현재 없으며 도감은 기존 준비 중 안내를 유지한다.

구형 프로필은 목록을 비워 두고, 신규 지정 항목은 계정에 안정 ID로 보존한다. 기존 ID의 조건을 확인할 수 없으면 미확인으로 표시한다. 숨김 Unity Edit Mode 5/5, Play Mode 2/2 통과. 격리 프로필로 중복·4번째 제한, 해제·저장 복원, XP 부족·충족·해금 완료, 기존 클리어 조건과 미확인 목표, 한영 HD·FHD·QHD의 UI 경계를 확인했다. QA50F 177개 파일의 SHA-256을 재확인했다. 실제 사용자 화면과 물리 입력은 미검증이다.

### QA51G — CORE51A~F Windows x64 내부 검수판

- 실행 폴더 `Game/Builds/TFQA51G`, 별도 제품명 `Task Force Game QA 51G`. 기준 게임 소스 `86c37596f340020e75d37116e20130523a45541a`, 실제 빌드 소스 `8cbd18f837aae77485329a019706b0fdacfa204f`. `Docs/QA/TFQA51G`에 일반 실행, 성능 기록, 기록 검토, 임시 9병과 선택 CMD 및 한국어 안내를 보관한다.
- 숨김 Unity Edit Mode 91/91, Play Mode 36/36 통과. 물자 양도, 장식 나무의 시드와 저장, 조명기구, 미귀환 카드, 계정 경기 비교, 해금 목표 및 선택된 49A~F·50B/C·O/Esc/F10·카메라·미니맵 회귀를 검증했다. 이 테스트 이후 변경은 QA 런처 파일명과 새 패키지 스모크의 체크포인트 준비에 한정했다.
- 최종 패키지 실행 8/8 통과. 일반·임시 9병과 편성, 저장·이어하기, 비전투 샌드박스·목표·탑승·정산, QA50F UI, QA51G UI 및 선택 기록을 검증했다. 임시 9병과 경로는 일반 계정·XP·해금·경기 저장을 기록하지 않는다. 초기 시도에서 한글 런처 이름과 나무 체크포인트 스모크 준비를 수정했다. Windows PowerShell 기록 검토는 최종 빌드의 기록 경로를 지정해 통과했고 네 CMD 인자를 확인했다.
- `qa51g-101b96e2` 기록의 바닥 물자는 983묶음·1,572개, 활성 NPC 0. 숨김 FPS/GPU는 N/A다. 47G의 실시간 55분 1.301초 비전투 결과는 이전 기록이며 재실행하지 않았다.
- 패키지 177개 파일의 SHA-256을 검증했다. 목록 SHA-256 `5EFC13B90066A27E9C23B7C6218AFBB1C8655FF2A20126C89C308F601C719CA5`, 실행 파일 `87D5C08B532F525632680BDF1306A28104094E106528EB793B9E5519167B28FF`, 게임 DLL `2761AB57A90B7D6D01E660113E1D8AECCDD85CA2CF73531C9FA9686D96267DAA`. 이전 QA50F·49G·48D 각 177개, QA46F·45H·44G·43F 각 176개 파일의 체크섬은 기존 목록과 일치했다.
- 실제 화면 가독성, 물리 입력, 실제 FPS/GPU, 전체 아이템, 전투 포함 실시간 생존은 미검증이다. 로그와 XML은 `Game/Logs/TFQA51G-*`에 있다.

## CORE-52A Map01 화면·카메라 검수

- 숨김 Unity D3D11 Play Mode 1/1, 실제 FHD/QHD PNG 6컷. 기본 RTS 대원 본체 8–12 px, 최대 근접 8° 77–103 px. 8인 조명기구 상세가 구조선 안내 일부를 가리는 현상 확인. 측정 조건과 [원본·수치](QA/TFCORE52A/README.md).

## CORE-52B Map01 시작 카메라

- 신규 경기 기본 직교 크기 65 → 24, 시작 초점은 편성 중앙. 같은 초점에서 FHD 대원 본체 9 → 24 px, QHD 8인 화면에서 대표 대원 33 px. 8명 화면 포함 확인. Play Mode 10/10, Edit Mode 7/7. [실제 PNG와 측정값](QA/TFCORE52B/README.md).

## CORE-52C 구조선·기상 HUD 겹침

- 설치물 상세를 미니맵 제목 위로 옮김. 8인 구조선 안내와 FHD 360×105.6 px, QHD 480×140.8 px 겹침을 실제 렌더에서 0으로 확인. Play 10/11, Edit 20/20. Map01Floors 지역 경고 1건은 변경 전에도 동일 실패. [전후 PNG와 수치](QA/TFCORE52C/README.md).

## CORE-52D Map01Floors 지역 기상 경고

- 수정 전 `RadioAndMinimapUseSeparateLeadTimesAndRetainTheForecastOnRestore`는 590초의 복원 경계에서 `Regional Weather Alert`가 없어 실패했다. Map01Floors에는 지역 기상과 라디오가 있지만 구조선이 없어 상설 미니맵을 생성하지 않는다. 미니맵 도입 시 경고 문구의 생성과 갱신도 같은 조건에 들어갔다.
- 지역 경고 문구를 미니맵의 생성 조건에서 분리했다. 기존 첫 기상 즉시 안내, 60초 전 라디오 예고, 10초 전 지역 경고를 같은 테스트에서 검증했다. 복원 경계는 시간을 멈춘 상태로 확인해 재난 효과를 진행시키지 않았다.
- 숨김 BelowNormal D3D11 Play Mode 11/11, Edit Mode 20/20. 정상 Map01 1·8인 기상 저장/이어하기, O·Esc·F10, 미니맵, 저시력 설정과 설치물 겹침 회귀를 포함했다. 52D 설치물 렌더 검증의 경계 TSV는 [52C 결과](QA/TFCORE52C/after-layout.tsv)와 바이트 단위로 동일했다. 로그는 `Game/Logs/TFCORE52D-{PlayMode,EditMode}.{log,xml}`이다. QA51G 등 기존 검수판 8개와 등재 파일 1,412개 SHA256을 확인했다.

## QA52E Windows x64 카메라·HUD 검수판

- `Game/Builds/TFQA52E`에 별도 제품명 `Task Force Game QA 52E`로 패키징했다. 빌드 소스 `2f812b5cce4c48460c1c730ac3475eebffa8dca2`, 게임 기준 `e4b6b15138f47e0df9033e3417ace94346b4f517`. 01 일반·02 성능 기록·03 기록 검토·04 임시 9병과 실행을 포함한다. [한글 실행 안내](QA/TFQA52E/README.md)
- 숨김 BelowNormal Edit 32/32, Play 14/14, 패키지 8/8. 일반·임시 9병과 메뉴, 격리 저장·이어하기, 기존 QA51G UI, 8인 카메라·설치물·구조선·기상, 옵트인 기록과 PowerShell 검토를 확인했다. 실제 패키지 D3D11 QHD 캡처에서 10초 지역 경고가 라디오 아래에, 설치물 상세가 미니맵 위에 표시됐다. [패키지 원본 QHD](QA/TFQA52E/Packaged-QHD.png)
- SHA256 등재 178개, 목록 포함 179개. 목록 SHA256 `F2144E858E8122D872F5B0CA18B063C753976F5D4E7F60D49DBC15FDC7B078B5`. 기존 8개 QA 목록과 등재 1,412개가 일치했다. 47G 실시간 비전투 55분은 과거 결과다. 실제 물리 입력·사용자 화면·FPS/GPU·전투 포함 실시간 생존은 미검증이다.

## CORE-53A Map01 비전투 프레임 표본

- 숨김 BelowNormal D3D11 Play Mode 1/1. 1·8인 FHD/QHD 각 48개, 총 192개 CPU Main Thread·오프스크린 벽시계 표본. GPU 요청별 시간은 N/A. 실제 FPS와 전투 성능은 미측정. 기존 QA 9개 체크섬 일치. [HUD 원본과 수치](QA/TFCORE53A/README.md).

## CORE-53B GPU 타이밍 API 확인

- 숨김 D3D11 Play Mode 1/1. 1·8인 FHD/QHD에서 FrameTimingManager가 새 프레임 타임스탬프와 양수 CPU를 192/192 반환했으나 GPU는 모두 0, 유효 GPU 표본 0으로 N/A. 실제 플레이 FPS는 미측정. [API 응답과 CPU 수치](QA/TFCORE53B/README.md).

## CORE-53C 미니맵 우클릭 일반 이동

- GDD §10의 조작 규칙을 반영했다. 좌클릭은 카메라를 옮기고, 우클릭은 미니맵 좌표를 기존 NavMesh 지면으로 변환해 현재 선택 대원의 일반 이동을 요청한다. 지도 바깥·테두리·비보행 지면과 포커스가 없는 상태, 일시정지·모달·조작 중에는 이동을 시작하지 않는다. 두 버튼은 미니맵 뒤 월드 입력으로 전달되지 않는다.
- 숨김 BelowNormal Play Mode 5/5, Edit Mode 20/20. 실제 Map01의 합성 1·8인 편성에서 HD/FHD/QHD 오프스크린 UI를 사용해 좌우 경로, 선택 ID, 비선택 대원 미이동, 비보행 클릭 시 기존 경로 유지, 일시정지·정지·기존 이동을 검증했다. O·Esc·F10과 카메라 저장·이어하기 회귀를 포함했다. 실제 화면과 물리 입력은 미검증이다. QA52E를 포함한 기존 검수판 9개와 등재 파일 1,590개 체크섬이 일치했다.

## 후속 HUD 디자인 수용 기준

- 8인 편성에서 구조선·기상 경고·일반 설치물 상세를 동시에 표시하고, 720p 큰 글자 설정과 QHD를 비교해 글자 잘림, 패널 겹침, 클릭 영역 간섭이 없는지 확인한다.

## CORE-53D 개인 지도 메모

- Map01 미니맵 옆 **지도 메모**에서 지점을 선택하고 이름·색상·아이콘을 지정해 추가·수정·삭제할 수 있다. 편집 중에는 지도 지점 선택만 허용하고, Esc로 미저장 편집을 닫는다. 기존 좌클릭 카메라와 우클릭 일반 이동은 편집기를 닫으면 그대로 사용할 수 있다. 메모는 사용자가 지정한 좌표만 담고 연결된 게임 개체나 이동 명령을 만들지 않는다.
- 고정 목록 UI는 5칸, 이름은 기존 카메라 북마크와 같은 24자 한도를 적용했다. 경기 저장에 ID·좌표·이름·색상·아이콘을 선택 필드로 기록하며, 기존 저장에 해당 필드가 없으면 빈 목록으로 불러온다.
- Windows 숨김 BelowNormal Play Mode 7/7, Edit Mode 28/28. 정상 Map01 합성 1·8인에서 추가·수정·삭제와 저장·이어하기 시 ID 유지, 클릭 차단과 Esc, 기존 미니맵 카메라·일반 이동 및 O/F10, 120% UI HD/FHD/QHD 배치를 확인했다. QA52E 등 기존 9개 검수판과 등재 파일 1,590개의 체크섬이 일치했다. 실제 화면 렌더 및 물리 입력은 미검증이다. 로그는 `Game/Logs/TFCORE53D-Checks.*`, `Game/Logs/TFCORE53D-EditMode.*`에 있다.

## CORE-53E 미니맵 표시 옵션

- 표시 설정 하단에 미니맵·아군·개인 메모·공개 임무/구조선·기상 필터를 모았다. 개인 메모 필터는 표식만 숨기며 편집과 경기 저장 상태를 유지한다. 새 설정과 구형 설정의 메모 표시 기본값은 기존 표시와 일치하도록 켜짐이다.
- 필터와 별도로 구조선 카드와 지역 기상 경고를 표시한다. 현재 미니맵에 일반 설치물 표식 레이어는 없으며, 기존 아군 물자 목록과 설치물 상세는 별도 UI에서 제공한다.
- 숨김 BelowNormal Edit Mode 22/22, Play Mode 9/9. 합성 정상 Map01의 8인 편성에서 전체 필터 끄기·복원, 긴급 안내, 메모 ID 보존, 입력 격리를 확인했다. HD/FHD/QHD의 120% 설정 배치와 한영 필터 문구 너비를 검사했다. QA52E 등 기존 9개 묶음과 등재 파일 1,590개의 체크섬이 일치했다. 실제 화면 렌더 및 물리 입력은 미검증이며, 로그는 `Game/Logs/TFCORE53E-{PlayMode,EditMode}.*`에 있다.

## CORE56A O 성장 창의 대원별 투자 상태

- O 성장 창에 선택 대원 이름, 레벨, AP, SP를 함께 표시한다. 스킬 투자 버튼은 기존 조건에 따라 필요한 레벨, SP 부족, 최고 단계를 표시한다. Q/W/E/R 슬롯은 정의가 비어 있거나 레지스트리에서 실행 비활성으로 표시된 경우 따로 표기한다. 기존 투자 조건과 저장 형식은 유지한다.
- Windows 숨김 BelowNormal에서 Edit Mode 3/3, Play Mode 2/2 통과. 편성 QA 격리와 9병과 36개 슬롯의 정의 상태, 합성 O 키와 포커스, 정상 Map01에서 두 의무장교의 개별 레벨·AP·SP·회복 투자 및 메뉴 저장·이어하기를 확인했다. 실제 화면과 물리 키, 새 패키지에서의 QA 04 실행은 미검증이다. 검증 결과는 `Game/Logs/TFCORE56A-{EditMode,PlayMode}.xml`에 있다.

## CORE56B 알파팀 접촉 및 구조선 상태

- Map01 목표 카드에 알파팀 접촉 확인을 계속 표시한다. 구조선 위치가 공개된 뒤에는 기존 구조선 상태에 따라 접근 중 또는 탑승 가능을 한 줄로 표시한다. 기존 목표 위치 공개 범위, 접촉 완료 판정, 구조선 시간, 저장 형식과 정산은 유지한다.
- Windows 숨김 BelowNormal Edit Mode 9/9, Play Mode 5/5. 합성 정상 Map01에서 접촉 전 접근 예약과 접촉 완료 후 대기 상태를 각각 메뉴로 저장·이어하기 했다. 구조선 공개 전 상태, 45분 공개, 50분 탑승, 결과에 알파팀 완료 ID 1건과 이력 1건 기록을 확인했다. 테스트가 접촉 처리와 같은 프레임에 이전 HUD 문구를 읽던 문제는 다음 프레임을 기다리도록 교정했다. 실제 화면·물리 입력·실시간 50분 진행은 미검증이다. 검증 로그는 `Game/Logs/TFCORE56B-{EditMode,PlayMode}.xml`에 있다.

## CORE56C 회복·지원 소모품 수량 선택 중 정리 보호

- F1~F5에서 회복제 또는 체력·기동 강화제의 분할 수량을 선택하는 동안 정리 버튼을 잠근다. 수량 확인이나 취소를 하면 기존 정리 기능을 다시 쓸 수 있다. 스택 한도, F6~F8, 저장 형식과 아이템 사용 규칙은 유지한다.
- Windows 숨김 BelowNormal Edit Mode 2/2, Play Mode 3/3. Map01에서 에너지 회복제 3개를 세 칸에 나눈 뒤 정리 버튼으로 최대 스택 3개로 합쳤고, 메뉴 저장·이어하기에서 세 개의 인스턴스 ID와 체력 강화제 ID를 확인했다. 체력 강화제 사용 중 정리 요청은 사용 슬롯을 유지했고, 사용 취소 후 수량은 보존됐다. 수용 공간과 구형 초과 스택 보존, 1·8인 양도 회귀도 확인했다. 실제 화면·물리 입력과 기존 빌드 바이너리 전체 재해싱은 미검증이다. 결과는 `Game/Logs/TFCORE56C-{EditMode,PlayMode}.xml`에 있다.

## CORE56D F 도약 결과 안내

- 일반 F 도약의 착지 거부, 재사용 대기, 착지 완료를 기존 상태 줄에 표시한다. 일반 도약 9m와 재사용 대기 2.5초, 정찰 R의 50/60/70/80m 범위와 별도 층간 착지 조건을 유지한다. 맵, 지형 및 저장 형식은 유지한다.
- Windows 숨김 BelowNormal Edit Mode 1/1, Play Mode 6/6. 정상 Map01 1층과 격리된 2층 같은 층 도약, 막힌 착지, 일반 도약의 재사용 대기와 이어하기, 정찰 R의 상승·하강·범위·취소, 일반 계단 보행을 확인했다. 숨김 창에서 포커스가 없어 Esc 테스트 2건이 처음에 입력을 거부했다. 실제 입력 라우터에 포커스 있음·없음을 각각 전달해 방어 조건과 취소를 검증했다. 실제 화면과 물리 입력은 미검증이다. 로그는 `Game/Logs/TFCORE56D-{EditMode,PlayMode}.xml`에 있다.

## CORE57A Map01 고정 지원 물자 획득 경로

- Map01 7개 지역 중 시작기지·연구소·도심 병원·산업 물류·삼림·항만의 지원 물자 9묶음(13개)이 기존 지점과 층에서 생성되고 시작 지점과 보행 가능한 NavMesh로 이어짐을 확인했다. 일곱 번째 지역에는 이 범위의 확정 지원 품목이 없다. 기존 위치·수량·115/115/125회 생성 정책을 유지한다.
- 고정 회복제와 일반 지원 설치물은 기존 거리 안이라도 장애물이나 끊긴 NavMesh 너머에서는 즉시 획득할 수 없다. 우클릭 예약은 기존 접촉 가능 지점으로 접근하며, 이어하기 때 저장된 접근 지점의 접촉 조건을 다시 확인한다. 회차 생성 물자와 기존 저장 형식은 유지한다.
- Windows 숨김 BelowNormal Edit Mode 2/2, Play Mode 3/3. 실제 시작기지 치료제에 합성 장애물을 두고 근처 줍기와 직접 획득이 차단됨을 확인했다. 합성 장애물을 치운 뒤 실제 우클릭으로 보행 접근을 예약해 저장·이어하기 했고, 치료제 인스턴스가 같은 ID로 한 번만 이동했다. 도심 병원 외부 경로와 이미 획득한 고정 물자의 재생성 방지도 확인했다. 물리 입력, 실제 화면, 9묶음 각각의 수동 획득은 미검증이다. 로그는 `Game/Logs/TFCORE57A-{EditMode,PlayMode}.xml`에 있다.

## CORE57B 설치형 지원 물자의 직접 접촉

- 물자 보관함의 열기·입출고와 휴식 지점·야전 의료소·보관함 회수는 기존 9m 및 같은 층 조건에 더해 직접 연결된 NavMesh와 장애물 없는 접촉을 확인한다. Map01에서 지면과 구운 NavMesh의 높이 차는 기존 도약과 같은 표본 허용 범위로 처리한다. 진행 중 접촉이 끊긴 회수는 취소하며, 저장·이어하기에서도 접촉 조건을 재검사한다.
- 기존 HP 90% 이상, 빈 보관함, 2초 회수, 설치 시간, 자동 반경 회복, 수리·발전기·기타 설치물 동작을 유지한다.
- Windows 숨김 BelowNormal Edit Mode 2/2, Play Mode 4/4. 보관함 패널 열기와 입출고, 장애물 생겼을 때 패널 닫힘과 진행 중 회수 중단, 휴식 지점·야전 의료소의 회수 차단과 반경 회복 유지, 정상 접촉 회수의 이어하기와 아이템 ID 보존을 확인했다. 실제 화면과 물리 입력은 미검증이다. 로그는 `Game/Logs/TFCORE57B-{EditMode,PlayMode}.xml`에 있다.

## CORE57C 대원 간 지원 물자 양도 경로

- F1~F5의 일반 회복제·지원 물자 양도는 기존 9m·같은 층 조건과 함께 직접 연결된 NavMesh와 장애물 없는 경로를 확인한다. 분할 수량 입력 중 받는 대원이 이동하거나 통로가 막히면 확인 버튼에 거리·층·경로 상태를 표시한다. 선택 대원이 바뀌면 기존 분할 요청을 닫으며 실행 직전에도 대상·원본 아이템·경로를 다시 확인한다.
- Windows 숨김 BelowNormal Edit Mode 2/2, Play Mode 4/4. 격리 Map01에서 같은 이름의 받는 대원 구분, 합성 장애물 차단과 재개, 거리 초과, 선택 변경, 수량·중첩과 아이템 ID 저장·이어하기를 확인했다. 복층 검수 맵에서 다른 층 양도 거절을 확인했다. 실제 화면과 물리 입력은 미검증이다. 로그는 `Game/Logs/TFCORE57C-{EditMode,PlayMode}.xml`에 있다.

## CORE57D 아군 직접 지원의 접근 복원

- 이어하기에서 아군 접촉형 지원 명령의 저장된 접근 지점을 대상의 현재 위치, 기존 스킬 범위, 같은 층과 직접 보행 경로로 재검사한다. 지점이 유효하면 기존 이동을 이어가고, 장애물 등으로 유효하지 않으면 같은 지원 명령과 대상 ID로 접근 지점을 다시 찾는다. 기존 1m, HP·MP·재사용 대기·준비 시간 및 저장 형식을 유지한다.
- Windows 숨김 BelowNormal Edit Mode 3/3, Play Mode 5/5. Map01 의무장교 E의 정상 접근과 가로막힌 저장 접근 지점, 취소·미소비, 같은 액션 ID·아군으로 1회 완료를 확인했다. 기존 W 회복 및 저장 중 R 준비·완료도 검증했다. 장애물은 게임 장면의 합성 테스트용이며 실제 입력·화면은 미검증이다. 로그는 `Game/Logs/TFCORE57D-{EditMode,PlayMode}.xml`에 있다.

## CORE58A 블리자드 이어하기의 이동 속도 복원

- 블리자드 저장을 이어 하면 대원 상태의 보행 속도는 29m/s였는데 NavMeshAgent에는 맑은 날 속도 30m/s가 남았다. 저장된 기상을 대원 이동 상태보다 먼저 복원하여 같은 프레임부터 실제 보행 속도를 맞췄다. 모닥불 100m·180초·HP +1.5/s와 비중첩, 기상 수치 및 독립 풍향 주기는 유지한다.
- Windows 숨김 BelowNormal Edit Mode 2/2, Play Mode 4/4. 변경 전 새 회귀 테스트에서 29m/s 기대 대비 30m/s를 재현했다. 수정 후 블리자드 이어하기 즉시 29m/s, 종료 후 30m/s, 모닥불 2개 중첩 방지, 종료 시 HP 보너스와 HUD 상태 전환, 남은 수명 및 기존 MP 회복 유지와 풍향 회귀를 확인했다. 실제 화면과 물리 입력은 미검증이다. 로그는 `Game/Logs/TFCORE58A-{EditMode,PlayMode}.xml`에 있다.

## CORE58B 낮·밤 전환과 조명기구 충전 표시

- 조명기구가 299.5 MP에서 충전 중인데 상세창에 300/300으로 보이던 문제를 수정했다. 실제 최대치에 도달하면 300/300을 표시한다. 기존 낮 180초·밤 420초 주기와 조명 충전·소비·자동 꺼짐은 그대로 적용된다.
- Windows 숨김 BelowNormal에서 수정 전 재현 1건 실패, 수정 후 Edit Mode 2/2 및 Play Mode 2/2 통과. 격리 Map01에서 낮→밤 경계의 조명 표시, 야간 이어하기, 두 설치물의 개별 상태·MP와 설치/휴대 중첩 복원을 확인했다. 사용자 화면과 물리 입력은 확인하지 않았다. 로그는 `Game/Logs/TFCORE58B-{baseline-PlayMode,EditMode,PlayMode}.xml`에 있다.

## CORE59A 공병의 일반 지원 설치물 수리 이어하기

- 공병 군사훈련 2단계 B→W의 진행 중 저장을 발전기·조명기구·모닥불·물자 보관함·간이 휴식 지점·야전 의료소에 연결했다. 수리 중인 대원과 설치물 ID를 기록하고, 이어하기에서 기존 훈련·거리·층·HP·MP 조건을 다시 검사한다. 저장 시점의 HP·MP로 계속하며 초당 설치물 HP +50과 대원 MP −1을 적용한다.
- Windows 숨김 BelowNormal Edit Mode 1/1, Play Mode 3/3. 격리 Map01에서 공병의 투자 전 잠김, B→W 발전기 수리, 수리 중 복구 저장, 수동 저장 뒤 Continue의 대원·설치물 ID와 HP·MP 이어짐, Esc 취소 후 자연재생만 유지, 1인·8인 발전기 설치·충전·회수 회귀를 확인했다. 첫 Play 실행에서 Continue 직후 입력 차단 프레임에 Esc를 호출해 실패했으며, 입력이 열린 프레임에서 재검증했다. 로그는 `Game/Logs/TFCORE59A-EditMode.xml`, `Game/Logs/TFCORE59A-Verified-PlayMode.xml`에 있다.

## CORE59B 공통 자가 응급치료 해금 전 명령 차단

- 9병과가 공유하는 B→Q 자가 응급치료는 군사훈련 1단계 투자 전 즉시 사용과 Shift 예약 모두를 잠김으로 돌려보낸다. 실행 중인 이동과 기존 예약을 유지하고 MP와 재사용 대기시간을 소모하지 않는다. 투자 후 기본 HP25·MP20·재사용 30초 및 저장 복원에는 기존 정의를 사용한다.
- Windows 숨김 BelowNormal에서 수정 전 Play 테스트가 잠김 대신 예약됨으로 실패했다. 수정 후 Edit Mode 13/13, Play Mode 3/3 통과. 미해금 즉시 입력의 이동 유지, 미해금 Shift 입력의 예약 차단, 훈련 후 사용과 재사용 대기 복원, 기존 특급전사 이동·스태미나 및 의료 지식·통신 숙련 MP 회귀를 확인했다. 로그는 `Game/Logs/TFCORE59B-{baseline-PlayMode,EditMode,PlayMode}.xml`에 있다.

## CORE59C 통신병 E 일반 지도·물자 탐색

- O 성장창에서 해금한 E로 지도 지면을 지정하면 반경 500/600/700/800m의 일반 물자 표식과 미니맵 범위를 30초 유지한다. 기본 MP 40, 재사용 60초다. 기존 지면 선택과 지도 경계를 사용하며, 재사용 대기 중이거나 선택을 취소한 경우 추가 비용과 영역이 발생하지 않는다.
- 영역 ID·소유자·위치·반경·잔여 시간을 별도로 저장하고, 이어하기에서 정의와 지도 경계를 확인한다. 기존 저장에 영역 목록이 없으면 빈 목록으로 읽는다. W 타워 HP 250·시전 1.5초·통신병당 1개는 GDD v162 승인값을 문서에 반영했다.
- Windows 숨김 BelowNormal Unity Edit Mode 5/5, Play Mode 2/2. 네 등급 데이터, 9병과 슬롯 표시, 격리 Map01의 O 투자·취소·지도 밖 거절·재사용 제한·일반 물자 경계·미니맵 컴포넌트·남은 시간과 이어하기를 확인했다. 공통 자가 응급치료 회귀도 통과했다. 초기 실행에서 W YAML 필드와 새 미니맵 CanvasRenderer 누락을 발견해 수정했다. 로그는 `Game/Logs/TFCORE59C-Verified-{EditMode,PlayMode}.xml`에 있다. 물리 입력과 실제 화면 렌더는 미검증이다.

## CORE59D 통신병 W 지원 타워 설치와 저장

- GDD v162의 지원 타워 HP 250, 설치 시전 1.5초, 통신병당 활성 1개 제한을 적용했다. 1m 이내의 기존 지면·자리 판정, 기본 MP 30·재사용 60초, 단계별 범위·수명 및 중복 시 최고 재사용 감소율을 사용한다. 설치 완료 시에만 자리와 MP를 사용하며, 제한에 걸리면 기존 타워와 빈 설치 지점을 유지한다.
- 설치 중에는 기존 대원 행동 저장을, 완료한 타워는 고유 ID·소유자·위치·HP·남은 시간을 복원한다. HP 필드가 없던 저장은 250으로 초기화한다. 이전 저장에 남은 복수 타워는 각자 만료할 때까지 유지하고, 활성 타워가 있는 동안 새 배치를 거절한다. 기존 임시 표시와 만료 방식을 유지한다.
- Windows 숨김 BelowNormal Unity Edit Mode 2/2, Play Mode 3/3. 격리 Map01에서 1m 밖 거절, 설치 중 취소 시 무소모, 시전 중 저장·이어하기, 타워 250 HP 생성 및 합성 175 HP와 HP 필드 없는 저장 복원, 동일 대원의 추가 설치 거절, 두 대원의 지원 범위 비중첩·만료를 확인했다. E 일반 보급 탐색 저장 회귀도 통과했다. 로그는 `Game/Logs/TFCORE59D-{EditMode,PlayMode}.xml`에 있다. 실제 화면·물리 입력과 복수 타워가 들어 있는 구형 저장의 이행은 미검증이다.

## CORE59E 집단 응급처치 명령 검증과 기획 동기화

- 의무장교 B→W 집단 응급처치는 군사훈련 4단계 이전에 즉시 사용과 Shift 예약을 거절한다. 해금 후 즉시 사용에서 대상 없음, 재사용 대기, MP 부족, 행동 불가를 기존 이동·예약 취소 전에 검사한다. 해금 후 Shift 예약은 실행 시점에 기존 조건을 다시 확인한다. 치료술 숙련의 기존 HP +20%, 집단 응급처치 반경 30m·기본 HP40·MP60·재사용 90초 및 상태 해제 규칙은 유지한다.
- 기획실 GDD v167·ITEM_DESIGN v4의 의료 키트 즉시 사용, 변이 박쥐 방어 5, 지정 웨이브의 LV1~3 수량 30% 대체와 LV4 균등 선택을 저장소 GDD의 해당 항목에 반영했다. LV1~3 정수 처리 규칙은 미정이며 실제 아이템 사용 시간과 몬스터 생성은 후속 작업이다.
- Windows 숨김 BelowNormal Unity Edit Mode 4/4, Play Mode 2/2. 수정 전 잠긴 B→W가 Shift 예약으로 들어가는 것을 재현했다. 수정 후 잠김·치료 불필요·재사용 대기와 이동 유지, 실제 HP48·경상 해제·MP60 사용, 훈련 4단계·이동·재사용 대기 이어하기를 확인했다. 최초 재실행에서 고정 테스트 좌표가 저장 복원 허용 범위를 벗어나 NavMesh 표면에 맞춰 재검증했다. 로그는 `Game/Logs/TFCORE59E-baseline-PlayMode.xml`, `Game/Logs/TFCORE59E-EditMode.xml`, `Game/Logs/TFCORE59E-Verified-PlayMode.xml`에 있다.

## CORE60A Map01 LV1 정규 지상 생성 후보

- 감염 고라니와 감염 쥐 군집을 기존 정의로 정규 지상 생성에 등록했다. 새 경기의 LV1은 7종에서 각 배치마다 균등 추첨하며, 실패 재시도와 같은 버전의 저장 복원에서 다음 후보를 유지한다. 구형 저장은 기존 5종 순환을 사용한다. 기존 배회 풀, 다른 등급의 실제 선택, 웨이브 수량·타이머, 공중형 생성 상태는 유지한다.
- 감염된 나무는 기존 고정 위치·시드·ID와 감염 확률 10%를 사용한다. 감염형 3m 판정은 비전투 상태 조회용이며 정규 생성 풀과 연결하지 않는다.
- 저장소 GDD와 몬스터 외형 문서에 승인된 반올림·지상 균등 구성·나무 반응 범위·후보 소진 생략 규칙을 반영했다. 기획실 ITEM_DESIGN v5의 항목은 저장소 GDD 아이템 절의 대응 문단에 반영했다. 의료 키트 0초는 앞선 문서 동기화 내용을 유지한다. 공중 30% 대체, LV2~3 지상 균등 및 LV4 균등 실제 생성은 후속이다.
- Windows 숨김 BelowNormal Unity Edit Mode 8/8. 합성 생성 요청으로 LV1 후보, 기존 전 웨이브 수량과 5·20개 생성 지점, 생성 재시도·저장 복원 순서, 신규 정의·인스턴스 ID 및 정지형 나무 3m 경계를 확인했다. 로그는 `Game/Logs/TFCORE60A-EditMode.xml`에 있다. 실제 개체 생성·이동·전투, 물리 입력·화면은 미검증이다.

## CORE60B Map01 LV2 정규 지상 생성 후보

- 감염된 군인 두 종류와 오염 변이체를 기존 고유 ID와 승인된 기본 속성으로 등록했다. 정규 웨이브 LV2 지상 후보는 4종에서 7종으로 늘었고 새 경기는 균등 추첨한다. 이전 저장의 LV2는 기존 4종 순환을 유지하며, 생성 지점·다른 등급의 선택·수량·타이머·배회 풀은 기존 경로를 사용한다.
- GDD v172~174의 어비스 웜 HP 30,000·방어 50·이동 스탯 3.0, LV2 추가 3종 크기·치명타 방어 10%, 폭풍 와이번 치명타 방어 25%를 저장소 기획 문서에 반영했다. MONSTER_ART의 대응 문단에도 크기를 맞췄다. ITEM_DESIGN v5의 대응 규칙은 기존 GDD 아이템 절에 있다. 공중 생성과 신규 지상 개체의 고유 효과는 후속이다.
- Windows 숨김 BelowNormal Unity Edit Mode 13/13. 합성 생성 요청으로 이전·신규 LV2 후보, 생성 수량, 중간 저장·이어하기 후 다음 후보와 생성 위치, 독립 정의·개체 ID 및 HP 검증, 이전 LV1·전체 웨이브 수량 회귀를 확인했다. 현재 지상 생성 가능 정의는 LV1/2/3/4 순서로 7/7/3/3개다. 로그는 `Game/Logs/TFCORE60B-EditMode.xml`에 있다. 실제 개체 생성·추격·전투·화면은 미검증이다.

## CORE60C Map01 LV3 정규 지상 생성 후보

- 브루트·리퍼·크리퍼를 기존 승인 기본 데이터와 고유 ID로 등록했다. 새 경기의 정규 LV3 지상 후보는 3종에서 6종으로 늘었으며 유효 후보 내 균등 추첨한다. 이전 저장은 3종 순환을 이어가고, 생성 위치·수량·타이머와 기존 다른 등급의 선택을 유지한다. 리퍼와 크리퍼의 크기 필드는 기존 기획 데이터에서 미정이며 공중 개체와 고유 능력은 이번 생성 변경에 포함하지 않았다.
- 기획실 GDD v178의 15분 이후 배회 LV1 50·LV2 50, 지역별 총량과 같은 LV 후보 균등 선택, 웨이브별 같은 LV4 유형 상한 2 및 후보 소진 시 LV3 대체를 저장소 §7.3~7.5에 반영했다. 배회·LV4·공중 실제 생성은 후속이다.
- Windows 숨김 BelowNormal Unity Edit Mode 18/18. 합성 생성 요청으로 LV3 후보 6종과 구형 3종, 거절한 요청의 재시도와 저장 복원, 남은 생성 지점·순서, 전 웨이브 등급별 수량, 고유 정의·개체 ID를 확인했다. 정규 지상 후보는 LV1/2/3/4 순서로 7/7/6/3종이다. 로그는 `Game/Logs/TFCORE60C-EditMode.xml`에 있다. 실제 개체 생성·추격·전투·화면은 미검증이다.

## CORE60D Map01 LV4 지상 후보와 등급 대체

- 콜로서스·레비아탄·멘탈리스를 기존 ID와 승인된 기본 게임 데이터로 등록했다. 정규 LV4 지상 후보는 3종에서 6종으로, 전체 지상 후보는 23종에서 26종으로 늘었다. 폭풍 와이번 치명타 방어 25%와 지하형 어비스 웜 HP 30,000·방어 50·이동 스탯 3.0은 카탈로그에 등록했다. 공중·지하 개체는 지상 출현 후보에서 제외한다.
- 새 경기의 정규 LV4는 상한에 이르지 않은 지상 후보 중 균등 추첨한다. 같은 웨이브에서 동일 ID는 최대 2회 배정하며, 전체 LV4 수용량을 넘는 몫은 해당 웨이브의 LV3 수량에 합산한다. 현재 웨이브별 LV4 최대 계획은 9마리이고 지상 후보 수용량은 12마리여서 승인된 기본 수량과 타이머는 그대로다. 이전 저장의 LV4 순환 순서는 유지된다.
- Windows 숨김 BelowNormal Unity Edit Mode 26/26 통과. 합성 요청으로 기존 웨이브 등급별 수량, 유형별 상한, LV4 계획 15개 중 3개 LV3 대체, 재시도·저장·미리보기의 동일 순서와 안정 ID 검증. 로그는 `Game/Logs/TFCORE60D-EditMode.xml`에 있다. 기존 QA 14개의 SHA256 목록(2,475개 항목) 일치를 확인했다. 전체 바이너리 재해싱, 공중·지하 이동, 특수 능력, 실제 개체 출현·추격·전투 및 화면은 미검증이다.

## CORE60E Map01 공중·지하 구성 미리보기

- 정규 웨이브의 합성 미리보기에 공중 4종과 지하 1종의 구성 자격을 연결했다. 15/25/35/45분에 기존 LV1~3 수량의 30%를 0.5 올림으로 공중형에 배정한다. 공중 후보가 없으면 같은 LV 지상형으로 채운다. 지정 웨이브 LV4 후보에는 와이번, 25분부터는 어비스 웜을 포함한다. LV4 유형당 2마리 상한과 소진분의 LV3 대체를 유지한다.
- 실제 경기 생성기는 지상 전용 경로를 유지한다. 미리보기의 합성 저장은 정상 경기와 구분하고 같은 시드·시각·순번에서 동일한 다음 요청을 복원한다. 기존 경기 수량·타이머·구형 저장 순서와 배회 로직은 유지한다. 공중·지하 실제 생성과 이동, 배회 15분 구성 변경 및 후보 확장은 후속이다.
- GDD v179~184의 지정 웨이브, 배회 지상형 조건, 강화 감염체·캐리어 효과 규칙과 MONSTER_ART v14의 어비스 웜 초거대형·지상 몸체 25m를 해당 문단에 동기화했다. 강화 감염체와 캐리어 고유 효과는 문서만 반영했다.
- Windows 숨김 BelowNormal Unity Edit Mode 32/32. 지정 시각·반올림·같은 LV 대체·LV4 상한·수량 보존·미리보기 저장/복원과 정상 지상 생성 요청 회귀를 합성 요청으로 검증했다. 로그는 `Game/Logs/TFCORE60E-EditMode.xml`에 있다. 실제 개체 생성·이동·추격·전투와 화면은 검증 범위에 포함하지 않았다.

## CORE60F Map01 공중·지하 중립 배치 요청

- 공중 4종·지하 1종의 합성 웨이브 요청을 중립 배치 레코드로 변환한다. 정의 ID와 위치를 공용 카탈로그와 맵 경계로 재검증한다. 기존 샌드박스에서 같은 레코드로 중립 표식을 생성하고, 맵 밖이나 유한하지 않은 위치는 거절한다. 표식에는 전투 구성 요소·내비게이션 에이전트·충돌체가 없으며 세션 종료와 함께 사라진다.
- 실게임의 지상 개체 팩토리는 비대상 정의를 생성 전에 거절한다. 공중 30%와 지하형 25분 조건은 기존 구성 미리보기에서 재사용하며 일반 경기 소환·공중/지하 이동 및 정상 경기의 비지상 저장은 후속이다.
- GDD v190의 어비스 웜 치명타 방어 30%를 기본 카탈로그와 기획 문서에 반영했다. 타이탄 이동 저하 10초와 하이브 마더 추가 개체의 활성·미처치 집계는 기획 문서만 동기화했다.
- Windows 숨김 BelowNormal Unity Edit Mode 33/33, Play Mode 1/1. 합성 웨이브 요청의 ID·위치 직렬화와 경계 검사, 경기 미시작 상태의 샌드박스에서 다섯 종 배치·제거 및 저장 미생성을 확인했다. 로그는 `Game/Logs/TFCORE60F-EditMode.xml`, `Game/Logs/TFCORE60F-PlayMode.xml`에 있다. 기존 QA 14개 체크섬 목록 2,475개 항목을 대조했다. 실제 개체 행동·사용자 화면과 전체 기존 바이너리 해시는 검증하지 않았다.

## CORE60G Map01 새 경기 배회 등급 구성

- 새 경기는 시작 LV1 300건, 이후 2분마다 100건의 배회 생성을 요청한다. 15분 이전 주기는 LV1 100건, 첫 적용 시각인 16분부터는 매 주기 LV1·LV2 각 50건이다. 각 등급의 지상 후보 7종을 지역과 독립적으로 균등 추첨한다. 공중·지하 개체와 고정 감염 나무는 제외한다.
- 기존 지역 가중치와 생성 위치 검사의 입력을 보존한다. 슬롯에 원래 예정된 시각으로 등급을 결정하므로 처리가 밀려도 구간이 바뀌지 않는다. 배치 실패 건은 기존 집계대로 처리한다. 구형 저장은 LV1 기존 5종·지역·위치 시드와 순서를 유지한다.
- GDD v194와 MONSTER_ART v15의 확정 내용만 관련 부분에 동기화했다. 박쥐의 중형·공중 및 치명타 방어 0%는 카탈로그에도 반영했다. 특수 이벤트 전용 LV4는 문서의 구상 상태만 기록했다. ITEM_DESIGN v5의 후보 소진 규칙은 이미 반영돼 있었다.
- Windows 숨김 BelowNormal Unity Edit Mode 38/38. 50분까지 합성 요청 2,800건, 16분 첫 혼합 주기, 여섯 지역의 동일 후보, 이전 순서 및 혼합 주기 중 저장·재개를 검증했다. 로그는 `Game/Logs/TFCORE60G-EditMode.xml`에 있다. 실제 배치 성공률·개체 행동·화면은 검증하지 않았다. 기존 QA 14개 체크섬 목록 2,475개 항목의 일치를 확인했다.

## QA60H Windows x64 패키지

- `Game/Builds/TFQA60H`에 QA57E 이후 게임 변경을 담은 새 빌드를 만들었다. QA60H 전용 제품으로 일반·기록·검토·임시 9병과 진입을 제공한다. 게임 기준 `7975eee`, 빌드 소스 `5d76ab4`.
- Edit Mode 30/30, Windows 헤드리스 패키지 5/5, 기록 검토 1/1. 일반 메뉴·격리 9병과·스킬 투자·일반 회복·인벤토리·낮밤·설정·저장 이어하기를 확인했다. 새 파일 178개, 이전 QA 14개 개별 파일 SHA256 2,475개 일치. 정확한 범위와 체크섬은 [검증 기록](QA/TFQA60H/VERIFICATION.md)에 있다.
- Silence와 배회 최소 거리 50m는 이 빌드에 반영되지 않았다. 사용자가 조작하는 화면, FPS/GPU, 실제 개체 행동이나 전투 진행은 검증하지 않았다.

## CORE61A LV2 응급 의료 키트 즉시 사용

- 공통 액티브 장비의 0.5초 기본값을 사용하던 키트에 승인된 사용 시간 0초를 지정했다. 사용 명령에서 효과를 즉시 적용하며 새 사용 예약을 만들지 않는다. 본인 HP 자연회복 +3/초·60초, 인스턴스별 대기 180초, 효과 비중첩과 아이템 보존은 유지한다. 도감과 물자 상세의 시전 시간 문구를 수정했다.
- 양도 후 키트 ID와 개별 대기시간, 원래 사용자에게 남는 회복 효과를 이어하기에서 확인했다. 구형 저장의 진행 중 시전 타이머도 기존 경로로 읽힌다.
- Windows 숨김 BelowNormal 지원 장비 Edit Mode 4/4, Play Mode 2/2. 격리된 일반 인벤토리에서 0초 사용, HP 상한, 중복 거절, 만료와 저장 복원을 확인했다. 로그는 `Game/Logs/TFCORE61A-EditMode-Support.xml`과 `Game/Logs/TFCORE61A-PlayMode-Confirm.xml`에 있다.
- GDD v202·MONSTER_ART v18의 Silence와 배회 50m는 기획 문서에 동기화했다. ITEM_DESIGN v5의 키트 즉시 사용과 후보 소진 규칙은 기존 문서에 반영돼 있었다. QA60H를 포함한 기존 QA 15개의 체크섬 목록 2,652개 항목의 일치를 확인했다.

## CORE61B 일반 기타 장비 생성 후보 검수

- 일반 경기 기타 장비는 시작부터 3분 30초마다 5회 추첨한다. 전술 배낭(LV1), 에너지 팩·응급 의료 키트·전술 통신 모듈(LV2)은 승인 후보로 등록돼 있으며, 후보 ID는 인벤토리 조회와 이어하기에서 사용한다. 추가 등록이 필요한 일반 회복·수납 후보는 발견되지 않아 런타임 코드와 기존 후보는 유지했다.
- 기존 등급 추첨은 15분 전 100/0/0%, 15~30분 70/30/0%, 30분 이후 20/50/30%다. 같은 등급 후보는 균등 추첨하고, 유효 후보가 없으면 같은 분류에서 하위 등급으로 내려간다. 승인 LV3 후보가 없는 현재 상태에서 LV3 추첨은 LV2로 대체된다. 기존 규칙은 모든 하위 후보까지 없으면 해당 1회 생략, LV3는 ID별 성공 생성 최대 2개다.
- Windows 숨김 BelowNormal 지원 장비 Edit Mode 10/10. 28:00까지 45건과 이후 20건을 합성 배치로 처리해 등록된 ID, LV3 요청의 LV2 대체, 저장·재개 뒤 같은 추첨 순서와 직전 회차 재생성 방지를 확인했다. 로그는 `Game/Logs/TFCORE61B-EditMode.xml`에 있다. 실제 좌표 배치, 사용자 화면, LV3 실물 상한 도달은 미검증이다.
- GDD v204·ITEM_DESIGN v6의 조명탄 0초와 크리퍼 가상 상태 확률을 기획 문서에 동기화했다. MONSTER_ART v18의 Silence 문구는 기존 문서와 일치했다. Silence와 배회 최소 거리 50m는 기획 상태를 유지했다. 기존 QA 15개 체크섬 목록 2,652개 항목의 일치를 확인했다.

## CORE61C 가상 보급품 연료

- 새 Map01 경기의 특수 보급 추첨에서 기존 연료 티켓 10%를 묶음당 1개 생성에 사용한다. 다른 후보의 확률과 예약분은 유지한다. 새 수납은 슬롯당 최대 2개이며 기존 ID `fuel`을 유지한다. 획득·보관·양도·드롭 및 저장 복원을 지원한다.
- 특수 보급 저장 버전 1은 이전 경기의 연료 티켓 생략과 집계를 유지한다. 기존에 저장된 최대 5개짜리 연료 묶음은 그대로 읽되 추가 연료를 그 슬롯에 넣을 수 없다. 항만 고정 연료 2개는 위치 미확정으로 기획에만 남아 있다. 연료 사용 효과는 후속이다.
- Windows 숨김 BelowNormal Edit Mode 3/3. 합성 특수 보급 2회에서 타 후보 순서와 예약 건수, 저장·재개 뒤 중복 없는 생성 기록을 비교했다. 획득·새 스택 상한·양도·드롭·땅 위 묶음과 인벤토리 ID 복원도 검증했다. 로그는 `Game/Logs/TFCORE61C-EditMode-Confirm.xml`에 있다. 기존 QA 15개 체크섬 목록 2,652개 항목의 일치를 확인했다. 실제 맵 배치와 화면은 미검증이다.

## CORE61D 조명탄 인벤토리 사용 시간 검수

- 조명탄과 조명총의 일반 아이템 정의는 이미 사용 시간 0초다. 기존 인벤토리 공통 경로는 사용 확정이 성공한 호출에서만 해당 아이템을 반영하며 별도 시전 타이머를 만들지 않는다. 인벤토리 실행 코드와 효과 설정은 기존대로 유지했다.
- Windows 숨김 BelowNormal Edit Mode 1/1, Play Mode 1/1. 다른 일반 소모품 0.5초 및 저장된 남은 시전 시간, 취소 후 수량을 확인했다. 월드 효과 대신 합성 승인 콜백으로 조명탄 거절 시 수량 유지, 승인 시 같은 호출에서 1개 소비, 동일 인스턴스의 중복 호출 거절을 검증했다. 로그는 `Game/Logs/TFCORE61D-EditMode.xml`과 `Game/Logs/TFCORE61D-PlayMode.xml`에 있다.
- 실제 조명 연출·범위와 사용자 입력 화면은 미검증이다. QA60H 포함 기존 QA 15개 체크섬 목록 2,652개 항목을 대조했다.

## CORE61E Map01 방어구 7종 등록 검수

- GDD204·ITEM6 기준 7종의 기본 데이터는 모두 정의돼 있다. 일반 경기 생성 및 이어하기 후보는 LV1 기본·경량, LV2 강화·특수, LV3 특수 강화복·중갑의 6종이다. 중갑은 구형 공통 추첨 목록과 별개로 승인 방어구 목록에서 조회한다.
- LV3 충격파 방어구는 별도 ID `armor.shock-guard`와 일반방어 40·치명타방어 10%·쉴드 50·이동 보정 0의 기본 메타데이터가 있다. 고유 액티브가 후속이므로 기존대로 일반 획득·생성·복원 후보에 포함하지 않는다. 장비 정의와 실행 코드는 유지했다.
- Windows 숨김 BelowNormal Edit Mode 13/13, Play Mode 1/1. 일반 방어구 6종의 장착·해제·양도 및 정의/인스턴스 ID 복원, 합성 추첨에서 LV3 두 후보의 성공 상한 각 2개와 하위 등급 대체를 확인했다. Play Mode에서는 특수 강화복 이동 보정과 쉴드 상한이 현재 장착자에게만 적용됨을 확인했다. 로그는 `Game/Logs/TFCORE61E-EditMode.xml`, `Game/Logs/TFCORE61E-PlayMode.xml`에 있다.
- 실제 랜덤 맵 배치, 액티브 효과, 피해 판정과 화면은 미검증이다. QA60H 포함 기존 QA 15개 체크섬 목록 2,652개 항목을 대조했다.

## CORE61F Map01 경량 프레임 LV3 보급

- ITEM_DESIGN v6에 따라 `frame.light`의 인벤토리 등급을 LV2에서 LV3로 맞췄다. ID, 전용 장착 칸 하나, 인벤토리 한 칸당 1개, 장착 중 소유자의 게임 이동 스탯 +0.1(기본 보행 +1.0 m/s)을 유지한다.
- 새 정상 경기에서 시작과 3분 30초마다 기존 파츠 추첨 5회(30분 이후 10회)를 그대로 진행한다. 프레임은 LV3 추첨에서 한 번에 1개씩 배치하며, 같은 경기에서 성공한 배치는 최대 2개다. 빈 등급과 상한 이후의 추첨은 예약 건수로, 배치 지점 실패는 별도로 센다. 구형 경기 저장은 기존 파츠 규칙을 이어가며, 새 경기에서 프레임은 별도 구형 추첨으로 중복 배치되지 않는다.
- 숨김 BelowNormal Unity 검증에서 Edit Mode 3/3과 Play Mode 2/2가 통과했다. 시드 123에서 31분 30초 누적 파츠 추첨 55회 중 프레임 2개 배치, 53회 예약, 배치 지점 실패 0회를 확인했다. 장착·해제·양도에 따른 소유자별 보행 보정과 이어하기 시 인스턴스 ID 복원, 동일 시각 재개 시 추가 배치 없음도 확인했다. 로그는 `Game/Logs/TFCORE61F-EditMode.xml`과 `Game/Logs/TFCORE61F-PlayMode.xml`에 있다.

## CORE61G Map01 일반 파츠 후보 확대

- ITEM_DESIGN v6 초기 파츠 10종 중 런타임 정의와 승인 데이터가 일치하는 4종을 새 정상 경기 파츠 풀에 연결했다. LV1 `optic.basic`, LV2 `optic.scope`와 `magazine.extended`, LV3 `frame.light`다. 기존 ID와 슬롯당 1개를 유지한다.
- `grip.basic`과 `optic.advanced`는 기존 정의가 승인 데이터와 달라 보류했다. `grip.advanced`, `reload.quick`, `modifier.ammo-common`, `modifier.ammo-shotgun`은 런타임 아이템 정의가 없다. 후속 에너지·화염 파츠는 10종 집계에서 제외했다.
- 정상 경기의 등급 추첨은 기존과 같고 해당 등급의 후보를 균등 선택한다. LV3 프레임이 두 번 배치되면 같은 분류의 하위 등급으로 대체하며, 새 경기의 구형 추가 추첨에서 승인 파츠를 중복 배치하지 않는다. 구형 경기 저장은 기록된 파츠 버전을 유지한다.
- 숨김 BelowNormal Unity Edit Mode 7/7, Play Mode 2/2 통과. 시드 123, 31분 30초까지 55회 중 55개 배치, 경량 프레임 2개, 후보 없음 0회, 배치 지점 실패 0회였다. 일반 획득·양도·저장 복원, 동일 인스턴스 ID 및 이어하기 뒤 중복 배치 없음 확인. 로그는 `Game/Logs/TFCORE61G-EditMode.xml`과 `Game/Logs/TFCORE61G-PlayMode.xml`에 있다.

## CORE61H 일반 파츠의 승인 데이터와 QA 인벤토리

- 초기 10종 중 `grip.basic`과 `optic.advanced`의 승인 수치를 별도 도감 데이터에 기록했다. 기존 런타임 정의와 저장 ID는 유지하고 승인 추첨 후보에는 추가하지 않았다.
- `grip.advanced`, `reload.quick`, `modifier.ammo-common`, `modifier.ammo-shotgun`을 안정 ID와 한영 이름·등급·분류·슬롯이 있는 QA 인벤토리 미리보기로 등록했다. 각 미리보기는 공용 인벤토리 한 칸을 사용하며 QA 저장에서만 복원할 수 있다. 공통·샷건 분류는 구분하되 장착 슬롯 메타데이터는 하나를 공유한다. 에너지·화염 분류는 후속 상태를 유지한다.
- 정규 파츠 후보는 4/10이다. QA 미리보기에 장착 효과를 부여하지 않았으며 기존 정상·QA 추첨 및 구형 경기 저장 정책을 유지했다. 직전 55/55는 CORE61G 실측이다.
- 숨김 BelowNormal Unity Edit Mode 10/10 통과. 보관·양도·동일 ID 복원 및 일반 저장에서의 미리보기 거절, 같은 슬롯의 중복 장착 저장 거절, 기존 등급 대체·LV3 상한 회귀를 확인했다. 로그는 `Game/Logs/TFCORE61H-EditMode.xml`이다.

## CORE62A Map01 연속 세계 시계

- GDD 206의 900초 세계 시계와 `HH:mm` HUD를 적용했다. 주야 상태는 06시·18시에 전환하며, 05~07시와 17~19시의 75초 구간에 방향광과 환경 조명을 보간한다. 시작 시각 무작위, 영구 야간, 조명 밝기 옵션, 생존·웨이브·기상·풍향 타이머를 유지했다.
- 기존 장면 색상과 방향광을 기준으로 밤의 방향광은 낮의 15%, 환경 조명은 낮의 35%로 설정했다. 현재 밝기 선택을 양쪽에 곱한다. 카메라 방향과 태양 방향은 유지한다.
- 저장의 세계 시계 버전만 구분한다. 600초 레거시 오프셋은 기존 주야 구간 내 진행률로 06~18시 또는 18~06시에 한 차례 대응한다. 이전 파일을 읽을 때 덮어쓰지 않으며, 다시 저장한 버전 2는 그대로 복원한다.
- 숨김 BelowNormal Unity Edit Mode 11/11, Play Mode 2/2 통과. 실제 Map01 카메라 장면의 방향광·환경 조명 값, HUD 텍스트, 일시정지, 기존 타이머, 격리 합성 구형 저장의 메뉴 복원과 재저장, 설치 조명 상태를 확인했다. 로그는 `Game/Logs/TFCORE62A-EditMode.xml`, `Game/Logs/TFCORE62A-PlayMode.xml`이다. 화면 캡처와 기존 전투·시야 혼합 진단은 이번에 실행하지 않았다.

## CORE62C Map01 Silence 이벤트 요청

- GDD 206의 전용 LV4 `silence`를 지상형·초거대형 메타데이터로 등록했다. 승인 기본 수치와 30 XP는 이벤트 전용 정의에 기록했다. 기존 정규 디자인 32종과 실제 생성 후보는 유지한다.
- 기존 웨이브 활성 집계와 배회 중인 LV2 이상 개체의 수를 합산한다. 400 이하에서 401 이상으로 바뀌면 요청 번호를 한 차례 기록한다. 최종 웨이브 또는 기존 Silence가 있는 경우에는 해당 전환을 소비한다. 차단 조건 해제만으로 뒤늦게 요청하지 않으며, 400 이하로 내려간 뒤의 다음 전환에서 다시 평가한다.
- 저장에 임계 상태와 요청 번호를 보존한다. 이 필드가 없는 구형 저장은 복원 시 개체 수를 기준으로 초기화한다. 실제 개체 생성, 오라, 화면 표시 및 행동은 아직 연결하지 않았다. 차단 중 초과한 뒤 기존 개체가 제거될 때의 지연 재요청 규칙은 미확정으로 남겼다.
- 숨김 BelowNormal Unity Edit Mode 7/7. 합성 개체 수 경계, 차단 및 재무장, 실제 생성 카탈로그에서의 분리, 합성 저장에서 요청 복원과 구형 세계 시계 회귀를 확인했다. 로그는 `Game/Logs/TFCORE62C-EditMode.xml`에 있다.

## CORE62D Silence 상태와 공통 스킬 시작 판정

- Map01의 중립 표식 위치로부터 3차원 거리 150m 이내에서 새 액티브 스킬 시작을 제한한다. HUD와 입력, 자동 일반 회복, 대기 중인 예약에 같은 상태를 적용한다. 이미 시전 준비나 효과 진행에 진입한 일반 회복은 기존 조건에 따라 마친다. 이동·아이템·패시브에는 제한을 적용하지 않는다.
- 중립 표식은 경기 저장에 한 번 기록하며, 이어하기에서 현재 대원 위치로 상태를 계산한다. 재사용 대기시간이나 효과를 중복 추가하지 않는다. 기존 CORE62C의 요청 및 일반 웨이브는 그대로이며 실제 Silence 출현, 모델, 전투 연결은 미구현이다.
- 숨김 BelowNormal Unity Edit Mode 5/5, Play Mode 3/3 통과. 범위 경계, 자원 미소비, 진행 중인 합성 회복 완료, 즉시 의료 키트와 패시브, 정상 이동, 저장 복원 및 범위 이탈을 확인했다. 로그는 `Game/Logs/TFCORE62D-EditMode.xml`, `Game/Logs/TFCORE62D-PlayMode.xml`에 있다.

## CORE62E Silence 중립 엔티티 수명 주기

- Map01의 Silence 상향 경계 요청을 독립 중립 표식 한 개의 생성에 연결했다. 전용 ID `silence`와 요청 번호, 월드 고유 ID를 갖는다. 위치는 기존 Map01 지상 앵커 중 처음 유효한 좌표를 사용한다. 일반 웨이브 요청이나 정규 LV4 후보는 그대로다.
- 150m 봉쇄 상태는 매 판정 시 표식의 현재 위치를 사용한다. 명시적으로 제거하면 즉시 해제된다. 이어하기에서는 같은 ID와 위치의 표식 하나만 복원한다. 최종 웨이브나 기존 인스턴스로 막힌 요청, 배치에 실패한 요청은 지연 재시도하지 않는다.
- 숨김 BelowNormal Unity Edit Mode 6/6, Play Mode 3/3 통과. 합성 개체 수로 격리 Map01의 중립 표식 생성, 위치 기반 판정, 제거, 저장·이어하기, 최종 웨이브 억제 및 재요청 경계를 확인했다. 실제 보스 외형·애니메이션 및 전투 행동은 미구현·미검증이다. 로그는 `Game/Logs/TFCORE62E-EditMode.xml`과 `Game/Logs/TFCORE62E-PlayMode.xml`에 있다.

## CORE62F 샌드박스 공중·지하 중립 개체 이동

- 까마귀, 박쥐, 비행 실험체, 와이번과 어비스 웜을 기존 정의 ID와 개체별 고유 ID를 가진 샌드박스 이동 개체로 연결했다. 개체 메뉴에서 지점을 지정하면 기존 게임 이동 스탯으로 A→B를 이동한다. 지상 개체의 배치 미리보기는 기존 규칙을 유지한다.
- 실제 게임의 공중 고도·지하 깊이 규칙은 확정하지 않았다. 샌드박스에서만 지면 참조점 기준 공중 +2m, 지하 −2m를 사용하며 지하 개체의 기본 도형은 지면에 표시한다. 어비스 웜 몸길이 25m는 기존 정의와 카탈로그에 유지된다.
- 별도 샌드박스 프리셋에 현재 위치·목적지·이동 중 여부·고유 ID를 저장한다. 불러오면 이동이 이어지고, 제거·종료 시 정리된다. 이동 개체 필드가 없는 이전 프리셋은 기존처럼 동작한다. 정규 웨이브와 일반 경기 저장 규칙에는 연결하지 않았다.
- 숨김 BelowNormal Unity Edit Mode 5/5, Play Mode 3/3 통과. 격리 Map01에서 다섯 종의 배치·중간 위치 저장·동일 ID 복원·목적지 도착·제거, 일반 경기 저장 격리와 기존 Silence 이벤트를 확인했다. 실제 적대 AI·일반 웨이브 출현, 새 모델·애니메이션, 실제 사용자 입력은 미검증이다. 로그는 `Game/Logs/TFCORE62F-EditMode.xml`, `Game/Logs/TFCORE62F-PlayMode.xml`이다.

## CORE62G Map01 세계 시각별 중립 탐색 시야

- GDD 208에 따라 보급품과 중립 지도 목표의 기본 탐색 반경을 06:00~18:00에는 200m, 18:00~00:00에는 200→100m, 00:00~06:00에는 100→200m로 적용했다. 야간은 선형 보간하며 21:00과 03:00은 150m다. 17:30의 일몰 연출에도 기본 200m이며 05:30은 여전히 야간으로 분류된다.
- 층·날씨·일반 장비 보정 및 별도 공개 영역과 50m 고정 시야 규칙을 유지했다. 영구 야간은 후속 선택 전까지 기존 150m 고정이다. 적대 개체 발견과 목표 지정에는 기존 경로를 유지했으며 이번 검증은 중립 탐색에 한정했다.
- 숨김 BelowNormal Unity Edit Mode 20/20, Play Mode 2/2 통과. 시간 경계와 자정 연속성, 층 보정, 실제 Map01의 안개와 맑음, 조명 공개, 50m 고정 상태, 일시정지와 저장 복원을 확인했다. 로그는 `Game/Logs/TFCORE62G-EditMode.xml`과 `Game/Logs/TFCORE62G-PlayMode.xml`에 있다.

## CORE62H Map01 일반 배회 배치 거리

- Map01의 배회 배치 최소 거리를 30m에서 50m로 조정했다. 후보를 유효한 지면으로 확정한 뒤 생존·미탈출 대원 각자의 수평 거리 50m 이내를 제외한다. 기존 시야·지형·점유 제한과 지역·주기·등급별 요청 수를 유지했다. 이전 체크포인트에서 이어지는 새 배치 요청에도 50m를 적용하며 저장 형식과 추첨 순서는 유지한다.
- 숨김 BelowNormal Unity EditMode 6/6, PlayMode 1/1 통과. 격리 Map01에서 두 대원 각각 49m 및 정확히 50m 차단, 51m에서 기존 시야 차단, 시야 밖 유효 지면 허용을 확인했다. 합성 배치 요청으로 차단 집계, 구형 체크포인트 호환, 복원 후 후보 ID·지역·시드 순서를 확인했다. 일반 개체를 생성하지 않아 실경기 배치 성공률과 개체 행동은 미검증이다. 로그는 `Game/Logs/TFCORE62H-EditMode.xml`과 `Game/Logs/TFCORE62H-PlayMode.xml`에 있다.

## QA63A Windows x64 독립 검수판

- `Game/Builds/TFQA63A`에 CORE62C~H를 포함한 별도 검수판을 생성했다. EditMode 34/34, PlayMode 6/6, 패키지 5/5, 기록 검토 1/1 통과. 기존 QA 16개에서 파일 2,833개를 SHA256으로 재검증했다. [검증 기록](QA/TFQA63A/VERIFICATION.md)

## CORE63B 웨이브 구성 요청과 샌드박스 개체 연결

- 웨이브 구성 미리보기의 공중형 4종과 어비스 웜 요청으로 기존 샌드박스 개체를 생성할 수 있다. 요청의 정의·등급·이동 유형과 Map01에 등록된 기준점 ID·지면 좌표를 검증한다. 기존 샌드박스 개체 생성·제거·이동·프리셋 복원을 재사용하고 고유 ID를 보존한다. 샌드박스에서 한 번에 한 개체만 허용하며 일반 경기나 일반 저장으로 내보내지 않는다.
- 정규 웨이브는 현재 지상 NavMesh와 지상형 저장 복원 경로를 사용한다. 공중·지하형의 정규 이동·위치 판정과 복원이 준비되지 않아 정규 후보 편입은 보류했다. 지정 시간의 공중 30% 반올림과 지상 대체, LV4 동일 종 최대 2개와 LV3 대체, 25분 이후 어비스 웜은 구성 미리보기의 기존 규칙을 유지한다. 정상 경기 개체 행동·전투·실제 등장 확률은 미검증이다.
- 숨김 BelowNormal Unity EditMode 17/17, PlayMode 2/2 통과. 최초 시험에서 설치물용 배치 조건이 웨이브 기준점을 거부해 기존 웨이브와 같은 지면 검증을 적용했다. 프리셋을 적용한 프레임에 진입 입력을 막는 기존 규칙도 유지하고 다음 프레임에 배치를 검증했다. 로그는 `Game/Logs/TFCORE63B-EditMode.xml`과 `Game/Logs/TFCORE63B-PlayMode.xml`에 있다.

## CORE63C 정상 경기 중립 개체 이동과 저장

- 공중·지하형 중립 개체를 정상 경기의 수명 주기와 저장·이어하기에 연결했다. 정의 ID, 개체 GUID, 이동 유형, 기준 위치, 부호가 있는 높이 오프셋, 목적지를 복원하고 이동 중이던 개체는 기존 정의의 일반 이동 속도로 목적지까지 이어간다. 격리 검증에서 지정한 높이는 정규 고도나 깊이 규칙으로 사용하지 않는다.
- 새 중립 개체가 있을 때에만 월드 형식 v2를 기록한다. 기존 지상형의 위치·목적지 처리와 월드 v1은 유지했다. 새 기록에 중복 ID, 일치하지 않는 이동 유형 또는 맵 밖 위치·목적지가 있으면 복원을 거절한다. 중립 개체는 기존 일반 웨이브나 배회 수량에 포함되지 않는다.
- 숨김 BelowNormal Unity EditMode 26/26, PlayMode 2/2 통과. 격리 정상 경기의 메뉴에서 v1을 읽고, 공중·지하 중립 개체의 A→B 이동 중 v2 저장·복원, 두 개체의 ID·높이·목적지 일치, 도착·제거를 확인했다. 정규 후보 등록, 이동 경로 선택, 개체 렌더링, 실제 적대 행동과 전투는 범위 밖이다. 로그는 `Game/Logs/TFCORE63C-EditMode.xml`과 `Game/Logs/TFCORE63C-PlayMode.xml`에 있다.

## CORE63D 정상 경기 공통 개체 이동

- 지상형과 공중·지하 중립 개체가 같은 정상 경기 팩토리의 루트와 목적지 컴포넌트를 사용한다. 지상형의 목적지 저장·복원은 기존 NavMeshAgent에 위임한다. 공중·지하형은 정상 카탈로그의 승인 속도로 맵 경계 안에서 지정한 A→B를 직선 이동한다. 층·장애물과 독립적으로 이동하며 v2의 고유 ID·기준점·높이 오프셋·목적지를 복원한다.
- 기존 v1 지상형 저장 형식과 정규 웨이브 후보는 유지했다. 지상 전용 전투 개체 초기화는 NavMeshAgent에 의존하며 공중·지하 중립 개체는 그 초기화를 사용하지 않는다. 공중·지하형의 정규 후보 투입, 전용 모델, 적대 행동·전투는 범위 밖이다.
- 숨김 BelowNormal Unity EditMode 29/29, PlayMode 2/2 통과. 중립 지상 검증 개체의 Native NavMesh 도착 및 공중·지하 개체의 장애물 교차 경로, 이동 중 정상 메뉴 저장·복원·도착·제거를 확인했다. 로그는 `Game/Logs/TFCORE63D-EditMode.xml`과 `Game/Logs/TFCORE63D-PlayMode.xml`에 있다.

## CORE63E 정규 웨이브 후보 적격성

- 지상·공중·지하 후보가 정규 생성 팩토리의 동일한 준비 상태 판정을 거치도록 구성했다. 실제 요청을 전달하기 전에도 타입 준비 상태와 등급의 일치를 확인한다. 미리보기는 기존과 같이 준비 중인 비지상 정의를 포함할 수 있다.
- 운영 후보는 지상형 26종이며, 공중형 4종과 어비스 웜 중 정규 등록을 추가한 타입은 0종이다. 공통 이동과 중립 v2 저장 복원은 갖췄지만 정규 개체의 초기화·수명·복원은 지상 NavMeshAgent를 요구한다. 중립 개체를 정규 개체 대신 생성하거나 웨이브 집계에 넣지 않는다.
- 지정 시각의 30% 반올림·같은 등급 지상 대체, LV4 균등 추첨·ID당 2개 제한·LV3 대체, 어비스 웜 25분 조건과 최종 웨이브 예산은 기존 규칙을 유지했다. 숨김 BelowNormal Unity EditMode 30/30, PlayMode 2/2 통과. 격리 정상 경기에서 미준비 5종과 등급 불일치 요청이 개체·수량·저장 상태를 변경하지 않는지, 별도 비전투 중립 개체가 v2로 복원되는지 확인했다. 실제 적대 행동·전용 렌더링·전투는 미검증이다. 로그는 `Game/Logs/TFCORE63E-EditMode.xml`, `Game/Logs/TFCORE63E-PlayMode.xml`이다.

## CORE63F 이동 유형별 정상 개체 복원

- 정상 월드의 공통 몬스터 기록에 직접 이동형을 추가했다. v3 기록은 기존 개체 ID와 승인된 카탈로그 등급·기본 HP, 이동 유형, 기준 좌표·높이 오프셋·목적지를 보존한다. 이어하기는 같은 개체 로더에서 지상형의 기존 NavMesh 초기화와 공중·지하형의 직접 이동 초기화를 구분한다.
- v2의 별도 중립 배열은 읽을 때 동일한 일반 개체 레코드로 변환한다. 새로 저장할 때 직접 이동형이 있으면 v3를 쓰며, v1 지상형 기록은 기존 형식과 순서를 유지한다. 일반 웨이브·배회 집계와 별개인 독립 개체만 직접 이동형으로 복원한다.
- 격리 정상 경기에서 다섯 타입을 공통 팩토리로 생성하고 실제 메뉴의 v1·v2·v3 저장을 검증했다. 이동 재개와 도착·제거, v2→v3 변환, ID·높이·목적지·기본 HP, 중복 ID·맵 밖 목적지 거절을 확인했다. 숨김 BelowNormal Unity EditMode 30/30, PlayMode 2/2 통과.
- 정규 웨이브 등록은 기존 지상형 26종을 유지했다. 정규 생성의 `SpawnResolved`와 `Combatant.Initialize`는 아직 지상 NavMeshAgent를 사용하며 웨이브 활성·제거 집계는 `Combatant`에 연결된다. 공중·지하형을 해당 경로에 투입하거나 적대 행동·전용 외형을 시험하지 않았다. 로그는 `Game/Logs/TFCORE63F-EditMode.xml`, `Game/Logs/TFCORE63F-PlayMode.xml`이다.

## CORE63G 이동 유형 독립 수명 집계

- 지상형 정규 웨이브와 공중·지하 독립 개체가 동일한 수명 등록·제거 경로를 사용한다. 공통 등록은 비어 있지 않은 개체 GUID, 유효 등급, 양의 HP를 확인하며 같은 ID의 중복 등록을 거절한다. 웨이브 소속 개체를 처음 제거할 때만 해당 등급의 활성 수량을 줄인다. 독립 개체 제거는 웨이브 수량에 영향을 주지 않는다.
- 지상형은 기존 제거 통지를 유지하면서 GUID로 집계한다. v1 지상 웨이브 개체 복원과 v2/v3 직접 이동형 복원에 동일한 등록을 적용했다. 기존 저장 형식과 후보 수량·시간·대체 규칙은 유지했다.
- 숨김 BelowNormal Unity EditMode 31/31, PlayMode 2/2 통과. 합성 정규 웨이브에서 복원 후 중복 등록·중복 제거와 등급별 수량을 확인했다. 격리 정상 월드에서 공중·지하 독립 개체의 생성·v2/v3 복원·제거 후 웨이브 수량이 그대로임을 확인했다.
- 실제 정규 후보는 지상형 26종을 유지한다. 공중·지하형의 독립 이동과 수명 등록은 준비됐지만 정규 팩토리는 여전히 지상형 `Combatant` 초기화를 선택한다. 공중·지하형의 고유 기능·전용 외형·적대 행동·전투는 미검증이다. 로그는 `Game/Logs/TFCORE63G-EditMode.xml`, `Game/Logs/TFCORE63G-PlayMode.xml`이다.

## CORE63H 정규 공중·지하 후보 투입 판정

- 정규 웨이브 후보는 지상 26종, 공중·지하 신규 0종이다. 등록된 까마귀·박쥐·비행 실험체·폭풍 와이번·어비스 웜은 독립 개체로 생성·이동·수명 등록·복원할 수 있다. 정규 후보 투입과 미리보기 범위는 이번 작업에서 변경하지 않았다.
- `MonsterCatalogAsset.cs`의 `MonsterDefinition.CanSpawn`은 지상형과 기존 실행 정의를 요구한다. `Encounter.SurvivalWaves.cs`의 `SpawnSurvivalWaveMonster`는 이 조건을 통과한 경우에만 `Encounter.cs`의 지상형 `SpawnResolved`를 호출한다. 그 팩토리가 붙이는 `Combatant`의 `Initialize` 및 `WorldCheckpoint.Entities.cs`의 복원은 Native NavMeshAgent를 사용한다.
- `Encounter.NeutralCreatures.cs`의 `CreateDirectCreature`는 공통 루트와 직접 이동·수명 등록을 제공한다. `WorldCheckpoint.cs`의 v3 직접 이동 레코드는 `IndependentDirect`로 저장하며 웨이브 번호·생성점 ID를 받지 않는다. 정규 개체 팩토리에 필요한 실제 출현 높이/깊이 데이터, 플레이어가 확인할 개체 표시, 일반 게임 내 제거 후 웨이브 수량·정산 처리의 연결은 남아 있다. GDD가 확정한 어비스 웜의 몸길이 25m는 생성 깊이 값으로 사용할 수 없으며 샌드박스의 ±2m는 검증용이다.
- 격리 테스트에서 다섯 정의의 정규 생성 요청을 거절하고 개체·수량·저장 상태가 그대로임을 확인했다. 정상 저장 로더는 직접 이동 기록에 웨이브 이력을 덧붙이거나 구형 지상 레코드로 바꿔 넣는 경우도 거절했다. 숨김 BelowNormal Unity EditMode 31/31, PlayMode 2/2 통과. 실제 전투·고유 능력·전용 외형·정규 공중/지하 등장률은 미검증이다. 로그는 `Game/Logs/TFCORE63H-EditMode.xml`, `Game/Logs/TFCORE63H-PlayMode.xml`이다.

## CORE64A 일반 군사훈련 패시브 및 회수품 재설치

- 회수품이 직전 설치 최대 HP를 가지고 있을 때 새 설치자의 공학 숙련 계산을 덮어쓰던 문제를 수정했다. 정상 새 설치는 설치물 정의값에 현재 설치자의 공병 훈련 3단계 배율을 한 번 적용한다. 회수품의 현재 HP는 유지하며 새 최대치가 더 낮으면 해당 최대치로 제한한다. 이미 설치된 구조물의 이어하기는 저장된 최대·현재 HP와 ID를 그대로 복원한다.
- 실제 적용 및 복원을 확인한 조합은 8병과의 9건이다. 특급전사는 소총수·기관총병·재블린·진압병 훈련 3과 정찰병 훈련 4에서 최대 스태미나 +20 및 이동스탯 +0.1을 한 번 적용한다. 의무장교 훈련 3은 최대 MP +100·자연 MP +0.5/s이며 투자 순간 현재 MP는 그대로다. 통신병 훈련 3은 자연 MP +0.5/s다. 진압병 훈련 2는 최대 쉴드 +20, 공병 훈련 3은 일반 지원 설치물 최대 HP +20%다. 저격수는 이 감사의 다섯 패시브 적용 대상에 포함되지 않는다.
- 숨김 BelowNormal Unity EditMode 16/16, PlayMode 3/3 통과. 휴식처의 훈련 전 200·훈련 후 240, 회수·양도·재설치, 설치물 ID·현재 HP 복원과 각 병과 고유 적용을 확인했다. 고유 전투 스킬·피해 판정은 미검증이다. 로그는 `Game/Logs/TFCORE64A-EditMode.xml`, `Game/Logs/TFCORE64A-PlayMode.xml`이다.

## CORE64B 통신병 보급의 회복 물자 접근 및 저장

- GDD 208의 통신병 훈련 4단계 보조 E는 기존대로 MP50, CD120초, 5초 준비 후 게임 내 보급품 8/2/2를 생성한다. 돌풍의 기존 가상 위치 보정과 취소 시 소모하지 않는 규칙을 유지한다.
- 도착한 치료제와 감염치료제는 같은 층과 기존 픽업 거리 외에 기존 고정 물자와 같은 지면 접근 판정을 거친다. 장애물 너머에서 바로 획득되지 않으며 이동 예약을 복원할 때도 같은 조건을 적용한다.
- 숨김 BelowNormal Unity EditMode 14/14, PlayMode 2/2 통과. 격리 정상 경기에서 잠김·취소·착지·대기 중 이어하기·MP와 재사용 대기, 두 회복품 장애물 차단, 치료제만 획득한 뒤 별도 저장·이어하기로 미획득 2개 묶음과 개별 ID·수량 보존 및 재생성 없음을 확인했다. 기존 고정 회복 물자도 검증했다. 8개 묶음은 아이템 ID와 수량만 확인했으며 실제 장비·탄약 운용과 전투는 미검증이다.
- 기존 PlayMode 픽스처가 HUD 버튼 가시성에 의존해 잠긴 입력을 잘못 읽던 부분을 실제 보조 슬롯 입력 처리 경로로 검증하도록 조정했다. 로그는 `Game/Logs/TFCORE64B-EditMode.xml`, `Game/Logs/TFCORE64B-PlayMode.xml`이다.

## CORE64C 진압병 R 전선 돌파 이동

- 일반 경기 진압병 R을 기존 성장 투자와 연결했다. 같은 층에서 지정 방향으로 100m 이동하며 단계별 MP 50/60/70/80, 재사용 60초를 적용한다. 이동이 차단되거나 유효하지 않으면 자원을 소비하지 않는다.
- 경로 폭 3m의 접촉 판정, 가상 HP 변화, 2초 기절과 밀침은 아직 연결되지 않았다.
- 숨김 BelowNormal Unity PlayMode 2/2, EditMode 30/31. 진압병 R 신규 검사와 동일 층 도약 회귀가 통과했다. 기존 의무장교 응급치료 델리게이트 동일성 검사 1건이 실패했다. 로그는 `Game/Logs/TFCORE64C-PlayMode.xml` 및 `Game/Logs/TFCORE64C-EditMode.xml`이다.

## CORE64D 응급치료 슬롯 공유와 영구 야간 탐색

- 응급치료를 다른 슬롯에 바인딩할 때 초기화 생성자가 표시 지원 함수를 다시 감싸 동일 참조가 깨졌다. 슬롯 사본은 검증된 정의의 효과 함수와 비공개 단계 데이터를 공유하며 투자 종류와 필요 단계만 바꾼다.
- GDD v0.214 확정에 따라 영구 야간 기본 탐색 시야를 100m로 적용했다. 일반 시간 보간과 층·날씨 보정, 별도 공개 영역, 조명 및 시계 저장을 유지한다. 바닥 묶음 파괴는 승인 규칙을 기획 문서에만 반영했다.
- Windows Unity 숨김 BelowNormal 검증: EditMode 41/41(스킬 레지스트리 22, 세계 시계 19), PlayMode 5/5(의무장교 응급치료·집단 응급처치 정상 사용과 이어하기, 진압병 R 이동·이어하기, 중립 물자 탐색·별도 공개, 세계 시간 조명·구형 이어하기). 로그는 `Game/Logs/TFCORE64D-{EditMode,PlayMode}.xml`이다.

## CORE64E 바닥 물자 묶음 제거와 이어하기

- 유효한 양수의 가상 이벤트를 통지하면 바닥 묶음 전체를 한 번만 제거한다. 직접 통지는 현재 분대 대원만 허용하고, 범위 통지는 이미 판정된 바닥 묶음 ID를 받는다. 제거 직후 표식과 습득이 차단되고, 기존 예약은 다음 처리나 복원 시 무효화된다. 저장은 사라진 묶음을 제외하며 시간 만료 규칙은 추가하지 않았다.
- 기존 직접 지정 입력과 범위 효과 실행부에 바닥 묶음 통지 연동은 남아 있다. 공격 실행 없이 중립 이벤트로 수명 경로를 검증했다.
- Windows 숨김 BelowNormal Unity PlayMode 4/4. 신규 검사는 양수/0/음수/무한대, 누락된 대원, 반복 통지, 2개 묶음 전량 제거, 예약 및 저장 복원, 다른 묶음·소지품·장착 방어구·설치물 보존을 확인했다. 별도로 1인·8인 누락 습득 예약과 고정 지원품 이어하기 회귀 3건이 통과했다. 로그는 `Game/Logs/TFCORE64E-PlayMode.xml`이다.

## CORE64F 바닥 묶음 지정과 범위 효과 전달

- 분대 대원의 바닥 보급 표식 지정에 요청 ID를 부여했다. 같은 요청에 돌아온 유효한 양수의 효과 결과만 기존 묶음 제거로 전달한다. Esc, 이동, 선택 변경, 일시정지로 이전 요청을 취소하고, 사라졌거나 내용이 이미 바뀐 묶음은 무효 처리한다.
- 기존 지역 토네이도 접촉 판정을 바닥 묶음 위치에도 적용했다. 기존 범위·수치, 지진의 구조물 전용 규칙, 소지품·장착품·설치물 처리에는 변경이 없다.
- 일반 공격의 결과 경로는 Combatant를 대상으로 하므로 보급 묶음 직접 효과 결과를 발행하는 실게임 연결은 남아 있다. 직접 지정은 UI 선택 경로와 모의 결과로 검증했다.
- Windows 숨김 BelowNormal PlayMode 5/5. 직접 지정·취소·중복·이어하기, 모의 영역과 실제 토네이도 영역 안팎, 기존 1인·8인 예약 복원 및 고정 물자 회귀를 확인했다. EditMode는 10건 통과, 별도 실행 옵션이 필요한 표식 성능 계측 1건 제외. 로그는 `Game/Logs/TFCORE64F-Final-PlayMode.xml` 및 `Game/Logs/TFCORE64F-EditMode.xml`이다.

## CORE64G 경기의 바닥 묶음 효과 결과 전달

- 바닥 보급품 직접 지정 요청을 경기 객체가 관리한다. 이미 판정된 결과는 요청 ID·대원·묶음 ID·묶음 개정 번호가 유효할 때 한 번만 전해진다. 범위 효과는 판정 대상 ID 또는 기존 위치 판정을 사용하며 직접 효과와 같은 결과 형식과 묶음 제거 처리를 공유한다.
- 기존 토네이도 생산자가 공통 수신 경로를 사용한다. 일반 공격은 여전히 캐릭터 대상 결과만 생성한다. 이번 단계에서 새 일반 공격·범위 피해 생산자는 연결하지 않았다.
- Windows 숨김 BelowNormal PlayMode 5/5. UI 선택, 잘못된 요청·대원·묶음, 취소, 명중 실패, 무효 수치, 중복, 범위 대상 및 비대상, 소지품·설치물 보존과 격리 저장 복원을 확인했다. 로그는 `Game/Logs/TFCORE64G-PlayMode.xml`이다.

## CORE64H 바닥 묶음 직접 지정의 결과 생산 경로 확인

- `RtsInputController`에서 보급 표식을 고르면 `Encounter.RequestGroundSupplyEffect`가 요청 ID·대원·묶음 ID를 내보낸다. 기준 `779e984`에서 이 요청을 구독하는 코드는 격리 PlayMode의 모의 생산자뿐이다. 기존 `UnitCommand.Issue(Order, Combatant)`와 `Combatant.ApplyOrder`는 캐릭터 참조를 보유한다. `Combatant.UpdatePlayerAttack`은 살아 있는 캐릭터 대상이 없으면 명령을 종료하고, `Strike` 및 `ReceiveAttack`에서 해당 캐릭터의 결과를 계산한다. 대상 선택 이전에 만들어진 명령 단위의 공용 결과는 없다.
- 현재 일반 공격 결과를 바닥 묶음에서 생성하려면 해당 묶음을 결과 계산 대상으로 처리할 게임 규칙과 생산 경로가 필요하다. 다른 캐릭터의 결과를 옮기면 그 결과가 실제로 적용된 개체와 묶음 ID가 어긋난다. 이번 범위는 결과 전달이므로 생산자 연결은 보류한다. 새 수신 API나 임시 피해는 추가하지 않았다.
- 기존 토네이도 접촉 결과의 묶음 통지와 UI 선택·모의 결과·저장 복원 경로는 CORE64G의 격리 PlayMode 5/5에서 검증됐다. 이번 변경은 소스 호출자 감사 기록이며 Unity 검사를 재실행하지 않았다.

## QA65A Windows x64 독립 검수판

- `Game/Builds/TFQA65A`에 별도 검수판을 생성했다. EditMode 56/56, PlayMode 11/11, 패키지 스모크 5/5, 기록 검토 1/1. SHA256 목록에 기재된 신규 파일 176개와 이전 QA 17개의 파일 3,009개를 대조했다. [검증 기록](QA/TFQA65A/VERIFICATION.md)

## CORE65B 바닥 보급품 직접 지정 완료

- GDD v0.215와 ITEM_DESIGN v0.11의 13:40 승인 반영. 대원이 바닥 묶음을 직접 지정하면 기존 명령 큐에 등록한다. 기존 바닥 보급품 상호작용 거리, 같은 층·직접 접근, 유효 대원, 표식 공개 및 묶음 ID·개정 번호 확인을 통과해 명령이 완료될 때 양수 결과를 한 번 보낸다. 클릭 즉시 제거하거나 명중 난수를 추첨하지 않는다.
- 접근 중인 명령과 대기 중인 명령은 `clear-supply`로 저장한다. 이어하기에서 같은 묶음과 개정 번호를 확인하고 재개한다. 취소·선점·무효 시 제거하지 않는다. 기존 토네이도·범위 효과와 캐릭터 공격 경로를 유지했다.
- Windows 숨김 BelowNormal PlayMode 최종 5/5. 직접 지정 후 접근, Esc 취소, 다른 대원의 선점, 대기 명령 및 제거 결과의 저장 복원, 단일 양수 결과와 중복 방지, 일반 범위·토네이도 및 기존 습득 예약 회귀를 확인했다. 첫 실행 4/5에서 재개 직후 메뉴가 나타나기 전에 두 번째 저장을 시도한 테스트를 수정했다. 로그는 `Game/Logs/TFCORE65B-Final-PlayMode.xml`이다.

## CORE65C 진압병 R의 가상 괴수 접촉 상태

- 100m 같은 층 이동이 확정된 순간에만 폭 3m 경로 안의 가상 지상 괴수에게 단계별 HP 300/450/600/800 감소를 한 번 적용하고, 살아 있는 괴물의 기존 기절 만료를 최소 2초 뒤로 설정한다. 기존 위치·MP·재사용 시간 및 HP·기절의 저장 경로를 재사용했다. 밀침 거리·방향·막힌 위치 처리는 미확정이다.
- Windows 숨김 BelowNormal Unity EditMode 13/13(4단계 수치 포함), PlayMode 2/2. 정지한 판타지 개체로 취소·이동 차단, 폭 경계 안팎, 종점 너머, 중복 등록, 기절 만료, 대원과 개체의 저장·이어하기 및 일반 도약 회귀를 확인했다. 실제 전투·물리 입력·GPU는 미검증이다. 로그는 `Game/Logs/TFCORE65C-{EditMode,PlayMode}.xml`이다.

## CORE65D 진압병 R 괴수 밀치기

- GDD v0.216의 13:53 승인에 따라, 이동 성공 후 접촉한 생존 괴수를 돌진 경로 바깥으로 최대 3m 한 번 이동한다. 중심선 접촉은 진행 방향 오른쪽이다. 기존 NavMesh 직선 경로, 같은 층, 맵 범위, 장애물 여유 검사를 사용해 처음 막히는 위치 이전의 마지막 유효 지점에서 멈춘다. 기존 HP 감소·2초 기절·MP/CD를 유지하고 결과 위치는 기존 괴수 저장 데이터에 기록한다.
- Windows 숨김 BelowNormal EditMode 23/23, PlayMode 2/2. 정지한 가상 괴수로 열린 방향의 3m 이동, 중심선 방향, 벽 앞 부분 이동, 맵 경계, 취소와 이동 차단, 중복 방지, 주야 및 위치·기절 이어하기, 일반 도약 회귀를 확인했다. 실제 사용자 입력, 전투 및 전용 애니메이션은 미검증이다. 로그는 `Game/Logs/TFCORE65D-{EditMode,PlayMode}.xml`이다.

## CORE65E 진압병 E 가상 행동불가

- GDD v0.216의 진압병 E를 일반 투자창과 지면 지정에 연결했다. 선택 지점과 같은 층의 50m 안에 있는 가상 괴수에게 2/3/4/5초 행동불가를 적용한다. 기존 기절이 더 늦게 끝나면 해당 만료 시각을 유지한다. 기본 MP30과 재사용 45초이며 기존 게임 기절 저장 자료를 사용한다. 별도 지정 거리·투사체·시각 연출은 미정이다.
- Windows 숨김 BelowNormal EditMode 18/18, PlayMode 3/3. 네 단계 수치, 투자 UI, E 지정·취소, MP 부족, 지면 밖·유효하지 않은 높이, 반경 안팎, 짧은 효과의 중복, 만료·이어하기 및 진압병 R·응급치료 회귀를 확인했다. 로그는 `Game/Logs/TFCORE65E-EditMode.xml`, `Game/Logs/TFCORE65E-Final-PlayMode.xml`이다. 실제 물리 입력·종합 전투는 미검증이다.

## CORE65F 스나이퍼 W 가상 괴수 취약

- 기존 투자·W 입력에서 보이는 가상 지상 괴수를 선택하여 30초 동안 HP 감소량을 단계별 15/20/25/30% 증폭한다. 기본 MP50, CD60. 이미 계산된 HP 결과에만 적용하고 같은 효과는 합산하지 않는다. 활성 중 약한 값은 기존 효과를 유지하며 같은 값 또는 강한 값은 만료를 갱신한다. 가상 괴수의 ID·세대로 예약을 확인하고, 적용된 배율·남은 시간은 기존 몬스터 저장에 포함한다. 정규 슬롯 36개 중 정의 연결 24개, 이 가운데 활성 정의 21개다.
- 숨김 BelowNormal Unity EditMode 18/18, PlayMode 3/3. 네 단계 수치, 투자와 가상 개체 선택, 취소·무효·MP 부족·쿨다운, 모의 HP 변화량 및 약한 효과 중복·만료, 예약과 적용 상태의 저장 복원, R과 응급치료 회귀를 확인했다. 별도 지정 거리·시각 연출은 미정이며 전투·물리 입력은 미검증이다. 로그는 `Game/Logs/TFCORE65F-{EditMode,PlayMode}.xml`이다.

## CORE65G 진압병 E·스나이퍼 W 지정 거리 및 취약 갱신

- GDD v0.219에 따라 진압병 E의 최대 지정 거리는 200m, 효과 반경은 50m다. 스나이퍼 W의 최대 지정 거리는 600m다. 시전자부터 지정 지점 또는 괴수까지의 기존 게임 거리로 판정하고 경계를 포함한다. 초과하면 효과와 MP·재사용 대기시간을 적용하지 않는다. 기존 층과 가시성 규칙을 유지한다.
- W 재사용은 더 높은 활성 취약 배율 하나를 유지하고 마지막 정상 적용부터 30초로 갱신한다. 배율과 갱신된 남은 시간은 기존 저장에 포함한다.
- Windows 숨김 BelowNormal EditMode 18/18, PlayMode 4/4. 정확한 두 거리 경계와 0.25m 초과 거절, 소비 없음, 두 스나이퍼의 낮은 배율 재사용, 갱신된 상태의 저장·기존 만료 이후 지속·최종 만료, 전선 돌파와 응급치료 회귀를 확인했다. 실제 물리 입력 및 전투는 미검증이다. 로그는 `Game/Logs/TFCORE65G-{EditMode,PlayMode}.xml`이다.

## CORE65H 정찰병 E 아이템 탐색 반경 표시

- GDD v0.219의 공병 Q는 단계별 HP 500/750/1000/1250, 1.5초 설치, MP40, 15초당 1충전, 1m 배치 및 대원당 동시 3개 제한이 기존 경로에 연결돼 있다. 일반 회수는 소스를 대조했다.
- 정찰병 E 슬롯의 도움말에 현재 투자 단계의 아이템 탐색 반경(250/300/350/400m)과 켜짐·꺼짐, 적용 중인 MP 소모율을 표시한다. 도움말과 아이템 탐색 판정은 같은 반경 값을 사용한다.
- Windows 숨김 BelowNormal Unity EditMode 1/1, PlayMode 2/2. 공병 Q 수치·설치·Esc 무소비 취소·충전·상한·이어하기와, 실제 편성 및 O 투자 UI를 거친 정찰병 E의 250→300m 표시·켜고 끄기·이어하기를 확인했다. 로그는 `Game/Logs/TFCORE65H-{EditMode,PlayMode}.xml`이다. 공병 Q 회수 재실행, 정찰병 E 3·4단계 화면, 물리 입력과 실제 렌더는 별도 미검증이다.

## CORE66A 공병 R 중립 수리 동료

- 기존 Map01 월드에 공병 소유 중립 게임 개체의 등록·제거와 개별 ID, 위치, HP, MP, 수리 중인 설치물의 저장·복원을 연결했다. 등록 시 HP200 및 MP 상한250을 사용한다. 소유자의 R 투자 단계별 총 한도 1/2/3/4와 수리형 한도 2를 함께 확인한다.
- 기존 설치물 회복 경로에서 지정한 설치물이 30m 이내에 있고 손실 HP와 남은 MP가 있을 때 HP를 초당 30 회복하며 동료 MP를 초당 1 소비한다. 수리가 끝나거나 대상이 사라지거나 범위를 벗어나면 중단한다.
- GDD v0.220의 R 최초 충전과 최대 보유 충전은 미확정이다. R 단축키와 O 투자 UI를 통한 생성, 동료 선택·이동과 실제 화면은 이번 단계에 포함하지 않았다. R 생성 시 동료 시작 MP도 가정하지 않았으며 격리 검사에서 명시적으로 주입했다.
- Windows 숨김 BelowNormal PlayMode 2/2. 일반 Map01 편성·설치·수리 범위/자원·한도·제거 후 슬롯 반환·저장 복원 및 기존 공병 직접 수리를 확인했다. 두 검사 모두 소수점 경계에서 설치 완료를 앞당겨 검사할 수 있어 설치 시작과 완료 시각을 분리했다. 최종 로그는 `Game/Logs/TFCORE66A-Recheck-PlayMode.xml`이다.

## CORE66B 공병의 중립 운반 동료

- Map01에 HP300의 공병 소유 운반 동료를 등록하고 기존 인벤토리 형식으로 일반 슬롯 두 칸을 저장·복원한다. 수리형과 운반형을 합한 대원별 R 단계 한도 1/2/3/4와 각 역할 한도 2를 등록 및 복원에 적용한다.
- 기존 묶음의 범위·층·개정 번호를 확인하고, 아이템 중첩 또는 슬롯 공간이 부족하면 묶음을 바닥에 남긴다. 인접 아군에게 양도할 때는 기존 9m·같은 층·직접 접근·수용 검사를 적용한다. 장비는 운반 동료의 일반 슬롯에서 아이템 데이터로 유지되며, 동료를 제거하면 기존 바닥 묶음 형식으로 떨어진다. 유효한 드롭 위치를 확보할 수 없는 경우 소지품과 동료를 유지한다.
- Windows 숨김 BelowNormal PlayMode 2/2. Map01 편성부터 등록·혼합 한도·획득 거절·양도·저장·이어하기·제거 후 아이템 ID 중복 방지 및 기존 수리 동료 회귀까지 확인했다. 기존 인벤토리·보관함 EditMode 회귀 3/3도 통과했다. 로그는 `Game/Logs/TFCORE66B-Final-PlayMode.xml`과 `Game/Logs/TFCORE66B-EditMode.xml`이다.
- GDD v0.222의 R 최초/최대 충전 미확정으로 단축키 생성은 활성화하지 않았다. 운반 조작 UI, 실제 화면 및 수동 입력은 별도 검수 범위다.

## CORE66C 공병 O 투자와 R 지원 동료 생성

- GDD v0.227에 따라 O에서 공병 R에 투자하면 R 키와 R 슬롯에서 수리형·운반형을 선택할 수 있다. 선택을 확정하면 공병 근처의 유효 지면에 기존 지원 개체를 등록한다. 두 역할을 합한 공병별 한도는 R 단계에 따라 1/2/3/4대이며 역할별 한도는 2대다.
- 초기·최대 생성 충전 2개, 30초당 1개 충전을 적용한다. 생성 성공 시에만 MP40과 충전 1개를 차감한다. 취소·한도·자원 부족은 차감하지 않는다. HUD에 현재 충전, 다음 충전 시간, 역할별 개수를 표시한다. 기존 저장 경로가 개체 ID와 충전 진행을 복원한다.
- 수리 동료는 자체 MP250으로 시작한다. 실제 수리 중에만 MP1/s를 소비해 설치물 HP30/s를 회복하며, 수리하지 않는 시간에는 최대250까지 MP1.5/s를 채운다. 수리는 생성 충전을 사용하지 않는다.
- Windows 숨김 BelowNormal PlayMode 4/4. 편성·O 투자·R 버튼과 역할 선택, Esc·한도·MP 부족, 생성·충전·저장 복원, 슬롯 반환, 기존 운반·수리·바리케이드를 검증했다. 성장 슬롯 표시·충전·바리케이드 EditMode 회귀 3/3도 통과했다. 로그는 `Game/Logs/TFCORE66C-Final-PlayMode.xml`과 `Game/Logs/TFCORE66C-EditMode.xml`이다. 실제 화면·물리 입력, 동료의 개별 이동·작업 명령 UI, 두 역할 바깥의 기능은 별도 범위다.

## CORE66D 지원 동료 작업 HUD

- Map01 스킬 HUD의 지원 동료 버튼에서 기존 수리형과 운반형을 개별 ID로 선택한다. 수리형은 기존 월드 선택으로 손상된 아군 설치물에 수리를 시작하거나 중지한다. 대상 선택 중 Esc 또는 우클릭은 선택만 취소한다.
- 운반형은 두 슬롯의 물품과 수량을 표시한다. 가까운 공개 바닥 묶음을 클릭해 습득하고, 양도할 슬롯과 아군을 클릭하면 한 개를 보낸다. 기존 수용·중첩, 9m, 같은 층, 접근 가능 판정과 기존 저장·복원을 사용한다.
- Windows 숨김 BelowNormal PlayMode 4/4. Map01 편성·R 생성·HUD 대상 선택·Esc·수리 시작과 중지·적재 표시·습득·한 개 양도·충전 및 이어하기를 확인했다. 로그는 `Game/Logs/TFCORE66D-Final-PlayMode.xml`이다.
- 현재 UI는 두 지원 역할이 현재 위치에서 수행할 수 있는 작업을 제공한다. 동료 이동과 실제 화면·물리 입력은 별도 검수 범위다.

## QA66E Windows x64 중간 검수판

- `Game/Builds/TFQA66E`에 CORE65B–66D를 포함한 별도 검수판을 생성했다. EditMode 14/14, PlayMode 13/13, 패키지 실행 5/5, 기록 검토 1/1. 새 파일 176개와 이전 18개 검수판의 파일 3,185개 체크섬을 대조했다. [검수 기록](QA/TFQA66E/VERIFICATION.md)

## CORE67A 기관총병 R 압도적 화력의 가상 영역 상태

- O 투자와 R 영역 선택을 기존 지속 효과 타이머에 연결했다. 반경 50m의 선택 층에 있는 유효 가상 괴수에 1초마다 기본 HP 감소 300/400/500/600을 4/5/6/7초 동안 적용한다. 기본 MP60/70/80/90, 재사용 90초다. 선택은 기존 유효 지면을 사용하며, 시전 캐릭터가 이동하면 효과가 끝난다.
- 시전 전에 선택을 취소하면 기존 자원과 재사용 상태가 유지된다. 시전 후 저장한 영역 위치, 남은 틱과 재사용 시간은 기존 이어하기 경로에서 복원된다.
- Windows 숨김 BelowNormal EditMode 7/7, PlayMode 4/4. 네 단계의 수치와 틱 횟수, Map01 O 투자·영역 선택·선택 취소·이동 중단·기본 자원 및 이어하기, 일반 상태·지원 UI 회귀를 확인했다. 실제 화면과 물리 입력은 별도 검수 범위다. 로그는 `Game/Logs/TFCORE67A-EditMode.xml`, `Game/Logs/TFCORE67A-Recheck-PlayMode.xml`이다.
- 일반 QWER 36칸 중 정의 연결 26칸, 활성 23칸, 비활성 정의 3칸, 빈 슬롯 10칸이다. 이 수치는 레지스트리 상태이며 36칸 전체 플레이 검증 수와 별개다.

## CORE67B 기관총병 W 가상 보조 상태

- O 투자와 W의 켜기·끄기를 연결했다. 활성 동안 초당 MP1을 소비하고 MP가 0이면 해제된다. 활성 상태와 MP는 기존 경기 이어하기에서 복원된다.
- 격리 검사에서 확정된 양수 HP 감소 결과를 전달하면 같은 층의 반경 1m 안에 있는 다른 가상 괴수에 단계별 40/50/60/70%의 보조 HP 변화를 한 번 적용한다. 주대상과 아군은 제외하며, 이 보조 변화는 새 결과를 발행하지 않는다.
- 현재 경기의 일반 HP 변경 경로에는 단일 주대상과 승인된 효과 출처를 함께 전달하는 연결이 없다. GDD의 발생 기준·중첩 결정은 후속 항목이며 자동 발동은 미연결이다. HUD는 이 상태를 표시한다.
- Windows 숨김 BelowNormal EditMode 10/10, PlayMode 4/4. O 투자·W 토글·MP 고갈 해제·이어하기와 1m 보조 결과/연쇄 방지, 기존 R·정찰병 E·공병 지원 회귀를 확인했다. 로그는 `Game/Logs/TFCORE67B-{EditMode,PlayMode}.xml`이다.
- 일반 QWER 36칸 중 정의 연결 26칸과 활성 상태 24칸이며 활성 수에는 W 토글이 포함된다. W의 실제 경기 자동 효과와 전체 36칸 검수는 별도다.

## CORE67C 소총수 W의 가상 영역 HP 효과

- GDD v0.236의 소총수 W를 O 투자와 기존 맵 지점 선택에 연결했다. 유효한 지점이 확정되면 같은 층의 반경 15m 안에 있는 가상 괴수에 단계별 기본 HP 감소 500/600/700/800이 한 번 적용된다. 기본 MP60/70/80/90, 재사용 25초다.
- 현재 동작은 지점을 확정할 때 한 번 해결하는 가상 상태 효과다. 최대 지정 거리와 효과 도달 시간은 기획 확정 대기다. 이어하기에는 이미 변경된 HP와 남은 재사용 시간이 복원된다.
- Windows 숨김 BelowNormal EditMode 10/10, PlayMode 4/4. 네 단계 수치, O 투자·W 지점 선택, 취소·무효 위치·MP 부족 시 미소비, 범위 안팎, 이어하기 후 HP 효과 미재실행 및 영역 상태 회귀를 확인했다. 실제 화면과 물리 입력은 별도 검수 범위다. 로그는 `Game/Logs/TFCORE67C-{EditMode,PlayMode}.xml`이다.
- 일반 QWER 36칸 중 정의 연결 27칸, 활성 표시 25칸, 비활성 정의 2칸, 빈 슬롯 9칸이다. 활성 표시에는 자동 효과 연결을 기다리는 기관총병 W 토글이 포함된다.

## CORE67D 진압병 W의 가상 영역 HP 효과

- GDD v0.239의 진압병 W를 O 투자와 맵 지점 선택에 연결했다. 지정할 수 있는 최대 게임 거리는 400m이며, 선택된 층에서 반경 15m 안의 가상 괴수에 단계별 기본 HP 감소 400/550/700/850을 한 번 적용한다. 기본 MP30, 재사용 25초다.
- 취소·무효 지점·거리 초과·MP 부족에는 효과나 자원 차감이 발생하지 않는다. 이어하기에서 이미 변경된 HP와 재사용 시간을 복원한다. 실제 화면과 물리 입력은 별도 검수 범위다.
- Windows 숨김 BelowNormal EditMode 17/17, PlayMode 6/6. 400m와 400.25m, 반경 15m 안팎, O 투자·W 선택·취소·MP 부족 및 이어하기, 기존 진압병 R/E·가상 영역·지원 효과 회귀를 확인했다. W 검사는 성장 UI를 닫은 뒤 HUD 갱신을 기다리고, 기존 R 복원 검사는 2초의 부동소수점 오차를 허용한다. 로그는 `Game/Logs/TFCORE67D-EditMode.xml`, `Game/Logs/TFCORE67D-Final-PlayMode.xml`이다.
- 일반 QWER 36칸 중 정의 연결 28칸, 활성 표시 26칸, 비활성 정의 2칸, 빈 슬롯 8칸이다. 활성 표시에는 실제 경기 자동 발동 연결을 기다리는 기관총병 W 토글이 포함된다.

## CORE67E 스나이퍼 R 집중사격의 가상 단일 대상 상태

- 스나이퍼 R을 O 투자와 기존 시야·같은 층의 가상 괴수 선택에 연결했다. 단계별 기본 HP 감소 4000/6000/7000/8000을 한 번 적용하며 기본 MP30/35/40/45를 소비한다. 최대 지정 거리는 미정이다.
- GDD §6의 공통 초기 충전 규칙에 따라 최초 4충전, 최대 4충전으로 시작하고 기본 40초마다 1회 회복한다. 0.1초 사용 잠금을 별도로 적용한다. 남은 충전·회복 시간·사용 잠금은 이어하기에서 복원한다.
- 기존 장전 자원은 일반 인벤토리 카운터와 분리된 상태다. 장전 자원 1개 비용과 일반 방어 판정은 후속 범위이며, 이번 단계의 HP 변화는 기존 가상 직접 HP 결과를 사용한다.
- Windows 숨김 BelowNormal EditMode 7/7, PlayMode 5/5. O 투자·가상 괴수 선택·취소·미공개 대상 거절·MP 부족 시 미소비, 처음 4충전, 0.1초 잠금 및 이어하기 후 중복 미적용과 40초 순차 회복을 확인했다. 기존 스나이퍼 W·다른 가상 상태·공병 지원 회귀도 통과했다. 실제 화면·물리 입력은 별도 검수 범위다. 로그는 `Game/Logs/TFCORE67E-{EditMode,PlayMode}.xml`이다.
- 일반 QWER 36칸 중 정의 연결 29칸, 활성 표시 27칸, 비활성 정의 2칸, 빈 슬롯 7칸이다. 활성 표시에는 기관총병 W 토글과 스나이퍼 R의 가상 HP·MP·충전 경로가 포함된다.

## CORE67F 스나이퍼 E 특수 모드

- GDD v0.239에 따라 O 투자 후 E에서 둔화, 관통탄, 폭발탄 또는 끄기를 선택한다. 취소하면 이전 모드를 유지하며, 선택 자체에는 MP나 쿨타임이 들지 않는다. 선택한 모드는 저장·이어하기에 보존되며 구형 저장은 선택 없음으로 열린다.
- 기존 R의 일반 가상 HP 결과가 살아 있는 괴수에 적용되면 둔화가 단계별 10/15/20/25%로 3초간 적용된다. 둔화가 실제 적용될 때만 추가 MP5를 차감하며 R의 기본 MP를 먼저 확보한다. 관통탄과 폭발탄은 각각 50%의 규칙과 선택 상태만 등록되었으며, 효과와 MP 소모 경로는 연결 대기 상태다.
- 일반 QWER 36칸 중 정의 30칸, 활성 28칸, 비활성 2칸, 빈 슬롯 6칸이다. 활성에는 E처럼 일부 효과가 연결 대기인 슬롯도 포함된다.
- Windows 숨김 BelowNormal Unity EditMode 22/22 및 PlayMode 3/3 통과. 첫 Play 실행에서는 이어하기 직후 입력이 열리기 전에 다음 모드 선택을 시도한 신규 시험 1건이 실패했다. 기존 이어하기 시험과 같은 대기 후 재실행하여 모두 통과했다. 로그는 `Game/Logs/TFCORE67F-{EditMode,PlayMode}.xml`에 있다. 물리 입력, 실제 화면, 종합 전투는 미검증이다.

## CORE68A 재블린 Q 폭발물 훈련

- GDD v0.239의 가상 폭발 계열 효과 +5/10/15/20%를 일반 효과 분류 전용 배율로 등록했다. 미투자 또는 다른 효과 분류의 배율은 1이다.
- O 투자 창에서 현재 및 다음 배율을 미리 볼 수 있다. 저장·이어하기는 기존 Q 투자 랭크를 사용한다. 해당 분류를 사용하는 공용 경기 효과 경로가 없어 Q는 미연결 상태이며, 일반 QWER 집계는 정의 30칸, 활성 28칸, 비활성 2칸, 빈 슬롯 6칸이다.
- Windows 숨김 BelowNormal Unity EditMode 19/19 및 PlayMode 3/3 통과. 가상 배율, 분류 격리, O 투자 및 이어하기, 의무장교 성장·스나이퍼 E 회귀를 확인했다. 첫 컴파일에서 신규 시험의 병과 식별자를 수정한 뒤 재실행했다. 로그는 `Game/Logs/TFCORE68A-{EditMode,PlayMode}.xml`에 있다. 물리 입력과 실제 화면은 미검증이다.

## CORE68B 스나이퍼 R 최종 게임 사거리

- GDD v0.242에 따라 지정 확정 시 캐릭터의 최종 게임 사거리와 현재 거리를 비교한다. 기존 게임 스탯이 장비·파츠 및 적용 가능한 보정을 계산하며, 툴팁도 같은 값을 표시한다. 경계는 포함하며 사거리 밖에서는 효과·MP·충전을 소비하지 않는다. 층 및 공개 상태 요건은 그대로 적용한다.
- 최초·최대 4충전, 기본 40초마다 1회 회복과 기존 HP·MP 및 0.1초 사용 잠금을 유지한다. 독립된 일반 인벤토리 비용과 일반 방어 적용은 연결 대기다.
- Windows 숨김 BelowNormal Unity EditMode 13/13 및 PlayMode 4/4 통과. 파츠가 반영된 경계와 0.25m 바깥, 범위 초과 시 자원 보존, 이어하기, 스나이퍼 E/W 및 자가 회복 회귀를 확인했다. 기록은 `Game/Logs/TFCORE68B-{EditMode,PlayMode}.xml`에 있다. 실제 화면과 물리 입력은 미검증이다.

## CORE68C 재블린 E 가상 범위 효과

- GDD v0.244에 따라 일반 경기에서 O 투자 후 E로 최대 600m의 게임 지점을 지정한다. 같은 층 반경 60m 안의 가상 괴수에 단계별 HP 감소 2000/3000/4000/5000을 한 번 적용한다. MP40과 30초 쿨타임을 사용하며, 취소·유효하지 않은 지점·MP 부족 시 자원을 소비하지 않는다.
- 기존의 가상 범위 효과 분류를 사용해 Q의 +5/10/15/20% 배율이 E에 적용된다. 자동 이동이나 발사체 없이 기존 가상 HP 결과만 사용한다. 일반 QWER 36칸 중 정의 30칸·활성 30칸·빈 슬롯 6칸이며, 활성 집계에는 일부 효과만 연결된 슬롯도 포함된다.
- Windows 숨김 BelowNormal Unity EditMode 23/23, PlayMode 3/3 통과. O/E UI 경로, 지정 거리·반경 경계, 취소·유효하지 않은 점·MP 부족에서 미소비, Q 2단계 배율, 저장 후 HP·쿨타임과 효과 중복 방지, 진압병 W·스나이퍼 R 회귀를 확인했다. 로그는 `Game/Logs/TFCORE68C-{EditMode,PlayMode}.xml`에 있다. 실제 화면과 물리 입력은 미검증이다.

## CORE68D 재블린 R 가상 범위 효과

- GDD v0.249에 따라 O 투자 후 R로 최대 900m 이내의 게임 지점을 선택한다. 같은 층 반경 15m 안의 가상 괴수 HP를 단계별 5000/6000/7000/8000 감소시키는 1회 효과다. MP60/70/80/90 및 30초 쿨타임을 사용한다.
- 기존 가상 효과 분류의 Q 보정은 E와 R에 적용된다. R은 공용 가상 HP 처리와 기존 범위 지정 UI를 사용한다. 일반 QWER 36칸 중 정의·활성 31칸, 빈 슬롯 5칸이다. 활성 집계에는 일부 효과만 연결된 슬롯도 포함된다.
- Windows 숨김 BelowNormal Unity EditMode 23/23, PlayMode 3/3 통과. O 투자 및 R 사용, 거리·반경 경계, 취소·무효 지점·MP 부족·쿨타임 중 미소비, Q 2단계와 R 4단계의 HP 8800 감소, 이어하기 후 상태 보존과 재적용 방지, 재블린 E 및 스나이퍼 R 회귀를 검증했다. 로그는 `Game/Logs/TFCORE68D-{EditMode,PlayMode}.xml`에 있다. 실제 화면과 물리 입력은 미검증이다.

## CORE68E 재블린 W 공중형 분류

- GDD v0.251의 공중형 괴수 전용 가상 효과를 카탈로그 분류로 등록했다. 게임 지정 거리 600m, 반경 60m, 단계별 HP 감소 1250/1750/2000/2500, MP40, 쿨타임 30초다. O에서 투자할 수 있고 툴팁은 Q 보너스를 반영한 예정 수치를 표시한다.
- 공중형 괴수는 카탈로그에만 있으며 일반 경기에서 활성화되는 대상이 없어 W를 미연결 상태로 유지한다. 중립 표식과 동료는 효과 대상에서 제외된다. 일반 QWER 36칸 중 정의 32칸, 활성 31칸, 비활성 1칸, 빈 슬롯 4칸이다.
- Unity 숨김 BelowNormal EditMode 23/23, PlayMode 3/3 통과. 공중형 카탈로그 분류와 반경 경계, 일반 경기 O 투자·W 미연결 표시·MP/쿨타임 미소비·저장 복원 및 E/R 회귀를 확인했다. 로그는 `Game/Logs/TFCORE68E-{EditMode,PlayMode}.xml`에 있다. 공중형 상대의 실제 경기 효과, 실제 화면, 물리 입력은 미검증이다.

## CORE68F 소총수 R 집중사격 지정 미리보기

- GDD v0.251의 R 단계별 예비 물자 1/1/2/2, MP50/60/70/80, 쿨타임 160/140/120/90초를 등록했다. O에서 투자하고 R에서 현재 캐릭터의 최종 게임 사거리 안에 있는 공개된 같은 층의 가상 괴수 한 개체를 미리 지정하거나 Esc로 취소할 수 있다. 툴팁에 거리와 예정 비용, 현재 보유량을 표시한다.
- 가상 연속 효과와 물자 예약·차감의 경기 경로는 연결 대기다. 미리보기는 명령을 예약하거나 HP, MP, 물자, 쿨타임을 변경하지 않는다. 저장·이어하기는 투자 단계만 유지한다. 일반 QWER 36칸 중 정의 33칸, 활성 31칸, 비활성 2칸, 빈 슬롯 3칸이다.
- Unity 숨김 BelowNormal EditMode 19/19, PlayMode 3/3 통과. O/R UI, Esc 취소, 최종 거리 경계와 0.25m 바깥, 미소비·예약 없음·투자 복원 및 스나이퍼 R·자가 회복 회귀를 확인했다. 로그는 `Game/Logs/TFCORE68F-{EditMode,PlayMode}.xml`에 있다. 실제 화면과 물리 입력은 미검증이다.

## CORE69A 통신병 R 범위 효과 미리보기

- GDD v0.255에 따라 반경 50m, 단계별 회당 가상 HP 감소 2000/2500/3000/4000, 횟수 1/2/3/4, MP60/70/80/90, 쿨타임 120초를 등록했다. O에서 투자하고 R에서 예정 수치를 열어 본다. R 재입력, Esc 또는 지도 클릭으로 닫을 수 있다.
- 지정 거리, 이벤트 간격과 위치 간격, 중첩 및 지속 규칙은 미확정이다. 경기 효과는 연결 대기이며 미리보기는 좌표·명령을 예약하지 않고 HP·MP·쿨타임을 바꾸지 않는다. 이어하기에는 투자 단계만 복원한다. 일반 QWER 36칸 중 정의 34칸, 활성 31칸, 비활성 3칸, 빈 슬롯 2칸이다.
- Unity 숨김 BelowNormal EditMode 22/22, PlayMode 4/4 통과. O 투자, R 미리보기·취소·미소비, 저장 복원, 지도 탐색·일반 보급·소총수 R 미리보기 회귀를 확인했다. 로그는 `Game/Logs/TFCORE69A-{EditMode,PlayMode}.xml`에 있다. 실제 화면과 물리 입력은 미검증이다.

## CORE69B 공병 W/E 설치물 미리보기

- GDD v0.255의 공병 W/E를 등록했다. 단계별 동시 유지 한도는 각 1/2/3/4개, 설치 MP40, 쿨타임 60초, 일반 설치 거리 1m, 설치물 자체 MP 상한 300이며 제거될 때까지 유지하는 설정이다.
- O에서 두 슬롯을 독립적으로 투자하고 W/E에서 수치를 열어 본다. HP와 대기 중 자원 회복 값은 미확정이다. 경기 설치는 연결 대기이며 미리보기를 열거나 닫아도 설치물, MP 및 쿨타임이 바뀌지 않는다. 일반 QWER 36칸 중 정의 36칸, 활성 31칸, 비활성 5칸이다. 활성 집계에는 일부 효과만 연결된 슬롯도 포함된다.
- Unity 숨김 BelowNormal EditMode 22/22, PlayMode 3/3 통과. W/E 단계별 등록값과 별도 투자, 취소 및 미소비, 이어하기, 바리케이드 설치와 통신병 R 미리보기 회귀를 확인했다. 로그는 `Game/Logs/TFCORE69B-{EditMode,PlayMode}.xml`에 있다. 실제 화면, 물리 입력, W/E 경기 설치는 미검증이다.

## CORE69C 정규 웨이브 공중형 괴수 첫 연결

- 감염 까마귀 `infected-crow` 1종을 Map01 일반 경기 정규 웨이브에 연결했다. 지정 웨이브의 기존 LV1 30% 대체를 사용하고 등급 총량과 생성 지점은 유지한다. 일반 지상 후보 26종은 기존 NavMesh 경로를 사용한다. 기존 저장은 저장된 웨이브 구성 선택을 보존하며, 구형 저장은 기존 지상 구성으로 재개한다.
- 새 개체는 정규 웨이브의 HP·고유 ID·생성/제거 집계에 들어간다. 공용 위치 이동은 지상 NavMesh와 분리했으며, 임시 표현은 샌드박스의 기존 높이 오프셋과 도형을 재사용한다. 이동 목적지와 HP, 웨이브·생성점은 새 월드 저장 형식으로 복원한다. 샌드박스 중립 개체의 기존 저장 형식도 읽을 수 있다.
- 실제 전투, 자동 추격, 최종 모델 및 높이는 이번 범위에 포함되지 않는다. 나머지 공중형 3종과 지하형 1종은 일반 웨이브에 연결 대기다. 재블린 W의 경기 효과도 이 단계에서는 연결 대기다.
- Unity 숨김 BelowNormal EditMode 51/51, PlayMode 5/5 통과. 이전 두 웨이브 기록을 합성한 뒤 실제 15분 웨이브 생성기로 LV1 500개 중 까마귀 150개를 생성했고, 직접 이동과 HP·저장 복원, 1개 제거 후 웨이브 집계, 지상 NavMesh 및 중립 개체 이전 형식 회귀를 확인했다. 첫 Play 실행의 비교에 배회 괴수가 포함되어 웨이브 개체만 집계하도록 시험을 수정했다. 로그는 `Game/Logs/TFCORE69C-{EditMode,PlayMode}.xml`에 있다. 실제 화면과 물리 입력은 미검증이다.

## CORE69D 공병 W/E 일반 설치물

- GDD v0.259의 공병 W/E를 일반 경기의 설치·수리·회수 경로에 연결했다. 각 슬롯의 단계별 소유 한도는 1/2/3/4개다. 설치 거리 1m 이내, 설치 1.5초, 기본 MP40 및 쿨타임 60초이며, 유효한 설치가 완료될 때만 자원을 사용한다.
- 설치물 HP300, 초기·최대 자체 MP300, 대기 중 자체 MP 초당 +1을 적용한다. 고유 ID·HP·자체 MP를 저장하며, 회수·제거 시 같은 종류의 설치 한도가 비워진다. 표시용 일반 구조물만 생성되며 두 슬롯의 고유 효과는 연결 대기다. 일반 QWER 36칸 중 등록 36칸, 사용 경로 활성 33칸, 비활성 3칸이다. 활성 수에는 일부 효과만 연결된 슬롯도 포함된다.
- Unity 숨김 BelowNormal EditMode 39/39, 최종 PlayMode 4/4 통과. W/E 독립 설치 한도, 준비·취소·중복 위치·거리, HP·MP 회복과 수리, 고유 ID·쿨타임 복원, 회수 후 재설치를 확인했다. 첫 Play의 기존 바리케이드 HP 비교 1건은 코드 변경 없이 재실행했을 때 통과했으며 원인은 확인하지 못했다. 로그는 `Game/Logs/TFCORE69D-{EditMode,PlayMode}.xml`에 있다. 실제 화면과 물리 입력은 미검증이다.

## CORE69E 정규 웨이브 공중형 괴수 4종

- 감염 까마귀에 이어 변이 박쥐(LV2), 비행 실험체(LV3), 와이번(LV4)을 일반 경기 정규 웨이브에 연결했다. 지상 후보 26종과 기존 지점은 유지하고, 지정 웨이브에서 LV1~LV3의 기존 30% 대체 및 같은 등급 지상 대체 규칙을 사용한다. LV4는 기존 후보 균등 선택, 동일 ID 최대 2개, 후보 소진 시 LV3 대체를 유지한다.
- 공중형 4종은 동일한 실제 개체 생성·HP·고유 ID·목적지·웨이브 집계와 저장 복원 경로를 사용한다. 이전 저장은 지상 전용 또는 까마귀만 등장하던 구성 그대로 이어진다. 표현에는 기존 임시 도형과 높이를 사용한다. 지하형 어비스 웜, 자동 추격·전투, 최종 모델 및 높이는 이 작업 범위 밖이다.
- CORE69D에서 발생한 바리케이드 HP 비교 간헐 실패의 원인은 계속 미해결 상태다.
- Unity 숨김 BelowNormal EditMode 52/52, 주 PlayMode 4/5, 설치 재검증 2/3. 실제 25분 웨이브 896개체 중 까마귀 210, 변이 박쥐 54, 비행 실험체 3, 와이번 1을 생성했다. 네 등급에서 이동·HP/ID·목적지 복원과 제거를 확인했다. 주 실행과 재검증 모두 기존 바리케이드 HP 비교에서 1건 실패했으며 기대값은 변경하지 않았다. 로그는 `Game/Logs/TFCORE69E-{EditMode,PlayMode}.xml`, `Game/Logs/TFCORE69E-Retry-PlayMode.xml`에 있다. 실제 화면과 물리 입력은 미검증이다.

## CORE69F 바리케이드 HP 저장 정밀도 회귀

- 단독 재현에서 바리케이드 HP는 저장 전 `500.17282840196276`, 파일 읽기와 복원 뒤 `500.17282840196282`였다. 최대 HP는 양쪽 모두 550이었다. 월드나 설치 과정을 제외한 Unity JSON 직렬화 시험에서도 같은 값이 한 부동소수점 간격만큼 바뀌어 저장 형식이 원인임을 확인했다.
- 설치물의 현재·최대·기본 최대 HP는 기존 숫자 필드를 유지하면서 정수 표현으로 원래 값을 함께 저장한다. 새 저장은 이를 사용해 정확히 복원하며, 숫자 필드만 있는 구형 저장도 읽을 수 있다. 두 표현의 불일치가 직렬화 오차 범위를 넘으면 기존 저장 검증이 거절한다. 바리케이드 비교 기준 및 게임 내 HP 계산은 변경하지 않았다.
- 수정 전 바리케이드 단독 PlayMode 0/1 및 직렬화 단독 EditMode 0/1로 재현했다. 수정 후 저장·설치 EditMode 15/15, 바리케이드 단독 PlayMode 1/1, 설치·정규 공중형·중립 개체 저장 종합 PlayMode 7/7을 두 번 연속 통과했다. 로그는 `Game/Logs/TFCORE69F-*` 및 `Game/Logs/TFCORE69F-EditMode.xml`에 있다. 실제 화면과 물리 입력은 미검증이다.

## CORE70A 정규 웨이브 어비스 웜

- GDD v0.260 및 MONSTER_ART_DESIGN v0.18의 어비스 웜 LV4 데이터와 기존 카탈로그가 일치함을 확인했다. HP 30,000, 일반 방어 50, 이동 스탯 3.0, 치명타 방어 30%, 초거대형 길이 25m를 그대로 사용한다.
- 25분부터 마지막 이전까지 기존 LV4 균등 후보에 포함한다. 동일 ID 최대 2개, 후보 소진 시 LV3 대체, 웨이브 총량은 기존 규칙을 유지한다. 지상·까마귀·공중형 전체만 사용하던 구형 저장은 각각 이전 후보 풀로 이어진다.
- 실제 정규 웨이브 개체로 등록하며 지상 NavMesh 없이 이동한다. 고유 ID·HP·목적지·웨이브 소속과 제거 집계를 기존 공중형 개체 경로로 저장·복원한다. 지하형 1종·공중형 4종·지상형 26종이 일반 웨이브 후보로 연결됐다. 임시 도형과 기존 높이 오프셋은 최종 외형이나 깊이를 확정하지 않는다.
- 헤드리스 Unity EditMode 64/64, PlayMode 5/5 통과. PlayMode의 7번째 웨이브(35분)에서 정규 개체 1,172마리 중 어비스 웜 1마리가 실제 생성됐고, 일반 장애물을 지나는 이동과 목적지·ID·감소한 HP의 저장 복원, 제거 후 수량 차감을 확인했다. 별도 5번째 웨이브에서 기존 공중 4종과 지상 NavMesh 복원을 확인했다. 첫 PlayMode 실행은 38자 테스트 슬롯 이름이 기존 36자 제한을 넘어 4/5였고, 이름을 줄인 뒤 모든 검사를 통과했다. 로그는 `Game/Logs/TFCORE70A-EditMode.xml`과 `Game/Logs/TFCORE70A-PlayMode.xml`에 있다. 전투·고유 능력·최종 외형·수동 화면은 미검증이다.

## CORE70B 재블린 W 정규 공중형 HP 효과

- GDD v0.260 기준으로 O 투자 후 W에서 최대 600m의 게임 지점을 지정하면 같은 층 반경 60m의 정규 공중형 괴수에 HP 감소 1250/1750/2000/2500을 한 번 적용한다. MP40, 쿨타임 30초, 기존 Q 배율을 사용한다. 층은 공중형의 지도 기준 좌표로 판정한다.
- 정규 웨이브에서 생성된 공중형 두 개체의 반경 경계와 바깥, 지상형·어비스 웜·중립 표식·수리 동료 제외, 취소·거리 초과·MP 부족·쿨타임, 저장 복원 후 HP 중복 적용 방지를 확인했다. W 1단계와 Q 2단계의 조합에서 HP 1,375가 감소했다. Windows 숨김 BelowNormal Unity EditMode 59/59, PlayMode 5/5 통과. 로그는 `Game/Logs/TFCORE70B-{EditMode,PlayMode}.xml`에 있다.
- QWER 정의 36칸, 사용 경로 활성 34칸, 비활성 2칸이다. 활성에는 일부 효과가 연결 대기인 기존 슬롯도 포함되며, 이번에는 재블린 W 한 칸을 활성화했다. 실제 화면과 물리 입력은 미검증이다.

## QA70C Windows x64 중간 검수판

- `Game/Builds/TFQA70C`에 CORE67A–70B와 설치물 HP JSON 정밀도 수정을 포함한 별도 검수판을 생성했다. EditMode 90/90, PlayMode 13/13, 패키지 실행 5/5, 기록 검토 1/1. 새 파일 176개와 기존 QA 19개 검수판의 파일 3,361개 체크섬을 대조했다. [검수 기록](QA/TFQA70C/VERIFICATION.md)

## CORE70D LV2 강화·장갑 감염체 패시브

- 기획실 GDD 266·몬스터 외형 문서 18을 대조했다. 일반 Map01의 강화 감염체는 실제 HP 감소 후 이동 스탯 +0.3을 10초간 적용한다. 개체별 상태이며 수치는 중첩하지 않고 재발동 시 시간만 갱신한다. 일시정지와 이어하기는 기존 경기 시간 기준을 사용한다.
- 장갑 감염체의 가상 HP 손실을 공용 적용 경로에서 20% 줄인다. 현재 HP로 손실을 제한하기 전에 감소를 적용하며, 쉴드는 추가하지 않는다. 기존 저장 파일은 신규 타이머 필드 없이도 열리며, 새 저장은 남은 시간을 복원한다.
- Windows 숨김 BelowNormal Unity EditMode 63/63, PlayMode 5/5 통과. 정규 Map01 팩토리로 생성한 실제 LV2 개체의 이동·재발동·만료·개체별 상태와 저장·재사용 초기화, 장갑 HP 감소와 낮은 HP 경계를 확인했다. 지상·공중·지하 수명 주기와 공중형 가상 상태도 회귀 검증했다. 로그는 `Game/Logs/TFCORE70D-{EditMode,PlayMode}.xml`이다.
- 기존 QA 20개 패키지와 파일 3,537개 체크섬을 대조했다. 실제 화면·물리 입력·실시간 전투는 미검증이다.

## CORE70E LV3 브루트·캐리어 패시브

- 기획실 GDD 266과 몬스터 외형 문서 18을 대조했다. 일반 Map01의 브루트는 HP 손실 직전 현재 HP가 최대치의 50% 이하일 때 공용 가상 HP 손실을 30% 줄인다. 50%를 처음 넘겨 내려가는 결과에는 직전 HP를 적용한다. 구형 세이브와 새 세이브 모두 복원된 현재 HP로 같은 규칙을 판단한다.
- 캐리어의 게임 지도 반경 50m 이내 다른 정규 괴수는 이동 스탯 +0.1을 받는다. 같은 오라는 한 번만 적용한다. 범위와 출처를 현재 생존 개체·위치에서 다시 계산하므로 범위 이탈과 마지막 출처 제거 시 남는 지속시간이 없으며 이어하기에서 중복이 발생하지 않는다. +20% 효과 강도는 동일한 공용 오라 상태에 포함된다. 이 수치를 소비할 독립 가상 효과 경로는 연결 대기다.
- Windows 숨김 BelowNormal Unity EditMode 63/63, PlayMode 6/6 통과. 일반 Map01 개체로 HP 경계·가상 손실, 50m 경계와 중첩·이탈·출처 제거, 저장 복원 및 LV2·지상·공중·지하 회귀를 검증했다. 로그는 `Game/Logs/TFCORE70E-{EditMode,PlayMode}.xml`에 있다.
- QA70C 포함 기존 QA 20개, 목록의 파일 3,537개 체크섬을 대조했다. 실제 화면, 물리 입력, 실시간 전투는 미검증이다.

## CORE70F LV2 사망 범위 효과의 발생·복원

- 기획실 GDD 266과 몬스터 외형 문서 18을 대조했다. 감염된 군인 폭발형은 일반 Map01에서 사망할 때 반경 5m·게임 HP 감소 200으로 정의된 1회 이벤트를 발행한다. 오염 변이체는 반경 20m·초당 게임 HP 감소 20으로 정의된 영역 상태를 60초 동안 남긴다.
- 사망 세대당 한 번만 처리한다. 비사망 제거와 무관한 개체는 효과를 만들지 않는다. 순간 이벤트는 이어하기에서 재발행하지 않고, 살아 있는 지속 영역은 원래 출처 ID와 남은 시간으로 복원한다. 현재 문서에는 HP 적용 대상과 지속 영역 중첩 규칙이 명시되지 않아 대상별 차감은 연결 대기다.
- Windows 숨김 BelowNormal Unity EditMode 63/63, PlayMode 7/7 통과. 일반 Map01 개체와 가상 상태로 두 반경 경계, 만료, 저장 복원, 중복·잘못된 출처 거부 및 기존 LV2·LV3·지상·공중·지하 회귀를 확인했다. 로그는 `Game/Logs/TFCORE70F-{EditMode,PlayMode}.xml`에 있다. 기존 QA 20개 패키지의 파일 3,537개 체크섬이 일치한다.

## CORE70G 크리퍼 은신 표시와 이어하기

- 기획실 GDD 271의 최신 확정인 비활동 3초를 적용했다. 일반 Map01에서 생성된 크리퍼의 이동·행동 또는 양수 HP 감소는 표시 은신을 해제하고 대기 시간을 초기화한다. 은신 중에는 모델과 HUD 표시 자격을 끄며, 은신 해제 후에는 기존 정찰 시야를 적용한다.
- 기존 전투 시야와 명령·대상 선택 경로는 그대로 둔다. 게임 시간의 비활동 초를 저장하며 이어하기에서 이미 발동된 상태와 남은 대기를 복원한다. 개별 게임 탐지 반경과 표시 연결 규칙이 확인되지 않은 변이 사냥개·박쥐는 연결 대기다.
- Windows 숨김 BelowNormal Unity EditMode 63/63, PlayMode 8/8 통과. 일반 Map01 크리퍼의 3초 발동, 이동 명령·양수 HP 감소 해제, 0 변화 유지, 모델 표시 플래그·시야 표시 자격, 저장 복원·위조 시간 거부와 지상·공중·지하 회귀를 확인했다. 첫 EditMode 실행은 사전 CPU가 기준을 넘겨 시작하지 않았으며 부하가 내려간 뒤 통과했다. 로그는 `Game/Logs/TFCORE70G-{EditMode,PlayMode}.xml`이다. 실제 렌더 화면과 물리 입력은 미검증이다.
- 기존 QA 20개 패키지의 파일 3,537개 체크섬이 일치한다.

## CORE70H 비행 실험체의 소모품 조명 억제

- 기획실 GDD 276과 몬스터 외형 문서 18을 대조했다. 일반 Map01 비행 실험체의 지도상 반경 100m 안에 중심이 있는 인벤토리 조명탄·조명총 영역은 시야와 화면 마커에서 잠시 비활성화된다. 고정 조명·기본 시야·훈련 공개 효과는 기존 경로를 유지한다.
- 범위를 겹치는 실험체가 하나라도 살아 있으면 비활성 상태를 유지한다. 마지막 출처가 벗어나거나 제거되면 원래 만료 시각까지 남은 시간만 사용한다. 저장에는 원본 영역 ID·출처·남은 시간만 남기고 이어하기에서 복원된 개체 위치로 다시 계산한다. 출처 필드가 없는 구형 기록은 기존 일반 공개 영역으로 읽는다.
- Windows 숨김 BelowNormal Unity EditMode 74/74(기본 63건, 시야 별도 11건), PlayMode 10/10 통과. 첫 EditMode 필터에 포함되지 않은 시야 클래스를 올바른 네임스페이스로 별도 실행했다. 로그는 `Game/Logs/TFCORE70H-{EditMode,Vision-EditMode,PlayMode}.xml`이다. 100m 경계, 실험체 중첩·제거·이탈, 두 조명의 만료·저장 복원과 고정 조명 및 지상·공중·지하 개체 회귀를 확인했다. 화면 렌더와 물리 입력은 미검증이다. 기존 QA 20개 패키지의 파일 3,537개 체크섬이 일치한다.

## CORE71A 하이브 마더 추가 소환 집계와 저장

- GDD 276과 MONSTER18의 확정값인 LV2 100개체, 반복 간격 60 게임초, 정규 웨이브와 별도 수량을 적용했다. 첫 발동 기준, 배치 지점과 종류 분배는 미확정이다. 일반 웨이브는 타이머를 자동으로 시작하지 않으며, 첫 시각과 유효 배치 전체가 주어지는 연결 경로까지만 준비했다.
- 제공된 계획은 100개체의 일반 지상 LV2 정의와 맵 위치를 모두 검증한 뒤 실제 Map01 팩토리에 전달한다. 생성된 ID를 정규 웨이브 외 출처로 기록하며 활성 개체 통계와 미처치 LV2 이상 집계에 포함한다. 출처가 제거되면 이후 요청은 거절하며 이미 생성된 생존 개체는 유지한다.
- Windows 숨김 BelowNormal Unity EditMode 63/63, PlayMode 7/7 통과. 실제 정규 웨이브의 하이브 마더에 검증용 첫 시각·배치를 공급해 100개체 생성, 하나 제거 후 99개체와 남은 타이머 복원, 같은 시각 중복 거절, 다음 60초 경계의 추가 배치와 부모 제거 후 거절을 확인했다. 일반 지상·공중·지하 개체와 설치물 HP 저장 회귀도 통과했다. 로그는 `Game/Logs/TFCORE71A-{EditMode,PlayMode}.xml`이다.
- 기존 QA 20개 패키지의 파일 3,537개 체크섬이 일치한다. 일반 경기 자동 발동, 실제 화면과 물리 입력은 미검증이다.

## CORE71B Silence 특수 이벤트 실개체

- 기획실 GDD 278과 MONSTER18에 따라 활성 LV2 이상 개체 수가 400 이하에서 400 초과로 바뀔 때 기존 맵 지상 지점에 특수 이벤트 개체 Silence 한 마리를 등록한다. 이미 살아 있거나 최종 웨이브인 경우 해당 전환은 소비된다. Silence는 정규 웨이브 후보 31종과 정규 생성 수량에 포함되지 않으며 현재 활성 개체 집계에는 포함된다.
- 일반 지상 개체 팩토리와 NavMesh를 사용한다. HP20,000, 초거대형·지상형, 이동 3.1, 방어 50 및 기존 150m 신규 액티브 잠금은 승인값이다. 오라는 현재 위치를 따르며 사망·제거·이탈 시 즉시 해제된다. 이미 시작한 기술과 아이템, 패시브, 일반 행동 규칙은 기존대로 적용한다. 기존 공용 표시 모델을 사용하며 전용 외형과 능동 공격 동작은 연결되지 않았다.
- 새 저장에서 개체 ID·HP·위치·이벤트 순번을 복원한다. 구형 중립 표식은 같은 ID와 순번의 이벤트 개체 하나로 옮긴다. 구형 표식에는 HP가 없어 최대 HP로 초기화한다.
- Windows 숨김 BelowNormal Unity EditMode 106/106, PlayMode 8/8 통과. 경계·최종 웨이브·중복 억제, 실제 개체 이동과 150m 경계, HP 복원·구형 표식 전환, 사망 및 제거 후 해제, 진행 중 회복·아이템·기존 개체 회귀를 검증했다. 로그는 `Game/Logs/TFCORE71B-{EditMode,PlayMode}.xml`에 있다. 실제 렌더 화면과 물리 입력은 미검증이다. 기존 QA 20개 패키지의 파일 3,537개 체크섬이 일치한다.

## CORE71C Map01 고정 감염 나무 개체

- 기획실 GDD279 및 MONSTER18에 따라 Map01 숲 외곽의 기존 등록 위치 한 곳(-1040, 0, 770)에 기존 경기 시드로 일반형 90%, 감염형 10%를 배정한다. 감염형은 기존 위치 ID와 외형을 사용하며 공통 개체 수명에 HP600, 일반 방어10, 이동0으로 등록된다. 정규 웨이브 31종과 웨이브 집계는 그대로다.
- 저장은 배정, 개체 HP, 제거 여부를 기존 나무 위치 레코드에 기록한다. 이어하기는 추첨을 하지 않는다. 배정만 있는 구형 감염형은 HP600으로 복원하고, 나무 기록이 없는 구형 저장은 맵의 기본 외형을 유지한다. 제거된 나무는 이어하기 후에도 다시 나타나지 않는다.
- 숨김 BelowNormal Unity EditMode 110/110, PlayMode 두 실행 15/15 통과. 실제 Map01에서 시드 15 감염형과 시드 123 일반형, 위치·ID·기존 통행 경로, 부분 HP 및 제거 복원, 구형 레코드, 지상·공중·지하 개체와 설치물 HP 저장 회귀를 확인했다. 최초 PlayMode 4/5에서 이어하기 직후 두 번째 저장 메뉴 갱신 전에 버튼을 찾은 테스트 타이밍을 수정했다. 로그는 Game/Logs/TFCORE71C-{EditMode,Tree2-PlayMode,Regression-PlayMode}.xml이다. 근접 반응 애니메이션, 실제 화면 및 물리 입력은 미검증이다.

## CORE71D 공중·지하 정규 웨이브 목적지 갱신

- Map01에서 정규 웨이브로 등장하는 공중 4종과 지하 1종이 기존 웨이브 목적지 판단과 재요청 간격을 사용한다. 같은 좌표 요청 경로를 통해 지상 개체는 NavMesh 목적지를 받고, 공중·지하 개체는 기존 직접 이동 컴포넌트로 좌표를 받는다. 기존 맵 경계와 저장된 높이 오프셋을 사용한다.
- 자동 이동 중인 개체의 목적지와 웨이브 상태를 이어하기에서 복원하며, 기존 저장의 정지 상태도 읽는다. 정지 시 진행 중인 이동이 종료되고 제거 시 기존 웨이브 집계에서 빠진다. 지상 설치물 접근 로직과 개체별 특수 행동은 이번 검증 범위 밖이다.
- 숨김 BelowNormal Unity EditMode 110/110, PlayMode 12/12 통과. 실제 Map01 웨이브에서 공중 4종과 어비스 웜의 이동 시작, 이어하기 후 새 목적지 반영, 정지·제거 및 지상 이동, 고정 나무와 HP 저장 회귀를 확인했다. 첫 실행은 테스트 코드가 Unity의 C# 9에서 지원하지 않는 혼합 튜플 선언을 사용해 컴파일 단계에서 중단됐고, 선언을 분리한 뒤 통과했다. 결과는 Game/Logs/TFCORE71D-EditMode.xml과 Game/Logs/TFCORE71D-Retry-PlayMode.xml에 있다. 실제 화면, 수동 입력, 전투 행동은 미검증이다.

## CORE72A LV3 고급 조준 장치의 일반 파밍

- GDD287 및 ITEM_DESIGN11에 맞춰 기존 optic.advanced ID를 일반 경기 파츠 후보에 추가하고, 장착 시 공용 게임 능력치에 사거리 +200m와 치명타 확률 +10%p를 반영한다. 기존 조준 분류 슬롯을 공유하며 장착된 아이템의 ID를 저장한다. 일반 파밍 후보는 초기 승인 파츠 10종 중 4종에서 5종으로 늘었다.
- 새 경기에서는 기존 시간대별 등급 추첨과 낮은 등급 대체를 사용한다. 경량 프레임과 고급 조준 장치는 각각 성공 배치 최대 2개로 별도 집계하며, 이어하기에서 해당 수를 복원한다. 기존 저장의 파밍 버전과 후보 순서를 유지한다.
- 숨김 BelowNormal Unity EditMode 103/103, PlayMode 4/4 통과. 실제 Map01 일반 파밍에서 획득한 고급 조준 장치로 장착·교체·해제·양도와 공간 부족 차단, 최종 능력치, 인스턴스 ID 및 파밍 상한 저장 복원을 확인했다. 기존 스나이퍼 R UI가 같은 최종 사거리 속성을 읽는 것은 코드로 확인했으며 스킬 실행과 물리 입력·화면은 미검증이다. 로그는 Game/Logs/TFCORE72A-{EditMode,PlayMode}.xml에 있다.

## CORE72B 전술 통신 장비의 지원 스킬 재사용 시간 표시

- GDD291과 ITEM_DESIGN11 기준 에너지 팩은 일반 파밍과 최대 MP +100, 자연 회복 +1.5/s, 양도·이어하기가 연결돼 있다. 전술 통신 장비는 일반 파밍과 기타 슬롯 효과가 연결돼 있었으나 일부 지원 스킬 도움말에는 보정 전 재사용 시간이 나왔다.
- 자가 응급처치·의무장교 회복·정찰 이동/보조·통신 지원 스킬의 도움말에서 실제 재사용 계산을 사용한다. 장비를 든 대원의 다음 자가 응급처치 재사용 시간은 30초에서 27초로 표시된다. 이미 시작된 타이머는 장비를 양도하거나 버려도 기존 만료 시점을 사용한다.
- 숨김 BelowNormal Unity EditMode 200/200, PlayMode 재실행 6/6 통과. 고정 시드 Map01에서 파밍, 획득, 기타 슬롯 적용, 양도·버리기, 새 타이머와 진행 중 타이머, 이어하기 후 인스턴스 및 표시를 확인했다. 최초 PlayMode 4/5의 실패는 테스트가 투자 메뉴를 닫은 직후 버튼 갱신을 기다리지 않아서 발생했으며, UI 갱신 뒤 입력하도록 테스트를 수정했다. 로그는 Game/Logs/TFCORE72B-{EditMode,Retry-PlayMode}.xml에 있다. 실제 화면 렌더링과 물리 입력은 미검증이다.

## CORE72C 응급 의료 키트의 회복 타이머 경계

- GDD298 및 ITEM_DESIGN11을 대조했다. 전술 배낭은 일반 파밍과 소지 기반 과적 기준 +5, 공용 양도·저장 경로에 이미 연결돼 있다. 응급 의료 키트는 사용 시점과 만료 시점이 프레임 중간에 있을 때 실제 적용 시간만큼 회복량을 합산한다.
- LV2, 즉시 사용, 초당 HP +3·60초, 인스턴스별 재사용 180초와 비중첩을 유지한다. 기존 저장의 남은 효과 시간으로 적용 구간을 복원한다. 별도 저장 필드나 세이브 변환이 필요 없다.
- 숨김 BelowNormal Unity EditMode 205/205, PlayMode 8/8 통과. 실제 Map01 일반 파밍에서 키트를 획득해 즉시 사용했고, 효과 시작이 포함된 1초 검증 구간의 0.25초 회복분 +0.75 HP와 이어하기 후 만료가 포함된 구간의 0.75초 회복분 +2.25 HP를 확인했다. 만료 후 기본 회복과 남은 재사용 시간, 양도 뒤 아이템 ID·효과·쿨다운 회귀도 확인했다. 로그는 Game/Logs/TFCORE72C-{EditMode,PlayMode}.xml에 있다. 실제 화면과 물리 입력은 미검증이다.

## CORE72D LV3 충격파 방어구 기본 효과와 일반 파밍

- GDD299 및 ITEM_DESIGN11의 LV3 충격파 방어구를 기존 armor.shock-guard ID로 일반 Map01 파밍에 연결했다. 일반 방어 +40, 치명타 방어 10%, 최대 쉴드 50, 이동 보정 0을 장착 시 적용한다. 일반 파밍 방어구는 승인 7종 중 6종에서 7종으로 늘었다.
- 새 경기에서 기존 시간대와 등급 추첨, 동일 LV3 ID당 성공 배치 상한 2개를 사용한다. 구형 경기와 별도 예약 파밍 검증은 기존 6종 후보를 유지한다. 인스턴스 ID, 장착 슬롯과 생성 누적 수는 기존 저장 경로로 복원한다.
- 기존 F8 방어구 사용 경로는 임시 쉴드만 지원한다. 충격파 방어구의 가상 액티브는 대상 판정과 방어구 사용 경로 검증이 남아 있으며 도감에 준비 중으로 표시한다.
- 숨김 BelowNormal Unity EditMode 105/105, PlayMode 5/5 통과. 고정 시드 Map01에서 30분 전 생성 제외, 이후 일반 파밍 획득·장착, F8에서 기본 장비 상태만 적용, 기존 방어구 해제·대원 간 양도, 능력치·인스턴스·생성 상한 복원을 확인했다. 최초 PlayMode 4/5에서 테스트가 해제 대상 대원을 선택하지 않아 명령이 거절됐으며, 해제와 양도 전에 각각 명령을 내리는 대원을 선택하도록 테스트를 수정했다. 로그는 Game/Logs/TFCORE72D-{EditMode,Retry-PlayMode}.xml에 있다. 실제 화면과 물리 입력은 미검증이다.

## CORE73A 공통 게임 피해 분류 데이터와 표시

- GDD304 §6.1.1 및 §11에 따라 스킬·아이템 정의에 대표 피해 유형을 한 개만 둔다. 유형은 일반·폭발·화염·에너지·감염·출혈·환경이며 비피해의 없음과 매핑 미확정을 구분한다. 출처, 적용 형태, 범위 형태, 기존 판정 정책은 각기 별도 속성이다. 저장은 기존 정의 ID를 사용하고 분류는 정의에서 다시 읽는다.
- 현재 일반 기본공격 장비와 집중사격 정의는 일반, 소총수 W·진압병 W·재블린 W/E/R은 폭발이다. 공병 W/E는 폭발과 설치물 출처만 기입했다. 상태 판정과 수치 계산은 기존 경로를 사용한다. 슬롯에는 임시 문자 아이콘, 상세 툴팁에는 한국어 또는 영어 유형명을 표시한다.

| 아직 연결하지 않은 정의 | 남은 기획 확인 |
|---|---|
| 기관총병 W/R | W의 2차 가상 피해 및 R의 지속 영역에 지정할 대표 유형 |
| 스나이퍼 E | 모드별 성격이 다른 정의의 대표 유형 |
| 진압병 R | 이동 접촉 효과의 대표 유형 및 표시 정책 |
| 통신병 R | 미리보기 정의의 대표 유형, 적용 형태 및 판정 |
| 공병 W/E | 설치물 가상 효과의 적용 형태·범위·판정 |
| 수류탄·지뢰 아이템 | 기존 파밍 예약 ID만 존재하며 획득 가능한 아이템 효과 정의는 미등록 |

- 숨김 BelowNormal Unity EditMode 204/204, PlayMode 6/6 통과. 분류 필드 간 독립성, 스킬 슬롯 재바인딩, 기존 인벤토리 JSON 복원, 일반 Map01의 슬롯 아이콘·한글 호버·비피해 표시 생략과 회복·인벤토리·방어구 이어하기 회귀를 확인했다. 재사용되는 임시 글자 아이콘이며 최종 아트·실제 렌더링·물리 입력은 미검증이다. 로그는 Game/Logs/TFCORE73A-{EditMode,PlayMode}.xml에 있다.

## CORE73B 충격파 방어구 F8

- GDD305 및 ITEM_DESIGN11 기준, 장착한 LV3 충격파 방어구를 F8로 사용하면 착용자 주변 게임 반경 5m의 괴수에 행동불가 2초를 부여한다. HP 피해나 MP 소비 없이 기존 범위 상태와 만료 규칙을 사용한다. 일반 범위 상태의 같은 층 판정과 비중첩 규칙을 재사용하며, 형태별 별도 예외는 추가하지 않았다.
- 발동은 즉시 완료되므로 대기 중인 시전이 없다. 180초 재사용 대기시간은 기존 아이템 재사용 필드에 기록되며 장착 해제·양도와 이어하기에서 인스턴스에 남는다. 적용된 괴수 상태의 남은 시간은 기존 개체 저장 경로로 복원한다. F8 슬롯은 사용 가능 상태나 남은 시간을 표시한다.
- 숨김 BelowNormal Unity EditMode 205/205, PlayMode 6/6 통과. 일반 Map01에서 F8 버튼, 반경 경계와 범위 밖, 2초 만료, HP·MP 유지, 장착 요구, 양도·이어하기의 인스턴스 대기시간 및 괴수 상태 복원과 기존 진압병 행동불가 상태를 확인했다. 최초 PlayMode 5/6의 실패는 이어하기 직후 갱신 전 F8 표시를 읽은 테스트 타이밍이었으며, 슬롯이 갱신된 뒤 읽도록 수정했다. 로그는 Game/Logs/TFCORE73B-{EditMode,Retry-PlayMode}.xml이다. 실제 화면·물리 입력과 괴수 유형별 별도 대상 규칙은 미검증이다.

## CORE73C 리퍼의 정규 경로 도약

- GDD307과 MONSTER_ART18의 LV3 리퍼 도약을 일반 Map01에서 연결했다. 리퍼가 이미 받은 지상 경로 중 다음 구간을 향해 최대 15m를 즉시 이동한다. 45초 재사용 대기시간은 착지와 기존 목적지 재지정이 성공한 뒤 시작한다. 착지 피해는 없다.
- 기존 같은 층 판정과 지면 지지·NavMesh·장애물 검사를 사용한다. 착지할 수 없으면 기존 경로를 계속 이용하고 기존 경로 요청 간격으로 다시 확인한다. 기존 스턴·정지·이동 제약을 따르며 별도의 대상 선택을 추가하지 않았다.
- 저장은 리퍼 개체별 남은 재사용 시간과 기존 목적지를 읽는다. 이전 저장의 생략된 재사용 값은 0으로 읽는다. 사전 연출이나 층간 도약은 별도 기획 확인이 필요하다.
- 숨김 BelowNormal Unity EditMode 270/270, PlayMode 11/11 통과. 정상 웨이브 리퍼에 일반 이동 좌표를 입력해 스스로 도약하는지, 15m·45초 경계와 착지 HP, 장애물과 층 검사, 착지 프레임 저장 및 이어하기 후 목적지·쿨다운, 구형 레코드와 일반 지상·공중·지하·고정 나무·Silence 회귀를 확인했다. 최초 PlayMode 10/11에서 비동기 경로 요청 직후 저장 시 목적지가 빠졌으며, 착지 전에 유효 경로를 계산하고 즉시 적용한 뒤 통과했다. 로그는 Game/Logs/TFCORE73C-{EditMode,Retry-PlayMode}.xml에 있다. 실제 화면·물리 입력·대규모 성능은 미검증이다.

## CORE73D 연료 인벤토리 접근

- ITEM_DESIGN13에서 일반 특수 파밍 10%, 묶음 1개, 새 슬롯 최대 2개 및 항만 고정 2개를 확인했다. 연료 줍기와 대원 간 양도에 기존 보급품의 지상 직접 접근 검사를 연결했다. 연료 사용과 발전기 연계는 보류 상태다.
- 실제 Map01Settings에는 연료 고정 위치가 없다. 항만 기존 스태미나 보급 위치를 격리 테스트 설정 복제본에서만 사용해 연료 2개를 고정 배치했다. 일반 경기의 항만 연료 좌표 확정은 남아 있다.
- 숨김 BelowNormal Unity EditMode 230/230, PlayMode 4/4 통과. 일반 생성과 설정 기반 고정 생성, 우클릭 명령이 사용하는 획득 경로, 장애물 차단, 스택 2개, 양도·보관함 입출고와 이어하기에서 인스턴스 ID를 확인했다. 최초 PlayMode 3/4에서는 특수 파밍 회귀 테스트가 기존 조명 아이템만 세어 연료를 포함한 전체 집계와 불일치했다. 연료를 회귀 집계에 포함한 뒤 통과했고, 시드 123의 두 회차에서 특수 보급품 16묶음 중 연료 3묶음을 확인했다. 로그는 Game/Logs/TFCORE73D-{EditMode,Retry-PlayMode}.xml에 있다. 실제 화면·물리 입력과 운영 항만 고정 배치는 미검증이다.

## CORE73E 리퍼의 일반 층간 도약

- GDD317과 MONSTER_ART19의 18:29 승인 사항을 동기화했다. 정규 웨이브 LV3 리퍼가 이미 할당받은 일반 이동 목적지가 유효한 위층·아래층 표면에 있으면 도약할 수 있다. 장애물, 착지면, 3차원 거리 15m를 검사한다. 대기시간 45초와 착지 시 HP 유지 규칙을 적용한다. 목적지에 도달하면 이동을 종료하고, 남은 경로가 있으면 착지 프레임에 연결한다.
- 기존 `Map01Floors` 별관의 1층·2층 지형에서만 층간 동작을 검증했다. 격리 테스트에 일반 경기 설정을 적용해 정규 리퍼를 생성하고, 위층 착지 후 저장·이어하기와 대기시간 경계의 아래층 복귀를 확인했다. 같은 층 경로는 일반 `Map01`에서 검증했다.
- 일반 `Map01`의 지형 배치와 신규 도약 개체는 별도 작업이다. 실제 화면·물리 입력·전용 연출은 미검증이다.
- 숨김 BelowNormal Unity 최종 EditMode 4/4, PlayMode 14/14 통과. 최초 PlayMode는 11/12였고, 신규 검사는 별관 미리보기의 편성 단계에서 중단됐다. 테스트에 격리 일반 경기 설정을 적용한 뒤 단독 1/1과 최종 묶음이 통과했다. 결과는 `Game/Logs/TFCORE73E-EditMode.xml`, `Game/Logs/TFCORE73E-Final-PlayMode.xml`에 있다.

## CORE73F 일반 파밍 손잡이 두 종

- ITEM_DESIGN v14의 일반 손잡이 `grip.basic` LV1과 고급 손잡이 `grip.advanced` LV2를 새 일반 Map01의 파츠 후보에 연결했다. 기존 손잡이 장착 슬롯 한 개를 공유하며, 교체된 파츠는 가방으로 돌아간다. 표시용 행동 빈도 +10%·+20%는 기존 기획 카탈로그에서 읽는다. 기존 기본 손잡이의 레거시 효과는 유지했다. 새 표시값은 공격 실행에 연결되지 않는다.
- 기존 경기의 저장된 일반 파츠 추첨 버전과 격리 QA 전용 후보를 유지한다. 새 버전은 기존 등급별 규칙, 같은 분류의 낮은 등급 대체, LV3 개별 상한을 재사용한다.
- 격리 Map01에서 실제 생성과 획득, 15분 전 LV2 미생성, 인벤토리 버튼 장착 및 교체, +10%·+20% HUD 문구, 해제와 양도, 이어하기 후 장착 및 가방의 인스턴스 ID를 확인했다. 실제 입력·화면 가독성과 공격 동작은 미검증이다.
- 격리 Unity의 최종 EditMode 107/107, PlayMode 4/4 통과. 최초 EditMode 106/107에서 일반 손잡이 등록이 QA 전용 후보를 변경하는 결함이 드러났고, 두 등록 상태를 분리하여 해결했다. 검증 로그는 `Game/Logs/TFCORE73F-Final-EditMode.xml`과 `Game/Logs/TFCORE73F-PlayMode.xml`에 있다.

## CORE73G 강화 장비 모듈의 일반 파밍과 소지 표시

- ITEM_DESIGN v14 승인값에 따라 신규 일반 Map01 기타 장비 풀에 LV3 강화 장비 모듈 `gear.enhancement`를 연결했다. 기타 슬롯 한 칸을 쓰며, 같은 모듈을 둘 이상 소지해도 공격력 +20% 표시 보너스는 한 번만 적용된다. 공격 계산이나 실행에는 연결하지 않았다.
- 30분 이후 기존 LV3 티켓만 사용하며, 성공 배치 기준 동일 ID 최대 2개다. 상한 이후에는 기존 같은 분류 하위 등급 후보를 사용한다. 기존 경기의 생성 버전·QA 전용 후보와 구형 `gear.vitals`의 최대 HP·MP +50 효과를 보존했다.
- 숨김 BelowNormal에서 EditMode 112/112, 최종 PlayMode 4/4 통과. 일반 파밍에서 30분 전 미생성, 2개 성공 배치, 비중첩 표시, 양도·드롭, 이어하기 후 각 인스턴스 ID와 생성 상한을 확인했다. 첫 PlayMode 3/4에서 신규 테스트 저장 이름이 UI의 36자 제한을 넘어 잘렸고 이름만 줄여 다시 통과했다. 로그는 `Game/Logs/TFCORE73G-EditMode.xml`, `Game/Logs/TFCORE73G-Final-PlayMode.xml`에 있다. 실제 화면·물리 입력·공격 동작은 미검증이다.

## QA74A Windows x64 중간 검수판

- 게임 소스 `ef6cbd8`에 패키징 진입점을 추가한 `8e3e772`에서 `Game/Builds/TFQA74A`를 만들었다. 한글 안내와 일반/성능 기록/기록 검토/격리 QA 9병과 실행 파일을 제공한다.
- EditMode 43/43, PlayMode 22/22(시드 123 19건, 시드 15 3건), 패키지 실행 5/5, 기록 검토 1/1 통과. 패키지 목록의 176개 파일과 기존 QA 20개 검수판의 3,537개 파일 SHA-256을 확인했다.
- 실제 화면·물리 입력·플레이 FPS/GPU·공격/전투 및 전체 스킬 직접 플레이는 별도 검수다. 세부 범위와 SHA-256은 `Docs/QA/TFQA74A/VERIFICATION.md`에 기록했다.

## CORE74B 자동소총 분류의 가상 장비 카탈로그

- ITEM_DESIGN v14의 Vesper·Rook(LV2), Aegis·Swift(LV3)를 기존 고유 ID와 호환 병과로 일반 Map01 파밍에 추가했다. 게임 규칙상 기존 자동소총 분류이며, 일반 인벤토리에 하나씩 소지·양도·저장할 수 있다. 한국어·영어 장비 설명에는 카탈로그 숫자를 표시한다. Aegis·Swift의 치명타 10% 단위는 미확정으로 표시한다.
- 기존 장비 60/40 분류와 그 안의 자동소총 40% 티켓, 시간별 등급, 성공 생성 기준 LV3 각 2개, 같은 분류의 하위 LV 대체를 재사용한다. 승인된 네 정의가 없는 티켓은 생략한다. 기존 방어구 티켓 순서와 구형 저장의 추첨 버전은 보존한다.
- 이 네 정의는 표시용 인벤토리 아이템이다. 기존 F7 장착 아이템을 교체하지 않으며 가상 공격 계산·무기 동작·게임 발사에는 연결하지 않았다.
- 최종 EditMode 23/23, PlayMode 4/4 통과. 최초 EditMode 22/23은 시드 123이 30분 전에 LV2 두 종을 모두 추첨한다는 테스트 가정이었다. 같은 시드에서 등장 시점, 전체 네 ID와 각 LV3 상한을 각각 검사하도록 픽스처를 수정했다. 일반 Map01 획득·표시 문구·양도·이어하기, 기존 QA 미리보기와 방어구 회귀를 확인했다. 실제 화면·물리 입력·공격 동작은 미검증이다. 로그는 `Game/Logs/TFCORE74B-Final-EditMode.xml`, `Game/Logs/TFCORE74B-PlayMode.xml`에 있다.

## CORE74C 카탈로그 장비의 F7 표시 장착

- Vesper·Rook·Aegis·Swift는 일반 Map01에서 가방 항목이나 F7로 끌어 놓기를 통해 표시 장착한다. F7을 누르면 가방으로 해제한다. 교체된 표시 장비는 새 장비가 있던 칸에 돌아간다. 가방이 가득 찼거나 받을 병과가 호환되지 않으면 양도·해제를 거절하고 원래 인스턴스를 보존한다.
- F7 표시 항목을 양도하거나 드롭할 수 있다. 저장에는 기존 주 장비와 표시 장비의 인스턴스를 각각 기록하고 중복 ID와 잘못된 병과를 거절한다. 구형 저장에는 표시 장비가 없다. 기존 경기의 장비·파밍 데이터와 격리 QA 미리보기는 유지했다.
- F7의 표시 장비 선택과 툴팁은 기존 게임 동작에서 사용하는 주 장비와 분리했다. 공격·피해·발사 계산에는 연결하지 않았다. Aegis·Swift 치명타 +10%의 단위는 미확정으로 유지한다.
- EditMode 27/27, 최종 PlayMode 5/5 통과. 일반 Map01에서 F7 표시 장착·교체·해제, 가득 찬 가방의 거절, 양도, 이어하기, 드롭·재획득을 검증했다. 최초 PlayMode 4/5는 먼저 비운 상자의 정의를 다시 읽은 테스트 픽스처 오류였다. 빈 상자를 건너뛰도록 수정해 같은 시드로 통과했다. 실제 화면·물리 입력·공격 동작은 미검증이다. 로그는 `Game/Logs/TFCORE74C-EditMode.xml`, `Game/Logs/TFCORE74C-Final-PlayMode.xml`에 있다.

## CORE74D 저격소총 분류 카탈로그와 F7 표시 장착

- ITEM_DESIGN v14와 GDD v317의 Falcon·Specter(LV2), Horizon·Sentinel(LV3)을 일반 Map01의 기존 저격소총 분류 티켓에 연결했다. 스나이퍼만 소지·양도·F7 표시 장착할 수 있다. 기존 인스턴스 교체·해제·저장 복원 경로를 재사용한다.
- 승인된 장비 분류 비율과 LV 시간 규칙을 유지한다. LV3 같은 ID는 성공 생성 최대 2개이며, 한도가 찬 뒤에는 같은 분류의 하위 LV 후보를 사용한다. 옛 생성 버전을 읽어 같은 후보 풀로 이어가며 새 저격소총 분류 선택은 기존 방어구·자동소총의 ID 선택 순서를 소모하지 않는다.
- Horizon·Sentinel은 승인된 치명타 +15%p를 표시한다. Aegis·Swift는 기존 단위 미확정 표시를 유지한다. 카탈로그 장착·표시 수치는 일반 인벤토리 범위이며 공격·피해·발사 계산에 연결하지 않았다.
- 최종 EditMode 32/32, PlayMode 6/6 통과. 네 저격소총 항목의 정상 파밍과 슬롯 저장, 스나이퍼 외 병과 거절, Falcon·Specter의 일반 Map01 표시 장착·교체·해제·양도·이어하기, 기존 자동소총·방어구·QA 미리보기 회귀를 확인했다. 처음에는 테스트 매개변수화 과정에서 이전 지역 변수명이 남아 컴파일이 중단됐고 수정 후 실행했다. 로그는 `Game/Logs/TFCORE74D-Final-EditMode.xml`, `Game/Logs/TFCORE74D-PlayMode.xml`에 있다. 실제 화면·물리 입력·공격 동작은 미검증이다.

## CORE74E 샷건·기관총 분류의 일반 파밍과 F7 표시 장착

- ITEM_DESIGN v14와 GDD v317을 대조해 승인된 샷건 Morrow·Bastion(LV2), Reaver·Rampart(LV3), 기관총 Tempest(LV2)·Cyclone(LV3)을 기존 ID로 일반 Map01 파밍에 연결했다. 샷건은 공병·진압병·재블린, 기관총은 기관총병의 F7 표시 장착·교체·해제·양도·저장 경로를 사용한다.
- 기존 장비 분류 티켓, 시간별 LV, 같은 LV3 ID당 성공 생성 최대 2개와 같은 분류의 하위 LV 대체를 유지한다. 구형 저장은 저장된 후보 버전을 사용한다. 기존 방어구·자동소총·저격소총의 선택 순서를 보존한다.
- Reaver·Rampart·Cyclone의 치명타 +10%p와 Tempest의 게임 이동 스탯 +0.05는 승인된 표시값이다. 이번 여섯 아이템의 표시값에 새로 정해야 할 수치는 없었다. 실제 게임 스탯 적용, 공격·피해·조준·발사 계산 및 Aegis·Swift의 기존 치명타 단위 미확정은 별도 범위다.
- EditMode 39/39, PlayMode 8/8 통과. 여섯 ID의 저장·병과 제한, 시간별 등장과 LV3 상한을 확인했다. 일반 Map01에서 공병의 Morrow·Bastion과 기관총병의 Tempest·Cyclone을 포함한 네 분류의 파밍·F7 표시 장착·교체·해제·양도·드롭·이어하기를 검사했다. 로그는 `Game/Logs/TFCORE74E-EditMode.xml`, `Game/Logs/TFCORE74E-PlayMode.xml`에 있다. 실제 화면과 물리 입력은 미검증이다.

## CORE74F 신속 장전 모듈과 공통 탄환 파츠

- ITEM_DESIGN v14 승인값으로 LV1 신속 장전 모듈 `reload.quick`과 LV2 철갑탄 `modifier.ammo-common`을 일반 Map01 파츠 파밍에 추가했다. 새 경기는 기존 시간별 LV·대체 규칙을 쓰고, 구형 저장은 당시 후보 목록을 사용한다.
- 신속 장전 모듈과 철갑탄은 각각 한 개를 장착하는 별도 슬롯을 쓴다. 현재 활성 장비에서 신속 장전 모듈은 공통 호환, 철갑탄은 자동소총·저격소총·기관총과 호환된다. 반자동소총은 승인된 공통 그룹이지만 후속 계열이므로 일반 생성·검증에 포함하지 않았다. 샷건·에너지·화염 계열 전용 파츠도 일반 후보에서 제외했다.
- 기존 F7 장착·교체·해제·양도 및 저장 경로를 사용한다. 가상 재장전 대기 −0.5초와 게임 공격력 +20%는 툴팁과 장착 정보용 수치이며 발사·재장전·공격 계산에는 연결하지 않았다.
- EditMode 132/132 및 구형 미리보기 ID를 추가한 선별 호환성 검사 23/23, 최종 PlayMode 8/8 통과. 일반 Map01에서 파츠 생성과 표시 장착·교체·양도·저장·해제를 확인했다. 첫 PlayMode 6/8은 새 파츠 풀 버전의 이전 기대값과 수동 해제가 이어하기 후 자동 완료된다는 테스트 가정 때문이었다. 기존 초기 정지 규칙에 따라 대기 작업은 취소되고 파츠는 장착된 채 복원되며, 다시 해제하면 동일 ID가 가방으로 돌아오는 것을 확인했다. 로그는 `Game/Logs/TFCORE74F-EditMode.xml`, `TFCORE74F-Compatibility-EditMode.xml`, `TFCORE74F-Final-PlayMode.xml`에 있다. 실제 화면·물리 입력·발사·재장전·공격 동작은 미검증이다.

## CORE75A 기존 9병과·Map01 콘텐츠 연결 현황

기준 소스는 `dd48def819c9dc9e95e4244d96330273c36601bb`, 기획은 GAME_DESIGN v317, ITEM_DESIGN v14, MONSTER_ART_DESIGN v19이다. 일반 연결 수는 새 Map01 경기의 진입점 기준이다. 등급·시점·생성 한도가 있는 후보 수를 한 경기의 출현 수로 해석하지 않는다. 데이터, UI, 생성·저장에 대한 증거와 효과 실행 증거는 별도로 기록한다.

| 범위 | 데이터 등록 | 일반 경기 연결 | 남은 범위 |
|---|---:|---|---|
| 기존 9병과 QWER | 36/36 슬롯, 공유 ID 합산 시 33개 | 34/36 사용·패시브·부분 적용 진입점. B 훈련 별도 | 2개 미리보기 전용(소총수 R, 통신병 R). 기관총병 W 일부 결과, 스나이퍼 E 일부 모드·R 일부 자원, 공병 W/E 설치 이후 효과·R 일부 역할은 미연결. 34는 전체 효과 완료 건수가 아님 |
| 일반 몬스터 LV1~4 | 31/31 (8·8·7·8) | 지상 26·공중 4·지하 1, 일반 생성·수명·저장 경로 | 고유 능력·종합 행동 검증 별도. 하이브 마더는 추가 생성 경로가 있으나 첫 시점·배치·종 배분이 미정이어서 일반 자동 기동 보류 |
| 고정·특수 몬스터 | 2/2 (감염 나무, Silence) | 정규 풀 밖에 각각 기존 위치 시드 배정과 별도 이벤트 | 나무는 실제 등록 위치 1곳, 전용 외형·전체 행동 검증 별도 |
| 초기 주 장비 | 19/19 (기존 5 + 표시 장비 14) | 기존 5는 초기/기존 경로, 새 일반 파밍·F7 표시 장착은 14/19 | 14는 일반 인벤토리·표시만. 실제 스탯·공격 효과 미연결. Aegis·Swift 치명타 단위 미확정. 후속 반자동 5는 범위 밖 |
| 기본 소모품 | 8/8 | 일반 추첨 8/8 | 회복·강화·스태미나와 나머지 카탈로그 ID를 구분. 제외한 전투성 항목의 실제 효과 검증 별도 |
| 특수 소모품 | 5 추첨 ID, 3 실물 정의 | 3/5 (조명탄·조명총·연료) | 수류탄·지뢰 2개 추첨 예약. 연료는 보관·양도·저장만 지원하며 항만 고정 2개 좌표와 사용처 보류 |
| 기타 장비 | 5/5 (후속·레거시 정의 별도) | 일반 추첨 5/5 | 배낭·에너지 팩·통신 장비·의료 키트의 승인 효과는 연결. 강화 모듈 1종은 표시·소지이며 실제 공격 계산 미연결 |
| 방어구 | 7/7 | 7/7 파밍 및 F8 장착 | 충격파 방어구는 기존 비피해 상태 경로에 연결. 종합 전투 검증 별도 |
| 설치물 | 8/8 (예약 ID 포함) | 7/8 일반 추첨·설치 | 거치형 1종은 추첨 예약이며 자동 배치 보류 |
| 초기 파츠 | 10/10 (미리보기 포함) | 9/10 파밍·인벤토리 | 샷건 전용 1종은 미리보기. 후속 에너지·화염 2종 별도. 신속 장전·공통 탄환 등 표시 전용과 실제 경량 프레임 이동 보정을 구분 |

대표 피해 유형은 일반·폭발·화염·에너지·감염·출혈·환경 7개다. 비피해와 미정은 구별한다. CORE73A와 현재 정의에서 **대표 유형 미정 5개 슬롯**(기관총병 W/R, 스나이퍼 E, 진압병 R, 통신병 R), **대표 유형은 있으나 적용 형태·범위·판정이 남은 2개 슬롯**(공병 W/E), **실물 정의 대기 2개 아이템**(수류탄·지뢰)을 확인했다. 구현 대기와 기획 대기가 일부 중복되므로 표의 행을 합해 전체 잔여 건수로 쓰지 않는다.

근거는 `ClassSkills` 및 `SkillRegistryTests`, `Map01MonsterDesignCatalog`·`MonsterCatalog`와 CORE69C/E·70A·71A–C, `ApprovedEquipmentCatalog`·`FarmPolicy`·`FarmSession`·`Encounter.Farming`·`EquipmentContent`와 CORE73A–74F에 있다.

### 일반 물자 보관함 수정

보관함 행을 표시한 뒤 같은 슬롯의 물자가 바뀌면 기존 버튼은 새 물자를 옮겼다. 입고·출고 버튼이 표시한 인스턴스 ID와 현재 슬롯의 ID를 확인하고, 일치할 때만 기존 용량·수량·접근 검사와 양도를 실행하도록 수정했다. 기존 저장 형식과 기획 수치는 유지한다.

- 변경 전 PlayMode 재현 0/1: 에너지 회복제를 표시한 행으로 스태미나 회복제가 입고됐다. 변경 후 EditMode 257/257, PlayMode 6/6 통과. Map01 보관함의 오래된 행 거절, 갱신 후 정상 입고·출고, 설치·회수·이어하기 및 장비·파츠 인벤토리 회귀를 확인했다. 로그는 `Game/Logs/TFCORE75A-Before-PlayMode.xml`, `Game/Logs/TFCORE75A-PlayMode.xml`, `Game/Logs/TFCORE75A-EditMode.xml`에 있다. 실제 화면·물리 입력·전투 및 전체 스킬 수동 검수는 범위 밖이다.

## CORE75B 샷건 전용 파츠의 일반 Map01 연결

- ITEM_DESIGN v14에 따라 `modifier.ammo-shotgun`의 기존 ID와 LV2를 사용한다. 새 Map01 경기의 기존 파츠 추첨에 이 항목을 포함해 초기 파츠 후보가 9종에서 10종이 됐다. 이전에 저장한 경기는 저장 당시 후보 버전으로 이어간다.
- 초기 호환 장비 중 자동소총·저격소총·기관총은 공통 파츠를, 샷건은 샷건 전용 파츠를 쓴다. 두 파츠가 사용하는 장착 슬롯은 하나다. 기존 병과별 장비 제한을 따르며, 장착과 저장 복원에서 동일한 아이템별 호환 검사를 적용한다. 후속 에너지·화염 파츠는 비활성 상태다.
- F7 장착 정보의 게임 공격력 +20%는 표시용이다. 공격·피해·발사 계산에는 연결하지 않는다. 기존 QA 미리보기 저장은 같은 정의 ID와 인스턴스 ID로 읽는다.
- 숨김 BelowNormal Unity EditMode 136/136 및 PlayMode 7/7 통과. 일반 Map01의 시간별 획득·F7 장착·교체·해제·양도·이어하기, 공통 파츠 거절, 저장 데이터의 호환·슬롯 제약과 구형 추첨 버전을 확인했다. 로그는 `Game/Logs/TFCORE75B-EditMode.xml` 및 `Game/Logs/TFCORE75B-PlayMode.xml`이다. 실제 화면·물리 입력·공격 동작은 미검증이다.

## CORE75C 거치형 기관포의 일반 Map01 설치물 등록

- GDD와 ITEM_DESIGN의 기존 ID `mounted`를 일반 Map01 설치물 추첨에 연결했다. 기존 티켓 5%, 1개 묶음, 슬롯당 1개, 설치시간 2.5초, 기본 HP300과 MP300을 사용한다. 직접 추첨과 발전기 상한 시 재추첨의 기존 가중치·배치 제약을 유지한다. 이전 경기 저장은 예약 티켓을 포함한 당시 생성 규칙으로 이어간다.
- 기존 설치 지점 검사, 완료 시 1개 차감, 취소 시 보존, 소유자·HP·MP·설치물과 물품 ID, 일반 회수·제거·저장을 재사용했다. 1인 탑승·하차는 기존 비전투 상호작용을 사용한다. 탑승자가 하차해야 회수할 수 있다. 수동 MP 소모 버튼은 격리 QA 전용이다. 공격·발사·타겟팅과 무기 동작은 연결하지 않았다.
- 숨김 BelowNormal Unity EditMode 60/60 및 PlayMode 5/5 통과. 일반 Map01의 생성·획득·설치 시전 경계·취소·완료 차감, 단일 탑승, HP/MP/소유권 저장, 하차 후 회수와 일반 구조물 제거를 확인했다. 이전 추첨 버전, 나머지 설치물, 보관함 및 QA 좌석을 회귀 검사했다. 로그는 `Game/Logs/TFCORE75C-EditMode.xml`과 `Game/Logs/TFCORE75C-PlayMode.xml`에 있다. 실제 화면·물리 입력·전투는 미검증이다.

## CORE75D 특수 소모품의 인벤토리 등록

- ITEM_DESIGN v14의 예약 ID `grenade`와 `mine`을 일반 Map01의 특수 소모품에 연결했다. 특수 분류 내 추첨은 수류탄 30%, 지뢰 20%이며 각각 묶음 2개, 슬롯 최대 3개다. 기존 세 항목의 티켓과 수량은 유지한다. 기존 저장은 당시의 후보 구성으로 계속 생성한다.
- 두 아이템은 일반 획득·중첩·양도·드롭·보관함·이어하기 경로를 사용한다. 슬롯에는 사용 불가를, 툴팁에는 대표 유형 Explosive와 사용 효과 미연결을 표시한다. 효과, 적용 형태, 범위, 판정 정책은 미연결이다.
- 숨김 BelowNormal Unity EditMode 137/137, PlayMode 6/6 통과. 두 아이템의 Map01 생성·획득, 3개 한도 및 분리, 양도·드롭·보관함 입출고, 바닥과 인벤토리·보관함 ID 복원, 사용 거절과 기존 특수 물자 회귀를 확인했다. 로그는 `Game/Logs/TFCORE75D-EditMode.xml`과 `Game/Logs/TFCORE75D-PlayMode.xml`에 있다. 실제 화면, 물리 입력, 미연결 효과는 미검증이다.

## CORE75E 콜로서스의 일반 이동 도약

- GAME_DESIGN v317과 MONSTER_ART_DESIGN v19의 게임 이동값을 사용한다. 콜로서스는 이미 지정된 일반 이동 경로에서 최대 15m, 재사용 30초로 도약한다. 기존 유효 착지면 검사와 경로 이어가기 규칙을 공통으로 사용하므로 같은 층·위층·아래층으로 이동할 수 있다. 리퍼는 종전 15m·45초와 기존 발동 조건을 유지한다.
- 이어하기는 개체별 남은 도약 재사용 시간, 층과 일반 이동 목적지를 복원한다. 구형 저장의 리퍼 전용 필드도 읽는다. 콜로서스의 별도 자동 발동 조건과 착지 효과는 미연결이다.
- 숨김 BelowNormal Unity EditMode 87/87, PlayMode 5/5 통과. 같은 층 이동과 Map01Floors의 위·아래층 착지, 거리·장애물 제한, 재사용 직전/직후, 저장 복원, 리퍼·공중형 기존 이동을 확인했다. 첫 컴파일에서 매개변수화한 저장 이름의 상수 선언을 고쳤다. 이어진 EditMode 86/87에서 필드 별칭이 구형 JSON 값을 읽지 못하는 것을 확인해 구형 필드를 직접 읽도록 수정했다. 최종 로그는 `Game/Logs/TFCORE75E-Compatible-EditMode.xml`과 `Game/Logs/TFCORE75E-PlayMode.xml`이다. 실제 화면·물리 입력·전투는 미검증이다.

## CORE75F 하이브 마더의 추가 생성 일정과 위치 계획

- 기획실 GAME_DESIGN v318에 따라 일반 정규 웨이브에서 하이브 마더가 등장하면 첫 60초 타이머를 시작한다. 기한에 도달한 보스의 현재 게임 위치에서 반경 30m 안의 서로 다른 NavMesh 지점 100개를 기존 위치 검사로 준비한다. 준비가 끝난 생성은 기존 팩토리로만 전달하며, 다음 기한은 처리 후 60초다. 제거 또는 경기 종료 후에는 새 요청을 받지 않는다.
- 이어하기에서는 개체 ID·현재 위치·남은 타이머로 위치 계획을 다시 계산한다. 구형 저장에서 타이머가 없던 개체의 이전 등장 시각은 추정하지 않는다. 정규 웨이브의 선택 난수·정규 수량과 별도 추가 개체 생존·미처치 집계를 유지한다.
- LV2 종 배분은 기획 미확정이다. 게임은 자동으로 종을 배정하거나 개체를 생성하지 않는다. 테스트에서만 고정된 합성 목록을 공급해 팩토리 연결과 중복 방지·저장 복원을 확인한다.
- 숨김 BelowNormal Unity EditMode 108/108 및 최종 PlayMode 5/5 통과. 최초 PlayMode 3/4는 첫 이어하기 직후 HUD가 갱신되기 전에 두 번째 저장 메뉴를 연 테스트 오류였다. 한 프레임을 기다린 뒤 같은 시드로 통과했다. 로그는 `Game/Logs/TFCORE75F-EditMode.xml`, `Game/Logs/TFCORE75F-PlayMode.xml`, `Game/Logs/TFCORE75F-Final-PlayMode.xml`이다. 실제 화면·물리 입력·전투는 미검증이다.

## CORE76A 공병 R 운반 지원 유닛의 물자 획득과 양도

- 운반 지원 유닛의 작업 패널에서 바닥 물자를 우클릭하면 해당 유닛의 기존 획득·수용량 검사를 실행한다. 별도 물자 선택 상태에서도 우클릭으로 확정할 수 있다. 거리가 먼 물자는 기존처럼 거절하며 자동 접근은 보류한다.
- 양도 버튼이 표시한 물품 인스턴스 ID를 입력에 포함한다. 버튼을 누르기 전에 슬롯이 바뀌거나, 클릭 후 받을 아군을 고르는 동안 첫 물품이 교체되면 양도를 거절한다. 물자 보관함의 기존 ID 비교를 공통 인벤토리 검사로 재사용했다.
- 기존 두 슬롯의 중첩과 가득 찬 경우 거절, 아군에게 9m 이내 양도, 장비 소지 및 개체 제거 시 드롭, 저장 복원을 유지했다.
- 숨김 BelowNormal Unity EditMode 181/181 및 PlayMode 5/5 통과. Map01의 우클릭 입력 경로, 양도 양쪽 시점의 ID 검사, 정상 양도와 남은 스택 복원, 보관함 회귀, 두 슬롯·9m·가득 찬 경우 거절·장비 소지·제거 후 드롭을 확인했다. 로그는 `Game/Logs/TFCORE76A-EditMode.xml`과 `Game/Logs/TFCORE76A-PlayMode.xml`이다. 실제 화면·물리 입력은 미검증이다.

## CORE76B 공병 설치물 수리의 저장·이어하기

- 운반 지원 유닛은 별도 재고 개체이며 일반 게임 이동 요청과 완료 이벤트에 연결되어 있지 않다. 기존 범위 안 즉시 획득은 유지하고, 범위 밖 대기 획득은 미연결로 남겼다.
- 공병의 기존 보조 W 수리는 일반 Map01의 거치형 설치물에도 적용됐지만, 진행 중 저장에서 해당 설치물 종류가 허용 목록에 없어 복구 저장을 거절했다. 기존 설치물 ID·대원 ID·수리 유효성 검사와 저장 복원 경로에 같은 종류를 추가했다. HP와 MP의 기존 수리 동작 및 수치, 취소, 저장 데이터 형식을 유지한다.
- 변경 전 PlayMode 1/2에서 거치형 설치물 수리 중 복구 저장이 Unsafe로 거절되는 것을 재현했다. 변경 후 숨김 BelowNormal Unity EditMode 102/102, PlayMode 6/6 통과. 복구 저장, 수동 저장·이어하기, 수리 재개·Esc 취소와 기존 발전기·운반 유닛 회귀를 확인했다. 로그는 `Game/Logs/TFCORE76B-Before-PlayMode.xml`, `Game/Logs/TFCORE76B-EditMode.xml`, `Game/Logs/TFCORE76B-PlayMode.xml`이다. 실제 화면·물리 입력·전투는 미검증이다.

## CORE76C 강화 장비 모듈의 일반 능력치 조회

- LV3 강화 장비 모듈의 승인된 +20%를 캐릭터의 소지 패시브 능력치 조회에 연결했다. 기존 첫 소지 패시브 선택을 재사용하며, 조회는 백분율과 같은 배율을 반환한다. 인벤토리의 활성 모듈 표시는 캐릭터 조회값을 읽는다.
- 하나 이상 소지할 때 1.20배, 소지하지 않을 때 1.00배다. 인스턴스의 소유권으로 매번 계산해 양도·드롭·저장 복원 후 자동으로 갱신된다. 저장 데이터나 비전투 능력치 수식 및 실제 공격·피해 경로는 변경하지 않았다.
- 숨김 BelowNormal Unity EditMode 215/215 및 PlayMode 4/4 통과. 합성 기본값 75의 조회 결과 75/90, 소지·중복·양도·드롭·이어하기, 화면 문구의 조회값 일치와 최대 HP/MP·이동·회복·쿨타임 회귀를 확인했다. 로그는 `Game/Logs/TFCORE76C-EditMode.xml`과 `Game/Logs/TFCORE76C-PlayMode.xml`이다. 실제 공격·피해 적용은 미연결이며 실제 화면·물리 입력은 미검증이다.

## CORE76D F7 카탈로그 장비의 이동 보정과 스탯 조회

- 일반 F7 장착 후보 14종의 카탈로그 수치를 기존 아이템 정의에서 읽는다. 인벤토리 툴팁과 장착 상태 조회는 같은 수치를 사용한다. Aegis·Swift 치명타는 목록과 도감에서 단위 미확정으로 표시한다. 나머지 승인 사거리와 치명타는 조회·표시 전용이다.
- Rook과 Tempest를 F7에 장착하면 기존 일반 보행 집계에 이동 스탯 +0.05를 한 번 반영한다. 승인된 게임 단위 환산으로 일반 상태에서는 +0.5m/s다. 가방 보관 중에는 적용되지 않으며, 교체·해제·양도·드롭·이어하기 후 현재 F7 소유권에서 다시 조회한다. 기존 이동 배율·제한을 따르며 실제 공격 계산과는 별도다.
- 숨김 BelowNormal Unity EditMode 137/137, PlayMode 7/7 통과. 카탈로그 14종과 미정 치명타, 네 병과의 기존 장착 경로, Rook·Tempest의 보행 스탯 및 NavMesh 에이전트 속도, 장착·교체·해제·양도·드롭·이어하기와 기존 파츠를 확인했다. 로그는 `Game/Logs/TFCORE76D-EditMode.xml`과 `Game/Logs/TFCORE76D-PlayMode.xml`에 있다. 실제 화면·물리 입력·전투는 미검증이다.

## CORE76E 헌터 이동 버프 상태

- 기획실 GAME_DESIGN v318의 헌터 이동 스탯 +0.2, 지속 10초, 재사용 대기 60초를 실제 Map01 헌터에 연결했다. 기존 이동 상태 계산을 거쳐 일반 상태의 게임 속도가 +2m/s가 된다. 개체별 단일 상태이며 재사용 대기 중 추가 요청으로 중첩되거나 지속시간이 갱신되지 않는다.
- 자동 발동 조건은 미확정이다. 명시적으로 전달된 게임 상태 요청만 받으며, 일시정지 동안 게임 시간이 흐르지 않는다. 저장은 남은 지속시간과 재사용 시간을 구분하고 기존 저장의 빈 필드는 비활성으로 복원한다. 제거 시 상태를 정리한다.
- 숨김 BelowNormal Unity EditMode 109/109, PlayMode 4/4 통과. 실제 Map01에서 개체별 속도, 10초·60초 경계, 중복 거절, 일시정지, 이어하기와 제거, 다른 개체와 기존 이동 회귀를 확인했다. 로그는 `Game/Logs/TFCORE76E-EditMode.xml`과 `Game/Logs/TFCORE76E-PlayMode.xml`이다. 실제 화면·물리 입력·전투는 미검증이다.

## CORE76F 타이탄 이동 저하 상태

- 기획실 GDD v318과 사용자 승인에 맞춰 기존 Map01 타이탄의 명시적 상태 요청을 연결했다. 일반 범위 판정에 들어오는 활성 대원의 이동 스탯을 10초간 0.3 낮추고, 상태가 전달되면 타이탄의 재사용 대기시간을 60초로 설정한다. 같은 효과는 하나만 적용된다. 기존 거리 판정을 사용하며 별도 층 규칙을 도입하지 않았다.
- 자동 발동 시점은 미확정으로 보류했다. 일시정지 시 시간이 흐르지 않으며 이어하기는 대원 효과와 타이탄의 남은 재사용 시간을 복원한다. 이미 받은 효과는 기존 시간대로 만료되며 타이탄이 비활성화되면 새 요청을 보낼 수 없다.
- 숨김 BelowNormal Unity EditMode 110/110과 PlayMode 5/5 통과. 정상 Map01 개체의 반경 경계, 이동 에이전트 속도, 중복·만료·재사용·일시정지·이어하기 및 헌터와 기존 이동 상태를 확인했다. 결과는 `Game/Logs/TFCORE76F-EditMode.xml`과 `Game/Logs/TFCORE76F-PlayMode.xml`이다. 실제 화면·물리 입력·전투는 미검증이다.

## CORE77A 헌터·타이탄 이동 상태 자동 발동

- GDD v321에 맞춰 일반 Map01 헌터는 등장 시 이동 스탯 +0.2를 10초간 얻으며, 기존 저장 타이머로 60초 주기를 유지한다. 타이탄은 게임 좌표 반경 100m에서 유효한 대원을 감지할 때 이동 스탯 −0.3을 10초간 적용한다. 60초가 지난 뒤 유효 대원이 범위에 있으면 재적용하고, 범위가 비어 있으면 대기한다.
- 양쪽 모두 기존 시간·거리·비중첩 효과를 사용한다. 이어하기에서 생성되는 헌터는 저장된 남은 시간부터 재개한다. 기존 저장에 발동 타이머가 없으면 다음 활성 프레임부터 새 규칙을 적용한다.
- 일반 Map01의 등장·만료·반복·범위 입출·일시정지·이어하기 자동 검사를 갱신했다. PC 부하가 지속되어 Unity EditMode/PlayMode 실행은 0건이며 실제 화면·물리 입력·전투도 미검증이다. 정적 diff 검사와 기존 QA 21개 체크섬 목록 및 파일 수 3,713개를 대조했다.

## CORE77B QA74A 상자 및 투자 키 피드백

- 일반 파밍 상자가 비면 표시와 선택 대상에서 제외하고 주변 획득 후보에서도 건너뛴다. 남은 아이템과 기존 묶음 획득 규칙을 유지한다. 소진된 상자는 기존 저장 필터에서 제외되어 이어하기에 나오지 않는다.
- Esc로 F10 기본 메뉴와 SP 창을 닫고, F10에서 이전 게임 시간 배율로 복귀한다. SP 탭의 Q/W/E/R/B와 행 버튼은 같은 투자 규칙을 사용한다. 마지막 SP를 쓰면 창을 닫고 그 프레임의 월드 입력을 차단한다. 잠금·포인트 부족은 창과 잔여 포인트를 유지한다.
- Unity PlayMode 2/2 통과. Esc와 F10, O 사용자 설정 키, Q/W/E/R/B, 마우스 버튼의 마지막 SP, 잠금·부족, 마지막 획득 후 상자 표시 제거 및 저장 복원을 검증했다. 별도 사용자 화면·물리 입력은 미검증이다. CPU 부하로 EditMode와 기존 QA 3,713개 파일 SHA-256 대조는 보류했다. CORE77A-V PlayMode 4/4는 별도 선행 실행 결과이다.

## CORE77C 게임 사거리와 스킬 범위 프리뷰

- A 선택 모드는 활성 대원의 기존 최종 게임 사거리를 원으로 읽어 표시한다. 지정형 스킬의 사용 거리에는 실선 원, 효과 반경에는 점선 원, 정의된 경로 폭에는 점선 윤곽과 각각 다른 라벨을 표시한다. 승인된 거리와 반경·폭 데이터만 사용한다.
- 선택 변경, Esc, 모드 전환, 기존 명령 접수 및 O 투자 모드 진입·종료에서 프리뷰를 정리한다. 기존 O 투자 입력 차단과 게임 판정은 유지한다.
- 첫 PlayMode 2/3에서 격리 프로필에 진압병이 잠겨 프리뷰 픽스처 1건이 실패했다. 테스트 프로필에서 기존 해금 경로를 사용한 후 PlayMode 3/3이 통과했다. 프리뷰 값·경로 폭·정리 및 CORE77B 입력·상자 회귀를 확인했다. 후속 CPU 부하로 EditMode 및 QA 21개 패키지 3,713개 파일별 SHA-256 대조를 보류했다. 실제 렌더와 물리 입력은 미검증이다.

## CORE78A 크리퍼 가상 출혈 상태 요청

- 명시적으로 전달된 크리퍼 상태 요청의 유효 추첨값을 하급 70%, 상급 30%로 분류한다. 기존 공통 게임 출혈 하급 60초·상급 300초, 동일 상태 갱신, 상급 우선, 해제와 저장 복원 경로를 사용한다. 정상 경기의 자동 발동을 연결할 독립 상태 이벤트가 없어 명시적 요청까지만 반영했다.
- 첫 Unity 실행은 테스트가 기존 남은 시간 메서드에 잘못된 인자를 전달해 컴파일에서 중단됐다. 호출을 바로잡은 뒤 숨김 BelowNormal PlayMode 3/3 통과. 명시적 요청, 하급·상급 처리, 일시정지, 이어하기, 해제 및 헌터·타이탄 일반 상태 회귀를 확인했다. CPU 부하로 EditMode와 이전 QA 3,713개 파일의 SHA-256 대조는 보류했다. 새 검수판은 만들지 않았다.

## CORE78B 만료한 이동 강화 아이템의 이어하기

- 기존 HP·상태 알림은 크리퍼 출처 ID와 유효 대상을 함께 제공하지 않는다. 출혈은 CORE78A의 명시적 게임 상태 요청만 유지한다.
- 이동 강화 아이템 효과가 만료된 뒤 정리 프레임 전에 저장하면 남은 시간이 0인 효과가 기록될 수 있었다. 새 저장에서는 만료 시점부터 해당 효과를 제외한다. 기존 저장에 남은 시간이 0인 이동 강화 효과가 있으면 복원 시 적용하지 않는다. 남은 시간이 있는 효과의 정산과 저장 방식은 기존 경로를 사용한다.
- 수정 전 PlayMode 0/1로 만료 경계에서 저장 항목이 남는 문제를 재현했다. 수정 후 PlayMode 3/3으로 저장 경계·구형 저장 이어하기, 기존 아이템 효과 유지 및 크리퍼 명시적 상태 요청 회귀를 확인했다. PC 부하로 EditMode 및 기존 QA 3,713개 파일별 SHA-256 확인은 보류했다. 실제 화면·물리 입력 및 새 빌드 검수는 하지 않았다.

## CORE78C 대표 피해 분류 기반 게임 스탯 조회

- 기존 캐릭터 스탯 조회에 대표 피해 타입 7종에 대한 읽기 전용 수정자 선택을 추가했다. 출처·적용형태·범위 형태·판정 정책은 각각 독립 조건이며, 매핑 미확정과 비피해는 구별한다.
- 특성 장착과 아이템의 소지·장착을 기존 소유 상태에서 조회한다. 등록 ID 중복을 거절하고 같은 아이템을 여러 개 보유해도 동일 등록값은 한 번 조회한다. 저장 파일에 수정자 값을 추가하지 않으며, 이어하기에서는 기존 ID로 복구한 소유 상태에서 다시 조회한다.
- 승인된 운영 보정이 없어 실제 조회는 배율 1.0, 가산 0이다. 새 조회는 어떤 피해 실행 경로에도 연결하지 않았다. 격리 EditMode 26/26 통과. 합성 분류·소유권·구형 저장 왕복과 크리퍼, 헌터·타이탄 저장 검증, 단축키 및 일반 상자 회귀를 포함했다. 기존 QA 21개 목록과 파일 3,713개의 SHA-256 일치 확인. 새 PlayMode 실행·실제 화면·입력은 미검증이며 새 빌드도 생성하지 않았다.

## CORE78D 캐리어 오라의 괴수 스탯 조회

- 캐리어의 기존 오라 조회를 사용해 반경 50m 안의 다른 괴수에게 공격력 스탯 배율 1.20을 읽기 전용으로 제공한다. 대표 타입이 확정된 정의의 공통 RPG 수정자 조회에서도 이 배율을 한 번 반영한다. 비피해와 미확정 타입 조회는 기본값을 유지하며 실제 피해 계산 경로에는 연결하지 않았다.
- 기존 이동 스탯 +0.1과 중복 방지, 범위 이탈·비활성화 해제를 그대로 사용한다. 이어하기에서 기존 개체 위치로 오라를 다시 계산하며 저장 필드를 추가하지 않았다.
- PlayMode 3/3 통과. 범위 경계, 캐리어 두 개의 중복, 이탈·비활성화 및 복원과 헌터·타이탄 이동 상태 회귀를 확인했다. 후속 CPU 부하로 EditMode와 QA 개별 SHA-256 재검사는 이번 단계에서 보류했다. 기존 QA 3,713개는 CORE78C에서 일치했다.

## CORE78E 폭풍 와이번 환경 오라 영역

- 일반 웨이브의 살아 있는 폭풍 와이번마다 고유 월드 ID와 현재 위치를 읽어 반경 100m의 수평 영역을 제공한다. 영역이 겹쳐도 출처 ID별로 조회하며, 개체가 비활성화되거나 경기 종료 시 해당 오라를 반환하지 않는다.
- 이어하기에서 복구된 개체의 ID와 위치로 영역을 다시 계산한다. 새 저장 필드나 별도 만료 타이머를 추가하지 않았다. 기상 토네이도의 생성과 처리 경로는 독립적으로 유지한다.
- 승인된 초당 HP 30은 정의에 기록했다. 적용 대상, 층 판정과 오라 간 또는 기상 토네이도와의 중첩 규칙이 미정이므로 적용 연결을 보류했다.
- 격리 PlayMode 2/2 통과. 일반 웨이브 와이번의 영역 경계·위치·일시정지·저장 복원·비활성화와 기존 비행 실험체의 조명 영역 회귀를 검증했다. 화면 렌더링, 물리 입력, 전투와 실제 HP 적용은 미검증이다. 새 빌드와 기존 QA 전수 재해시는 수행하지 않았다.

## CORE78F 일반 파밍 장부와 연료 획득 미리보기

- 기획실 GDD v323 §9.4와 ITEM_DESIGN v14 §6의 일반 파밍 분류는 기본 70, 특수 20, 주장비 10→15, 파츠 5→10, 기타 5, 설치 5다. 시작 및 30분 전 115회, 30분 이후 125회이며 주기는 210초다. 희소 후보 처리, 기존 저장의 후보 버전, 생성 시도·성공 묶음·개별 수량 집계는 기존 경로를 유지했다.
- 이미 일반 경기에서 획득 가능한 연료의 바닥 미리보기가 비어 있던 점을 수정했다. 기존 도감 문구와 바닥/소지 수량, 슬롯 최대 2개 및 현재 가방 수용 가능 여부를 표시한다. 항만 연료 전용 승인 좌표는 없어 기존 배치를 유지했다.
- 격리 Map01 PlayMode 3/3 통과. 시작·3분30초·31분30초의 시도/성공 묶음/개별 수량은 각각 115/112/176, 115/110/170, 125/124/182였다. 30분 이전 LV3 미등장, 이후 해당 회차에서 동일 ID 최대 2개, 이어하기 시 묶음 ID·장부 보존, 병원 외부 고정 물자 경로, 연료 획득·양도·보관 복원을 확인했다. EditMode 실행과 QA 전수 해시는 PC 부하로 보류했다.

## CORE78G O 스킬 투자 중 대원 변경 보호

- O 투자창에서 단일 대원을 바꾸면 새 대원의 표시를 즉시 갱신한다. 변경한 프레임에는 버튼·키 투자와 월드 입력을 차단한다. 여러 대원 선택 또는 선택 해제 시 기존처럼 창이 닫힌다.
- 투자 대상 재검증, SP 1점, 레벨·랭크 제한, 마지막 SP 사용 또는 Esc의 창 닫기 규칙을 유지했다. 격리 장면에 대원 두 명의 선택 변경, 버튼·명령 호출, 별도 SP와 B 랭크의 이어하기 회귀 테스트를 추가했다.
- PlayMode 최종 3/3, EditMode 4/4 통과. EditMode에서 9병과 × QWER 표시 데이터와 투자 한도를 확인했다. 첫 PlayMode 2/3에서 의무장교 기존 테스트가 마지막 SP 투자 직후 닫힌 창을 조회해 실패했다. 테스트가 자동 닫힘을 확인하고 다시 열도록 정정했으며 재검사는 전부 통과했다.

## CORE78H 변이 사냥개·박쥐 은신 공개 메타데이터

- 사냥개와 박쥐의 기존 ID에 가상 은신 공개 반경 50m를 등록했다. 발견한 두 개체의 도감에 값을 표시한다. 이전 저장과 이어하기는 기존 개체 ID에서 현재 정의를 다시 읽는다.
- 기존 층·안개·은신의 판정은 그대로 유지한다. 이 값은 도감 및 정의 데이터이며 경기 내 자동 은신 공개, 실제 화면·입력은 검증하지 않았다.
- 기획실 GDD v324~325 확정값과 기존 9병과·LV1~4 몬스터·아이템 이후 신규 7병과까지의 개발 순서를 문서에 동기화했다. 신규 병과와 검수판 제작은 보류한다.
- 격리 PlayMode 2/2, EditMode 1/1 통과. 두 종과 비교 개체의 저장 복원, 도감 텍스트, 전체 카탈로그의 활성 ID 범위 및 기존 와이번 오라 회귀를 확인했다. 이전 QA 전수 재해시는 수행하지 않았다.

## CORE78I 에너지 팩 변경 시 AP 창의 MP 갱신

- 가방이 바뀌면 열린 AP 창의 최대 MP·자연회복·다음 투자 예상값을 실제 캐릭터 스탯으로 다시 계산한다. 훈련·장비 수치와 중첩 규칙, 최대치가 오를 때 현재 MP를 지급하지 않는 기존 동작은 유지했다.
- 수정 전 격리 PlayMode에서 캐릭터가 450 MP·+2.5/s로 바뀌었는데 열린 AP 행에는 350 MP·+1/s가 남는 문제를 재현했다. 회귀 테스트에 장비 획득과 이어하기, 예비 팩 승계, 마지막 팩 드롭 후 MP 상한과 HUD 일치를 추가했다.
- 수정 전 재현 1건 실패를 확인했다. 수정 후 Unity 회귀와 이전 QA 전수 해시는 PC 부하로 시작하지 않았다. 정적 변경 검사(git diff --check)는 통과했다.

## CORE78J 지원 설치물 회수 시작 전 보관 공간 확인

- 간이 휴식 지점·야전 의료소·물자 보관함을 회수할 때 가방에 아이템이 들어갈 자리가 없으면 버튼과 작업 시작을 막고 기존 가방 부족 문구를 표시한다. 직접 호출도 같은 수용 검사로 차단한다.
- 완료 시 수용 공간 재검사, 건강도 90% 기준, 내용물이 있는 보관함의 회수 제한과 취소·소비 규칙은 기존대로 동작한다. 보관함의 회수 가능 상태에서 가방을 채우고, 직접 호출과 버튼이 모두 차단되며 공간 확보 후 다시 활성화되는 회귀 검사를 추가했다.
- 정적 변경 검사(git diff --check) 통과. 높은 CPU 부하로 CORE78I AP/MP 수정 후 회귀와 지원 설치물 Unity 검사는 모두 보류했다. 기존 QA 전수 재해시는 수행하지 않았다.

## CORE78K AP·지원 설치물 격리 회귀 보강

- 보관함 가방 공간 검사의 테스트용 물품을 별도 가방에 양도해, 뒤의 월드 드롭 검사가 테스트용 물품까지 세는 오류를 피했다. 회수 시작 후 가방에 자리가 없어지면 완료 시 보관함 ID·보유 내용·설치 상태가 보존되고, 공간을 비우면 다시 정상 회수할 수 있는 경계를 추가했다.
- AP 창 회귀에서 이어하기 후 에너지 팩 두 개를 버릴 때 가방에는 팩이 남지 않고, 최초의 두 인스턴스 ID가 각각 월드에 남는지 검사한다.
- CPU 사전 점검 부하로 Unity 실행 0건. 정적 변경 검사(git diff --check) 통과. 이 작업은 테스트만 수정했다.

## CORE78L 병과 확장 전 편성 등록 목록 정리

- 편성과 해금 확인, 성장 프리셋의 대원 추가, 이어하기의 맵 병과 확인, 도감의 병과 표시가 맵의 `FormationSettings.roles`를 동일한 대소문자 구분 ID로 조회한다. QA 편성 제목의 병과 수는 해당 목록에서 읽는다.
- `Data/Map01Settings.asset`의 9병과 등록 순서·해금값·배치 한도는 바꾸지 않았다. 실제 추가 작업에서는 승인된 병과 ID를 `Data/MatchCoreRules.cs`에 먼저 등록한 뒤, 편성 목록과 `Resources/Skills/RoleSkillLoadouts.asset`을 연계하고 프로필 해금 및 이전 저장의 ID 호환성을 검증해야 한다. 편성 화면 카드 배치는 이미 목록 길이로 계산하며 지도 배치 슬롯 한도는 별도다.
- 신규 7병과의 데이터·활성화 및 패키징 작업은 수행하지 않았다. CORE78I/J/K의 AP 창·지원 설치물 PlayMode 미실행 기록은 유지한다.
- 격리 EditMode 9/9 통과. 등록 ID 조회, 해금·QA 소유권 우회, 이름·편성 한도, 성장 데이터 표시를 확인했다. 실제 편성·이어하기 화면과 기존 QA 파일 전수 해시는 미검증이다.

## CORE79A 반복 파밍 주기의 생성 상한과 후보 없음 집계

- 일반 파밍 장부에 파츠·기타 장비·주장비 선택에서 낮은 등급을 포함해 후보가 없었던 생략 건수를 추가했다. 이 값은 기존 생략 총계의 일부이며 배치 위치 실패나 기존 저장의 미기록 생략 건수를 소급 분류하지 않는다.
- 승인된 210초 주기, 115/115/125회 시도, LV3 동일 ID 성공 생성 최대 2개, 낮은 LV 후보 대체, 고정 위치 및 추첨은 변경하지 않았다.
- 격리 테스트를 31분30초 저장·이어하기 뒤 35분과 38분30초까지 확대했다. 기존 장부 복원, 각 추가 주기 125회 및 월드의 ID별 LV3 상한을 검사한다. EditMode에는 배치 실패, 후보 없음, 기존 저장 필드 누락과 일관되지 않은 장부 상태 검사를 추가했다.
- CPU 부하로 Unity 실행은 0건이었다. CORE78I/J/K의 미실행 상태도 그대로다. 정적 변경 검사(git diff --check)는 통과했으며 신규 패키지나 이전 QA 재해시는 수행하지 않았다.

## CORE79B 일반 지원 툴팁 쿨타임 표시

- 의무장교 치료·감염치료·소생, 정찰 도약, 쌍안경 툴팁은 기존 공통 계산에서 나온 현재 적용 대기시간을 기본값으로 표기하던 문구를 고쳤다. 최대 소수 둘째 자리까지 표시한다. AP 숙련은 기존 랭크 기여분을 표시하며, 실제 대기시간 계산·진행 중 타이머·훈련과 장비 규칙은 그대로다.
- 선행 PlayMode 3/3 통과. CORE78I AP 표시, CORE78J/K 보관함 회수, CORE79A 파밍 장부와 이어하기를 검증했다. Map01 이어하기 후 35분에 125회 시도/124묶음, 38분30초에 125회 시도/125묶음이었으며 각 LV3 동일 ID는 최대 2개였다.
- 신규 툴팁 회귀 첫 실행은 0/2였다. 툴팁 버튼 갱신 대기와 마지막 SP 자동 닫힘 흐름을 테스트에 반영했다. 이후 CPU 부하로 재실행은 보류했다.

## CORE79C 소생 준비의 저장 검증

- 이어하기에서 소생 준비 저장이 실제 정해진 랭크 및 최대 준비 시간과 일치하는지 확인한다. 배우지 않은 준비 랭크, 정해진 시간을 넘는 남은 시간, 소생에 존재하지 않는 결제 후 진행 단계는 손상된 저장으로 판정한다. 정상 준비의 남은 시간과 기존 저장 형식은 유지한다.
- 격리 PlayMode 4/4 통과. CORE79B 툴팁 2건의 수정 후 회귀, 소생 Esc 취소 시 MP/CD 보존, 일반·구형 저장의 남은 준비 시간 및 1회 결제·완료를 확인했다. 실제 사용자 화면·물리 입력과 이전 QA 파일 전수 해시는 확인하지 않았다.


## TF-CORE-80C 후속 7병과 개발용 등록

- GDD v329 / ITEM v16 기준으로 보급병, 분대지정사수, 화염방사병, 특수무기전문병, 특수침투병, 폭발물 전문병, 생체병기의 고유 ID와 QWER/B 성장 슬롯을 개발용 목록에 등록했다. 에너지 운용병은 별도 병과로 등록하지 않는다.
- 기본 HP·MP·이동은 확정값과 추천값을 분리한다. 신규 병과의 실제 스킬 효과, 기본 장비, 특성, 해금 및 편성 활성화는 후속으로 남긴다. 기존 9병과 및 일반 QA 선택은 기존 등록 경로를 사용한다.
- 바리케이드 일반 지형 배치와 Aegis·Swift 장비 표시의 후속 PlayMode 검증은 통합 회귀 목록에 남긴다.

## CORE82A QA16 환경 파츠 상태

기존 TF-CORE-30B의 파츠별 내구도, 정상·손상·제거 외형, 콜라이더·시야 차단·NavMesh 장애물 전환을 QA16의 수동 개발 UI에 연결했다. 고유 ID와 유효한 작성 상태가 있는 벽·문·창·지붕만 목록에 표시한다. 수동 상태 전환은 작성된 최대 내구도와 손상 임계값을 사용한다.

QA16 메모리 체크포인트에서 파츠의 ID·정의·내구도를 함께 확인하고, 누락이나 중복 또는 정의 불일치가 있으면 적용 전에 거부한다. 훈련을 끝내면 세션 시작 전 상태를 돌려놓는다. 기존 정상 경기의 저장 형식과 개폐 동작은 유지한다.

현재 Map01에 등록된 두 파츠는 개폐 전용 문이다. 내구도가 있는 본편 건물 파츠의 배치와 손상 외형, 층별 설계값은 이 단계의 후속 항목이다.

PlayMode `Map01DevelopmentEnvironmentPartTests` 1/1 통과. 중립 벽·창 fixture에서 독립 상태, 외형 루트·시야 차단·NavMesh 통과, 중복 ID 거부, 일시정지, 훈련 종료 시 원상 복원 및 같은 세션 재개를 확인했다. 본편 아트·실제 화면 조작·진행 중인 이동 명령의 복원은 미검증이다.

## CORE82B 본편 개폐문의 탐색 시야 복원

Map01 병원·물류창고의 기존 개폐문은 닫힘 상태로 이동을 막지만, 일반 탐색 시야가 조회하는 차단 대상에는 포함되지 않았다. 본편의 보급품 및 중립 지점 탐색 시야가 저장된 문 상태와 기존 닫힘 콜라이더를 함께 읽도록 연결했다. 닫힌 출입구는 직접 탐색 시야를 차단하고 열린 출입구는 연결한다. 개폐 명령과 이어하기에서 같은 상태를 적용한다.

두 문의 고유 ID, 기존 저장 필드와 구형 저장의 기본 열림 처리, 지역 및 층 판정, 기존 공유 공개 효과의 우선순위를 유지했다. 저장소의 Map01 씬과 프리팹에서 승인된 내구도형 벽·창·지붕 정의는 확인되지 않아 새 파츠·수치·외형은 추가하지 않았다.

PlayMode `AuthoredPassagesRestoreNeutralExplorationAndNavigation` 1/1 통과. 테스트의 대기 함수 범위 컴파일 오류를 수정한 뒤 두 문을 반대 상태로 둔 채 이어하기로 복원하여 직접 탐색 시야와 NavMesh 통과 여부를 확인했다. 실제 화면 조작과 내구도형 본편 파츠는 미검증이다.

## CORE82K 기존 Map01 아이템 등록과 야간 투시경

ITEM_DESIGN v16과 GDD v329 기준. 야간 투시경은 기존 소지 효과와 고유 ID를 사용하며, 아이템 LV2와 신규 Map01 기타 장비 추첨 목록을 연결했다. 15분부터 기존 LV2 분류 확률을 따르고 같은 LV 안에서는 균등 추첨한다. 세이브에 기록된 기존 추첨 버전과 기존 LV3 성공 생성 한도는 유지한다. 도감의 중갑·충격파 방어구와 거치형 설치물 항목을 일반 등록과 맞추고, 등록된 후속 장비·파츠에는 이름과 생성 0%를 표시한다.

| 범위 | 초기 실물 정의 | 신규 본편 추첨 후보 | 일반 효과 또는 남은 연결 |
|---|---:|---:|---|
| 주 장비 | 19 | 14 | 기존 5종은 기존 지급 경로. 표시 장비 14종 중 Rook·Tempest의 이동 보정 2종은 기존 연결. 다른 장비의 실제 전투 작동은 이 집계에서 제외 |
| 기본 소모품 | 8 | 8 | 치료·회복·강화·스태미나 6종과 기존 재고 2종 |
| 특수 소모품 | 5 | 5 | 공유 시야 2종, 연료·수류탄·지뢰 3종은 인벤토리 전용 |
| 기타 장비 | 6 | 6 | 배낭·에너지 팩·통신 장비·의료 키트·야간 투시경 5종의 일반 효과. 강화 모듈 1종은 스탯 표시·조회 |
| 방어구 | 7 | 7 | 7종 일반 장착 스탯 |
| 설치물 | 8 | 8 | 8종 일반 배치·재고. 거치형 1종 추가 작동은 미연결 |
| 파츠 | 10 | 10 | 일반 장착·표시 및 기존 수치 보정. 경량 프레임의 이동 보정 1종 포함 |
| 합계 | 63 | 58 | 분류별 정의 ID 수. 한 경기 생성량과는 별도 |

초기 수에 레거시 전용 소모품과 장비, 반자동 5종과 에너지·화염 파츠 2종의 후속 메타데이터를 포함하지 않았다. 생체병기 후속 전용 장비는 기획에 남아 있고 신규 본편 추첨에서 비활성이다. 기존 일반 설치물 수, 분류 확률·추첨 수, 보급과 별도 QA 풀은 유지한다.

신규 EditMode `Map01ApprovedGearAvailabilityTests` 1/1 통과. LV2 해금 이후 후보 연결, 구버전/신규 버전의 결정적 재개, LV3 상한 유지, 기존 소지 야간 시야 보너스, 양도와 고유 ID 복원, 후속 정의 미활성을 확인했다. 실제 Map01 배치·화면 입력 및 전투 효과는 미검증이다.

## CORE82L Map01 지역 식별과 레비아탄 출현 보류

GDD v329 §7.6은 레비아탄이 물가 전용 등록 지점에서만 출현하며, 후보가 없으면 동일 등급 대체를 사용하는 방향을 명시한다. 현재 Map01Layout에는 20개 일반 웨이브 위치, 강·항구 지도 자료, 기존 지역 ID가 있다. 레비아탄 전용으로 승인·표기된 지점 ID는 확인되지 않았다. 좌표 추정 없이 물가 전용 후보 연결을 보류했다. 현재 일반 LV4 등록, 웨이브 수량·개체별 상한 및 저장 데이터는 기존대로다.

일반 지도에서는 미발견 부가 목표의 카메라가 지역 중심 대신 지도 경계에서 잘린 기상 범위의 중심에 맞춰질 수 있었다. 이제 미발견 목표는 지도에 작성된 고유 지역 ID와 중심을 사용한다. 위치가 공개된 목표는 실제 목표 위치를 계속 사용한다. 누락·중복된 지역 ID는 목표 등록 및 숨은 목표의 지도 이동에 사용하지 않는다.

신규 EditMode `Map01ObjectiveRegionIdentityTests` 1/1 통과. 실제 Map01 레이아웃의 격리 복제본에서 기상 범위가 잘려도 기존 지역 중심이 유지되는지, 공개 전후 위치, 미등록·중복 ID 거부를 확인했다. 레비아탄 생성, 실제 카메라 화면과 물리 입력은 미검증이다.

## CORE82M 정상 Map01 9병과 스킬 연결표

기준은 `RoleSkillLoadouts.asset`의 본편 편성과 `ClassSkills`의 정의·실행 연결이다. 주 슬롯 Q/W/E/R 36개에 고유 정의 33개가 등록돼 있다. 코드상 `Implemented`가 참인 슬롯은 34개이며 패시브와 부분 연결을 포함한다. 소총수 R·통신병 R 2개는 실행 비활성 미리보기다. 아래의 일반 경로 15개는 본편에 회복·이동·시야·지원·설치 기능이 하나 이상 연결된 주 슬롯 수다. 공병 W/E/R과 진압병 R의 부분 연결도 이 수에 포함된다. 가상 결과·전투용 스탯 조회 및 군사훈련 보조 슬롯은 별도다. 이 집계는 소스 확인 결과다.

| 병과 | Q | W | E | R |
|---|---|---|---|---|
| 소총수 | 가상 능력치 패시브 | 가상 영역 HP 상태 | 일반 자가 이동 버프 | 데이터 미리보기, 효과 비활성 |
| 의무장교 | 일반 회복 | 일반 감염 완화·시간 회복 | 일반 아군 이동 버프 | 일반 소생 준비·취소·완료 |
| 정찰병 | 가상 능력치 패시브 | 일반 정찰 시야 | 일반 아이템 공개·MP 토글 | 일반 지점 도약 |
| 통신병 | 가상 능력치 패시브 | 일반 지원 설치·쿨타임 보정 | 일반 공유 시야 | 데이터 미리보기, 효과 비활성 |
| 기관총병 | 가상 능력치 패시브 | MP 토글·가상 결과 경로, 실제 효과 검수 보류 | 시간제 가상 스탯 | 시간제 가상 영역 HP 상태 |
| 재블린 | 가상 효과 분류 보정 | 일반 생성 공중 괴수의 가상 HP 상태 | 가상 영역 HP 상태 | 가상 영역 HP 상태 |
| 공병 | 일반 바리케이드 설치·충전 | 일반 구조물 배치·자원만 | 일반 구조물 배치·자원만 | 일반 수리·운반 두 역할만 |
| 진압병 | 가상 능력치 패시브 | 가상 영역 HP 상태 | 가상 행동불가 상태 | 일반 경로 이동, 접촉 효과 검수 별도 |
| 스나이퍼 | 가상 능력치 패시브 | 가상 취약 상태 | 모드 UI·감속 상태 일부, 나머지 효과 보류 | 가상 HP·충전 경로, 전체 효과 검수 별도 |

군사훈련 보조 바인딩은 18개(고유 정의 7개)다. 전원 B1 자가회복, 소총수·통신병 B2 공유 시야, 의무장교 B4 광역 회복, 정찰병 B2 은신·B3 쌍안경, 재블린병·스나이퍼 B2 쌍안경, 공병 B2 수리, 통신병 B4 보급이 등록돼 있다. B 투자에 따른 MP·자연회복·스태미나·이동·쉴드·설치물 보정은 보조 슬롯 바인딩과 별도의 스탯 조회다. QA16의 개발 병과·독립 훈련 상태는 이 본편 집계에서 제외한다.

소총수·의무장교 E 툴팁은 이동 보너스·지속시간과 현재 스킬 실행에 사용하는 MP·쿨타임을 표시한다. 의무장교 E에는 접촉 거리를 함께 표시한다. 통신병 B4 툴팁은 5초 준비, 현재 MP·쿨타임과 진행 중인 보급의 남은 시간을 표시한다. 취소하면 남은 시간 표시가 사라진다.

격리 PlayMode `Map01RoutineSupportTooltipTests` 1/1 통과. 소총수 E 2랭크 이동 효과, 통신 장비 보유 전후의 쿨타임, 통신병 B4 준비·남은 시간·취소 후 MP 유지 확인. 의무장교 E는 같은 표시 경로를 사용한다. 의무장교 개별 동작, 물리 화면·입력, 본편 전투 및 전체 36슬롯 실사용은 이번 검사 범위 밖이다.


## CORE83B 중립 NPC 이동 갱신

Map01 중립 NPC의 직접 이동은 고정 목적지가 남은 개체만 갱신한다. 동일 목적지 재요청은 이동 상태를 다시 쓰지 않고, 무효 목적지는 기존 이동을 유지한다. 도착·현위치 정지·제거 시 갱신 목록에서 빠지며, 이동 중 저장된 중립 개체는 복원 시 목록에 등록된다.

격리 Windows Unity PlayMode `Map01NeutralMovementQueueTests` 1/1 통과. 중립 개체 64개 중 16개에 사전 지정 목적지를 부여하고 동일 목적지 240회 재요청, 이동 중 유효 목적지 교체, 무효 요청 거부, 정지·제거·도착을 검증했다. 7회 갱신에서 실제 순회 94건, 같은 시나리오의 기존 전수 순회 기준 446건이다. 이는 개체 방문 횟수다. 본편 추격 경로, 실제 화면, 프레임 시간과 P95는 미검증이다.


## CORE84J 본편·QA16 공통 피해 타입 표시

- GDD v329 §6.1.1 및 CORE81P 기준, 일반 파밍 장비의 표시용 정의 14종에 대표 타입 일반과 독립 출처 아이템을 연결했다. 기존 인벤토리 슬롯의 임시 문자 아이콘과 장비 상세 툴팁에서 읽는다. QA16 혼합 편성은 기존 병과의 본편 주 슬롯 정의를 재사용하며, 훈련에서 대체된 지원 동작에 원래 슬롯의 피해 타입을 붙이지 않는다.
- 기존 독립 상태 4종(감염·출혈 각 하급/상급)에는 상태 출처와 대표 타입을 연결했다. QA16 상태 입력 슬롯에 아이콘과 한글 상세를 표시한다. 눈·토네이도·지진 3종은 환경 출처 및 타입의 정의만 추가했다. 기상 HUD의 타입 아이콘이나 HP 처리 및 통계 경로에는 연결하지 않았다.
- 대표 타입 미확정은 본편 스킬 5칸(기관총병 W/R, 스나이퍼 E, 진압병 R, 통신병 R), 신규 QA16 스킬 7칸(분대지정사수 W, 화염방사병 R, 특수무기전문병 E/R, 특수침투병 W, 폭발물 전문병 R, 생체병기 R)이다. 공병 W/E 2칸은 대표 타입 폭발이 확정되어 표시하며 적용형태·범위·판정 분류는 미확정이다. 비피해 및 미확정 타입 표시는 생략한다.
- 숨김 BelowNormal PlayMode의 변경 전용 데이터·표시 검사 1/1 통과. 로그는 Game/Logs/TFCORE84J-PlayMode.xml이다. 실제 화면 렌더링·마우스 입력·사용자 저장은 검사하지 않았다.


## CORE84K 탐사 지역 발견 기록과 미확정 피해 타입

QA16에서 개방된 기존 목표가 대원 또는 공유 시야에 들어오면 목표에 등록된 지역 ID를 분대의 기존 발견 목록에 저장한다. 지역 중심점이 시야 밖이어도 기록되며, 시야가 끝나면 목표의 현재 위치 표시는 기존대로 사라진다. 목표를 직접 완료해도 해당 지역 기록을 남긴다. 발견 목록은 기존 QA16 독립 체크포인트로 복원한다. 본편 Map01에 등록된 탐사 지점은 연구 자료와 알파팀 두 곳이다. 핵심시설은 기존 기획에 있으나 본편 Map01에 시설 목표 지점과 승인된 비전투 상호작용 정의가 없다.

| 경로 | 병과 | 슬롯 | 스킬 | 승인된 대표 피해 타입 |
|---|---|---|---|---|
| 본편 | 기관총병 | W | 소이탄 | 미확정 |
| 본편 | 기관총병 | R | 압도적 화력 | 미확정 |
| 본편 | 스나이퍼 | E | 특수탄환 교체 | 미확정 |
| 본편 | 진압병 | R | 전선 돌파 | 미확정 |
| 본편 | 통신병 | R | 공중지원 요청 | 미확정 |
| QA16 | 분대지정사수 | W | 관통탄 | 미확정 |
| QA16 | 화염방사병 | R | 연료방출 | 미확정 |
| QA16 | 특수무기전문병 | E | 과충전 | 미확정 |
| QA16 | 특수무기전문병 | R | 플라즈마 폭풍 | 미확정 |
| QA16 | 특수침투병 | W | 위상 충격 | 미확정 |
| QA16 | 폭발물 전문병 | R | 원격 활성화 | 미확정 |
| QA16 | 생체병기 | R | 변이 폭주 | 미확정 |

GDD v329 §6.1.1 및 본편·QA16 정의 기준. 위 12칸의 피해 타입 아이콘은 계속 숨긴다. 본편 공병 W/E와 QA16 폭발물 전문병 W/E의 대표 타입은 기존 승인값인 폭발이다.

숨김 BelowNormal PlayMode 1/1 통과. Map01 연구 지역의 중심점 바깥 공유 시야, 개방 전·일시정지 시 기록 방지, 공유 시야 종료, 독립 파일 재개 및 목표 미완료 보존을 확인했다. 로그는 Game/Logs/TFCORE84K-PlayMode.xml이다.


## CORE84M 신규 병과 공통 비전투 패시브

GDD v329 승인값에 따라 특수무기전문병 Q의 MP 자연회복 +0.5/1/1.5/2/s, 특수침투병 Q의 이동스탯 +0.05/0.1/0.15/0.2, 생체병기 Q의 HP 자연회복 +0.5/0.75/1/1.5/s와 B2의 최대 MP +50·자연회복 +0.5/s를 같은 역할·랭크 조회에서 가져온다. QA16은 기존 상태·툴팁에서 이 값을 사용하며 B2를 배워도 현재 MP는 즉시 증가하지 않는다.

본편 공통 대원의 회복률, 이동스탯, 최대 MP 조회에도 같은 규칙을 연결했다. 본편 편성에 등록된 9개 병과의 해당 추가 보정은 0이다. 신규 병과의 본편 편성·해금·시작 장비·계정 데이터, QA16의 상태 효과 및 미확정 대표 피해 타입 12칸에는 변경이 없다.

숨김 BelowNormal EditMode 1/1 통과. QA16 랭크 1~4의 실제 회복 시간 진행과 이동 값, B2 상한 및 기존 본편 병과 등록 범위를 확인했다. 로그는 Game/Logs/TFCORE84M-EditMode.xml이다.


## CORE84N 개방 전 병과 카탈로그와 QA16 편성

공통 병과 레지스트리에서 신규 7병과의 개방 전 정의를 조회한다. QA16 편성과 병과별 HP·MP·이동 초기화는 동일 정의에서 승인값을 우선 적용하고, 승인값이 비어 있는 항목만 기존 추천값을 사용한다. 정식 기본 스탯 묶음은 HP·MP·이동 세 값이 모두 승인된 보급병, 폭발물 전문병, 생체병기 3종에만 존재한다. QWER/B와 훈련 항목, 랭크별 성장 조건은 기존 카탈로그 및 공통 성장 규칙을 그대로 참조한다.

본편 편성·저장이 참조하는 활성 역할 9종의 ID와 저장 형식은 기존대로다. QA16의 로드 경로는 동일한 병과 정의와 안정적인 ID를 사용한다. 신규 병과의 해금, 시작 장비, 계정 활성화와 미확정 피해 타입 12칸은 보류 상태다.

변경 전용 숨김 BelowNormal EditMode 1/1 통과. 개방 전 7병과 기본값과 확정·추천 구분, 기존 병과 1명과의 QA16 혼합 편성, 본편 신규 역할 거부를 확인했다. 새 빌드와 실제 사용자 저장 검증은 수행하지 않았다.


## CORE84O 아이템 묶음 생성과 QA16 보급 이어하기

ITEM_DESIGN v16·GDD v329의 기존 고정점, 210초 주기, LV2/LV3 개방과 동일 LV3 ID 누적 상한을 사용한다. 본편과 QA16이 동일한 바닥 묶음 생성 함수를 사용하고, QA16 보급 선택 UI는 공통 시간별 최대 등급 조회를 사용한다. 본편의 후보·추첨 확률과 저장 형식, QA16의 승인된 연습용 후보 범위는 유지한다.

QA16의 주기 생성 일반 물품은 이어하기에서 정의 ID별 묶음 수량, 고정 생성점, 성공 생성 기록을 확인한다. 원래의 수량을 초과한 묶음과 장부보다 많이 남은 묶음은 거부한다. 바닥 장비 교체로 남은 허용 방어구는 단일 장비로 복원한다.

변경 전용 숨김 BelowNormal PlayMode 1/1 통과. Map01 실제 주기 묶음으로 정상 체크포인트, 잘못된 묶음과 초과 재고 거부, 실제 획득 후 바닥 묶음 제거와 소유 아이템 ID 복원을 확인했다. 새 빌드와 실제 사용자 저장 검증은 수행하지 않았다.


## CORE84P QA16 바리케이드 아이템과 설치물 HP 회복

ITEM_DESIGN v16의 일반 설치물 7종을 비교했다. QA16에서 공병 Q와 분리된 바리케이드 아이템이 지원 시설 목록에서 빠져 있었다. 기존 후보 표와 아이템 정의를 재사용해 획득·설치·회수·이어하기에 연결했다. 본편과 같은 회전·지형·겹침 판정을 사용하며 HP 500, 설치 2초, HP 90% 이상에서 회수 2초, 취소 시 아이템 보존을 적용한다. 공병 Q의 개수·충전은 별도 상태다.

QA16의 설치물 갱신에서 조명·발전기만 호출하던 본편 공통 HP 회복 경로를 다른 일반 설치물에도 연결했다. 설치물 자신의 HP는 초당 1 회복하며 대원에게 주는 오라와는 독립이다. 기존 보관함 회수 및 공병 시설 회복 검사의 기대 HP에는 경과 시간의 자연회복을 반영했다.

변경 전용 숨김 BelowNormal PlayMode 1/1 통과. Map01 QA16에서 취소, 설치 준비 이어하기, 회전·아이템 ID, HP 90% 회수 경계와 2초 동안 1/s 회복된 상태로 같은 아이템을 회수하는 흐름을 확인했다. 이전 검사는 반복하지 않았다.


## CORE84Q 정규 웨이브 생성점 이어하기 검증

GDD v329와 MONSTER_ART_DESIGN v19의 일반 등록 31종, 고정 감염 나무 및 특수 이벤트 Silence 구분을 확인했다. 기존 일반 웨이브의 20개 후보 중 5개 선택 및 최종 웨이브 20개 사용 규칙에서, 저장 검증이 후보 ID만 확인하던 부분을 수정했다.

이어하기 시 저장 시드로 실제 선택 지점을 다시 얻고, 진행 중 웨이브라면 이미 생성한 수까지만 각 지점에 배분해 살아 있는 저장 개체 수의 상한을 검증한다. 런타임과 복원은 같은 위치 선택 함수를 사용한다. 고정·독립·특수 이벤트 개체는 정규 웨이브 수량 검증에 포함하지 않는다. 생성 알고리즘·카탈로그·저장 형식과 하이브 마더의 LV2 종 배분, 레비아탄 물가 위치, 오라 중첩 보류 상태는 기존대로다.

변경 전용 숨김 BelowNormal EditMode 1/1 통과. 저장 시드, 진행 중 지점별 상한, 미선택 지점 거부, 제거 후 남은 개체 허용과 최종 20곳을 일반 생성 데이터로 확인했다. 실제 경기 이어하기 화면은 검증하지 않았다.


## CORE84R QA16 개폐문과 환경 파츠 이어하기

Map01에 등록된 병원·물류창고 개폐문 2개를 QA16 환경 파츠 목록에 연결했다. 기존 열림·닫힘 상태, 점유 확인, 저장 ID, NavMesh와 직접 탐색 시야 차단을 재사용한다. 본편과 QA16은 파츠 ID·정의·중복 검증 및 일괄 상태 적용 코드를 공유한다. 기존 실내·층 판정은 그대로 사용한다.

QA16의 새 체크포인트는 개폐문 상태까지 기록하며, 개폐문을 아예 기록하지 않았던 이전 형식은 두 문을 작성 기본값인 열림으로 복원한다. 벽·문·창·지붕의 내구도형 파츠에는 기존 작성 정의가 필요하며 새 맵 파츠나 수치를 추가하지 않았다.

변경 전용 숨김 BelowNormal PlayMode 1/1 통과. 한 문을 닫고 다른 문을 열어 둔 상태의 QA16 세션 재개, 시야와 이동, 신규 저장의 문 누락 거부 및 이전 형식의 기본 열림 복원을 확인했다. 실제 사용자 파일과 화면은 검증에 사용하지 않았다.


## CORE84S 정찰 이동과 특수침투병 E의 공통 목적지 검증

본편·QA16 정찰병 이동과 QA16 특수침투병 E가 공통으로 거리, 이동 가능 상태, 메시 보정과 층 일치 여부를 확인한다. 정찰병은 기존 착지 규칙을, 특수침투병 E는 승인된 같은 층 또는 위층에서 완성된 보행 경로만 허용하는 규칙을 사용한다. 특수침투병 E의 랭크별 150/200/250/300m, MP40, 기본 CD45초 및 기존 저장 형식을 유지한다.

승인된 이동이 시작된 뒤에만 해당 대원의 아이템 사용·시설 작업·탑승 접근을 정리하도록 일반 이동과 지원 이동의 경로를 통합했다. 유효하지 않은 지점이나 포인트 지정 취소에서는 진행 중인 작업과 MP·쿨타임을 보존한다. 특수침투병의 본편 편성·시작 장비·미확정 B4에는 변경이 없다.

변경 전용 숨김 BelowNormal PlayMode 1/1 통과. 실제 별관에서 잘못된 위치 지정과 취소, 위층 경로 시작, 아이템 작업 취소 시점, MP·쿨타임 1회 계산과 이동 도중 QA16 세션 재개를 확인했다. 기존 정찰 검사와 실제 사용자 화면·저장은 검증하지 않았다.
