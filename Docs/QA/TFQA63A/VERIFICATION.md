# QA63A Windows x64 검증

게임 기준 `75ae111e4424c7b9daba3a3108f9e3420c90ec5a`, 빌드 소스 `871d89b7a3d34ff3a886f1e2f933acaf585c67c7`. Unity 6000.3.31f1의 `Map01SceneAuthoring.BuildQa63AWindows`로 만들었다. Windows 제품명은 **Task Force Game QA 63A**다. 출력 경로는 `Game/Builds/TFQA63A`다.

| 검증 | 결과 |
| --- | --- |
| Edit Mode | 34/34. 세계 시각·영구 야간·구형 저장, 일반 탐색 반경, Silence 중복 방지·저장, 배회 요청 순서와 실패 집계 |
| Play Mode | 6/6. 중립 보급품의 시간대별 시야와 별도 공개, 두 대원의 49m·50m 경계와 기존 시야 제약, Silence 일반 회복·아이템·신규 스킬 제한과 메뉴 복원, 샌드박스 비전투 개체 5종의 위치 이동·프리셋 복원 |
| Windows 패키지 | 5/5. 일반 편성 메뉴, 격리 QA 9병과, 일반 회복·성장·인벤토리·시간·설정·저장 스모크, 별도 실행 이어하기, 무그래픽 성능 기록 |
| 기록 검토 | 1/1. 패키지의 검토 스크립트로 격리 기록 읽기 |
| 이전 QA 보존 | QA62B를 포함한 16개 패키지의 목록과 기재 파일 2,833개 SHA256 재검증. 추가 파일 없음 |

빌드와 검증은 숨김 BelowNormal CLI로 수행했다. 검수 중 실제 사용자 저장·계정과 활성 창에 접근하지 않았다. 로그는 `Game/Logs/TFQA63A-EditMode.xml`, `TFQA63A-PlayMode.xml`, `TFQA63A-Player-*.log`, `TFQA63A-Recording-Review.log`에 있다.

Silence 전용 모델·전투 행동과 공중·지하 정규 웨이브는 미구현이다. 적대 개체 탐지·전투·실경기 배치 성공률·실시간 생존·FPS/GPU·물리 입력과 화면은 미검증이다. 조명 이미지는 재제작하지 않았다. QA62B의 조명 증빙은 기존 기록에서 볼 수 있다.

## 패키지 무결성

- 총 177개 파일. `SHA256SUMS.txt`에 기록한 176개 파일의 SHA256을 다시 계산하여 일치함을 확인했다.
- `TaskForce.exe` SHA256 `87D5C08B532F525632680BDF1306A28104094E106528EB793B9E5519167B28FF`
- `TaskForce_Data/Managed/TaskForce.Rts.dll` SHA256 `2F45FC4A0FEFE92D83AC048C6BD10324E344B982B9C096870651C6DC4A25D326`
- `SHA256SUMS.txt` SHA256 `B25BDEDBBB114E792FD028809EA65CF8CE65F22B36BCF5EA7C8E28CFA2276674`
