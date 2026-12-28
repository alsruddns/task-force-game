# ART64 — 시각 에셋 연동 후보 목록 (읽기 전용)

- 기계 판독 원본: [`VisualIntegrationCatalog.json`](VisualIntegrationCatalog.json). 38개 후보, 67개 고유 시각 ID(하위 항목 포함), 421개 에셋/서브에셋 참조를 기록한다. 9인 외형, 6종 판타지 생물, 일반 동작, 민간 환경 및 UI/VFX 후보를 포함한다.
- Unity 실제 검사 기준: 최신 ART60 인물 스터디와 ART35 Logan, 개별 환경/생물 스터디에서 현재 바인딩, 경로, GUID/local ID, 스켈레톤 및 렌더 비용을 기록했다. 연결된 프리팹이 없는 최신 변형은 실제 스터디 씬 위치를 사용하며 기본 원본 프리팹을 최신 변형으로 간주하지 않는다. 개별 비용이 확인되지 않은 항목은 null이다.
- 승인·출시: 모두 본편 미통합 후보이며 연동 승인 대기 상태이다. 출처/라이선스 문서 및 확인 상태는 JSON에 있다. 출시 전 재배포 조건과 의존성 검토가 필요하다. 기존 `ArtVisualCatalog` 및 장식 슬롯 레지스트리는 그대로 유지한다.
- 검증: Unity 6000.3.31f1 읽기 전용 검사에서 15개 리그 및 3개 환경 집합 확인(PASS). 기존 ART63 실제 회귀 결과 64 PASS / 0 FAIL / 1 SKIP 중 관련 28개 테스트가 연결된다. ART64 자체 검증은 등록 ID, 파일과 meta GUID, 바인딩, 테스트 증빙, 승인 상태를 확인한다. ART64는 새 전체 게임 회귀를 주장하지 않는다. ART65의 선택적 잎 움직임은 별도 실제 art 회귀 65 PASS / 0 FAIL / 1 SKIP 및 렌더 증빙을 추가 기록했으며, 본편은 OFF 권장이다.

ART66 출처 감사(2026-12-29 KST): 기존 37개 후보에 `license_audit`를 연결했다. MPFB2/CMU/GNM/Poly Haven 및 실제 폰트 사용·현지 증빙, 28개 source map 해시 합치, 미확인 사항 및 배포 전 조치가 포함된다. 모두 needs_review로 유지하고 독립 CMU 데이터 판매 및 권리 미확인 폰트 배포는 BLOCKED. 상세 조건은 [`Docs/ASSET_LICENSES.md`](../ASSET_LICENSES.md) 참조.

ART67: 기존 잎 움직임 ID의 선택적 shader 대안을 추가했다(후보 수는 37개 유지). 동일 렌더 품질 및 CPU 갱신 제거, 66 PASS / 0 FAIL / 1 SKIP. GPU/실제 게임 FPS 검증과 본편 연동 승인 대기, 기본 OFF 유지.

ART68: 실제 독립 민간 저층 상가·아파트 모듈 한 세트 후보 추가. Unity 검사에서 4 renderer, 표준/저디테일 2,744/1,232 triangles, 공유 재질 12개 동일 및 0개 신규 재질/텍스처 확인. 실제 FHD 낮밤·LOD 증빙과 67 PASS / 0 FAIL / 1 SKIP. 기존 ART64 검사 결과는 보존하고 별도 actual asset binding 증빙을 연결했다. 승인 대기 유지.

ART69: 기존 7구역 overview ID에 독립 민간 외관 비교 대안을 추가(38개 후보 유지). 7개 anchor 및 원본 지형/도로/다리 참조 유지, 실제 FHD 8컷, overview 15,558→18,598 tris, 17 renderer, 68 PASS / 0 FAIL / 1 SKIP. 실제 배치·승인 미확정.

ART70: 기존 일반 idle ID에 독립 시각 자세 변주를 추가(후보 수 38개 유지). Ethan/Noah 원본 동일 위상 및 후보 비동기 실제 540 sample 확인, 기존 53-bone/발 marker/root/renderer 비용 보존, 9초 A/B 및 69 PASS / 0 FAIL / 1 SKIP. 본편 기본 OFF/승인 대기.

재검증(이 그래픽 작업트리 루트):

```powershell
py -3.13 ArtPipeline/TF-ART-64/verify_catalog.py
# 기존 로컬 Unity 검사 및 ART63 회귀 XML이 있을 때:
py -3.13 ArtPipeline/TF-ART-64/verify_catalog.py --local-evidence
```

Unity 검사 진입점은 `TaskForce.Art.SlicePreview.Art64CatalogInspection.Inspect`이며 검사 출력은 `TestResults/TFART64Inspection.json`이다. 카탈로그 생성기는 그 검사 및 기존 회귀 결과를 이용한다. 자동 import/복사/본편 연동을 수행하지 않는다.
