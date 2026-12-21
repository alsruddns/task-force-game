# TF-LOOT-01 검증용 보급 상자와 치료제

공식 기획실 GDD v0.25 §8.1과 AGENTS v16 기준. 기존 훈련 맵과 출격, 선택 및 체력 상태를 사용한다.

1. Windows x64 빌드 `Game/Builds/TFLOOT01/TaskForce.exe`에서 기본 분대 또는 편성 분대로 출격한다.
2. 살아 있는 아군 한 명을 선택하고 노란 **Supply crate** 표시 근처로 이동한다.
3. **Take nearby treatment**를 눌러 가까운 상자에서 하나를 얻는다.
4. 그 대원이 피해를 입으면 **Use treatment**를 눌러 회복한다. HUD에서 그 대원의 HP와 치료제 수량을 확인한다.

검증값은 일반 슬롯 5개, 획득 거리 3.5, 회복량 30, 상자 좌표 (−13, 0, −4)와 (−18, 0, −6)이다. 가장 가까운 유효 상자에서 한 번 수령한다. 가득 찬 인벤토리나 거리 초과는 상자와 아이템을 변경하지 않는다. 사망, 아이템 없음, 최대 체력 또는 다른 소유자일 때는 회복과 차감이 일어나지 않는다. 이 값은 출시 밸런스가 아니다. 전용 장비·탄약 슬롯과 정식 인벤토리 UI는 별도 범위다.

## 변경 파일과 검증

- `SupplySettings.cs`, `RtsPrototypeSettings.cs`, `Phase1Settings.asset`의 아이템·상자 설정
- `UnitInventory.cs`, `SupplyCrate.cs`, `SquadUnit.cs`, `Encounter.cs`, `UnitCommand.cs`의 대원별 수납·획득·사용
- `Combatant.cs`, `PrototypeHud.cs`, `SupplyMarkers.cs`의 체력 변경과 표시
- `SupplyCrateTests.cs`, `SupplyFlowTests.cs`의 검증

선별 Edit Mode 필터 `TaskForce.Tests.EditMode.SupplyCrateTests`. 선별 Play Mode 필터 `TaskForce.Tests.PlayMode.SupplyFlowTests` 및 기존 단축 탈출 경로를 직접 확인하는 `TaskForce.Tests.PlayMode.ExtractionDemoTests.FinalDeadlineSpawnsAllSitesOnceAndBoardingClearsWithEnemiesAlive`. 무관한 전체 테스트 및 50분 플레이는 실행 범위에 포함하지 않는다.

Edit Mode 2/2, Play Mode 2/2 통과. Windows x64 빌드를 한 번 생성했다. 실행 파일에서 기본 분대로 출격한 뒤 소총수를 선택해 상자에서 치료제를 받고, 교전 중 Use treatment를 눌러 사용 메시지와 치료제 수량 1→0을 확인했다. 연속 피격 중의 화면 캡처로는 순수 회복량을 분리하지 못했다. 회복과 최대 체력 상한은 자동 테스트에서 확인했다.