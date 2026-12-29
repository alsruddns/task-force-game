# ART89 — Static support art FBX portability candidate

Six existing original visual-only model objects from ART86 (6507d532) and ART87 (88fcb106) exported individually with the established TFART05 build_environment.py / TFART06 build_realism.py convention: selection-only MESH, unit scale enabled, -Z forward/Y up, no animation bake, stripped paths. No new design, production scene, asset IDs or ART88 effects. Original files unchanged. Candidate asset keys are the existing Blender object names, not runtime inventory IDs or GUIDs.

| Existing candidate | Source/reimport vertices | Source/reimport triangles | Named slots |
|---|---:|---:|---:|
| Medical kit | 208 | 364 | 4 |
| Shared supply chest | 412 | 750 | 4 |
| Field-rest station | 288 | 528 | 5 |
| Area lamp | 188 | 344 | 4 |
| Campfire | 185 | 306 | 5 |
| Field-aid station | 236 | 410 | 5 |
| Total | 1517 | 2702 | 27 |

Blender 4.3.2 reopened each FBX in a fresh scene. Six files total 163,992 bytes. 6/6 had precisely one mesh, unchanged vertex/triangle counts, material slot names and ordering, per-material triangle counts, world bounds and origin (0,0,0), local scale (1,1,1), no animation or external images. Maximum bidirectional nearest-vertex distance 2.666e-7 art units, maximum world bounds/origin difference 2.385e-7. Original geometry min Z = 0 for four models; medical kit +0.003, chest +0.0145 art units above their ground origins, retained rather than alter original artwork. FBX metadata 7400 / Y up / declared file unit scale 1.0; Blender Z-up roundtrip confirmed, not any Unity-specific unit conversion.

Generic FBX reimport retained all 27 material slot base colors exactly and the 3 emissive colors/strengths observed; original PBR property values are recorded in the manifest for explicit named URP binding. Unity shader, draw calls, camera, import scaling and runtime performance were not tested.

Later disposable Unity test should follow the existing TFART05 ModelImporter settings: no animation, no lights/cameras, QA readable, compression Off, globalScale1, file units/scale enabled; test actual bounds in Y-up space, mesh count, named material binding and ground origin before any integration. No Unity project files or prefab changed. No Windows render or editor. No real-world function or clinical procedure. ART88 remains a separate ambient candidate.
