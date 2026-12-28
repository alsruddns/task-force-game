# TF-ART-17: body/rig pipeline comparison

## Findings
Matched Unity 6.3 URP offscreen Radeon RX570 renders, same camera, lighting, reinforced wardrobe and opaque hood: A = original GNM procedural ordinary gait, B = same GNM body with ART15B mocap, C = native MPFB2 GameEngine rig and the same motion source. A runs at the same matched route speed/cadence though its original curves were authored for different pace. All cover 8.667 m on the 6.67 s presentation route. B and C preserve ordinary reciprocal arm movement; C is visibly narrower through waist/hip/thigh and longer-looking, but still has a tight garment, visible toe-shaped cosmetic shoes and imperfect fit of adapted wardrobe. Neither is a finished character. No visible/live FPS or player performance test. No female alternative was prepared; compare Claire separately before changing the production pipeline.

| Metric | A/B GNM | C MPFB2 |
|---|---:|---:|
| Actual clothed standing height (baked geometry, m) | 1.901 | 1.944 |
| Active near triangles | 18,891 | 19,476 |
| Active far triangles | 8,328 | 9,283 |
| Bones | 22 | 53 |
| Active skinned renderers | 3 | 3 |
| Materials | 14 | 13 |
| Near submeshes | 16 | 14 |
| Peak 60Hz local joint delta (degrees, diagnostic) | 9.76 / 12.42 | 13.99 |

Existing environment 44 renderers, 62,800 triangles. Native source helper geometry removed: mesh 13,380 vertices/26,756 triangles reduced to 9,500 body triangles, total 25,832 all cosmetic configs. Native Humanoid Avatar valid and human, but the actual comparison uses generic deterministic clip playback, not automatic Humanoid clip retargeting. Render batching preserved source deformation (maximum sampled error 7.31e-7 m). No extrapolated FPS. C has modestly more visible triangles and substantially more bone transforms; choose production pipeline only after garment fitting, both genders, animation quality and measured hardware cost. GNM remains intact.

Actual separate camera images in this folder, Body_Comparison_Sheet.jpg labels A/B/C (standing quarter, side, walk quarter); Body_Comparison_6p7s.mp4 H264 1920x1080, 24 fps, 160 frames, 6.667 s, no audio. Read left/middle/right. Scene Assets/TaskForce/Art/TFART17/TFART17_Preview.unity; Build17.Build and Capture17.Capture from Editor folder. Source generation ArtPipeline/TF-ART-17/build_mpfb_comparison.py. The MPFB generator and CMU raw source are not shipped with game.
## Tool comparison
MPFB2 generated core assets are CC0; tool source is GPL and is not included. Official links in provenance. This native model provides an experimentally validated Unity-compatible rig, source editability, and a leaner neutral male pilot. Extra joints are a cost to profile.
MetaHuman research only: official licence permits use with any engine or creative software, free under its standard Unreal terms for qualifying users below $1m revenue (review current terms before production). Official creator hardware recommendations 16 high-performance physical cores, 32 GB RAM, RTX3070/RX6800XT or Apple M2 Ultra and 8 GB VRAM exceed this RX570/4GB machine's visual hardware budget. LOD/groom variants can reduce runtime cost, so creator specifications do not demonstrate impossibility of a Unity exported character. No install, sign-in, export, actual render or performance test; do not pick MetaHuman based on a claimed visual comparison.
https://www.metahuman.com/license?lang=en-US
https://dev.epicgames.com/documentation/metahuman/metahuman-hardware-requirements-in-unreal-engine?lang=en-US
https://dev.epicgames.com/documentation/en-us/metahuman/platform-support-and-lod-specifications-for-metahumans
https://dev.epicgames.com/documentation/en-us/metahuman/controlling-metahuman-levels-of-detail-lods?lang=en-US

All processes hidden batch mode/BelowNormal where available. No user game, foreground editor, project settings, gameplay, production Map01 or develop changed.
