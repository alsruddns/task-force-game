# ART76 — Runner 원거리 색상 대비 1회 보정 / 실제 Unity 검수

ART75의 원거리 대비 약화에 대해 Runner의 옷/바지/신발 색상만 한 차례 보정했다. 채도 낮은 청회색, 차가운 피부, 비발광 원본 유기질 조직과 기존 패턴을 유지한다. Hive ART75 재질은 수정하지 않고 Unity에서 함께 검수했다. 사용자 승인 대기인 독립 시각 후보; 실제 gameplay ID/AI/기능/지도/본편 연결 없음.

- ART75 모델의 메시 topology, 로컬 정점, UV, skin weight, 22/23본 bind structure 정확 일치. 원본 SHA 무변경. Runner Surface76은 별도 Blender 파일, 12개 packed map 재개방 검사 통과(양자화 최대 오차 0.001961, normal map 정확 일치).
- Unity 전용 독립 FBX 및 24개 PNG(18 ART75 원본 color/normal, Runner76 color 6개). 실제 packed map 값을 linear→sRGB로 변환해 color texture로 저장, normal은 linear 그대로. 기존 URP Lit 사용, 실제 TextureImporter normal/sRGB/mips 및 256² 검사, emission·metallic 0. 18개 material asset은 격리된 비교 후보의 모든 A/B 케이스 포함. Normal/shader는 변경하지 않고 color만 보정. 원본 source/atlas/카탈로그 미변경.
- 실제 hidden Windows Unity 6000.3.31f1 Radeon RX570, D3D11, BelowNormal, 2 worker. 별도 transient scene, camera/light, same imported source animation frame 0. Skinned mesh BakeMesh의 정점 고정 후 material only switch, 지오메트리 동일 확인. 16장 FHD (1920×1080) 실제 출력: 각 모델 A/B rear-quarter near, 높은 RTS 220px 높이, 낮/낮은 조명 18px. 엔진 렌더 캡처 성공. 처음 C# editor assembly의 URP type reference 컴파일 오류가 있어 일반 RenderPipelineAsset으로 수정 후 통과했다. 실제 생산 씬이나 사용자 화면 없음.
- [Near_Actual_AB.jpg](Near_Actual_AB.jpg), [RTS_Far_Actual_AB.jpg](RTS_Far_Actual_AB.jpg): 실제 Unity 결과 crop 및 편집 비교. 우측 18px는 실제 1× crop과 2× 확대본. Hive Flat74 비교는 기존 ART74의 기본 diffuse 색을 사용한 새 Unity URP 단색 기준(roughness는 ART75 비교와 동일)이지 기존 CPU 투영 이미지의 그대로의 재현이 아니다.

| 대상 | 실제 Unity triangles | rig | 원본 분리 skin renderers / material slots / 고유 재질 |
| --- | ---: | ---: | --- |
| Runner | 11,937 | 22 | 9 / 13 / 6 |
| Hive | 15,540 | 23 | 8 / 8 / 3 |

모두 ART75 원본 소스 geometry와 triangles 일치. Unity import시 UV seam 등으로 vertex count Runner 9,365/Hive 11,308. 위는 독립 모델 import 비용이며 병합 및 실제 LOD는 아직 없다. 이전 ART74/75의 Blender source pose 검증과 별개로 Unity에 같은 source clip이 import된 것을 확인했다. 이것은 연속 foot contact/전체 애니메이션 검증이 아니다.

| 실제 FHD에서 18px | 배경 대비 픽셀 수 (차이≥8) | max-channel 대비 평균 |
|---|---:|---:|
| Runner 낮 ART75→76 | 86→84 | 38.45→47.99 (+24.8%) |
| Runner 낮은 조명 ART75→76 | 81→87 | 29.12→35.86 (+23.1%) |
| Hive 낮 Flat74→75 | 160→154 | 50.42→42.92 |
| Hive 낮은 조명 Flat74→75 | 158→149 | 23.18→38.53 |

모두 actual 18px 높이로 픽셀 체크. Runner의 낮 2픽셀 감소가 있으나 크기/폭 18×10 동일하고 대비가 두 조건 모두 상승하여 이번 단일 대비 보정 후보 목표 통과. ART75 CPU 투영 대비 수치와 실제 URP는 광원·투영·텍스처 샘플링이 달라 직접 합산/비교 불가. 특히 Hive는 CPU에서 day 대비 증가가 관측됐으나 실제 Unity 단색 비교에서는 감소; low-light에서만 개선. 양쪽에서 상부 곡선 모양이 물리 손잡이처럼 보일 수 있어 재질/형상 최종 승인 보류. Runner 옷의 기존 패치형 경계 및 후면 유기질 부착부도 실제 근접에서 드러난다. 추가 대규모 작업 없이 실제 한 번의 검수에서 얻은 문제를 그대로 기록한다. 다른 카메라 전면/실제 도시 환경/라이팅 및 전체 regression은 미실시.

재현: ArtPipeline/TF-ART-76/export_study.py, verify_packed.py, compare.py 및 Unity batch TaskForce.Art.CompareBodies.Capture17.CaptureSurface76. 실제 파일/결과 export_checks.json, packed_reopen.json, unity_checks.json, pixel_checks.json. QualitySettings 기존 미커밋 SHA256 90A6246B84DF30886FB817936DB3934EDD391241D003785606137C0E27014856 전후 동일. 기존 ART72 진단 보존. GPU 실측 타이밍/실게임 FPS/프로덕션 처리량 주장은 없음.
