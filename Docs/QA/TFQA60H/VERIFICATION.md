# QA60H Windows x64 검증

게임 기준 `7975eee058cea2bbd4b0b54e794aee965c0162d2`, 빌드 소스 `5d76ab459c3636c8aea0bf2405b02dfce9526fb6`. Unity 6000.3.31f1의 `Map01SceneAuthoring.BuildQa60HWindows`로 생성했다. Windows 제품명은 **Task Force Game QA 60H**다.

| 범위 | 실제 결과 |
| --- | --- |
| Edit Mode | 30/30. 일반 지원 투자·회복 옵션·인벤토리 수용, 게임 시간, 격리 설정·저장소 |
| Windows 패키지 | 숨김 실행 5/5. 일반 메뉴, 임시 9병과 스킬 패널, 회복·인벤토리·낮/밤·스킬 투자·화면 설정 및 임시 저장, 별도 프로세스의 이어하기, 기록 생성 |
| 기록 검토 | 1/1. 새 임시 경로에 생성한 헤드리스 기록을 실제 패키지의 검토 스크립트로 읽음 |
| 기존 QA 무결성 | 14개 판의 체크섬 목록과 목록에 있는 개별 파일 2,475개 SHA256 재검산 일치, 누락·추가 파일 없음 |

01~04 CMD 인수와 대상 경로를 확인하고, 실제 Windows 플레이어는 동일한 실행 파일과 검증 플래그를 붙여 숨김 BelowNormal로 실행했다. 기록 생성은 FPS/GPU 측정을 위한 검증으로 사용하지 않았다. 화면·물리 입력과 전투를 포함하는 실시간 생존은 미검증이다.

CORE60E~G 개체 카탈로그와 배회 요청 수 검증은 기존 개발 기록에 있다. QA60H에서는 실제 개체 행동이나 공격을 시험하지 않았다. GDD197/MONSTER16의 Silence 명칭·가상 수치·액티브 스킬 봉쇄 오라와 배회 최소 게임 거리 50m는 이 빌드에 반영되지 않았다.

## 패키지 무결성

- 파일 총 178개. `SHA256SUMS.txt`에 기재된 177개 파일의 SHA256을 재계산해 대조했다.
- `TaskForce.exe` SHA256 `87D5C08B532F525632680BDF1306A28104094E106528EB793B9E5519167B28FF`
- `SHA256SUMS.txt` SHA256 `10D22372DC1F860C8650B1E1B1F04F88C4B9C0D0679339E0B00736287A40EC68`
- 빌드 로그 `Game/Logs/TFQA60H-Build.log`, Edit Mode 결과 `Game/Logs/TFQA60H-EditMode-Confirm.xml`, 플레이어 로그 `Game/Logs/TFQA60H-Player-*.log`.
