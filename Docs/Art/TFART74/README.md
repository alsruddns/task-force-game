# ART74 — 코스믹 호러 실루엣 1차 원본 형상 연구 (승인 대기)

기준: 기획실 MONSTER_ART_DESIGN v0.11의 2026-12-29 전 등급 코스믹 호러·감염체·변이 괴물 통일 방향. 기존 Hollow Runner / Hive Mother 두 시각 후보만 연구했다. 다른 개체, 지하 어비스 웜, 개체별 gameplay ID·수치·기능은 이번 범위가 아니다. 원본 조형 연구이며 출시 승인이나 본편 적용이 아니다.

- Runner: 인간 원형, 낡은 일상복, 사지와 보행 원형 보존. 어깨의 덩어리형 장식 대신 작고 비대칭적인 유기질 겹주름, 머리·목·상부 실루엣 비틀림. 거대한 새 기관을 덧붙이지 않음. 과도한 고어/발광 없음.
- Hive: 기존 바위처럼 보이는 등 덩어리 13개 제거, 몸통의 유기질 색상과 연결된 불균형 만곡 조직 3개로 대체. 비정형 외곽, 빈 공간과 다양한 큰 면을 시도. 뾰족한 촉수/바위형 상체/발광/고어 없음. 기존 독립 다족 형상과 발은 유지.
- 판단: 기존 Hive의 바위 느낌은 줄었으나 겹주름이 아직 손잡이 같은 규칙적 곡선으로 보일 수 있으며 소스 단색 그림에서는 조직 세부와 그림자가 제한적이다. Runner는 인간 실루엣이 읽히지만 먼 거리에서는 변화가 미세하다. 두 모델 모두 승인 전 조형 후보로 남긴다. 특히 Hive 상부 연결/빈 공간·생물적 비정형성은 다음 실제 재질·광원 검토 필요.

## 실제 모델, 별도 가벼운 CPU 프리뷰

새 Blender 모델은 기존 ART16/27 소스 파일을 열고 별도 저장한 실제 수정 가능한 스킨 메시다. 숨김 Blender 5.3.1, BelowNormal, 1 worker. Blender 렌더러나 Unity/GPU는 실행하지 않았다. CPU painter 방식으로 평가된 실제 모델 삼각면을 같은 직교 고시점/옆면, 같은 원본 source frame 1, 동일 A/B 카메라 스케일/조명 방향에서 투영했다. 재질의 기본 색만 쓰는 단순 면 음영으로, Unity 실제 텍스처/광원/그림자/깊이 버퍼의 결과는 아니다.

- RTS_Mesh_AB.png: 1440×900, 기존/신규 고시점 실제 메시 CPU 투영.
- Side_Mesh_AB.png: 1440×900, 동일 모델 옆면 투영.
- Far_True_Pixel_AB.png: 1050×480, 1× 실제 크기 12/18px 목표 crop과 4× 확대본을 분리. 비발광, 공통 배경. 원본/연구 동일 거리 스케일. 배경 대비 채널 차이 8 이상인 픽셀의 높이는 Runner 12/18→12/18, Hive 11/17→12/18px. 이는 단일 시각 이미지이며, 게임 카메라 실제 크기/기존 atlas 교체/판정 또는 FPS 검증 아님.

기존 실제 Unity 이미지(변경 없음): [Runner ART16](../TFART16/Hollow_Runner_Detail_Quarter.png), [Hive ART27](../TFART27/Hive_Mother_Detail_Quarter.png), [Hive ART29](../TFART29/Hive_RTS_AB.png). Unity/ART29 실제 contact walk 및 LOD 비교는 후속 독립 시간에 검증 필요. ART48/49 atlas와 기존 카탈로그는 변경하지 않았다.

| 원본 모델 | 기존/연구 triangles (Blender 소스) | 본 수 | 5시점 원본 대조 낮은 정점 |
|---|---:|---:|---:|
| Runner | 10,821 / 11,937 | 22 | 570 |
| Hive | 17,232 / 15,540 | 23 | 1,146 |

build_study.py에서 원본 파일 SHA-256 무변경, skeleton bind 구조 및 하부 정점 위치 무변경 검사 통과. verify_source.py의 기존 저장된 source clip 프레임 1/13/25/37/49 샘플 2종에서 본 행렬 정확 일치, 하부 실제 변형 차이 0m. 이는 원본의 발 접지 상태를 그대로 유지한 소스 검증이지, 새로운 전체 foot-contact 애니메이션 검증/Unity regression은 아니다. 소스 triangle count이며 실제 Unity 병합/LOD/renderer/material budget은 미측정. 기존 palette 재사용, 원본 라이선스 조건 유지(기존 ART66 review pending), 외부 파일/소재 다운로드 없음.

개발 소스: ArtPipeline/TF-ART-74/build_study.py, verify_source.py, preview.py 및 두 Study74.blend. projected_faces.json은 재생성되는 임시 데이터로 git 제외. 실제 결과 mesh_metrics.json, source_pose_checks.json, far_pixels.json. 새로운 permanent gameplay IDs, 생산 프로젝트 import, rig/atlas 교체는 없다.
