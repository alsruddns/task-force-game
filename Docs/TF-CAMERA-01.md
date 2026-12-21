# TF-CAMERA-01 카메라 조작

**Use default squad** 또는 편성 완료로 훈련 맵에 진입한다.

- **방향키**로 맵을 이동한다. 카메라가 수직을 향해도 화면 위쪽과 오른쪽을 기준으로 이동한다.
- **휠 위**는 수직에 가까운 각도, **휠 아래**는 높은 대각 시점으로 전환한다.
- **+ / −**로 줌을 조절한다. 일반 키보드의 `=` / `Shift+=`와 `-`, 숫자패드의 `+` / `-`를 쓸 수 있다.
- **Reset Camera**는 기본 중심·각도·줌으로 복귀한다. 좌클릭·드래그 선택과 우클릭 이동은 양쪽 각도에서 사용할 수 있다.
- UI 위에 포인터가 있거나 UI 컨트롤에 포커스가 있으면 휠 각도와 키보드 줌이 적용되지 않는다. 텍스트 입력에 포커스가 있으면 방향키도 입력란에 남는다.

`Phase1Settings.asset`의 프로토타입 기본 피치는 60°, 휠 범위는 50–90°다. 직교 카메라의 기본 크기는 24이고 범위는 10–32다. 각도·줌의 스텝과 이동 속도를 별도로 조정할 수 있다. 각도와 직교 크기는 실제 카메라 투영에 적용되며 전투 시야 계산과는 독립이다.

Windows x64 확인용 빌드 경로는 `Game/Builds/TFCAMERA01/TaskForce.exe`다.

## 자동 검증

`TaskForce.Tests.PlayMode.RtsPrototypeTests`에서 아래 5건을 선별했다.

- `CameraWheelAndZoomKeysAreIndependentAndClamp`
- `CameraInputRespectsUiHoverAndTextFocus`
- `TopDownKeepsArrowPanClickDragAndMoveUsable`
- `ClickShiftDragBlankAndUiFollowSelectionRules`
- `RightClickMovesTheSquadAroundObstacleAndRejectsBlockedGround`

첫 실행에서 4건이 통과했다. 텍스트 입력 테스트는 실제 포커스를 유지하는 Canvas 입력란으로 준비 코드를 수정한 후 해당 1건만 재실행하여 통과했다.

## Windows x64

빌드는 성공했다. 실행본에서 기본 분대 진입, 넓은 기본 시야와 새 HUD 안내, 휠로 수직 탑다운 전환, 대원 클릭 선택과 우클릭 이동을 직접 확인했다. 원격 조작으로 보낸 줌 키의 화면 확대는 확인하지 못했다. 일반 키보드 및 숫자패드 줌, 방향키 이동, 드래그 선택과 UI 차단은 Play Mode 테스트로 확인했다.
