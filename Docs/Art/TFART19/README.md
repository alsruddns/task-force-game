# TF-ART-19 native Claire pilot

Original distinct adult female MPFB2 v2.0.18 core CC0 body, generated with neutral athletic macro: gender .13, muscle .53, weight .38, proportion .56, age .5. Male Ethan is unchanged. Claire uses her own native bone proportions and skin weights (53 native GameEngine bone transforms), not a male rescale; official CC0 base/targets/rig license previously documented ART17. Original Claire medical cosmetic wardrobe reused and fitted to native shape; slate/teal/ivory distinction. Drawn opaque hood, existing helmet and cosmetic modular slots; no real weapon/gear design. Adapted ART18 fitted jacket, trousers, gloves (surface thickness/cuffs), rounded closed original boots, now female calf-axis aligned upper shaft. Existing CMU ordinary locomotion data and exact clip ranges are independently retargeted on native proportions, same pace/phase; no raw data redistributed.

Editable source ArtPipeline/TF-ART-19/MPFB_Claire_Base.blend and MPFB_Claire_Fitted.blend; shared generation command ART17 build_mpfb_comparison.py with extra "claire" argument, then ART18 build_fitted.py with "claire" argument. Unity selected Build17.BuildClaire, Capture17.CaptureClaire. Isolated Assets/TaskForce/Art/TFART19/TFART19_Preview.unity includes ART18 Ethan and new Claire. Prior GNM, ART18 male, existing scenarios unchanged.
Actual matching offscreen Unity Radeon RX570 views: individual standing quarter, side, walking and jogging; pair identical trajectory poses at frames 105 / 260 / 400, high RTS view. No live FPS or continuous video for this bounded proof; numerical joint clearance is an ankle/ball proxy, not a full garment collision check. Visual inspection and regression cover several actual poses, source-vs-merged skin and gear/hood/LOD. Still pilot-level wardrobe, helmet/shoulder transitions, small dark lower-shin seam during jog and surface material need further art attention. The same-camera pair measures 1.866m and 1.772m clothed height, 8.667m matched travel. Minimum lateral ankle spacing (joint proxy) 0.166m / 0.159m; lowest ball joint relative to root −0.0073m / −0.0031m. No automated complete cloth/sole collision assessment. Male unchanged, stronger upper-body silhouette is next work.

| Metric | Ethan ART18 | Claire ART19 |
|---|---:|---:|
| Near triangle count | 16,394 | 16,767 |
| Far triangle count | 7,786 | 8,320 |
| Bones | 53 | 53 |
| Visible skin renderers | 3 | 3 |
| Visible materials | 13 | 15 |
| Near submeshes | 14 | 18 |

Actual geometry count from Unity import, not throughput or FPS claim. 44 unchanged authored static renderers / 62,800 authored triangles. Additional native avatar valid and human; exact generic motion sampling for matched comparison. All hidden background processes, not user foreground and no live display profiling. No production pipeline switch, develop merge, paid assets or new external asset licenses.
