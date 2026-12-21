# TF-WAVE-02 최종 웨이브와 구조선 탑승

공식 기획실 GDD v0.24 §7 및 §7.9와 AGENTS v16을 적용했다. 개발 시작 커밋은 `d1806fd`다.

## 실행

훈련 맵에서 분대를 출격시킨 뒤 **Start extraction demo**를 누른다. **Start wave demo**는 기존 정규 웨이브만 재생한다. 생존 기본 설정은 3,000초(50분)이고 훈련 맵의 단축 데모 설정은 20초다. 간격 10초, 최종 웨이브 지점당 2마리는 검증용 값이다.

최종 시각에는 같은 시각에 예정된 정규 웨이브를 실행하지 않는다. 기존 웨이브 스폰 후보 중 NavMesh 검사와 중복 제거를 통과한 모든 지점에서 기존 일반 감염체를 스폰한다. 남아 있던 적과 기존 풀을 유지한다. 각 지점의 여러 적은 시제품에서 같은 검증 좌표에 생성된다.

구조선 도착 후보 (−15, 0, −9), (−17, 0, −3), (−14, 0, 4)는 감염체 스폰 지점과 별도로 관리한다. 최종 웨이브가 시작되면 유효 후보 한 곳을 무작위로 고르고, 같은 런 동안 그 위치를 유지한다. 시제품은 이 시점에 지면 위 점선과 **Rescue boat** 표시를 공개한다. 유효 후보가 없으면 HUD에 설정 오류가 표시되고 클리어할 수 없다.

살아 있는 분대원이 반경 4 이내에 모이면 기본 검증 설정에서 탑승이 완료된다. `requiredBoarders`는 0일 때 살아 있는 전원, 양수일 때 최소 필요 인원으로 해석한다. 전멸하거나 누군가가 범위 밖에 있으면 기본 설정에서는 클리어할 수 없다. 탑승이 완료되면 웨이브와 전투 입력을 끝내고 완료 상태를 표시한다. 실제 구조선 모델, 출시 탑승 조건과 공개 시점, 보스·잔존 적 패널티는 별도 범위다.

## 변경과 검증

- `WaveSession.cs`에서 기존 타이머·스포너·풀·HUD 연결을 재사용한다. `SurvivalSettings.cs`는 시간과 구조선 후보를, `ExtractionProgress.cs`는 탑승 요건을 가진다.
- `Encounter.cs`, `UnitCommand.cs`, `PrototypeHud.cs`를 통해 기존 전투, 선택 입력, HUD에 연결한다. `RescueMarker.cs`는 테스트 영역을 표시한다.
- 선별 필터는 `TaskForce.Tests.EditMode.ExtractionProgressTests`와 `TaskForce.Tests.PlayMode.ExtractionDemoTests`, `TaskForce.Tests.PlayMode.WaveDemoTests`이다. 마지막 필터는 직접 변경된 기존 웨이브 경로의 회귀만 확인한다.
- Edit Mode 6/6, Play Mode 3/3 통과. Windows x64 빌드를 한 번 생성했다. 실행 파일에서 한 명 편성, 출격, 20초 단축 데모 시작, 최종 웨이브 2와 잔존 적 10마리, 구조선 표식 및 탑승 HUD를 확인했다. 데모 대원이 도착 전에 사망해 실제 화면에서 탑승 완료까지는 재현하지 못했다. 살아 있는 적을 남긴 채 탑승 완료되는 동작과 전멸 시 클리어되지 않는 조건은 선별 자동 테스트에서 확인했다.

Windows x64 실행 파일은 `Game/Builds/TFWAVE02/TaskForce.exe`다. 결과 XML은 `Game/TestResults/WAVE02-EditMode.xml`과 `WAVE02-PlayMode.xml`에 있다. 50분 전체 플레이나 밸런스 검증을 수행하지 않았다.
