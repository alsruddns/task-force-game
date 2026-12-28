# TF-ART-20 native male proportion pilot

User feedback: original native Ethan looked insufficiently masculine; body alone is not final character art. This is a true independent native adult male proportion revision, not a bulkier vest or uniformly scaled model. Existing Claire19 and Ethan18, GNM source, and approved ordinary mocap remain separate. MPFB2 v2.0.18 CC0 core, gender macro .98, muscle .70, weight .36, age .5, proportion .56; moderate official shape targets for upper shoulder span, torso V-shape and chest/back, neck and shoulder muscle. No ethnicity or race criterion. Refit the same opaque fitted placeholder garment to new body and rig, adjust boot shaft to actual calf. Costume style is temporary, not final Defilade-like art. No actual protective item or weapon design.

Source rest bone span and approximate clothed section extents measured by ArtPipeline/TF-ART-20/measure_proportions.py at native anatomical landmarks, not live pose or unverified anthropometric estimates:

| Metric | Ethan18 | Ethan20 | Claire19 |
|---|---:|---:|---:|
| Shoulder joint span (m) | .367665 | .412478 | .317758 |
| Hip joint span (m) | .211868 | .216377 | .191812 |
| Shoulder/hip joint-span ratio | 1.735 | 1.906 | 1.657 |
| Clothed chest width section (m) | .368 | .406 | .317 |
| Clothed waist width section (m) | .338 | .345 | .354 |
| Clothed hip width section (m) | .383 | .378 | .388 |

Upper body emphasis shoulder joint span +12.2%, chest width approx +10.3%, hip section -1.3%; waist +2.1%. Neck morphs applied but neck cross-section proxy as defined contains different jaw/neck regions; do not claim a measured neck width gain. Measurements are rest-specific for these assets only, no general claims about people. Detailed target weights and raw extent metrics in source/proportion_metrics.json. Same exact previous CMU ordinary source and retarget ranges, 53 native bones.

| Active geometry | Ethan18 | Ethan20 | Claire19 |
|---|---:|---:|---:|
| Near triangles | 16,394 | 16,381 | 16,767 |
| Far triangles | 7,786 | 7,778 | 8,320 |
| Visible skins | 3 | 3 | 3 |
| Materials | 13 | 13 | 15 |

Verified Unity native valid Human Avatar and source-vs-merged sampled skin max 9.59e-7m. Actual Unity RX570 hidden render captures no-outer-armor front/side/quarter to isolate true shape, same simple clothed base and hood, plus matched armor and shared pace snapshots and high RTS view. The flat teal front/side/quarter views are a capture-only silhouette diagnostic: chest surface smoothing and temporary opaque unlit material eliminate visually distracting folds/artifacts of the placeholder top; no mesh asset or gameplay skin changed and no claim of completed garment. Actual armor snapshots are unmodified. No live GPU timing or crowd capacity claim. Skin geometry cost essentially unchanged. Actual armored baked height 1.866m → 1.887m; Claire unchanged 1.772m; all three travel 8.667m in same gait track, minimum lateral ankle joint spacing .166m old / .168m revised / .159m Claire. Joint proxy not continuous garment/sole collision check. Still foundational shape/pipeline, not final costume texture/seam fidelity; future visual polish should focus original crafted materials and accurate garment layers.
Source generation: ART17 build_mpfb_comparison.py extra arg ethan20, ART18 build_fitted.py extra arg ethan20, source & editable blends ArtPipeline/TF-ART-20. Unity Build17.BuildEthan20 and Capture17.CaptureEthan20; separate art scene Assets/TaskForce/Art/TFART20/TFART20_Preview.unity. No production integration, gameplay or develop changes. All processes hidden background.
