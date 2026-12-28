# TF-ART-18 fitted native wardrobe pilot

Ethan-only visual proof over the ART17 MPFB2 native rig. The successful CMU ordinary walk/run source and original 53-bone actions remain unchanged. The original GNM and ART17 source models remain intact for A/B comparison. No production pipeline switch. Claire native garment variant remains unbuilt.

Original geometry: delete all anatomical toe/foot mesh vertices below 0.195 m, replace with closed rounded footwear lasts, ankle shafts and cuff geometry, sole and upper layers with foot/ball/calf weights. Boot pair 1,112 triangles. Add modest ease around sleeves/knees/calves and torso, fitted jacket hem, high collar, separate fitted cuffs and cargo fabric panels. Maintain narrow pelvis/waist silhouette, no exaggerated hips. Existing opaque gloves thickened with fitted sleeve cuffs; not a new separately modelled glove. Existing cosmetic modules, helmet/hood, and materials preserved. BuildFitted and CaptureFitted are additive entries in previous reusable editor tool, no prior scene change.

Actual Unity RX570 batch offscreen same camera/lighting frames: Fitted_Wardrobe_Comparison.jpg (ART17 top / ART18 bottom, quarter standing and walk, side standing), ART18_RTS_Day.png and single pose PNGs. Motion stills include walk and jog; no separate video for this bounded step since ART17 motion sequence already established. Visually reviewed boot silhouette, sleeve ease and fit in sampled poses; still smooth/toy-like details, collar looks broad, needs boot/tailored fabric material refinement. No full automated cloth intersection/foot-ground continuity sweep; skin animation, LOD, item and hood switching validated by regression.
| Metric | ART17 | ART18 |
|---|---:|---:|
| Active near triangles | 19476 | 16394 |
| Active far triangles | 9283 | 7786 |
| All configuration triangles | 25832 | 22750 |
| Bones | 53 | 53 |
| Active skinned renderers | 3 | 3 |
| Active materials | 13 | 13 |
| Active submeshes | 14 | 14 |

Near reduction 15.8%, far 16.1%. Saved native source assets are independent. Humanoid Avatar verified valid/human; original generic motion sampling retained for exact gait. Source-vs-merged animated skin deviation 8.48e-7 m. 44 unchanged static renders, 62,800 authored environment triangles. Do not infer framerate or crowd performance. Reuse existing Apache 2.0/GNM, MPFB2 CC0, CMU motion and Poly Haven metadata. No new external asset, no paid services. All processes hidden background, no gameplay/project settings/develop modifications.

Unity preview: Assets/TaskForce/Art/TFART18/TFART18_Preview.unity. Source: ArtPipeline/TF-ART-18/build_fitted.py and MPFB_Ethan_Fitted.blend. Original native rig and original motion actions from ART17. Source geometry and proof art only.
