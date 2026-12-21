# TF-SURV-01 50분 생존 프리셋

훈련 맵에서 분대로 출격한 뒤 **Start 50-minute survival**을 누른다. **Start wave demo**와 **Start extraction demo**는 이전 검증 설정을 사용한다.

50분 프리셋에는 5·10·15·20·25·30·35·40·45분에 정규 웨이브가 발생한다. 매 정규 웨이브에서 기존 일반 적에 더해 유효한 선택 스폰 지점 한 곳에 미니보스 한 마리가 추가된다. 선택된 유효 지점이 없으면 미니보스도 나오지 않는다. 미니보스는 기존 감염체 모델과 공격을 공유하고, 기존 시야 조건을 충족하면 금색 체력바와 표시로 구별된다. 체력 144는 `Phase1Settings.asset`의 검증값이다.

50분에는 정규 웨이브 대신 최종 웨이브가 발생한다. 유효 지점 전부에서 일반 적을 지점당 2마리씩 생성하며 미니보스 신규 생성은 없다. 살아 있던 적은 그대로 남는다. 구조선 후보 무작위 선정, 기존 탑승 조건과 종료 처리를 재사용한다. HUD에서 다음 웨이브와 최종 시각을 확인하고, 최종 이후에는 구조선 도착 및 탑승 진행률을 확인할 수 있다.

## 변경 및 검증

- `SurvivalSettings.cs`, `Phase1Settings.asset`은 50분 프리셋의 시간과 미니보스 체력을 설정한다.
- `WaveSession.cs`, `Encounter.cs`, `Combatant.cs`, `PrototypeHud.cs`는 기존 웨이브, 풀, 체력 표시와 진입 버튼을 연결한다.
- Play Mode 필터 `TaskForce.Tests.PlayMode.SurvivalPresetTests`, `TaskForce.Tests.PlayMode.ExtractionDemoTests`, `TaskForce.Tests.PlayMode.WaveDemoTests`를 실행한다. 실제 Unity 장면에 시간을 주입해 정규 9회, 50분 전환, 전 지점 스폰, 최종 신규 보스 없음, 풀 재사용을 검증한다.
- Windows 실행 파일은 `Game/Builds/TFSURV01/TaskForce.exe`다. 실제 50분 연속 플레이, 장시간 잔존 적 부하, 미니보스 고유 공격 및 출시 밸런스는 미검증이다. 미니보스와 일반 적이 동일 좌표에서 시작하는 시제품 배치도 장시간 부하 검토 항목이다.

- Play Mode 선별 검증은 서로 다른 테스트 4건을 통과했다. 첫 실행에서 기존 3건이 통과했고, 새 테스트의 위치 비교를 NavMesh 보정 좌표 기준으로 수정한 뒤 새 테스트 1건을 다시 실행해 통과했다.
- Windows x64 빌드에서 기본 분대로 50분 모드에 진입하여 첫 웨이브까지 300초와 최종 웨이브까지 50:00 표시를 확인했다. 20초 탈출 데모는 최종 웨이브와 구조선, 탑승 안내까지 확인했다. 수동 탑승 완료는 미검증이다.
