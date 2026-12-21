# TF-VIS-02 조명탄과 공유 시야

공식 기획실 GDD v0.19 §7.4와 AGENTS v13 기준. 시작 커밋은 `f4b28ee`다.

훈련 맵에 진입해 HUD의 **Place test flare**를 누른 뒤 지면을 좌클릭한다. 배치 위치에 황색 표식과 남은 시간이 표시된다. 버튼을 다시 누르거나 우클릭하면 배치 대기를 취소할 수 있다. 우클릭은 기존 이동 명령도 수행한다. UI 위 클릭은 지면 배치로 처리하지 않는다.

조명탄은 지정점과의 3차원 월드 거리가 반경 이내인 영역을 공유 시야에 추가한다. `Phase1Settings.asset`의 검증값은 반경 8, 게임 시간 8초다. 반경 경계는 포함하며 만료 시각부터 해당 공급원을 제외한다. 아군이나 다른 조명탄이 계속 관측하면 공유 시야는 유지된다. 공격 사거리와 기존 발사 판정은 그대로 적용된다. 시야를 제공하는 데이터는 해당 전투에 속하며 표시 코드는 별도로 읽기만 한다. 씬을 다시 열면 공급원이 초기화된다.

`VisionSettings.cs`와 `Phase1Settings.asset`에서 반경·시간을 설정한다. `FlareVision.cs`, `SquadVision.cs`, `Encounter.cs`에서 시야와 수명을 처리하며, `FlareMarkers.cs`, `PrototypeHud.cs`, `RtsInputController.cs`가 검증 도구와 표시를 제공한다. 정식 조작키, 아이템 소모, 실제 광원·투사 연출, 은신·차폐는 후속 범위다.

## 검증

Edit Mode 6/6, Play Mode 3/3이 통과했고 Windows x64 빌드에 성공했다. 실행 파일에서 기본 분대로 전투에 진입한 뒤 버튼과 지면 클릭으로 조명탄을 배치했다. 8초 표시가 줄고 만료 후 표식이 사라지는 것을 확인했다. 겹친 조명탄의 시야, 사거리 제한, 만료 후 발사 중단은 자동 테스트로 검증했다.

Windows x64 실행 파일은 `Game/Builds/TFVIS02/TaskForce.exe`에 둔다. 조명탄 및 영향을 받는 표적·시야 테스트만 필터링했다. 편성·XP·포복 전체 테스트는 이전 작업의 검증 결과를 사용했다.

- Edit Mode 필터 `TaskForce.Tests.EditMode.FlareVisionTests`
- Play Mode 필터 `RtsPrototypeTests.TestFlareButtonRevealsGroundAndExpiryStopsDirectFire`, `RtsPrototypeTests.AlliedVisionSurvivesExpiryAndSceneReloadClearsFlareSources`, `RtsPrototypeTests.SharedVisionGatesDirectTargetingAndDamage` (각각 `TaskForce.Tests.PlayMode` 네임스페이스)

결과 XML은 `Game/TestResults/VIS02-EditMode.xml`과 `VIS02-PlayMode.xml`에 기록한다.
