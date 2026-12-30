# QA66E Windows x64 중간 검수

게임 소스 `fe72da046b59ea5a307900513ff87b232254f515`에 패키징 진입점을 추가한 `810ae94944e2c1a6ff66844499e0ae60a3797577`에서 빌드했다. Unity 6000.3.31f1의 `Map01SceneAuthoring.BuildQa66EWindows`를 사용했다. 결과물은 `Game/Builds/TFQA66E`에 있으며 제품 이름은 **Task Force Game QA 66E**다.

| 검사 | 결과 |
| --- | --- |
| EditMode | 14/14. 가상 E/W 수치와 성장 슬롯 표시, 충전, 바리케이드, 일반 인벤토리·보관함 |
| PlayMode | 13/13. O 투자, E/W 가상 사거리·상태, 바닥 물자 묶음과 저장, 공병 R 역할 선택·생성 자원·충전·수리 MP·작업 HUD·이어하기, 정찰병 E, 바리케이드, Esc/F10·카메라·미니맵 |
| Windows 실행 파일 | 5/5. 일반 메뉴, 임시 QA 9병과 메뉴, 격리 프로필의 회복·성장·정리·시계·설정·저장 및 이어하기, 숨김 기록 생성 |
| 기록 검토 | 1/1. 패키지의 검토 스크립트에서 기록 ID `810ae94` 확인 |
| 기존 검수판 | QA43F부터 QA65A까지 18개 패키지의 목록 해시 및 파일 3,185개 체크섬 일치 |

공병 R 작업과 E/W 상태의 세부 검증은 Unity PlayMode에서 수행했다. 새 실행 파일에서 확인한 범위는 위 별도 실행 항목이다. 실제 화면과 물리 키·마우스, 플레이 FPS/GPU, 실시간 전투 생존 및 36개 스킬 전체는 별도 검수 범위다. 공병 동료 작업은 현재 위치에서 수행한다.

로그는 `Game/Logs/TFQA66E-{Build,EditMode,PlayMode}.log`, `TFQA66E-{EditMode,PlayMode}.xml`, `TFQA66E-Player-*.log`, `TFQA66E-Recording-Review.log`에 있다.

## 패키지 무결성

- 목록에 기재된 파일 176개를 다시 해시해 확인했다.
- `SHA256SUMS.txt` SHA256 `38B55F9803B751E02F037B2DCD80BBA9F3E01EF55A4185AF99787B2D32B1B959`
- `TaskForce.exe` SHA256 `87D5C08B532F525632680BDF1306A28104094E106528EB793B9E5519167B28FF`
- `TaskForce_Data/Managed/TaskForce.Rts.dll` SHA256 `1532FF76CEE0BAD481101CC370FA54185AE34D62A2255DAA9D704D59DF8394D5`
