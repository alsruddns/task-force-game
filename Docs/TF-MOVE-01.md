# TF-MOVE-01 달리기와 대원별 게이지

Windows 테스트 빌드에서 **Use default squad** 또는 편성 완료로 전투에 진입한다. 살아 있는 대원을 선택하고 바닥을 우클릭해 이동시킨 뒤, 포인터를 UI 밖에 둔 상태에서 **T**를 누른다. 한 명을 선택하면 HUD에 해당 대원의 달리기 상태와 남은 스태미나가 표시된다. **C**로 포복하면 달리기가 해제되며 기존 포복 사거리와 이동은 유지된다.

- T는 서 있는 선택 대원 각각의 상태를 반전한다. 여러 대원을 선택했을 때도 각 대원의 기존 상태를 기준으로 처리하며, 단일 대원의 게이지는 한 명을 선택했을 때 표시한다.
- 정지 상태에서 달리기를 켜면 다음 이동 때 달린다. 달리지 않는 동안은 걷거나 멈춰 있어도 회복하며, 게이지가 바닥나면 기존 목적지를 향해 걷는다. 회복 후 T를 다시 눌러야 달릴 수 있다. 포복 중 T는 무시한다.
- `Phase1Settings.asset`에서 프로토타입 값인 걷기 속도 6, 배율 1.5, 게이지 100, 초당 소모 40 및 회복 25를 조정할 수 있다. 출시 밸런스는 미정이다.

## 검증

Play Mode의 `RtsPrototypeTests`에서 아래 메서드만 선별한다.

- `SprintDrainsOnlyWhileRunningAndFallsBackToWalkingUntilToggled`
- `SprintInputRespectsFocusProneAndPerUnitSelection`
- `ProneActionRespectsUiFocusAndAppliesLiveRangeBoundaries`

Windows x64 검증 경로는 `Game/Builds/TFMOVE01/TaskForce.exe`다.

Play Mode 선별 테스트 3건이 통과했다. Windows x64 빌드는 성공했다. 실행본에서 기본 분대로 진입해 한 대원을 선택하고 HUD의 100% 게이지 및 바닥 우클릭 이동을 확인했다. 원격 조작으로 보낸 T 입력에 따른 상태 전환과 게이지 소모·회복은 실행본에서 확인하지 못했다. 해당 동작은 Play Mode 가상 키보드·NavMesh 테스트로 검증했다.
