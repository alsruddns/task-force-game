# TF-ART-09 — distant character mesh LOD / isolated player baseline

The same ART08 original scene, 11 art actors, URP, lighting/materials and camera remain intact. This is an art-only reversible proof, not production Map01 and not a new art-quality pass. Geometry for close and normal RTS camera remains the exact ART08 LOD0 asset.

## Geometry / transition
- At projected height below 24 pixels, swap the same renderer's mesh to LOD1; above 30 pixels restore LOD0. Hysteresis avoids thrashing. Fixed 1.8 m reference art height; no gameplay distance. Explicit disable restores LOD0. No unit simulation, speed, item, stat, movement or damage changes.
- Deterministic vertex clustering on existing original meshes, preserving submesh/material boundaries, UV group, dominant bone, normal octant and representative original skin weights; preserve source bindposes, 22-bone skeleton, modular armor, face accessory and held-cosmetic slots. No new third-party source assets. Not every mesh is reduced; retain original when reduction is <15% or a whole material group would disappear.
- For the 11 actors, enabled source skin triangles 170,283 -> 74,669 (-56.2%); vertices 133,651 -> 61,566 (-53.9%). Renderer count unchanged from ART08. These are structural geometry metrics, not direct GPU cost measurements. Source meshes and close view remain unchanged. Full Animator controllers continue sampling at ordinary frequency; no claim of CPU animation-rate reduction. Vertex skinning workload is reduced structurally at distance.
- Actual Unity PlayMode 11/11 tests passed. New test toggles projected 23/27/31px threshold and hysteresis, checks all submesh/bindpose counts, full skin restoration, armor/face changes at LOD1, baked mesh deformation, and previous independent routes complete with ankle residual <1 mm.

## Actual visual proof
Matched D3D11 Radeon RX 570 offscreen 1920x1080 Unity renders, shader warm-up, same lighting and pose:
- RTS_LOD0.png / RTS_LOD1.png: forced side-by-side diagnostic. LOD1 at regular camera visibly sacrifices fine silhouette/material details, so is intentionally not enabled there. LOD0 is current quality baseline.
- Far_LOD0.png / Far_LOD1.png: actual far view; corresponding Crop files are native-pixel crops around actors. At distance, silhouettes remain legible and recognizable. 123 of 2,073,600 pixels differ by >5/255; whole-frame metric is dominated by unchanged terrain, not a character-local error claim. No nudity/gore. Actual stills inspected.
- Camera still has muted/fogged flat prototype art and boundaries at far zoom. Not final Defilade-quality art. Future separate lighting/material polish is recommended.

## Use
Open Assets/TaskForce/Art/TFART09/TFART09_Preview.unity in graphics checkout only, enter Play, zoom camera to test LOD (or toggle DistanceMeshPreview). Builder menu Task Force/Art/Build TF-ART-09 distance preview. Player build method TfArt09Build.BuildPlayer; output to ignored Builds/TFART09 and benchmark only when -art09-benchmark flag is provided. No changes to default gameplay project scenes or develop. No new dependency/license; existing GNM Apache2.0 and Poly Haven CC0 metadata retained. No mass-monster extrapolation.

## Standalone player baseline (two launches completed)

Windows x64 Unity build succeeded (153,253,801 bytes) using the existing project version and frame timing instrumentation enabled temporarily for build, restored afterward. Radeon RX 570, D3D11, reported 4,074 MB VRAM; Ryzen 5 5600. 1920x1080 reported. Two hidden standalone launches (batch and non-batch), alternating LOD0/LOD1 twice at the identical far camera, 11 then 33 placed preview actors, 1.5s warm-up per mode + 2.5s sampling. Both exited normally. No other Unity process detected during sampling; system CPU load varied. Geometry repeat confirmed 33 actors 510,849 -> 224,007 triangles and 400,953 -> 184,698 vertices (enabled skins, not visibility-culling query).
- Actual CPU main-loop sample medians for batch 11: LOD0 0.232/0.241ms, LOD1 0.263/0.257ms; 33: LOD0 0.275/0.272ms, LOD1 0.320/0.325ms. Non-batch hidden 11: 0.182/0.182 vs 0.178/0.186; 33: 0.283/0.273 vs 0.267/0.274. CPU result mixed and not conclusive.
- **GPU frame samples = 0 in every slice, even non-batch hidden launch.** These are CPU-loop timing samples, NOT actual displayed FPS or GPU speed; do not invert into FPS. Direct3D hardware initialization and actual separate offscreen editor render were confirmed, but a presented on-screen player render/frame baseline has not been verified in this hidden session. No GPU memory usage measured; 4,074 MB is device capacity only.
- Raw batch/non-batch measurements and system load are retained as JSON. Next step when interactive desktop is available: explicitly visible player run with GPU profiler/frame capture and a representative scene before raising actor counts. Do not extrapolate from this limited sample to 2,500 opponents.
