# TF-STATUS-01 감염 상태와 감염치료제

훈련 맵의 게임 상태 효과다. 기존 LV1 적의 유효 공격에서 피해를 받고 살아 있는 아군에게 20% 확률로 적용한다. 120초 후 자연 종료한다. 감염 중 재피격은 중첩하거나 시간을 갱신하지 않는다. 설정은 `Phase1Settings.asset`의 `infection`에 있다. 지속 피해는 5초마다 1 HP로 검증용 수치다. 지연된 프레임에서 틱을 한꺼번에 적용하지 않는다. 지속 피해는 감염을 다시 유발하지 않는다. 사망·비활성화 및 새 전투 초기화에서 상태를 지우며 탈출 완료 후 지속 피해를 적용하지 않는다.

Windows 실행 파일 `Game/Builds/TFSTATUS01/TaskForce.exe`에서 분대를 출격시킨 뒤 `Cure crate` 표식 근처로 한 대원을 이동한다. `Take nearby supply`로 획득한다. 두 종류의 상자에 모두 닿으면 가장 가까운 재고 있는 상자가 선택된다. 적에게 유효 피해를 받아 HUD의 `Infection: Active`가 표시될 때 `Use infection cure`를 누른다. 그 대원의 일반 슬롯에서 하나가 차감되고 감염만 해제된다. 일반 치료제는 기존 체력 회복과 차감을 유지한다. 기본 플레이에서 감염을 강제로 발생시키지 않으며, 결정론적 검증은 자동 테스트로 수행한다.

변경 파일은 `InfectionSettings.cs`, `InfectionState.cs`, `Combatant.cs`, `Encounter.cs`, `RtsPrototypeSettings.cs`, `Phase1Settings.asset`의 상태 적용·시간·피해, `SupplySettings.cs`, `SupplyCrate.cs`, `UnitInventory.cs`, `UnitCommand.cs`의 보급과 사용, `PrototypeHud.cs`, `SupplyMarkers.cs`의 표시다.

Edit Mode 필터는 `TaskForce.Tests.EditMode.InfectionStateTests`와 `SupplyCrateTests`다. Play Mode 필터는 `TaskForce.Tests.PlayMode.InfectionFlowTests`와 `SupplyFlowTests`다. 이번 감염 및 공통 인벤토리 변경과 무관한 테스트는 실행하지 않는다. 결과 XML은 `Game/TestResults/STATUS01-EditMode.xml`과 `STATUS01-PlayMode.xml`에 있다.

Edit Mode 3/3, Play Mode 2/2 통과. Windows x64 실행 파일에서 출격, 상자 접근과 감염치료제 획득, 기본 확률에서 Infection: Active 및 Cure 1 표시를 확인했다. 직접 실행에서는 대원이 사용 전에 사망해 치료 완료까지 관찰하지 못했다. 감염 해제와 1개 차감, 일반 치료제와의 분리 및 자연 종료는 자동 테스트에서 확인했다.