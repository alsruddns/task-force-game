# ART68 — 독자적인 민간 저층 도심 상가·아파트 외관

별도 `TFART68_Preview.unity`에 세 가지 민간 저층 외관 모듈을 실제 제작했다. 기존 7구역의 도심 시각 후보만을 위한 독립 스터디. 병원·항만·창고 외관과 명확한 차이를 위해 낮은 건물군의 지붕과 창문 리듬, 발코니/차양을 중심으로 설계했다. 실제 지도 배치·건물 치수·도로·경로·충돌·이동·기능 및 gameplay와 무관하다. 외관이며 내부, 실제 개폐장치, 출입 로직 없음. 기존 ART61, ART63 및 원본 에셋 그대로 유지했다.

- **Stepped_Shops:** 서로 다른 높이의 2층 평지붕, 벽돌/중성 외장, 폭 넓은 불투명 상가 창과 기울어진 청록차양, 작은 옥상 설비 실루엣.
- **Terrace_Apartments:** 3층, 중앙 수직 색띠와 엇갈린 발코니, 창틀/창턱의 반복 리듬, 높은 난간 평지붕·옥상 돌출부 및 설비.
- **Gabled_Corner_Row:** 크기가 다른 두 민간 저층 동, 어두운 박공지붕, 다락 창 및 작은 옥상 돌출부. 넓은 창고 지붕과 달리 두 개의 좁은 박공 실루엣.

초안에서 고르게 밝은 지붕과 두꺼운 수평 차양을 짙은 기존 지붕 재질과 가벼운 경사 차양으로 다듬었다. 원본 소스 12개 공유 재질을 재사용하며 새 재질·텍스처 파일은 0개. 저디테일은 지붕 형태, 창의 위치, 발코니 슬래브와 앞판, 옥상 큰 덩어리를 유지하면서 창틀/창턱, 난간 가는 부재와 설비의 미세부를 생략한다. 별도 preview는 Reduced 기본. 비교는 같은 standard URP pipeline/조명(밤 장식 point light 5개)으로 geometry만 비교하므로 전체 저사양 프레임 비용 검증이 아니다. 실제 맵의 거리별 자동 LOD 결정은 미정.

## 원본 geometry 비용

| 모듈 | Standard tris | Reduced tris | 재질 슬롯 St./Red. |
|---|---:|---:|---:|
| Lot | 96 | 96 | 4/4 |
| Stepped_Shops | 602 | 322 | 8/8 |
| Terrace_Apartments | 1,502 | 550 | 8/8 |
| Gabled_Corner_Row | 544 | 264 | 8/8 |
| **합계** | **2,744** | **1,232** | **28/28** |

Reduced 삼각형 55.10% 감소, 4 batched MeshRenderer 및 고유 공유 재질 12개 동일. 추가 단일재질/텍스처 0. 기존 승인 환경 재질 출처는 ART06/23/30/52/53/59/63 및 기존 license ledger 참조. `asset_bindings.json`에 실제 Unity AssetDatabase mesh/material 경로, GUID, local ID, 각 모듈 standard/reduced 바인딩을 기록했다. 이 비용은 고립된 메시/재질 수이고 실제 게임 FPS나 대규모 도시 스트리밍 결과가 아니다.

## 실제 이미지

Unity 6000.3.31f1 / URP, Radeon RX570 D3D11 offscreen 1920×1080 원본 8장: RTS와 가까운 고시점, 낮/밤, 표준/저디테일. `RTS_Comparison.jpg`, `Close_Comparison.jpg`는 이 원본만 비교 편집했다. 낮엔 벽돌, 어두운 박공과 계단형 평지붕 차이가 선명하다. 밤엔 출입구의 따뜻한 장식 조명으로 전면 판독성을 유지한다. Reduced에서 창틀/난간 세부는 줄지만 핵심 silhouette 보존. 최종 세계에 배치된 건물/품질 승인 아님. 별도 유료 도구, 외부 에셋, 패키지·엔진 변경 없음.

재현: `TaskForce.Art.SurfacePolish.TfArt68Build.Build`, `TaskForce.Art.SurfacePolish.TfArt68Capture.Capture` 숨김 Unity 배치 및 `ArtPipeline/TF-ART-68/compare.py`. `geometry_metrics.json`, `capture_metrics.json`, `asset_bindings.json` 실제 측정/증빙.

실제 숨김 D3D11 전체 art PlayMode 회귀: 67 PASS / 0 FAIL / 1 SKIP, 68.493초 (`TestResults/TFART68.xml`). 신규 시험은 원본 재질 재사용, 4 renderer/28 slot/12 material, 2,744→1,232 tris와 외형 bounds 유지, geometry detail/낮밤 전환 및 Reduced 기본, collider/rigidbody 없음 확인.
