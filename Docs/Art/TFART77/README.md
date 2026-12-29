# ART77 — 지원 스킬 VFX 3종 (시각 후보)

사용자 우선순위 정정에 따라 공격 모션 대신 지원 스킬의 원본 시각 효과를 별도 아트 후보로 제작했다. 실제 게임 판정·범위·시간·회복량·피해·타겟팅은 구현하지 않았다. 기존 ART45의 일반 피드백과 구별되는 스킬 연출용 시각 언어이며, 기존 Unity 에셋은 수정하지 않았다.

| 시각 후보 | 색·모티프 | 시각 연출 |
|---|---|---|
| Recovery | 민트톤, 십자 | 얇은 이중 링과 상승하는 작은 십자 |
| Energy | 청보라, 마름모 | 분할 링·원형 보조선과 부유하는 빛 조각 |
| Communication | 청록, 동심 곡선 | 분할 전개 링과 중앙 기호 |

세 가지 모두 중립 마네킹을 이용한 원본 VFX 검토 장면이다. 게임 내 캐릭터, 무기, 실제 의료 처리, 실제 통신 시스템, 공격 로직과 무관하다. 프레임 1/8/18/30/36, 30FPS의 시각 키프레임만 존재한다. 0.23/0.57/0.97초 시점에서 모임/최대/정리 단계의 실제 렌더 이미지를 검토했다. 소스에서 Recovery를 기본 표시하며 다른 두 컬렉션을 독립적으로 전환할 수 있다.

## 검증
- Blender 5.3.1 Cycles CPU, 2 threads, 12 samples, 420x420. Windows 숨김 배치/BelowNormal, Unity 또는 GPU 실행 없음. 12개 렌더 정상 완료.
- [ART77_SupportSkill_Overview.png](ART77_SupportSkill_Overview.png) — 3종 RTS/근접 비교.
- [ART77_SupportSkill_Sequence.png](ART77_SupportSkill_Sequence.png) — 3개 시점의 연출 프레임 + 축소 샘플.
- 효과 자체의 mesh/triangle 수: Recovery 12/198, Energy 18/248, Communication 24/304. 마네킹과 검토 스테이지 제외, 실제 엔진 성능 지표 아님.
- [checks.json](checks.json), [reopen_checks.json](reopen_checks.json): 54개 효과 오브젝트 애니메이션, Blender 저장 후 재개방, 독립 컬렉션 및 시간 변화, 외부 이미지 의존성 없음 확인.
- 기획 수치와 실제 Unity 연결, gameplay, UI, 사운드, GPU·FPS, 실제 맵 조도·줌 비교, 효과 중첩·객체 풀링은 미검증. 이번 렌더는 게임 화면이 아님.

## 재현
'ArtPipeline/TF-ART-77/SupportSkillEffects77.blend'의 효과 컬렉션 01/02/03과 stage를 사용한다. 동일 폴더의 build_support_vfx.py 및 contact_sheets.py(기존 Pillow 환경)를 통해 소스와 실제 렌더, 비교표를 재생성하고 verify_reopen.py로 독립 컬렉션 및 예시 애니메이션을 확인한다. 변경된 사용자 우선순위에 따라 초기 몬스터 제스처 검토 후보는 커밋 및 통합하지 않았다.
