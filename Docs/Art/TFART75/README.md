# ART75 — 코스믹 호러 표면 재질 1차 연구 (승인 대기)

ART74의 Hollow Runner 및 Hive Mother 두 원본 조형 후보만 별도 복사하여 재질을 변경했다. 사용자가 확인한 비정형 유기질 방향을 유지하고, 피부는 채도 낮은 청록/회색, 겹조직은 회보라 계열로 구분했다. 낡은 일상복의 차가운 직물 색상/미세 직조를 남기고 규칙적 바위 패턴 대신 끊기는 낮은 강도의 조직 굴곡을 사용했다. 전부 원본의 연산 텍스처이며 과도한 고어/발광/외부 이미지/실제 생물 시스템 없음.

- 7종 공유 표면 팔레트, 각각 256×256 원본 Color 및 Normal map, 기존 UV 사용. 각 .blend 파일에 실제 이미지 packed. Runner 6개 재질/12개 맵, Hive 3개 재질/6개 맵. 메시별 material slot 16→16 / 8→8, 기존 source triangle count 11,937 / 15,540 그대로. 별도 texture sampler/roughness/normal strength 지정, emission 0, metallic 0. Unity shader와 GPU 비용 미검증.
- 원본 ART74의 메시·스킨 가중치·UV·삼각형 연결, transform 및 22/23본 리그 바인드 정확 일치. 새 모델을 다시 열어 검증한 2종 모두 통과. Packed image 18개가 모두 256²이며 미리보기 색상 배열과 파일 재개방 픽셀 최대 차이는 0.001961 이하(8-bit 양자화). 기존 원본 SHA 불변.
- 실제 Blender 평가 메시의 위치·UV·보간 노멀·원본 텍스처를 별도 가벼운 CPU 소프트웨어 rasterizer로 투영. 깊이 테스트가 있는 같은 pose frame 1, A/B 같은 각도/스케일/광원으로 비교. ART74는 source diffuse color 기준; ART75는 UV sample과 근사 normal 조명. **Unity 또는 Blender 엔진 렌더가 아니다**. 실제 roughness BRDF/엔진 normal filtering/그림자/환경 LUT/후처리 미포함, 실제 밉맵/LOD 성능 미측정. 낮은 조명은 테스트용 값일 뿐 실제 밤 scene 아님.

| 관측 18px 실제 크기 | 기존→신규 대비 픽셀 수 | 배경과 max-channel 차이 평균 |
| --- | ---: | ---: |
| Runner day | 92→82 | 32.78→21.54 |
| Runner low-light | 108→99 | 47.27→38.25 |
| Hive day | 134→144 | 21.59→30.16 |
| Hive low-light | 150→154 | 37.11→48.12 |

배경 대비 차이 ≥8인 픽셀; 12px 결과도 far_readability.json에 기록했다. Hive는 두 배경에서 가독성 개선 증거가 있으나 Runner의 어두운 직물/신발은 원래보다 대비가 약해졌다. 첫 지나치게 어두운 팔레트를 조정해 개선했으나 완전히 원래 대비를 회복하지 않았다. Runner 재질 최종 채택은 보류, 밝은 바닥/실제 환경, 낮밤 및 조명 다양화 렌더 확인 필요. Hive의 색 대비는 나아졌어도 기존 상부 조직의 손잡이 같은 형태를 이번 재질 작업으로 해결한 것은 아니다. 최종 외형/재질 승인 전 연구 후보로 보존한다.

실제 이미지: RTS_Day_Material_AB.png, RTS_LowLight_Material_AB.png, Side_Day_Material_AB.png(1440×1040); Far_Material_AB.png(1200×510)는 12/18px 1× 실제 크기 crop과 18px 3× 확대검사. Source material build/verification/preview script 및 실제 수정 Blender 파일 ArtPipeline/TF-ART-75. 원본 texture 배열/투영 JSON은 재생성되는 임시 파일로 제외. Reopen checks/mesh checks/far JSON 보존.

숨김 Blender 5.3.1, BelowNormal 1 worker와 CPU preview만 실행. 동일 PC의 core 작업 경합을 피하기 위해 Unity/GPU capture와 Unity 회귀는 실시하지 않았다. 후속 독점 Unity 시간에서 시각 재질·실제 LOD 검증할 것. 기존 ART48/49 atlas, ART74 원본 조형, ART72 진단 자료, 카탈로그, gameplay/production 변경 없음. 라이선스 ART66 review pending 그대로.
