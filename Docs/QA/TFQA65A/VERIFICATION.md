# QA65A Windows x64 검증

게임 기준 `9642da5a208311e20648c1bbefcdcd242eda6a51`, 빌드 소스 `a4739fa7c3ff4eb71dcf95f3a2d7caf322444123`. Unity 6000.3.31f1의 `Map01SceneAuthoring.BuildQa65AWindows`로 만든 Windows x64 제품 **Task Force Game QA 65A**. 경로는 `Game/Builds/TFQA65A`다.

| 검증 | 결과 |
| --- | --- |
| EditMode | 56/56. 일반 지원 스킬·훈련 패시브 데이터, 진압병 R 이동 수치, 응급치료 정의 공유, 세계 시계와 영구 야간 시야 |
| PlayMode | 11/11. 이동·스태미나·MP 패시브, 공병 회수품 재설치와 방호 쉴드, 통신병 5초 보급 취소·예약 저장 및 일부 획득 후 이어하기, 응급치료 회귀, 진압병 R 이동·MP·재사용 대기시간·이어하기, 중립 보급품 시야와 별도 공개, 바닥 묶음 모의 직접 통지·토네이도·저장, 공중·지하 중립 이동·저장·정규 후보 분리 |
| Windows 패키지 | 5/5. 일반 편성 메뉴, QA 9병과 보기, 일반 회복·성장·인벤토리·시계·설정·격리 저장, 별도 프로세스 이어하기, 무그래픽 성능 기록 생성 |
| 기록 검토 | 1/1. 패키지 기록 검토 스크립트로 격리 기록의 빌드 ID 확인 |
| 이전 QA 보존 | 17개 패키지의 SHA256 목록과 기재 파일 3,009개 검증 |

통신병 보급 예약과 일부 획득 복원은 위 PlayMode의 기존 격리 시나리오를 한 번 재실행했다. 패키지의 별도 프로세스 저장·이어하기는 일반 회복·성장·인벤토리·시계 스모크다.

진압병 R의 경로 접촉 효과, 바닥 물자에 대한 일반 공격 결과 생산, 공중·지하 정규 웨이브 후보는 미연결이다. 공중·지하 정규 후보는 현재 0종이다. 실제 사용자 화면·물리 입력·FPS/GPU·실시간 생존·전투는 미검증이다. 숨김 BelowNormal로 작업했으며 실제 사용자 계정·저장과 활성 창에 접근하지 않았다.

로그는 `Game/Logs/TFQA65A-{Build,EditMode,PlayMode}.log`, `TFQA65A-{EditMode,PlayMode}.xml`, `TFQA65A-Player-*.log`, `TFQA65A-Recording-Review.log`에 있다.

## 패키지 무결성

- TaskForce.exe SHA256 87D5C08B532F525632680BDF1306A28104094E106528EB793B9E5519167B28FF
- TaskForce_Data/Managed/TaskForce.Rts.dll SHA256 9EF32C95B548441F6FB97487F9EC09848DAFDA38147880190A916BE87AB54BEA

- 176개 파일의 SHA256 재계산 일치. 목록 포함 전체  파일.
- SHA256SUMS.txt SHA256 C8093A8E2227B67E3D5B06AA9D125FD4CA1D02AFBB17CCC35732C99A1F28B0F2
