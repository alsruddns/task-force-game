# CORE-53B 숨김 D3D11 GPU 타이밍 API 확인

Unity 6000.3.31f1 / URP / Direct3D11 / Radeon RX 570 Series에서 정상 Map01의 기존 모델과 HUD를 RenderTexture로 렌더했다. 비전투 합성 1·8인, 카메라 기본 직교 크기 24·피치 60°, 시드 123이다. 숨김 BelowNormal Play Mode를 한 번만 실행했다. 테스트 1/1 통과, 케이스마다 워밍업 12회 제외 후 48회씩 읽었다. 시작 직전 게임 프로세스가 없었으며 CPU 43.5–58.6%, GPU 3D 엔진 계수 합 0.1% 미만이었다.

| 편성·해상도 | API의 새 타임스탬프 | GPU 0 반환 / 양수 반환 | CPU Main Thread p50 / p95 / p99 (ms) |
| --- | ---: | ---: | --- |
| 1인 FHD 1920×1080 | 48 | 48 / 0 | 1.213 / 1.892 / 3.075 |
| 1인 QHD 2560×1440 | 48 | 48 / 0 | 1.274 / 1.606 / 1.757 |
| 8인 FHD 1920×1080 | 48 | 48 / 0 | 1.651 / 2.754 / 4.110 |
| 8인 QHD 2560×1440 | 48 | 48 / 0 | 1.475 / 1.991 / 2.052 |

`FrameTimingManager.IsFeatureEnabled()`는 true였다. URP 요청 제출 후 `CaptureFrameTimings()`를 호출하고 다음 Unity 루프에서 `GetLatestTimings(1, …)`를 읽었다. 192회 모두 새 타임스탬프와 양수 `cpuFrameTime`을 반환했지만 `gpuFrameTime`은 모두 정확히 0이었다. 이 경로에서 GPU 시간은 **N/A**다. 또한 API가 반환하는 타이밍에는 개별 RenderTexture 요청의 식별자가 없다. 이 결과로 드라이버, 다른 실행 모드 또는 실제 플레이의 GPU 시간까지 판단할 수 없다.

표의 CPU 수치는 FTM CPU 응답과 별도로 수집한 기존 `ProfilerRecorder`의 `Main Thread` 값(나노초를 밀리초로 환산)이다. 벽시계 간격 역시 별개다. GPU 0, CPU 시간, 벽시계 간격에서 실제 플레이 FPS를 추정하지 않았다. 48개 표본의 p99는 최댓값이다. 수동 입력, 사용자 화면, 실제 플레이 FPS·전투·장기 성능은 미검증이다.

[API 응답 집계](frame-timing-api-summary.tsv) · [192개 API 응답](frame-timing-api.tsv) · [CPU와 벽시계 집계](summary.tsv) · [원시 CPU와 벽시계 표본](samples.tsv). 출력 PNG 4컷은 로컬 `Game/Logs/TFCORE53B-Offscreen`에 있다. [53A의 같은 카메라/HUD 캡처](../TFCORE53A/README.md)를 참고할 수 있다.

[CORE-53A 재현 명령](../TFCORE53A/README.md)에 `-tfCheckFrameTimingApi`를 추가하면 같은 진단을 실행한다. 일반 게임과 사용자 프로필에는 접근하지 않았다. 드라이버·플러그인·기존 패키지는 변경하지 않았고 QA43F–QA52E 9개 목록과 등재 파일 1,590개의 SHA256을 확인했다.
