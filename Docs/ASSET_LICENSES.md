# 에셋 라이선스 관리

- 작성일: 2026-12-21
- 상태: Unity 공식 템플릿 및 패키지 도입, 외부 에셋 도입 전
- 초기 에셋 구매 비용 목표: 0원

## 관리 원칙

1. 에셋 도입 전 제작자, 공식 출처, 버전, 라이선스 원문 및 상업용 이용 조건을 확인한다.
2. Steam Windows 빌드에 포함하여 배포할 수 있는지, 수정 가능한지, 크레디트 의무가 있는지 확인한다.
3. GitHub 저장소는 공개되어 있으므로 에셋 원본을 소스와 함께 재배포할 권한도 확인한다. 권한이 없는 원본은 저장소 밖에서 관리하고, 필요한 경우 합법적인 재획득/임포트 절차를 문서화한다.
4. 무료 Unity 패키지도 출처와 라이선스 조건을 확인하고 도입한 버전을 기록한다. 유료 에셋 및 유료 서비스는 사용자 승인 후 사용한다.
5. AI 생성 에셋은 사용 도구, 생성 날짜, 모델/서비스 이용 조건, 작업에 사용된 외부 자료와 권리 근거를 가능한 범위에서 기록한다.
6. 제3자 고유 IP, 게임의 고유 모델·UI·캐릭터·맵·텍스트는 복제하지 않는다.
7. 불명확하거나 미확인된 에셋은 도입 검토 상태로 두고 라이선스 확인을 거친다.

## 에셋 도입 이력

현재 저장소에는 외부 에셋과 생성형 AI 에셋이 도입되지 않았다. 실제 도입 시 아래 항목을 한 건씩 기록한다.

| 에셋명/버전 | 대상 경로/ID | 제작자/제공자 | 출처 URL | 라이선스/원문 | 다운로드 또는 생성일 | 상업 이용·재배포/표기 조건 | 상태 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| — | — | — | — | — | — | — | 미등록 |

Unity Personal 라이선스 활성화를 확인했다. 계정의 이용 조건은 Unity의 해당 라이선스 약관을 따른다.


## Unity 초기화에 사용한 공식 구성 요소

2026-12-21 Unity 6000.3.31f1과 Universal 3D 공식 템플릿으로 프로젝트를 생성했다. Asset Store의 외부 모델·텍스처나 AI 생성 리소스는 도입하지 않았다. 아래 버전은 실제 Package Manager 의존성 잠금과 설치 패키지의 LICENSE.md를 확인한 값이다.

| 이름 / 버전 | 제작자 | 출처 | 라이선스 | 도입일 |
| --- | --- | --- | --- | --- |
| Universal 3D 템플릿 17.0.14 | Unity Technologies ApS | Unity Editor 번들 `com.unity.template.3d-cross-platform-17.0.14.tgz` | Unity Companion License | 2026-12-21 |
| Universal Render Pipeline 17.3.0 | Unity Technologies ApS | [Unity URP](https://docs.unity.com/en-us/engine/6000.3/manual/render-pipelines/universal-render-pipeline/requirements) | Unity Companion License | 2026-12-21 |
| AI Navigation 2.0.17 | Unity Technologies ApS | [Unity AI Navigation](https://docs.unity.com/en-us/engine/6000.3/manual/packages-list/packages-all/pack-safe/com-unity-ai-navigation) | Unity Companion License | 2026-12-21 |
| Input System 1.20.2 | Unity Technologies | Unity Package Manager `com.unity.inputsystem` | Unity Companion License | 2026-12-21 |
| Test Framework 1.6.0 | Unity Technologies ApS | [Unity Test Framework](https://docs.unity.com/en-us/engine/6000.3/manual/packages-list/packages-all/pack-core/com-unity-test-framework) | Unity Companion License | 2026-12-21 |
| Timeline 1.8.13 | Unity Technologies | Unity Package Manager `com.unity.timeline` | Unity Companion License | 2026-12-21 |
| uGUI 2.0.0 | Unity Technologies ApS | Unity Package Manager `com.unity.ugui` | Unity Companion License | 2026-12-21 |
| Visual Studio Editor 2.0.26 | Unity Technologies / Microsoft Corporation | Unity Package Manager `com.unity.ide.visualstudio` | MIT License | 2026-12-21 |

공식 템플릿에서 생성한 기본 씬, 렌더러 설정 및 입력 액션은 Unity 의존 프로젝트의 일부로 관리한다. Unity Companion License의 사용 범위, 저작권 및 고지 조건은 원문을 따른다. 패키지 원본 캐시는 공개 저장소에 포함하지 않고 잠금 파일로 재설치한다. 차후 출시 전 런타임에 포함되는 종속 패키지의 저작권 및 Third Party Notices도 점검한다. [Unity Companion License v1.4](https://unity.com/legal/licenses/unity-companion-license)

### Unity 템플릿 원본 라이선스 고지

com.unity.template.urp-blank copyright © 2021 Unity Technologies ApS

Licensed under the Unity Companion License for Unity-dependent projects--see [Unity Companion License](http://www.unity3d.com/legal/licenses/Unity_Companion_License).

Unless expressly provided otherwise, the Software under this license is made available strictly on an “AS IS” BASIS WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED. Please review the license for details on these and other terms and conditions.

## Phase 1 임시 시각 자산

2026-12-21 Phase1Rts 씬의 지형·장애물·군인 모델 및 선택 표시는 Unity 기본 프리미티브, LineRenderer와 직접 생성한 Material 설정으로 제작했다. URP의 기본 Lit/Unlit 셰이더 및 Unity 내장 글꼴을 사용했다. 추가 외부 에셋, Asset Store 구매 또는 생성형 AI 에셋의 사용은 없다.

## TF-ART-01 · Google GNM Body pilot (2026-12-28)

- Base: Google LLC GNM Body v4 preview (synthetic parametric body data), official source https://github.com/google/GNM at `69a73d4e70c0daacdb2af9e71cc8e52260868781`; model registry https://huggingface.co/google/gnm-v4. Code/model license: Apache License 2.0. The full upstream LICENSE is preserved at `Docs/Art/TFART01/GNM-LICENSE.txt`; the checked out upstream root included no separate NOTICE file.
- Changes: generated default synthetic bind-pose, converted axes, selected exterior skin/eye faces, conformed and expanded garment regions, reduced topology, consolidated skin weights to 22 bones, added original fictional equipment, materials and original procedural idle/walk animation. Both characters are visibly clothed. Rights & attribution are not an endorsement by Google. Distribution includes derivative meshes, not the raw model weights, GNM program or Python environment.
- Asset paths: `ArtPipeline/TF-ART-01/*.blend` and `Game/Assets/TaskForce/Art/TFART01/*.fbx`. Tools: Blender 5.3.1 for asset creation, Python 3.12/GNM for offline extraction, Unity 6000.3.31f1 for preview. No Mixamo, Tripo or marketplace assets, external uploads or paid services were used.
- Keep the GNM license and this attribution with any redistributed pilot assets, including a future release that incorporates them.

## TF-ART-02 continuation (2026-12-28)
Derivatives use only the TF-ART-01 GNM v4 generated meshes, our original modular costume/armor geometry, abstract fictional non-functional held props and original skeletal animation. No new upstream assets or external services. GNM license and attribution from TF-ART-01 remain attached. The actual generated Blender source/FBXs reside in ArtPipeline/TF-ART-02 and Game/Assets/TaskForce/Art/TFART02. Artwork-only equipment mappings and animation triggers; no gameplay data or rules.

## TF-ART-03 continuation (2026-12-28)
The GNM-derived TF-ART-02 models were given original UV projection, deterministic procedural 256px tile albedo/normal textures, original iris/pupil and clothing panel geometry. All maps and geometry are local and original; no external images, paid services, raw GNM weights or new third-party assets. Retain TF-ART-01 attribution and upstream Apache 2.0 LICENSE. Files: ArtPipeline/TF-ART-03 and Game/Assets/TaskForce/Art/TFART03. The separate inventory appearance adapter uses existing item IDs and presentation-only visual mappings, without gameplay behavior changes.

## TF-ART-04 continuation (2026-12-28)
Original nonfunctional cosmetic face styles (opaque shades, goggles and fictional lower-face covering/visor) created locally on the existing TF-ART-03 GNM-derived mesh and head bone. Existing body and textures reused, no new third-party content or externally generated images; Apache 2.0 GNM attribution/License unchanged. ArtPipeline/TF-ART-04 and Game/Assets/TaskForce/Art/TFART04 contain the editable source/preview.

## TF-ART-05 continuation (2026-12-28)
Original modular urban-quarantine environment meshes, terrain tile maps, original cloth hood cosmetic geometry, scenic props and lighting created locally using Blender. Existing TF-ART-03/04 GNM derivative bodies, materials and clips reused; no assets copied from reference games or outside images, no paid services, no raw GNM weights. Preserve GNM Apache 2.0 attribution and upstream LICENSE as in TF-ART-01. ArtPipeline/TF-ART-05 and Game/Assets/TaskForce/Art/TFART05 contain the editable proof.

## TF-ART-06 (2026-12-28): verified Poly Haven CC0 environment maps
Official Poly Haven license https://polyhaven.com/license (CC0 1.0 commercial use and redistribution); asset pages below. Exact official CDN filenames, MD5, bytes, authors and license are recorded in Docs/Art/TFART06/cc0_provenance.json, verified at download. Original 1k maps retained, local color/UV/roughness derivatives and original geometry only; no upstream model geometry or restricted reference-game assets.

- https://polyhaven.com/a/asphalt_01 (Dario Barresi, Charlotte Baglioni)
- https://polyhaven.com/a/road_damaged_clean (Dimitrios Savva, retained source candidate)
- https://polyhaven.com/a/concrete_pavement (Charlotte Baglioni)
- https://polyhaven.com/a/concrete_wall_007 (Dario Barresi, Rico Cilliers, Charlotte Baglioni)
- https://polyhaven.com/a/rusty_painted_metal (Amal Kumar)
- https://polyhaven.com/a/painted_rusty_metal_gate (Amal Kumar)
- https://polyhaven.com/a/aerial_grass_rock (Rob Tuytel)
- https://polyhaven.com/a/forest_floor (eye-candy.xyz)
- https://polyhaven.com/a/tree_small_02 (Rico Cilliers, leaf color/alpha and bark maps only; model geometry NOT downloaded/used)

Original foliage card crop, branch/tree geometry, building details, road meshes, civilian vehicle silhouette and preview motion created locally. Original GNM-derived character attribution and Apache 2.0 license remain intact in TF-ART-01. No paid service.

## TF-ART-07 continuation (2026-12-28)
Original locally authored idle, walk and run animation curves on the existing GNM 22-bone clothed meshes; all prior ART05/03 geometry, materials, equipment and face accessories reused, and ART06 environment/verified CC0 maps reused. No new external model/texture/motion asset, no paid service, and silent original rendered motion video only. Existing GNM Apache 2.0 license/attribution and Poly Haven CC0 provenance remain intact.

## TF-ART-12 continuation (2026-12-28)
Original deterministic macro-weathering color maps derived locally from the already verified TF-ART-06 Poly Haven CC0 photographs: FineAsphalt, Pavement, WeatheredWall, Ground and Roof. No new external retrieval or provider. Exact local input and output map relationships in Docs/Art/TFART12/weathering_provenance.json; upstream authors, asset pages, hashes and CC0 license retained in Docs/Art/TFART06/cc0_provenance.json. The new facade/roof decorative elements and plaza repairs/pallets are locally authored geometry. Retain existing GNM Apache 2.0 and CC0 records.

## TF-ART-13 continuation (2026-12-28)
Ethan_Field and Claire_Field are original locally tailored clothed appearances derived from the existing licensed GNM mesh and same 22-bone rig, with previous original animation curves, revised cosmetic geometry/mesh normals and original deterministic textile maps. No raw GNM model weights, outside asset provider or paid service. Source/Unity art files under ArtPipeline/TF-ART-13 and Game/Assets/TaskForce/Art/TFART13. Retain existing Google GNM Apache 2.0 LICENSE and exact attribution and existing Poly Haven CC0 records.

## TF-ART-14 continuation (2026-12-28)
Locally authored garment drape geometry and fitted decorative surface layers on existing Ethan_Field/Claire_Field licensed GNM-derived original neutral-base pilots, preserving the original 22-bone skeletal animation and modular cosmetics. New textile, helmet-cover and glove/boot albedo/normal maps are deterministic original local work with no downloaded third-party textures, paid services, external model data or raw GNM weights. Existing Apache 2.0 GNM attribution/LICENSE and Poly Haven CC0 environment metadata unchanged. ArtPipeline/TF-ART-14 and Game/Assets/TaskForce/Art/TFART14 contain editable source and exported art.

## TF-ART-15 continuation (2026-12-28)
Original local ambient pose offsets, preview-only skeletal locomotion blend and supported foot presentation correction on existing ART14 GNM-derived models and original prior animation clips. Silent actual Unity rendered 8-second diagnostic video; no new external images, music, motion capture or paid services. Existing Google GNM Apache 2.0 and Poly Haven CC0 attribution unchanged.

## TF-ART-15B: CMU ordinary-motion retarget (2026-12-28)
The data used in this project was obtained from mocap.cs.cmu.edu. The database was created with funding from NSF EIA-0196217. Official terms: https://mocap.cs.cmu.edu/ and https://mocap.cs.cmu.edu/faqs.php (commercial products may include motion data; no direct resale even converted). Two skeleton-only, original CMU joint rotation GLBs (ordinary walk/run) from CodePawl's documented LicenseRef-CMU-Mocap conversion https://huggingface.co/datasets/codepawl/cmu-mocap-glb; exact filenames, source URLs, input hashes, frame ranges and attribution in Docs/Art/TFART15B/mocap_provenance.json. The direct CMU binary server timed out; no outside body/mesh/texture from the dataset was used. Original GNM ART14 garment/body and 22-bone rig retained; project-specific locally retargeted ordinary locomotion clips only. No raw CMU motion files or source GLBs committed; do not redistribute/resell standalone motion assets. Existing GNM Apache2.0 and Poly Haven CC0 attribution remains intact.

## TF-ART-17 MPFB2 native body pilot (2026-12-28)
MakeHuman MPFB2 v2.0.18 official source https://github.com/makehumancommunity/mpfb2 commit d0a32e57a7f915cb2f2b95410e2117648c7bbb7e. Official core asset licence https://static.makehumancommunity.org/about/license.html (CC0 core mesh, targets and builtin GameEngine rig; GPL generator source remains external and is not redistributed). Native local male base reduced, clothed and independently fitted to existing original decorative ART14 gear. No external asset packs, raw source generator, GNM weights or raw motion assets committed. Existing Google GNM Apache2.0, Poly Haven CC0 and CMU commercial product motion licence attribution retained. Same exact ordinary CMU locomotion source as TF-ART-15B; original database funding acknowledgement and non-resale restriction unchanged. See Docs/Art/TFART17/mpfb_provenance.json and Docs/Art/TFART15B/mocap_provenance.json. MetaHuman was researched only and supplies no assets.

## TF-ART-18 native fitted wardrobe (2026-12-28)
Original local closed footwear mesh, fabric cuffs/collar/hem, fitted pockets and cloth geometry offsets generated from the ART17 CC0 MPFB2 native pilot; pre-existing original wardrobe, textile materials, 53-bone rig, and the exact previously documented CMU ordinary gait preserved. No new external asset or service. Retain prior GNM Apache-2.0, MPFB2 CC0 core asset, CMU product use/non-resale acknowledgement and Poly Haven CC0 provenance.

## TF-ART-19 native Claire pilot (2026-12-28)
Original generated neutral adult female MPFB2 v2.0.18 core CC0 mesh/targets/native rig, original fitted opaque wardrobe and prior original Claire cosmetic medical accents. Exact upstream commit, licensing and attribution remain as TF-ART-17. Existing CMU ordinary walk/run source data (same frames) independently retargeted on native bones; retain TF-ART-15B CMU product-use and non-resale attribution. No raw source data, new external assets, paid service or new licence shipped. GNM and prior original Ethan wardrobe remain untouched.

## TF-ART-20 revised native male proportion pilot (2026-12-28)
Original generated native male MPFB2 v2.0.18 core CC0 body, moderately adjusted original core shoulder/torso/neck morphs and native rig, original opaque placeholder garment refits; exact macro and morph weights Docs/Art/TFART20/body_morph_provenance.json. Original Claire and previous Ethan visuals preserved. Existing CMU original ordinary motion source, exact prior clip bounds and attribution maintained; no raw motion redistribution. Existing Apache-2.0 GNM, MPFB2 CC0, Poly Haven CC0 and CMU provenance intact. No new third-party external asset or paid service.

## TF-ART-16 original infected silhouettes (2026-12-28)
Hollow Runner derives from previous licensed GNM original infected mesh/rig; existing Google GNM Apache-2.0 licence and attribution retained. Bulwark Colossus continuous organic sculpture and generic 22-bone rig are locally authored original non-graphic fictional art. Both ambient animations and 512px colour/normal maps are original local work; no new external assets, actual weapons, raw upstream weights, or paid service. Existing Poly Haven environment CC0 and native human body/motion metadata unchanged. Editable source ArtPipeline/TF-ART-16 and Unity art assets Game/Assets/TaskForce/Art/TFART16.

## TF-ART-21 original fitted costume pilot (2026-12-28)
Locally authored independent original jacket and trouser meshes, fitted collar/shoulder yoke/closure/seams, original decorative vest surfaces and locally generated procedural 1024px textile/trim/boot/helmet/hood color and normal maps; no new outside assets. Preserved ART20 native CC0 MPFB2 proportions/53-bone rig, existing CMU ordinary locomotion retarget (previously licensed and attributed) and original cosmetic groups. Prior GNM Apache-2.0 and Poly Haven CC0 environment provenance intact. No raw upstream weights, source motion or paid service, actual equipment functionality or external publishing.

## TF-ART-22 original high-to-low jacket bake (2026-12-28)
Original ART21 continuous garment low mesh, locally generated high-detail cloth fold geometry and fabric shader. Actual Blender Cycles selected-to-active tangent normals, emission albedo and roughness bake, local smoothness mask conversion; new original 1024 maps and editable high source only. Approved ART20 body and prior MPFB CC0/GNM Apache-2.0/CMU ordinary movement provenance unchanged. No external assets, raw weights/motion, paid service, copied reference art or actual equipment functionality.

## TF-ART-23 original industrial block surface/art (2026-12-28)
Reuse already documented official Poly Haven CC0 1.0 asphalt_01, concrete_pavement, concrete_wall_007 (ART06 provenance ledger, original URLs/hashes and authors retained). New local procedural PBR macro-weathering, original brick mortar courses, original architectural trim and civilian environment geometry; no new third-party downloads, game-reference assets, paid service or external publishing. Existing GNM, MPFB2 and CMU motion provenance unchanged.

## TF-ART-24 original civilian props and vegetation (2026-12-28)
Original local scenic low-poly vehicle exterior silhouettes and decorative wheel/glass/trim, original locally shaped tree branches/canopies, no functional design. Reuse verified ART06 Poly Haven CC0 1.0 painted_rusty_metal_gate scanned surface only as low-weight texture input for original matte neglected paint (ArtPipeline/TF-ART-24/make_paint.py); existing licensed bark, leaf and terrain materials reused. Exact source URL, authors and hash in ART06 ledger. No new external assets, raw model packages, paid services or external publishing.

## TF-ART-25 original Claire medical identity wardrobe (2026-12-28)
Original local independent cloth meshes, fitted decorative pouches, teal/ivory class colour, original geometric diamond insignia (not a protected medical emblem), and 28 original procedural cloth/trim colour and normal textures. Preserved ART19 approved native Claire MPFB2 CC0 body, exact 53-bone rig and existing CMU ordinary-motion retarget (previously licensed and attributed), and ART20/22 Ethan untouched. Original GNM Apache-2.0 and CC0 environment provenance unchanged. No external assets, raw upstream weights, paid service, actual equipment functionality or external publishing.

## TF-ART-26 original head/boot visual cosmetics (2026-12-28)
Original local decorative cloth hood, rounded opaque eye inserts, cap textile panel/rim geometry and boot decorative lace/sole/seam overlays with original procedural colour/normal maps. Existing approved MPFB2 CC0 base face/body, ART25/22 garments, 53-bone native rig, CMU ordinary-motion retarget and attribution unchanged. No functional protective or weapon design, no external assets, no new paid service, no external publishing.

## TF-ART-27 — Original creature visual pilots
Mutant_Hound and Hive_Mother: original procedural mesh sculpture, 17/23-bone skeletons, original in-place ambient/walking animation, 5 original 512px color and normal texture pairs. All authored within Task Force; shared original helpers from ArtPipeline/TF-ART-16. No imported animal, third-party creature models, protected external reference assets, or external textures used. Existing ART26/ART16 and earlier license entries unchanged. Preview reuses pre-existing licensed scene only; no additional dependencies or gameplay implementation.

## TF-ART-28 — Original Hive Mother high-to-low surface
Original Task Force high-poly sculpture built from prior original ART27 low mesh. Two 2048px independently unwrapped color/normal/roughness textures and URP masks physically baked using Blender Cycles; original procedural spatial color and roughness nodes. No new external artwork, skin images, creature meshes, or third-party licenses. Prior original eye material and previous environment provenance unchanged. Original editable source, high mesh, bakes, scripts and preview present; high sculpt excluded from Unity FBX. Non-graphic purely cosmetic fictional creature.

## TF-ART-29 — Original creature cosmetic animation
All walk/idle curves authored specifically for Task Force fictional models in Blender, based on existing original ART27/28 rigs. No third-party motion capture, meshes or new materials used. Skeleton-only FBX and standalone animation clips reuse existing approved mesh/LOD assets. No external licence changes. Silent comparison videos use actual Unity offscreen scene frames, not generated imagery.

## TF-ART-30 — Original civic clinic architectural modules
Original geometric exterior modules and hand-authored signage glyph geometry, reused existing licensed source textures from ART06/23/24 recorded above. No external named font, brand, real medical emblem, new downloaded assets, or third-party changes. Original texture tints and authored model geometry only. Isolated art preview; no production map or functional architecture.

## TF-ART-31 — Original civilian harbor visual modules
Original geometric wharf, pier, decorative gantry exterior silhouette, generic freight containers and shed; no simulation, functionality, operational design, external named logos or third-party models. Original procedural 512px water color and normal maps created directly by the Unity art tool, static opaque material. Other tints reuse earlier verified CC0/documented original ART06/23/24 surface materials without new external dependencies.

## TF-ART-32 — Original human motion presentation blend
No new motion assets, model, textures or third-party license. Uses exact prior ART26 native Ethan/Claire visuals and already documented ordinary CMU walk/run plus original idle animation. Independent original Unity visual pose transition script and isolated preview; no production movement or game-state integration. Actual silent comparison video from same-camera offscreen Unity frames.

### TF-ART-33 — Noah and Alex wardrobe variants
Original in-project material tints of existing TF-ART-21/22/26 artist-authored textiles; no new external asset, no external insignia, no new texture or model provenance. Exact previously licensed MPFB2 CC0 53-bone male base, original clothing meshes/normal maps and original cosmetic modules reused; CMU motion derivatives as recorded in TF-ART-15B. No new rig, motion or gameplay asset.

### TF-ART-34 — Marcus and Owen wardrobe design
Original in-project garment triangle partitions and non-functional decorative canvas satchel/cloth strap mesh (procedural source `BuildWardrobes34.cs`). Existing ART21/22/26 self-authored textile maps and already-licensed MPFB2 CC0 native base/CMU-derived ordinary motion reused; no new external textures, models, protected graphics or real equipment assets.

### TF-ART-35 — Victor, Logan and Raven wardrobe prototype
Original in-project cut-and-sewn textile geometry and non-functional cloth cowl, shoulder drape and tapered scarf (`BuildWardrobes34.cs`). Existing ART21/22/25/26 authored textures and previous official MPFB2 CC0 male/female native bodies/rig and permitted CMU-derived noncombat locomotion reused. The self-authored ART25 medical visual marker remains on Claire and is removed only from Raven’s derived visual mesh copies. No external asset or logo acquired.

### TF-ART-36 — Scene look and surface detail
Original deterministic 512×512 detail albedo/normal maps generated in `BuildLook36.cs` from in-project mathematical periodic noise. No external image source, logo, or copied reference art. Previous ART06/23 official CC0 surfaces and all original art/motion/model provenance retained; the isolated URP material/grade variants only reuse existing source textures and new original generated detail.

### TF-ART-37 — North Clinic interior cutaway

All added visual architecture, furniture, railings, stair geometry, and procedural vinyl texture are original Task Force art. Existing ART30/36 material assets retain their prior recorded provenance. No new external assets, medical protected insignia, or functionality were acquired or introduced.

### TF-ART-38 — Map01 district composition

Reuses prior original ART30 clinic, ART31 harbor, ART37 annex meshes and existing ART36 material/grade assets; old assets retain their recorded provenance. All additional low-poly scenic buildings, trees, ribbons and procedural landscape macro image are original Task Force art. No external acquisition or license changes.

### TF-ART-39 — Carrier original fantasy creature

New original Blender mesh, rig, ordinary locomotion, procedural albedo/normal/metallic-smoothness textures and source script. Reuses existing project original art helper code from ART16 and presentation pipeline only. No external creature base, texture, motion, model weights or additional license; earlier ART36 environment provenance unchanged.

### TF-ART-40 — Wraith original fantasy flying-experiment visual

Original Blender mesh/source, noncombat ambient and glide animation poses, rig, and twelve original 1024 albedo/normal/smoothness-mask images. Prior original ART16 mesh helper and ART36/39 preview assets are reused under their recorded provenance. No external asset, biological model, motion capture or license acquired.

### TF-ART-41 — Original textile and cosmetic accessory alternatives

All replaced jacket-only meshes, garment seams, fitted satchel/cap cosmetic derivatives and material variants are original Task Force assets using the prior recorded ART22/25/26/34/35 sources. No additional models, textures, animation, real-world equipment functionality or license changes. Existing MPFB2/CMU provenance unchanged.

### TF-ART-42 — Original illustrative weather

Original procedural shader and transient camera-relative quad geometry only. No external image, sound, weather data, texture or model acquisition. Prior ART36/38 source provenance remains unchanged.

### TF-ART-43 — Original noncombat icon atlas

All 16 glyphs, procedural drawing coordinates, palette and UI mockup are original Task Force artwork; no copied icon library, third-party font file, protected symbol or brand acquired. Uses existing Unity built-in preview font and ART36 environment provenance. Atlas source and generated PNG are committed.

### TF-ART-44 — Original roster portrait derivatives

Actual Unity render derivatives of the prior approved ART35 MPFB2 bodies, original costume, existing CMU idle reference and original materials. Existing licenses retain their recorded provenance; no new source model, animation, font, artwork, external service or licensed portrait acquired. Original packing and native UI fixture code created for Task Force.

### TF-ART-45 — Original noncombat visual feedback

Original analytic mesh/vertex-color shader and abstract art motifs only, no additional asset, texture, recording, music, brand, protected medical symbol, physical illumination/medical system or external source. Reuses the ART36 original art scene with existing recorded provenance; no production game data changes.

### TF-ART-46 — Original woodland edge art candidate

Reuses existing original ART24 tree geometry/leaf materials and ART38 schematic cabin/geography, retains prior recorded provenance (including applicable CC0 surface material sources). Original forest-floor texture, scenic branch/stem/rock/understory and mesh grouping code added; no new external texture, asset, model, paid service or package.

### TF-ART-47 — Original decorative water UV movement

Existing original ART31/36 color/normal water maps and prior ART38 geographic/art assets reused with original presentation-only material offset code. No new source textures, shader package, licensed model, audio asset, external service or actual fluid/other gameplay functionality. Existing provenance remains unchanged.

### TF-ART-48 — Original Hollow Runner ultra-distance silhouette

Eight actual original ART16 Hollow Runner renders at one existing noncombat ambient pose, compiled into a padded original RGBA atlas and shared cutout meshes. Existing original model/material/animation provenance unchanged. No external texture, generated copyrighted model, motion source, service or additional license. No real-world biological model or functionality.

### TF-ART-49 — Original Hound two-pose ultra-distance silhouette

Original ART27 Hound and existing ART29 noncombat ContactWalk poses rendered at eight directions in Unity. Original alpha recovery/atlas/quad presentation code; all source provenance unchanged. No external model, textures, motion, music, additional license, real-world biological model or actual functionality.

### TF-ART-50 — Integrated original art study

Reuses existing ART30/36/35/32/43/44/45 original previews and accepted provenance (MPFB2 CC0 core, existing CMU clip terms, prior verified CC0 materials), no extra third-party model, texture, animation, artwork, music or external asset. Original composition code and illustrative HUD values only.

### TF-ART-51 — Original Ethan draped cloth

Derived from approved original ART26 garment meshes and existing body/rig (MPFB2 core CC0, prior ordinary CMU motion licensing); new original sculpt, actual high-to-low normal/albedo/roughness/AO bake and original woven decorative textile. No external assets/texture/model/motion, no additional license or functional equipment design.

### TF-ART-52 — Original clinic materials and detail

Original deterministic masonry/roof albedo/normal maps, opaque glass/interior-hint atlas and original thin decorative meshes. Existing authored clinic and verified earlier CC0 environment textures/props retained, no new third-party assets, models, audio, asset licenses or functionality.

### TF-ART-53 — Original civilian van and wooden scenery

Original static model geometry, paint/opaque glazing and wood texture maps. Prior authored/verified CC0 environment texture and material provenance unchanged. No new third-party asset, actual functional vehicle model, music or license.


## ART66 — 상업 출시 전 출처 증빙 감사 (2026-12-29 KST)

현재 그래픽 카탈로그 37개 전체를 읽기 전용으로 교차 확인했다. 상세 기계 판독 결과는 기존 `Docs/Art/VisualIntegrationCatalog.json`의 `license_audit`에 추가했다. **모든 후보의 본편 연동/상업 출시 승인 상태는 여전히 대기**이며 이 기록은 법률 자문 또는 포괄적 권리 승인서가 아니다.

- **MPFB2:** 로컬 v2.0.18 checkout과 기록된 commit이 일치하고 manifest에서 GPL-3.0-or-later 확인. [고정된 원문](https://github.com/makehumancommunity/mpfb2/blob/d0a32e57a7f915cb2f2b95410e2117648c7bbb7e/LICENSE.md), [공식 폐쇄소스 게임 FAQ](https://static.makehumancommunity.org/mpfb/faq/use_in_closed_source.html): 도구 코드와 CC0-1.0 기본 그래픽 자산/내보낸 결과는 구분된다. 실제 생성 스크립트는 bundled base/targets/`game_engine` rig와 기존 직접 제작 의복을 사용한다. 별도 애드온 설치 증거 없음. 제3자 팩·스킨·의상은 향후 각각 확인하며 도구 GPL 코드를 결과물과 함께 배포할 필요가 있다고 가정하지 않는다.
- **CMU:** [공식 홈](https://mocap.cs.cmu.edu/), [공식 FAQ](https://mocap.cs.cmu.edu/faqs.php), [실제 변환 제공자 CodePawl](https://huggingface.co/datasets/codepawl/cmu-mocap-glb). 직접 페이지 열기는 실패했으나 공식 검색 인덱스 및 제공자 카드에서 조건 확인. 상업 제품 안에 포함 가능하다는 원문이 있으나 변환된 데이터 포함 직접 재판매 금지. 기존 `TFART15B/mocap_provenance.json`에 CMU 및 NSF EIA-0196217 권고 credit 원문 보존. 실제 `08_01`/`09_01` skeleton GLB 2개는 기록 byte/SHA256과 일치하며 각 mesh 0 / animation 1. Quaternius 캐릭터 파일은 사용하지 않았다. 공식 원본 AMC/ASF 대조 및 변환 제공자 다운로드 revision은 미확인; 최종 제품 통합 형태·credit 검토 필요. Idle은 자체 제작 동작, CMU 3번째 clip 아님.
- **GNM Body v4:** [Google 코드](https://github.com/google/GNM), [공식 모델 카드](https://huggingface.co/google/gnm-v4) Apache-2.0. 로컬 checkout과 기록 commit 일치, 보존 LICENSE 해시 일치. 로컬 body 가중치 SHA256 확인(공식 원격 가중치 hash 비교는 미수행). Hollow Runner 및 이전 GNM 계열 의복/idle에서 파생된 기존 인간 외형에 attribution, LICENSE 및 필요한 변경/NOTICE 유지. 원시 weight·generator의 제품 재배포 전제 없음.
- **Poly Haven:** [공식 CC0 정책](https://polyhaven.com/license), 기존 9개 원천 ID / 28개 로컬 map의 크기·MD5 28/28 일치. ART06 derivation recipe, ART12 5개 원본/출력 경로 확인. 원본 나무 모델을 사용하지 않고 잎/나무껍질 텍스처만 원본 메시 제작에 활용했다. 직접 재질 슬롯의 texture GUID 미해결 0. 다른 씬/스크립트 의존성까지 최종 배포 검증했다는 뜻은 아니다.
- **폰트:** 실제 ART63 창고 표지 `Generic_Warehouse_Sign.png`는 Segoe UI/Bold를 사용한 완성 문구 PNG이며 `Art63_Sign.mat`에 바인딩됐다. 일부 비교 이미지/영상의 Segoe UI·Malgun Gothic은 출력된 픽셀만 사용. [Microsoft 공식 FAQ](https://learn.microsoft.com/typography/fonts/font-faq)는 이러한 고정 문구 그래픽과 글꼴 파일/개별 글리프 변환의 배포를 구별한다. 별도 폰트 파일이나 글리프 아틀라스 배포는 권리 확인 전 BLOCKED. ART43/44/50의 `LegacyRuntime.ttf`는 Unity 내장 미리보기 참조이며 원시 폰트 파일 미포함; [Unity Companion License](https://unity.com/legal/licenses/unity-companion-license) 및 [엔진 조건](https://unity.com/legal/editor-terms-of-service/software)과 실제 출시 UI 폰트/공지 검토 필요.

출시 전 순서: (1) 승인 에셋 및 실제 player 의존성 목록 확정 (2) 추가 외부 팩/권리 미확인 참조 제거 또는 확인 (3) CMU 제품 내 통합·독립 판매 금지와 credit, GNM LICENSE/변경 고지 확인 (4) 폰트·Unity 패키지 Third Party Notices 확인 (5) 배포용 빌드에서 raw capture/weights/generator/font 파일·preview 및 불필요한 자료 제외 확인. 범위 내 art asset 트리에서 원시 glb/amc/asf/bvh/npz/ttf/otf/woff 계열 추적 파일 0개 확인했으나 배포 빌드는 미검사이다. 미확인 원천은 needs_review 또는 금지 범위 BLOCKED로 유지. ART66에서 외부 다운로드, 권리자 연락, Unity import, 게임 파일 또는 에셋 변환은 수행하지 않았다.


## ART67 — 시각 shader 대안 출처 (2026-12-29 KST)
ART65 기존 장식 잎의 자체 작성 vertex 변형 수식을 GPU용 HLSL로 직접 작성했다. 기존 Unity URP 17.3.0 패키지의 Lit lighting, alpha/shadow/depth include를 그대로 참조하며 package 원본/엔진 변경, 다운로드, 추가 라이브러리 또는 신규 외부 에셋 없음. 기존 CC0/원본 재질과 임시 shader variant 사용; 비교 이미지의 Segoe UI는 ART66에 기록한 고정 래스터 문구에 한함. Unity 엔진 라이선스 및 최종 배포 의존성/notice 검토는 기존 needs_review 유지.


## ART68 — 민간 저층 외관 출처 (2026-12-29 KST)
원본 자체 제작 저층 상가/아파트/박공 병렬 외관 geometry와 저디테일 메시를 추가했다. ART23/30/52/53/59/63에서 기존 검증된 원본/CC0 파생 재질 12개 재사용, 새로운 외부 에셋·texture·재질·폰트 파일·브랜드 없음. 실제 재질/메시 GUID/local ID 기록은 `Docs/Art/TFART68/asset_bindings.json`. 비교 JPG Segoe UI는 고정 raster label만 사용. 기존 ART66 출처 검토 및 배포 승인 pending 유지.


## ART69 — 독립 도심/산업/항만 모형 출처 (2026-12-29 KST)
기존 ART38 지형과 원본 region anchor 및 전체 원본 mesh/material 참조를 그대로 사용. ART68 상가/아파트/박공, ART63 민간 창고 외관, 기존 ART31 항만 표면 및 색별 cargo/pier 단순화, ART59 포장 공유 재질의 로컬 시각 파생. 새 material/texture 파일, 외부 모델, 신규 글꼴 파일 및 출처 없음. ART63 고정 래스터 간판 및 ART69 비교 JPG의 Segoe UI 픽셀 출력에는 기존 ART66 폰트 범위 적용. 승인/최종 배포 검토 상태 유지. 실제 맵·게임플레이 변경 없음.


## ART70 — 일반 idle 자체 작성 변주 출처 (2026-12-29 KST)
기존 MPFB2 체형·53-bone rig 및 TFART26 원본 자체 idle clip 그대로. Ethan/Claire/Noah의 독립 시간 및 호흡·몸/목/어깨의 미세한 시각 자세 변주는 Task Force 자체 작성 코드. 새 motion capture, 외부 모델·clip·재질·texture, 추가 원천 라이선스 없음. 기존 GNM 계열 원본 idle 및 MPFB2 provenance 유지; 본편 연동/출시 승인 pending. 비교 영상 Segoe UI raster 문구는 ART66 조건 범위.
