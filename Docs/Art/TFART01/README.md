# TF-ART-01 — GNM character asset pipeline (pilot)

This independent art worktree contains two original, clothed fictional characters made using Google GNM Body v4 Preview as a human anatomical base; this is a technical/visual proof, not final game art.

## Reproduce
1. Install official Apache-2.0 Google GNM source at revision `69a73d4e70c0daacdb2af9e71cc8e52260868781` in a Python >=3.12 isolated venv, with numpy/trimesh. GNM obtains its official V4 BODY model weights automatically. Blender 5.3.1 required.
2. `python ArtPipeline/TF-ART-01/extract_gnm.py <outside_repo>/tfart01_bind.npz`
3. `blender -b --factory-startup --python ArtPipeline/TF-ART-01/build_characters.py -- <outside_repo>/tfart01_bind.npz <absolute_repo>/ArtPipeline/TF-ART-01 <absolute_repo>/Docs/Art/TFART01`
4. `blender -b --factory-startup --python ArtPipeline/TF-ART-01/verify_fbx.py -- <absolute_repo>/ArtPipeline/TF-ART-01`
5. Copy generated FBX files to `Game/Assets/TaskForce/Art/TFART01`; original editable .blend sources reside in ArtPipeline. Run Unity's TFArt01 import method on the separate graphics project only. For optional RTS screenshot: `blender -b --factory-startup --python ArtPipeline/TF-ART-01/render_rts.py -- <absolute_repo>`.
6. Raw GNM model weights, intermediate NPZ, local Python environment and temporary output copies must stay outside version control.

The models use an in-place idle of 2 seconds and walk of 1 second, procedural skeletal animation, generic rig with 22 consolidated GNM joints, wrap/conform clothing and modular fictional accessories. This does not modify gameplay hitboxes, movement, skills or other game rules; no root-motion gameplay movement. No combat weapon geometry is generated.

## Verification

- Blender actual 3D high-quarter renders: `Rifleman_Ethan_preview.png`, `Infected_Grunt_preview.png`. Visually inspected; original clothed silhouettes, no raw anatomical model in previews.
- `metrics.json`: source mesh counts. Rifleman 5,823 vertices / 11,485 triangles; infected 4,935 vertices / 9,761 triangles, both 22 bones.
- `fbx_roundtrip.json`: independent Blender FBX reimport and deformation samples from both clips; all vertices move, idle peak ~0.022 m and walk peak ~0.30 m. The two animation clips are actual skeletal deformation, not only transform movement.
- Remaining: final topology/garment seams, distinct face/shape presets, rig/animated pose and crouch refinement, hit/death clips, texture atlases/UV, LOD0/1/2, crowd GPU performance tests and gameplay integration are follow-up. Current triangle counts are pilot measurements only, not an approved crowd rendering budget.
- See ASSET_LICENSES.md and GNM-LICENSE.txt in this folder for license/provenance.

## Unity import and modular-visual contract

- Unity 6000.3.31f1 separate graphics worktree import completed successfully using `Unity.exe -batchmode -nographics -projectPath <absolute_graphics_worktree>/Game -executeMethod TfArt01Import.Build -quit -logFile <local_log>`. Imported Generic 22-bone rigs, looped clips, URP material assets, two model-only prefabs, Speed-blend Animator controllers, explicit no-root-motion, and isolated `Game/Assets/TaskForce/Art/TFART01/TFART01_Preview.unity` scene. Open that scene in the graphics project; existing Map01 scenes and game logic have not been changed. Unity headless `AnimationClip.SampleAnimation` + `SkinnedMeshRenderer.BakeMesh` proved in-engine deformation, both passed (Rifleman 6111 vertices/11465 triangles, idle delta 0.0122 m and walk 0.3018 m; infected 5031/9761, idle 0.0119 m, walk 0.3011 m). FBX import may duplicate vertices at material/normal boundaries and remove degenerate triangles. Manual Unity rendered appearance is not asserted.
- Source modularity verified by `verify_modular.py`: 21 independent skinned objects in Rifleman (body/base clothes plus 20 named helmet, chest/back panel, pack, shoulder strap, utility pouch, belt pouch, knee pad, boot cuff, insignia, belt and flap objects); eight in infected (body/base clothes plus seven hair/pocket/collar/placket/belt pieces). Each source object has a stable `VisualPart` and `ArtSlot` metadata (BodyAndBaseClothes, Armor, Costume), original vertex groups, one common rig armature. See `modular_source.json`.
- Equipment appearance direction: BodyAndBaseClothes is independent of equipped item definitions; armor visual references and cosmetic material variants should be data-driven (helmet/head, chest/back/spine, belt/hips, limb attachments), and future weapon visuals use right/left hand bone attachments. The pilot contains no functional weapon model and no weapon geometry. Use stable `head`, `spine_3`, `hips`, `left_hand`, `right_hand` bones as attachment anchors. Runtime pilot FBXs are combined for demonstration, NOT dynamically swapped equipment yet. Individual modular equipment mesh export, stable runtime socket transforms and item-to-visual mappings, body-clipping/rig validation and actual gameplay integration come in later steps. Equip/unequip must never change gameplay collider or stats through rendering code.
- GNM Body v4 local official weight SHA256: `262c7a3ff1a3b28926b3b251324a58c465eace7a8d1950c9da28f41db3556353`.
