# TF-ART-14 - tailored fictional field clothing

Art-only isolated continuation of ART13. Both existing GNM-derived clothed actor pilots are refined, with 4 Ethan, 2 Claire and 5 infected in the exact same ART13 environment and camera. No final production game integration, combat mechanics or actual functional equipment design.

## Materials and garments
- More distinct jacket and trousers material/volume treatment, rather than a smooth tight bodysuit: original direction-dependent elbow, knee, calf and waist folds and ~32 mm maximum vertex displacement, smooth easing near wrists and ankles, surface-fitted skirted jacket hem and waist band, fitted sleeve cuffs, larger visible front thigh pockets; existing hard decorative shoulder pieces retained and curved vest straps join top of front/back parts. Adjusted knee accessory fit and omitted intersecting obsolete knee patch overlay in these newly generated meshes only.
- Dark differentiated gloves and boots and cloth-covered helmets, original local 512px palette and woven normal maps for olive and slate roles. The main undergarment body is still a lightweight single skinned mesh with different surface materials, with separate fitted hem/cuff/strap/pocket geometry, not a full separately simulated jacket and pants.
- Claire retains smaller original neutral-body-derived appearance (not a separate female GNM sample), role palette and cosmetic medical mark.
- Same 22-bone skeleton and original five clips. New decorative garment surfaces interpolate nearest original body vertex skin weights; no joints, gameplay stats or motion key changes. Original mesh/cosmetic option categories remain reusable. Canonical palette materials share identical shader roles during skinned mesh consolidation to reduce material submissions.
- New local source: ArtPipeline/TF-ART-14/build_tailored.py and generate_textiles.py. Editable Ethan_Tailored.blend and Claire_Tailored.blend; both generated FBXs, prefabs, motion controllers, materials, texture maps and bundled far meshes in Game/Assets/TaskForce/Art/TFART14. 18 new original deterministic maps at 512px (6.83 MB disk including meta; no GPU memory claim). GNM Apache2.0/Poly Haven CC0 existing attribution retained. All art original, no external downloads, no paid assets.

## Art-only scene metrics
| Metric | ART13 | ART14 |
|---|---:|---:|
| Actors | 11 | 11 |
| Enabled skin mesh renderers | 29 | 29 |
| Enabled near skin triangles | 173,475 | 167,007 |
| Far skin triangles | 68,540 | 69,404 |
| Near skin material submeshes | 206 | 182 |
| Static renderers / triangles | 44 / 62,800 | 44 / 62,800 |

Near geometry -3.7%; far +1.26%, still 58.4% lower than current near; material submeshes -11.65% (proxy only, not measured draw calls). Source all selectable configurations: Ethan 26,617 -> 25,247; Claire 26,881 -> 25,511. Maximum sampled merged versus actual FBX animation mesh positional delta 7.17e-7 local mesh units, bind difference zero. The previous camera, distance thresholds, static batching and lighting remain unchanged. No FPS, GPU memory or full-map enemy capacity claim.

## Actual Unity comparison
Open Assets/TaskForce/Art/TFART14/TFART14_Preview.unity in the separate graphics checkout. Menu Task Force/Art/Build TF-ART-14 tailored clothing regenerates derived scene/meshes; Capture14.Capture makes actual GPU-warmed captures. 1200x1200 same close camera, equipment and lighting before/after for each actor: ART13_Ethan_Close.png, ART14_Ethan_Close.png, ART13_Claire_Close.png, ART14_Claire_Close.png. Original 1920x1080 high camera: ART13_RTS_Day.png, ART14_RTS_Day.png and ART14_RTS_Dusk.png. Close diagnostics omit abstract held props. These images are actual Unity RX570 offscreen captures, not AI concept images or production gameplay.

The clothing improvement is visible, but it remains a low-polygon game art proof. Shoulder decor, hand/boot shaping and face/head details still need artist-grade sculpting for a polished commercial result. The drape geometry is static skin-weighted shape, not a cloth physics simulation. No actual visible player GPU frame timing or production stress test in this isolated step.
All 16 previous/new art PlayMode tests passed (36.920 s); ART14 scene test confirms both original 22-bone appearance pilots, five clips, distinct garment material roles, four face styles, equipment swap, actual skinned far mesh animation and LOD restoration, static geometry and three bounded preview movement routes.
