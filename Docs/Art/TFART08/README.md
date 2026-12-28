# TF-ART-08 — reversible renderer consolidation

This is a separate ART07-derived Unity 6.3.31f1/URP preview, not production Map01, with the same 11 actors, terrain, existing original GNM-derived rig, lighting and camera. No gameplay, character abilities, item stats, geometry, texture atlas or source art was changed. This is a visual optimization proof, not a new art-quality milestone.

## Measured
| Metric (same scene, enabled renderers, not hardware draw calls) | ART07 | ART08 |
|---|---:|---:|
| Character skinned renderers | 351 | 29 |
| Character material submeshes | 409 | 188 |
| All character skins incl. hidden variants | 517 | 59 |
| Static environment renderers | 104 | 44 |
| Static material submeshes | 140 | 130 |
| Visible character triangles | 170,283 | 170,283 |
| Imported static triangles | 61,958 | 61,958 |

Visible renderer total: 455 -> 73 (-84.0%); material-submesh total: 549 -> 318 (-42.1%). These are conservative submission proxies, not measured draw calls, GPU time, FPS, VRAM usage or crowd capacity. Exact Unity import counts differ slightly from the original Blender authoring count.

Character mesh consolidation preserves the independently switchable Base/Light/Heavy/Amber/Ice groups and separate face accessories. It remaps bone weights to common bones and matching transformed bind poses, retains existing material submeshes, UV, normal and tangent data, and retains original animation controllers/rig. All merged assets are shared across same character type. Movement is still driven by the previous presentation-only route. Sampling the actual imported clips at 31% duration gave maximum vertex delta 0.0000022314457 local mesh units; bind-pose matrix difference 0. The test includes all five motions, even hidden equipment. This is a sampled test rather than exhaustive every-frame numerical verification.

Environment combines exact same material surfaces into spatial cells (12m) rather than flattening the full map; oversized modules are kept separate for culling. Static original scene and pipeline data are untouched. Generated combined mesh assets occupy approximately 19.4 MB on disk, not equivalent to a VRAM measurement. No additional third-party assets, licensing or tools were introduced; see prior Apache/CC0 provenance.

## Actual Unity renderer verification

Capture08 renders the matched ART07 and ART08 scene at identical idle phase, camera, lighting, 1920×1080, D3D11 Radeon RX 570. Shader asynchronous compilation is disabled during capture and two render requests warm the pipeline. Files Unity_ART07.png and Unity_ART08.png are true Unity offscreen camera outputs, not Blender or mockups. Both visually inspected, same silhouettes/lighting/vegetation; pixel channel maximum difference **1/255**, mean 0.0000003215, no pixel differs by >5. This prototype Unity scene still has flatter lighting and less polished material presentation than the Blender reference; this task intentionally does not alter that style. No on-screen gameplay, interactive GPU frames, or final target quality is claimed. See render_comparison.json.

## Tests and use

Unity Editor menu Task Force/Art/Build TF-ART-08 optimization preview rebuilds isolated scene. Open Assets/TaskForce/Art/TFART08/TFART08_Preview.unity, enter Play; 3 bounded movement routes and the remainder idle, same ART07 setup. Existing source remains reversible. Separate feature/graphics branch only.

All art PlayMode tests 10/10 passed (20.657 seconds); new test checks actual scene, 11 actors, consolidated 29 enabled skinned renderers, 44 static renderers and 61,958 static triangles, alpha-cutout, armor/held item equip and removal; face hood, goggles, removal; movement routes complete and hit animation works.

Geometry LOD decimation, automatic distant shadow LOD, crowds/GPU instancing, actual live frame timing, GPU memory and 2,500-enemy capacity were deliberately not claimed/implemented. Conventional skinned renderer instancing cannot simply be turned on without a different deformation/rendering architecture. Next stage should validate art under a repeatable hardware player render baseline, then design genuine far-distance mesh/animation LOD and crowd batching with no gameplay integration until separately approved.
