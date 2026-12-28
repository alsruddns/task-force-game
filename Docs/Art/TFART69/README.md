# ART69 — 1:10 기존 7구역 민간 외관 모델 비교 (NOT GAMEPLAY)

기존 ART38의 독립 300×300 시각 스터디를 복제한 `TFART69_Preview.unity`. 실제 3,000×3,000m Map01 데이터·게임 씬은 열거나 수정하지 않았다. **일러스트 모형이며 실제 배치 승인 전**. 기존 ART38 7개 구역 anchor transform, 강/다리/외곽 순환도로가 들어 있는 동일 geography mesh·transform·material, 고정 수목 집합과 원래 지역 mesh/좌표를 모두 보존했다. 이 작업은 새로운 지도/경로를 설계하지 않는다. 산림과 그 밖의 세 구역은 원본 그대로, 병원/기존 annex 근접 외관도 원본 그대로. ART46 전체 산림 대안은 지역 내부 수목/산책로 구성이 다르므로 새 지도 모형에 덮어쓰지 않았다.

- 도심: 기존 3개 단순 민간 건물 proxy의 실제 범위를 원본 ART68 상가/아파트/박공 외관의 standard/reduced 형상으로 교체한 시각적 버전. 수평 중심과 원래 proxy 범위를 사용한다. 포장 재질은 ART59의 기존 공유 재질 재사용. 병원은 기존 원본 외관 그대로.
- 산업: 두 기존 민간 건물 proxy 위치에 ART63 창고 외관을 원래 범위 안에 축소 재사용. 장식 채광창과 수평 실루엣을 유지하기 위해 가로세로 비율을 보존하여 원래 proxy 바깥으로 확장하지 않았다. 나머지 4개 proxy 및 기존 거리/배경 그대로.
- 항만: 기존 ART31 근접 외관 이미지를 유지. overview에서 단순 48-triangle proxy 대신 원래 art surface의 큰 부분과 기존 재질 범위로 간결하게 만든 cargo/목재 pier 모양(600 tris) 사용. 작은 프레임/창 장식만 생략; 상세 region view는 원본과 픽셀 동일. 새 기능, 실제 시설 또는 장비 구조 설계가 아니다.

첫 초안은 산업 sample 비율이 너무 높고 일부 로컬 표면 재질 경계가 부자연스러워 거부했다. 최종은 동일 가로세로 비율, 기존 ART38 asphalt 그대로, ART59 포장은 도심에만 재사용. 항만의 과도한 overview 근접 메시 2,580 tris 대신 600-triangle reduced 표현을 사용했다. 첫 초안 비교 자료는 로컬 TestResults에 보존.

## 실제 비용

| 동일 시점 선택 | Original tris | Revised tris | Original/Revised slot | Original/Revised shared materials |
|---|---:|---:|---:|---:|
| Overview reduced | 15,558 | 18,598 | 119/140 | 27/46 |
| 도심 선택 | 27,550 | 31,892 | 134/154 | 35/53 |
| 산업 선택 | 16,258 | 23,958 | 121/142 | 27/46 |
| 항만 선택 | 18,286 | 20,774 | 128/143 | 31/46 |

전체 17 renderer 동일. 새 공유 재질/텍스처 파일 0개이나, 기존 재질 종류가 늘어 overview 고유 재질 +19 및 slot +21, tris +19.5%. 실사용 성능/FPS 미검증이며 7개 구역 대표 모형의 추가 비용만 측정했다. 초기 overview 20,578→18,598 tris로 재검토했다. 도시 대표 sample standard 2,648/reduced 1,136; 산업 2개 sample standard 6,344/reduced 1,472; 항만 기존 standard 2,580/reduced 600. 기존 지역 원본 참조와 비교 전환 유지; overview와 나머지 구역은 reduced 표현 사용.

## 실제 시각 증빙

Unity 6000.3.31f1, Radeon RX570, D3D11 숨김 offscreen FHD 8장. Overview 및 도심/산업/항만 각각 동일 카메라 Original/Revised. `Overview_Summary.jpg`는 실제 overview와 3개 지역 확대 이미지를 모은 FHD 설명 모형; 표식은 설명 그래픽이고 지도 정보 수정이 아니다. `Overview_Comparison.jpg`, `City_Comparison.jpg`, `Industry_Comparison.jpg`, `Harbor_Comparison.jpg`와 원본 PNG를 별도 보존. 전체 overview에서 변화는 지붕 색/형태 중심으로 작지만 실제 고시점 확대에서는 주거·상가, 산업창고 및 항만의 민간 외관 차이를 식별할 수 있다. 항만 확대컷은 원본과 동일하고 overview low만 수정됨. 새 구성은 실제 지도 배치 승인 또는 전체 아트 완성도와 무관하다.

`geometry_metrics.json`은 원본 geography 참조/transform, 7개 anchor, 나머지 지역의 원본 재질/mesh, 비용 검사 증빙. `asset_bindings.json`은 실제 Unity AssetDatabase 후보 3개 patch mesh/material 경로/GUID/local ID. 기존 출처와 승인 pending 유지. `TfArt69Build.Build`, `TfArt69Capture.Capture` 및 `ArtPipeline/TF-ART-69/compare.py`로 독립 작업트리에서 재현 가능.

실제 숨김 D3D11 전체 art PlayMode 회귀: 68 PASS / 0 FAIL / 1 SKIP, 67.978초 (`TestResults/TFART69.xml`). 신규 시험은 ART38 원본 씬에서 직접 비교한 7개 anchor transform, geography 및 grove mesh/transform, 모든 원본 part mesh/material/transform, 선택적 patch 및 17 renderer/overview tris/지역 전환 검증.
