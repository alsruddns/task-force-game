# TF-ART-60 - Claire and Raven original decorative cloth surface study

Standalone TFART60_Preview.unity cloned from ART59. Approved original Claire26 and Raven35 female MPFB2 bodies and 53-bone native rigs, facial proportions, head coverings, body and garment meshes, ordinary animation clips, controller references, original distinguishing color tints and all other roster members retained. No geometry or weighting edits, no functional equipment, protection performance, weapon, combat, gameplay, or production integration. The ART51 Ethan approach informed the directional fabric shading and seam treatment; the male sculpt and bake are not copied onto these different UVs. This is a material-only original cosmetic candidate, not a new body or animation implementation.

## Original material work

- Source inputs: user-project original ART25 jacket/trouser albedo and normal images, whose PatternUV corresponds to the prior circumferential/longitudinal garment panels. Authored tapered, curved crease/shadow pairs, retained the existing textile microdetail, added restrained tangent normal and albedo relief. This is a procedural surface study, not a Blender geometry or physically simulated fabric bake.
- The first jacket/trouser-only pass was rejected as too subtle; the final adds an original woven inset surface with subtle edge stitch marks and reduces the distracting grid/checker on the existing decorative fabric panels (including Raven's drape). Claire's medical-colored trim and Raven's purple/navy role color, all facial and other material slots are preserved; the actual before/after material tint properties compare equal. Existing UVs and shapes are unchanged. Rendered folds are decorative painted/normal detail, not contour or physical deformation changes.
- Six original deterministic 1024x1024 compressed, mipmapped albedo/normal maps (jacket, trousers, and panel pairs) shared across eight replacement material assets. Only 4 Claire and 6 Raven material slots changed. Material counts per actor unchanged, no new skins or submeshes.

| Budget | Claire | Raven |
|---|---:|---:|
| Bones | 53 | 53 |
| Near / far triangles | 21,665 / 10,950 | 20,151 / 9,673 |
| Near / far submeshes | 32 / 32 | 26 / 26 |
| Visible skins | 3 | 2 |
| Distinct shared visible materials | 27 -> 27 | 26 -> 26 |
| Referenced texture bytes (Profiler runtime) | 35,045,820 -> 39,242,892 | 29,795,612 -> 33,992,684 |

The six new shared textures total 8,394,144 measured runtime bytes in the hidden nographics build; referenced texture-set size per actor rises 4,197,072 bytes. These are unique material-referenced textures, not independent per-character allocations or actual GPU memory/VRAM measurements. No FPS claims. ART59 environment budget remains 44 static renderers / 72,483 triangles. Existing near/far assets unchanged; test confirms reversible far/near switching. All eight actors retain exact mesh and material-slot shape, prior controllers and clips; the other six actors have zero material changes. Nine identical idle/walk/jog pose samples per changed actor produced exact 0m maximum bone-position and baked-vertex difference, with local quaternion delta <0.001 degrees. This verifies preservation of the existing animation, not a new movement quality improvement.

## Actual visual evidence

Twelve genuine FHD 1920x1080 actual Unity 6000.3.31f1 URP D3D11 RX570 hidden render frames. Each before/after uses same location, camera, 2.15s authored ordinary walk sample and ART36 day/night lighting. High RTS (orthographic size 15.5), two close diagnostic views (1.25). `Claire_Comparison.jpg` and `Raven_Comparison.jpg` show matched central crops of actual FHD images; `RTS_Comparison.jpg` shows full-view reduced sheets. Close view clearly removes the checker/striped panels, replaces them with quiet sewn cloth outlines and gives the sleeves/torso more gradual fold shading; two distinctive color identities remain readable. At standard high RTS distance, improvements remain subtle due to small actor footprint, not a gameplay readability breakthrough or body redesign. The exact material-only quality improvement is more evident in the close/intermediate views. Existing face/hood construction, silhouette, and stylized original sculpt are intentionally untouched and not final commercial fidelity.

`pixel_difference.json` records matched actual crop statistics, not a subjective quality score. Pixels with any channel difference >4 (0-255): close day/night Claire 31,155/30,215, Raven 41,598/41,309; high RTS crops Claire 164/134, Raven 187/183. These rectangular samples include background and do not quantify gameplay visibility or actual body motion. They show the newly-authored material renders are not merely an asset swap with zero visual impact. Both day and night close comparison sheets visually reviewed.

Final full art PlayMode: **61 passed, 0 failed, 1 skipped** (62.6361227 s); ART60 exact mesh/rig/cloth/clip and sampled pose regression passed (0.551399 s). Separate GPU-only diagnostic skipped in nographics. Logs: art60-build-final2.log, art60-render-final2.log, art60-tests.log and TestResults/TFART60.xml (local evidence).

Reproduce from repository root using `py -3.13 ArtPipeline/TF-ART-60/build_cloth.py` (existing NumPy/Pillow), hidden Unity executeMethod `TaskForce.Art.SlicePreview.BuildCloth60.Build`, hidden D3D11 `TaskForce.Art.SlicePreview.CaptureCloth60.Capture` and `py -3.13 ArtPipeline/TF-ART-60/compare.py`. All source prior licenses and original user-project body/model/texture provenance retained. Rejected first-draft source and render preserved locally in `TestResults/TFART60FirstDraft`. Hidden BelowNormal processes only. The separate earlier Unity-generated QualitySettings serialization difference remains untouched and excluded; no OS/engine/package change.
