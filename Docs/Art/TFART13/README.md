# TF-ART-13 — original Ethan and Claire character appearances

Isolated art-only continuation of ART12 scene. Six human actors are represented by four Ethan and two Claire field appearance pilots, five infected unchanged. Original unit placement, base environment, RTS camera, ART10 lighting, previous ART08 batching and ART09 distance mesh rules retained. No gameplay, weapon behavior, production integration, animation speed/stats, project settings or paid assets changed. These are original clothed fictional character designs, not final production model approval.

## Art
- Ethan: original GNM-derived neutral clothed shell/22 bones, reduced armor panel thickness and pouch bulk, modest boot/knee and waist fit, less exaggerated helmet brim. Small locally authored garment pocket/flap/cuff seams, fitted shoulder/pouch trim, subtle geometry drape displacement only on existing clothing vertices. Original olive field palette; fine original 512px procedural textile albedo and normal maps replacing prior coarse checker-weave.
- Claire: distinct female-character **appearance pilot**, modest tailored chest/waist/hip/head proportions and uniform 94% presentation height, muted slate-blue uniform and fictional restrained cream-on-teal medical role indicator. This uses the same GNM-derived neutral body topology/rig with original art tailoring, not a separately sampled, scientifically established female demographic mesh. Face covered during close review per preference. It remains a concept-to-game art prototype; character-specific anatomy, hair/face and higher-end clothing tailoring can be developed later.
- Actual Unity close diagnosis showed prior helmet bowl faces had reversed orientation: scalp and interior dome visible (Blender displayed double-sided). Corrected shell and rim winding with Blender mesh normal recalculation and expanded fitted hood cloth so head/ear coverage renders properly, preserving accessory switching. Final close output visually inspected with intact helmet and hood, no nude or gory imagery. This is a correction of previous rendering, not real protective equipment design. No real weapons introduced; close comparison omits held props.
- Existing normal gameplay-shaped preview retains original face accessory per actor. Close diagnostics temporarily select same reinforced cosmetic armor + hood and no held prop, hide other actors and use the same close camera method; those temporary capture changes are unsaved. Medical cosmetic accent is not a real protected symbol.

## Reproduction / provenance
`ArtPipeline/TF-ART-13/build_appearance.py` reads existing source ART07/Rifleman_Ethan_Motion.blend and exports independently editable Ethan_Field.blend and Claire_Field.blend plus FBXs to the new isolated art folder. No raw GNM weights or external services. `generate_textiles.py` deterministic original maps (10 PNGs, 2.10 MB on disk); palette is applied by Unity material mapping from these files, existing Blender asset materials remain editable. Original GNM Apache 2.0 LICENSE/metadata preserved, existing CC0 environment source remains unchanged. Models asset and animation source retained.
- Source combined geometry, all selectable configurations: previous 25,913 tris → Ethan 26,617, Claire 26,881; 22 bones, five previous clip keys unchanged (Idle Walk Run Attack Hit).
- Unity grouped mesh consolidation exact sampled animated BakeMesh difference 0.000000717 in local mesh coordinates; bind-pose difference 0. Small medical detail materials that collapse during LOD clustering now preserve their own exact material triangles rather than disabling whole-model decimation, retaining the existing threshold and normal close assets. New generated mesh assets rebuilt rather than carrying stale previous vertex buffers.

## Structural metrics (same ART12 scene)
| Metric | Before | After |
|---|---:|---:|
| Actors | 11 | 11 |
| Enabled skin renderers | 29 | 29 |
| Enabled close skin triangles | 170,283 | 173,475 |
| Far skin triangles | 74,669 | 68,540 |
| Enabled skin material submeshes | 188 | 206 |
| Static renderers / triangles | 44 / 62,800 | 44 / 62,800 |

Near +1.87% triangles, far -8.21% triangles vs previous; new close→far -60.5%. Material-submesh count +18, not measured GPU draw calls. No claim of CPU animation or FPS improvement. Dynamic animation keys, 22 bones, equipment slots, independent face styles and projected size LOD switch preserved.

## Actual hardware renders
RX570 D3D11, real Unity URP shader-warmed offscreen 1920x1080: ART12_RTS_Day.png, ART13_RTS_Day.png, ART13_RTS_Dusk.png. 1200x1200 actual diagnostic ART12_Ethan_Close.png, ART13_Ethan_Close.png, ART13_Claire_Close.png. Visually checked final outputs. Helmet restored and silhouette/costuming distinguishable, but these intentionally low-poly pilots remain less lifelike than final modern-ops art goals. Clothing seams, face/helmet tailoring and more sculpted realistic material detail deserve further iteration if approved.

Open Assets/TaskForce/Art/TFART13/TFART13_Preview.unity in isolated graphics checkout and Enter Play. Builder Task Force/Art/Build TF-ART-13 character appearance; Capture13.Capture generates real hardware preview stills. All 15 art PlayMode tests passed (31.430s), new actual scene test checks both appearance rigs, five clips, four cosmetic face variants, baked far mesh animation, gear swapping and restoration, all 3 bounded route actors, and exact environmental geometry count. No visible desktop profiling attempted; earlier hidden GPU samples were zero. No FPS/VRAM/crowd claims.
