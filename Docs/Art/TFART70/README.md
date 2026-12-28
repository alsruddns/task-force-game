# ART70 — 세 사람의 자연스러운 일반 idle 변주 (독립 시각 스터디)

ART41은 외형 교체 때 기존 일반 idle과 동일 53-bone rig를 보존했고, ART32의 `VisualGaitTransitionPreview.Initialize()`는 각 idle clock을 phase 0에서 시작한다. ART50/60의 초기 동시 갱신에서도 같은 idle sample time으로 진행한다. 기존 idle은 이미 살아 있는 작은 4초 자세 변화(고개 excursion 약 1.375°)가 있으나, Ethan과 Noah가 실제 동일 source clip을 사용해 **동일한 위상에서 540개 실제 60Hz pose sample 동안 최대 joint 차이 0.0000024°**로 거의 완전히 일치한다. 따라서 기존 움직임을 제거하지 않고 선택적 독자 변주만 추가했다. 실제 본편 전체 idle 동기화에 대한 주장은 아니다.

- **Ethan / Relaxed:** 느린 호흡과 가벼운 체중 중심 변화, 조용한 고개 움직임.
- **Claire / GentleSettle:** 다른 호흡·위상, 작은 반대 자세 변화와 어깨·고개 정돈.
- **Noah / CasualGlance:** 서로 다른 타이밍의 일상적인 고개 움직임과 몸의 미세 정착.

기존 일반 idle clip의 독립 phase/sampling rate, 아주 낮은 진폭의 자체 작성 연속적인 척추·목·어깨·골반 자세만 적용한다. 원본 모델/승인 체형·메시/리그·색/clip 파일 수정 0, 원본 angular pose sampling 그대로 복구 가능. 순간적인 외부 이동이나 root 회전 없음. 하체는 기존 sample의 발과 ball marker 위치에 맞춰 두 다리의 자세를 재계산하여 원본 접지를 유지한다. 일반적인 정적인 인물 시각 표현일 뿐, 실제 인체역학·군사 자세/weapon/AI/gameplay/controller 아님. 본편에는 연결하지 않았다.

## 실제 동일 sample 비교

| 대표 | 기존 고개 excursion | 변주 고개 excursion | 변주 최대 60Hz joint step | 기존/변주 최대 ball drift |
|---|---:|---:|---:|---:|
| Ethan | 1.375° | 5.929° | 0.1058° | 1.780 / 1.758 mm |
| Claire | 1.375° | 2.832° | 0.0941° | 1.474 / 1.555 mm |
| Noah | 1.375° | 6.706° | 0.1315° | 1.780 / 1.602 mm |

기존 Ethan/Noah 540 sample 중 0 frame이 0.5° 초과 차이, 변주 540/540 frame(평균 max joint 차이 4.327°, 최대 5.995°). 기존 peak joint step 약 0.0684°/60Hz, 새 최대 0.1315°/60Hz로 증가했으나 연속적 작은 변화다. 정적 원본보다 더 적은 각도로 움직인다는 주장 아님. 변주 후 원본 sample 발 marker 잔차 최대 0.000000695m, 외부 root 위치/각도 오차 0, 원본 근접 발바닥 mesh 최소 Y 약 -3.169mm 유지(중립 display floor -12mm 위). 실제 terrain/옷면 충돌/모든 발 전체 contact 검증은 아님.

기존 53-bone rig 각각 동일, Ethan 20,538/9,844 standard/reduced tris (3 visible skins/25 materials), Claire 21,665/10,950 (3/27), Noah 18,202/8,189 (2/21). A/B 동일 renderer/mesh/material 비용, 새 clip asset/rig/material/texture 0. **별도 preview default OFF, production 적용 보류**.

## 실제 영상

`Idle_Variation_AB.mp4`: 실제 Unity RX570 D3D11 360개 640×720 panel frame (2종 ×180)을 동일 외부 위치/같은 시간·카메라·조명으로 좌우 조합한 1280×720, 20fps, 180 frame, **9초 무음**. 첫 4.5초 높은 RTS, 다음 4.5초 가까운 비교. Neutral floor, 동일 모델 및 카메라에서 움직임 자체 비교. 높은 시점의 효과는 의도적으로 작으며 가까운 시점에서 독립 고개·어깨·체중 변화가 더 잘 보인다. 실제 decode pass. 비교 JPG 3장 별도 보존. capture wall mean 24.66ms/p95 30.80ms(포즈/mesh bake/readback/PNG write 포함, 실제 게임 FPS 아님).

재현: `TaskForce.Art.CompareBodies.Capture17.CaptureIdle70`, `ArtPipeline/TF-ART-70/compose.py`. 기존 원본 및 ART41/32/62 유지, 신규 upstream 모션/모델/라이선스·유료 도구/engine/package 없음. 원본 GNM-era idle/MPFB2 체형 provenance 유지.

실제 숨김 Unity 전체 art PlayMode 회귀: 69 PASS / 0 FAIL / 1 SKIP (68.355초, `TestResults/TFART70.xml`). 신규 시험에서 source 동일 위상, 독립 변주, 외부 root/기존 mesh 및 발 marker, 53 bones, peak joint continuity를 검증했다. 별도 GPU offscreen actual capture와 실제 동영상 decode 확인 완료.
