# ART71 — 기존 일반 장식 의상·가방·모자 fitting 감사

**검사만 수행; 수정된 외관 후보 아님.** ART41 원본 독립 scene에서 Ethan26/Claire26/Raven35, 동일 53-bone 공식 rig 및 기존 자체 의상 후보를 선택했다. 기본 원본 외형, 얇은 일반 겉옷+기존 장식 모자/가방, 두꺼운 일반 겉옷+같은 장식 모자/가방을 각각 ordinary idle, walk sample, stationary turn, seated sample에 적용했다. 실제 inventory/runtime/ID mapping/weapon/방호구 기능과 무관하고, 원본 ART41 및 이후 승인 외형에 변경 없음. 최신 ART60 외형과의 실제 통합 검사는 아니다.

## 실제 36 sample / 24 FHD 캡처

Unity 6000.3.31f1 RX570 D3D11, 숨김 batch. 3인×4자세×3외관, 동일 root/pose를 유지하고 각 선택 후 공개 원본 53-bone local position/rotation 비교. 높은 RTS 및 가까운 고시점 실제 프레임 24장(1920×1080). `Idle_Comparison.jpg`, `Walk_Comparison.jpg`, `Turn_Comparison.jpg`, `Seated_Comparison.jpg`는 동일 카메라 crop만 사용했다.

- 36/36 선택 성공, 53 bones 전부, root 위치/각도 오차 0, 원본 pose local position/rotation 차이 0. 모든 표본의 최저 visible mesh Y는 -2.75mm 이상으로 중립 바닥(-12mm)보다 높음. 이것은 해당 표본 바닥 기준 결과이며 모든 의상 면 간 교차/모션의 충돌 검사가 아니다.
- 명확한 시각 검토 항목: Claire/Raven의 일반 가방 끈 상단 뒤쪽이 얇은 돌출 끝처럼 보이는 상태가 idle/walk/seated에서 발생한다. 높은 RTS에서는 아주 작고 가까운 시점에 보인다. 확인 가능한 앞/사선 렌더만으로 의도된 끈 끝인지, 실제 겹침의 어느 mesh/정점이 원인인지 단정하기 어렵다. 별도 후면/단독 가방의 특정 표면 검증 없이 자산 좌표를 임의 수정하는 것은 더 나쁜 외관을 만들 수 있어 **fitting 개선은 미완료/보류**. 겉옷 또는 가방 새 후보를 중복 생성하지 않았다. 원본 변형과 사용 승인 상태 유지.

| 대표 | 기본 St./Red. tris | Light+장식 St./Red. tris | Padded+장식 St./Red. tris | 기본→Light/Padded visible skins |
|---|---:|---:|---:|---:|
| Ethan | 20,426 / 9,733 | 19,718 / 9,081 | 19,766 / 9,129 | 3→5/5 |
| Claire | 21,665 / 10,950 | 20,883 / 10,272 | 20,931 / 10,320 | 3→5/5 |
| Raven | 20,151 / 9,673 | 20,786 / 10,218 | 20,834 / 10,266 | 2→5/5 |

기본/Light/Padded visible 고유 재질 수 Ethan 24/27/27, Claire 27/30/30, Raven 26/30/30. 새 재질/메시/텍스처 또는 game integration 없음. 현재 값은 모자와 가방 포함 조합이며 기존 ART41 단일 의상 비용과 직접 동일하지 않을 수 있다. 실제 FPS/충돌 체커 아님. 기존 upstream 출처 그대로, 별도 권리 변경 없음. 실제 측정 `audit_metrics.json`; 재현 `TaskForce.Art.CompareBodies.Capture17.CaptureWardrobeAudit71`, `ArtPipeline/TF-ART-71/compare.py`. 원본 자산의 새 수정/상업 및 본편 승인 없음.

실제 숨김 Unity 전체 art PlayMode 회귀: 69 PASS / 0 FAIL / 1 SKIP (68.053초, TestResults/TFART71.xml). 기존 ART41 원본 회귀 포함. 감사 중 Unity의 두 Raven material legacy color 직렬화 차이는 기존 HEAD 값으로 정확히 복구했으며, 기존 QualitySettings 미커밋은 보존했다. 카탈로그의 기존 승인 상태 및 source/variant는 변경하지 않았다.
