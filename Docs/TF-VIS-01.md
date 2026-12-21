# TF-VIS-01 분대 공유 시야와 직접 공격

공식 기획실 GDD v0.18 §7.4와 AGENTS v12를 적용했다. 개발 기준 커밋은 `426fb84`다.

훈련 맵 설정의 1층 기본 시야는 20, 층당 보너스는 +5다. 대원의 층은 `SquadUnit.sightFloor`로 지정하며 자동 추정하지 않는다. 현재 분대에 등록된 살아 있는 대원 중 하나라도 적을 보면 공유 시야에 들어온다. 거리는 임시로 유닛 원점 사이의 기존 3차원 월드 거리를 사용하며 경계값을 포함한다. 층별 검증은 같은 높이의 훈련 맵 남쪽 구역에서 1·2·3층 설정을 바꿔 수행한다. 데모에는 실제 고층으로 전환하는 동선이 없다.

A로 직접 표적을 지정하려면 공격자의 사거리 안이면서 공유 시야 안이어야 한다. 사거리와 공유 시야는 피해 직전에도 검사한다. 표적을 잃으면 직접 공격을 멈추며, H는 사거리와 공유 시야를 충족하는 표적을 주기적으로 찾는다. 기존 장애물 공격 판정이 발사 시 추가로 적용된다.

적 모델과 행동은 유지되며 공유 시야에 든 적에게만 체력 표시가 나타난다. 표시와 H의 재탐색 주기는 기본 0.2초이고, 직접 지정·발사에는 현재 상태를 즉시 조회한다. 분대 정원이 4명인 이 프로토타입은 살아 있는 관측자만 조회하여 첫 일치에서 멈춘다. 모든 적과 대원 쌍을 매 프레임 계산하지 않는다. 조명탄, 공유 시야 차폐, 안개 렌더링은 후속 범위다.

## 변경 파일

- `VisionSettings.cs`, `RtsPrototypeSettings.cs`, `Phase1Settings.asset`의 시야 설정
- `SquadVision.cs`, `SquadUnit.cs`, `Encounter.cs`의 분대 시야와 체력 표시
- `Combatant.cs`, `UnitCommand.cs`의 직접 공격 및 H 표적 검증
- `SquadVisionTests.cs`, `RtsPrototypeTests.cs`, `AssemblyInfo.cs`의 검증

## 검증

Windows x64 실행 파일은 `Game/Builds/TFVIS01/TaskForce.exe`다. 사용자 요청에 따라 이번 변경과 직접 연관된 테스트만 아래 필터로 실행한다. 전체 편성·XP·포복·카메라 및 조작 회귀 묶음은 이전 작업에서 실행했으며, 이번에 반복하지 않았다. 기존 테스트 중 직접 공격이나 H 획득 경로를 실제로 호출하는 케이스만 포함했다.


Edit Mode 필터 `TaskForce.Tests.EditMode.SquadVisionTests`에서 4/4 통과. Play Mode에서는 아래 메서드로 필터링하여 6/6 통과했다.

- RtsPrototypeTests.SharedVisionGatesDirectTargetingAndDamage
- RtsPrototypeTests.ConfiguredFloorsExtendVisionOnTheSameTestLane
- RtsPrototypeTests.CombatOrdersDeathAndReuse
- RtsPrototypeTests.ProneActionRespectsUiFocusAndAppliesLiveRangeBoundaries
- RtsPrototypeTests.HoldTradesDamageWithoutChasing
- FormationFlowTests.NearbyLivingMembersShareEachEnemyLifeAndFarMembersReceiveNothing

결과는 `Game/TestResults/VIS01-EditMode.xml`과 `VIS01-PlayMode.xml`에 있다. Windows x64 빌드가 성공했다. 실행 파일에서 기본 분대로 전투 진입, 대원 선택과 우클릭 이동, 시야에 있는 감염체의 체력 표시를 직접 확인했다. 시야 밖 표적 거부, 시야 상실과 발사 중단 및 층별 경계는 자동 테스트에서 검증했다.