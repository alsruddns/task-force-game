# TF-ART-11 — original exterior and road visual repairs

Scope: isolated ART10 preview only; existing original 11 actors, camera, Unity 6.3 URP standard/low and day/dusk lighting, cosmetics/LOD preserved. No production Map01, gameplay roof transparency, navigation, collision, tactical behavior or game mechanics changed. No new third-party art or licenses; existing GNM/CC0 sources remain recorded in Docs/ASSET_LICENSES.md.

## Diagnosis

`ArtPipeline/TF-ART-11/diagnose_source.py` opens the existing ART06 Blender scene read-only and records the original mesh normals and elevations in source_geometry_diagnosis.json. Both shelter fabric wall faces point inward; both roof slopes have world Z normals -0.9085. Blender renders double sided by default, while the Unity opaque Env_Canvas material has back-face culling enabled. This is the confirmed missing-roof/wall visual defect, not intended gameplay building-transparency behavior.

The original long road planes overlapped at the intersection with 0.004 and 0.006m heights. The old thin lane strips had low contrast and visible dotted edges in Unity images; near-coplanar surfaces were a potential contributor, not a confirmed measured temporal z-fighting rate. Repair replaces the road with three non-overlapping quads at a single elevation, independently placed planar marks at .039m, no overlapping lane strip at crosswalk or central drain. Markings remain intentionally weathered rather than glaring white; original procedural 128×128 wear map, muted ochre lane strips and cream crossings.

## Changes

- Both original 5m-wide shelters retain position, size and pitched silhouette. Rebuilt exterior wall panels, both solid pitched roof sides with explicit outward winding, ridge/edge trims, roof fabric seams, side panel details, closed entry flap/trim/sill and low paving foundation. Opaque back-face culling remains enabled; no double-side material workaround. Existing original canvas map and licensed paving textures reused. New geometry and paint map are original programmatic art.
- Four existing ART08 spatial cells only rebuilt: Env_Road, Env_Markings, 0_1, -1_1. Source modules in ART06 loaded additively read-only for material and transform reconstruction; prior ART10 asset/scene untouched. Existing batched location, actor placement and lighting preserved.
- Static renderer count **44→44**, static triangles **61,958→62,184 (+226, +0.36%)**, material submesh count **130→137 (+7)**. Exact triangle and submesh counts are structural metrics, not hardware draw calls or timings. No new large texture, geometry or package. 29 enabled character skins and ART09 LOD unchanged by construction; tests verify armor/hood/LOD and lighting toggles remain independent.

## Actual hardware proof

RX570 D3D11 actual Unity URP 1920×1080 camera renders, matched ART10 camera/lighting and pose. Shader warm-up before capture; final images visually inspected. ART10_Day/Dusk.png vs ART11_Day/Dusk.png, same framing. ART10_Shelters.png vs ART11_Shelters.png are a matched translated-camera diagnostic to see entire two shelters. Real roofs and walls now render, prior missing faces and floating door panel gone, readable age-toned lane/crosswalk paint under daylight and dusk. Original scene remains prototype-quality and some larger structures/terrain still look simplified; not a full terrain rebuild or Defilade equivalent.

Open Assets/TaskForce/Art/TFART11/TFART11_Preview.unity in isolated graphics checkout, enter Play to toggle ART10 light presets. Builder Task Force/Art/Build TF-ART-11 environment repairs; Capture11.Capture reproduces GPU images. Actual PlayMode test includes top-left/right roof triangles at four sample points (upward normals and correct height), single layer at intersection, painted surface height, 44 static renderers and exact triangle counts, lighting/gear/hood/LOD toggles. All 13 art PlayMode tests passed (25.856s). See regression output.

No new hardware FPS measurement or heavy benchmark performed; initial earlier standalone hidden GPU timing returned zero samples. Do not extrapolate to production map or 2,500 opponents. Next step could address richer terrain/architectural material and detail fidelity in one bounded distinctive module, after approval.
