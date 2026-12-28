# ART67 — shader 대안: 잔잔한 잎 움직임 CPU 갱신 제거

ART65 CPU 참조의 시각 결과를 기존 ART46 산림/ART60 도시에서 재현하는 하나의 선택적 장식 shader 대안이다. 기존 공유 메시 그대로 사용하고 잎 재질 슬롯만 임시 공유 재질로 바꾼다. 원본 높이·공간 위상과 동일한 ART65 변위를 GPU vertex 단계에서 계산한다. 잎/비잎 인덱스 공유가 있는 메시나 지원 범위를 벗어난 재질은 적용하지 않는다. 실제 두 스터디는 거부 0개. 높이 0.16 이하와 모든 비잎 재질은 고정; GPU 변형의 직접 정점 readback은 수행하지 않았다. 기존 mesh, UV, 재질/텍스처 파일, 캐릭터, 씬 및 게임플레이/날씨와 무관하다. default OFF, low 항상 원본 복귀. 한 개의 독립 preview clock이며 동시 다중 소유·배포용 build variant stripping은 미검사.

새 vertex 변형은 자체 작성 HLSL. 기존 설치 URP Lit의 forward/alpha-test/shadow/depth/depth-normals include를 사용하며 package 자체 수정 또는 복제 없음. 검사 범위는 기존 opaque/alpha-test foliage 재질, D3D11. Motion-vector pass, 다른 플랫폼 및 최종 렌더러 모드/후처리 조합은 미검증이다.

## 실제 Unity D3D11 동등 비교 (RX570, Unity 6000.3.31f1)

동일 카메라, 조명, 원본 장면, 시간 0/0.5/1.17/2.33초에서 정적/ART65/ART67 각 4개 프레임 + shader strength 0 진단 프레임, 산림/도시 × 낮/밤 = 52개 960×540 실제 캡처. `Matched_Day.jpg`, `Matched_Night.jpg` (2880×1080)은 1.17초 시점의 3열 비교. 픽셀 측정은 PNG 원본으로 수행했다. 정적 반복 캡처 차이 0; ART67 zero-strength 대비 평균 휘도 차이 최대 0.000066/255; ART65와 ART67 움직임 이미지의 평균 절대 휘도 차이 최대 0.000373/255, 원본 정적 대비 실제 움직임은 0.387~1.309/255. 동일한 은은한 품질을 재현했다.

| 범위 | 기존 → shader scene renderer | 선택 tris / slot 유지 | 임시 공유 재질 수 | scene 고유 재질 | CPU Tick p95 기존 → shader 낮 / 밤 |
|---|---:|---:|---:|---:|---:|
| 산림 | 17 → 17 | 26,155 / 11 | 3 | 32→32 | 3.4411→0.0001 / 3.5636→0.0001 ms |
| 도시 | 44 → 44 | 25,191 / 64 | 5 | 53→54 | 1.2365→0.0001 / 1.4369→0.0001 ms |

CPU Tick은 워밍업 20회 후 동일 180회 호출의 CPU 벽시계 p95다. 신규 Tick은 shader global float 1회 대입이고 측정기 해상도 수준이다. CPU per-vertex 계산·업로드 78,465 / 60,259 정점 및 복제 메시 1 / 11개를 제거했다. 단, 초기 적용 2.25~5.56ms 및 임시 공유 재질 비용은 남는다. 원본 mesh 참조, 비잎 재질 참조, 저품질 정적, 원본 복구 모두 4/4 확인. 도시는 정적 범위 밖에서 일부 원본 재질이 유지되어 고유 재질 1개 증가.

**GPU timing N/A / 전체 FPS 개선 미확인.** 캡처 벽시계에는 렌더, readback, PNG 저장이 포함되고 상황별 더 느리거나 빨랐다. GPU shader 비용/최종 게임 프레임 개선 수치로 해석하지 않는다. 본편 기본 OFF 유지. 기존 ART65 참조도 그대로 보존하고 차후 승인/실제 성능 검수 대상으로만 등록한다.

재현: `TaskForce.Art.SlicePreview.CaptureFoliage67.Capture` 숨김 Unity 배치 후 `ArtPipeline/TF-ART-67/compare.py`. 측정 원본 요약 `metrics.json` 및 `pixel_metrics.json`.

실제 숨김 D3D11 전체 art PlayMode 회귀: 66 PASS / 0 FAIL / 1 SKIP, 67.792초 (`TestResults/TFART67.xml`). 신규 시험 원본 mesh·비잎 재질 불변, 공유 shader variant의 원본 텍스처/alpha 값 보존, global clock 갱신 및 비활성/저품질 복원 확인.
