# ART86 — Original Map01 support-object art candidates

Three separate game-only static appearance concepts for approved support content. The repository already has the simple ART83 closed pouch visual prop and ART53 civilian wood scenery, but these are distinct ground object appearance candidates with broad top markings and low-poly silhouettes for a high RTS camera. They are not a real equipment blueprint, medical device, functional container/rest-station construction reference or gameplay implementation. Existing items, stats, inventory, placement, healing, visibility, collisions and modes are untouched.

- Medical kit: compact closed muted teal case with a broad pale original plus theme. Color inspired by the original ART83 muted teal/ivory prop palette, not a copy of any real-world product.
- Shared supply chest: larger closed slate blue form; three square markings and pale top bars, distinct from existing wooden civilian scenery or ammo items. Pure visual marking, no storage mechanism shown.
- Field-rest visual station: long low olive/khaki soft pad silhouette with warm trim and paired pale rest marker, visibly distinct even without color. No engineering, real-world gear or operational design.

## Geometry/appearance budget

| Candidate | Vertices | Triangles | Material slots | Bounds (art units) |
|---|---:|---:|---:|---|
| Medical kit | 208 | 364 | 4 | 0.590 x 0.417 x 0.240 |
| Shared supply chest | 412 | 750 | 4 | 1.090 x 0.737 x 0.628 |
| Field rest station | 288 | 528 | 5 | 1.720 x 0.780 x 0.290 |

Total 1,642 triangles, 3 separate single mesh objects, 9 shared unique art materials, 0 external textures. Each origin is ground-centered zero, scale one, independently labeled collection. The dimensions are art proportions only, not final in-game size or real construction dimensions. Studio stage geometry/materials are separate and excluded from asset measurements. No optimization/runtime FPS claim; actual Unity draw calls, material import, LOD and Map01 scale/placement remain unverified.

## Verification and artifacts

Cloud Blender 4.3.2 Cycles CPU, 2 threads, 24 samples, no GPU; 7 actual renders (high/near per individual object plus common-scale group). Individual framing differs by size; common-scale shot and 64px downsampled samples are qualitative readability checks only, not actual runtime pixels. Both sheets inspected; top plus/squares/rest bars distinguish silhouettes, and close view shows deliberately stylized simple surfaces. Final commercial texture detail, wear, game lighting and integration are pending.
- ART86_SupportProps.blend: editable cloud source, 3 independent candidate collections plus preview-only stage. Reopened and verified 3 meshes, triangle counts, dimensions, individual origin/scale and no external images (reopen_checks.json).
- ART86_SupportProps_Review.png: 6 actual high/near frames.
- ART86_SharedScale_Review.png: actual common-scale RTS group render and 64px thumbnails.
- checks.json: exact geometry/slot/material/size metrics.

Reproduce on cloud: blender -b --threads 2 --python ArtPipeline/TF-ART-86/build_props.py -- OUTPUT_DIR. Reopen and validate: blender -b --threads 2 OUTPUT_DIR/ART86_SupportProps.blend --python ArtPipeline/TF-ART-86/verify_reopen.py -- OUTPUT_DIR. Run compose.py OUTPUT_DIR [DEJAVU_FONT_DIR] with Pillow to assemble sheets. Existing original project assets are not edited.

No Windows Blender, Unity, GPU, GUI, or production integration. No additional video needed. User PC used only for low-overhead repository reads and file/Git transfer.
