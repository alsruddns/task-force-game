# TF-VIS-03 구조물과 개별 시야

공식 기획실 GDD v0.22 §7.4와 AGENTS v15 기준. 시작 커밋은 `f58214a`다.

## 훈련 맵 설정

| 시야 차폐를 지정한 구조물 | 중심 좌표 (x, y, z) |
| --- | --- |
| 중앙 바리케이드 | (0, 2.5, 0) |
| 북쪽 창고 | (−14, 2, 13) |
| 동쪽 창고 | (15, 2.7, 14) |

각 구조물은 기존 충돌체에 활성 `SightOccluder`를 붙였다. 남쪽 보관소와 지붕 장식, 바닥, 낮은 소품과 아군은 차폐 대상에서 제외한다. 기존 `Obstacle` 레이어를 물리 질의 후보로 사용하고, 실제 차폐는 명시적으로 지정한 콜라이더에만 적용한다. 레이어, 충돌 및 NavMesh 설정을 변경하지 않았다.

기존 분대 시야의 거리 검사를 통과한 대원에게만 시야선을 확인한다. 현재 테스트 시야선은 양 끝 유닛 위치에서 월드 Y 방향으로 1만큼 올린 두 지점을 사용한다. 대원 한 명이라도 벽 옆에서 볼 수 있거나 기존 조명탄 범위에 적이 들어오면 공유 시야에 포함된다. 발사 전에 기존 사거리와 공유 시야를 재확인한다. 공유 시야가 확보된 사거리 내 적은 벽 너머로도 공격할 수 있다. 적 AI는 종전 공격선을 사용한다.

## 재사용 및 변경

`SquadVision`에 개별 시야 판정만 추가하고, `FlareVision`의 공개 범위와 `Encounter.IsSpotted`의 합산 결과를 공격과 기존 체력 표시에 그대로 사용했다. 새 구성 요소는 `SightOccluder.cs`와 `SightOcclusion.cs`다. `Phase1Rts.unity`와 `Phase1SceneAuthoring.cs`에 같은 구조물 설정을 적용했다. `Combatant.cs`에서는 플레이어 공격의 물리 공격선 검사를 제거하고 적 AI 검사는 유지했다. `SightOcclusionTests.cs`와 `RtsPrototypeTests.cs`에 검증을 추가했다.

## 검증 범위

직접 관련 테스트만 실행한다. 기존 편성·XP·포복 전체 묶음은 이전 작업에서 검증했으며 반복하지 않는다.

- Edit Mode 필터 `TaskForce.Tests.EditMode.SightOcclusionTests`
- Play Mode 필터 `MarkedBuildingBlocksOnlyIndividualSight`, `SharedVisionGatesDirectTargetingAndDamage`, `TestFlareButtonRevealsGroundAndExpiryStopsDirectFire` (모두 `TaskForce.Tests.PlayMode.RtsPrototypeTests`)

Edit Mode 1/1, Play Mode 3/3 통과. Windows x64 빌드가 성공했고 편성 화면이 열리는 것을 확인했다. 검사 중 사용자 입력이 감지되어 실기기 조작은 보류했다. 지정 구조물 옆 이동, 아군·조명탄으로 공개한 벽 너머 표적의 피해, 공개 근거 상실과 사거리 초과는 자동 테스트에서 확인했다.

Windows x64 실행 파일은 `Game/Builds/TFVIS03/TaskForce.exe`다. 테스트 결과는 `Game/TestResults/VIS03-EditMode.xml`과 `VIS03-PlayMode.xml`에 있다.
