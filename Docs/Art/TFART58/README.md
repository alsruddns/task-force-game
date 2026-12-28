# TF-ART-58 - Original stationary seated / low pose and rise

Visual-only prototype on the approved original Ethan and Claire MPFB2 character bodies, 53-bone rigs, wardrobes, and near/far meshes. The prior floor-level pose draft was rejected because the feet and knees entered the preview floor and joint changes were abrupt. The single refinement pass replaces that silhouette with a generic stationary seated/crouched pose, a held low posture and controlled return to the exact original idle. Feet remain at their original anchors, with moderated hip lowering and backward shift, stable limb bend interpolation, clamped decorative limb solve and smooth idle seam. This is not a gameplay stance or movement implementation: no production scene, input, character control, motion rule, combat behavior or weapon was added or modified. The artificially translated root in the regression test is only to establish that the decorative component does not own the caller's transform.

## Actual measurements

Hidden Unity 6000.3.31f1 batch mode, D3D11 Radeon RX 570, BelowNormal priority, two job workers. Same original characters, floor material and side/high cameras as initial draft. Final presentation uses stationary controls and candidates rather than the initial illustrative root translation. The existing floor surface is at -0.012m. The final capture runs deterministic pose samples at 60Hz and bakes each model's visible mesh every third sample (20Hz); minimum mesh height is the minimum measured vertex Y. Original draft mesh minima sampled four keyframes per camera, so the final test has wider coverage. Joint steps are maximum local quaternion angle change per adjacent 60Hz sample; they are not real-time FPS benchmarks.

| Metric | Ethan draft | Ethan refined | Claire draft | Claire refined |
|---|---:|---:|---:|---:|
| Minimum visible mesh Y (m) | -0.08680 | -0.00842 | -0.06645 | -0.00729 |
| Minimum knee marker Y (m) | -0.02832 | 0.35534 | -0.02802 | 0.32297 |
| Minimum foot ball Y (m) | -0.01929 | 0.00747 | -0.01319 | 0.01032 |
| Peak joint delta (degrees per 60Hz sample) | 33.18 | 6.21 | 30.53 | 6.05 |
| Model root error (m) | 0 | 0 | 0 | 0 |

Both refined meshes stayed above the display floor at all sampled bake points (at least 3.58 mm / 4.71 mm clearance). Peak joint step fell by about 81% / 80% and passed the new <10 degree test assertion. The approved rig and triangle budgets remain intact: Ethan 53 bones, 20,426 near / 9,733 far triangles; Claire 53 bones, 21,665 near / 10,950 far. Still images from descent, low pose and rise inspected; decoded movie side/high comparison frames also inspected. This verifies the specific original floor penetration and abrupt-pose defects in the chosen stationary art study, not all possible animation or clothing intersections.

Art PlayMode regression: **59 passed, 0 failed, 1 skipped** (61.2838588 s); ART58 test passed (0.373603 s), with added hand/knee/ball height and peak joint assertions, and prior root invariant/exact idle recovery. The one skipped test is the separate GPU-only art diagnostic. Test logs and XML are local evidence: `art58-refined-tests.log`, `TestResults/TFART58-refined.xml`, `art58-refined-movie.log`.

## Art evidence

`Seated_Pose_Comparison.mp4`: 160 actual Unity-rendered frames, H.264 1280x720, 20 fps, 8.0 s, silent, 4 s side and 4 s high view. Full decode exit 0. Eight 1920x1080 stills are included. Original draft comparison is retained in `Draft_Side_120.png`, `draft_motion_metrics.json`, and `README_DRAFT.md`; complete original source and render material were copied to ignored local `TestResults/TFART58Original` before refinement.

Reproduce from the existing art project using hidden Unity executeMethod `TaskForce.Art.CompareBodies.Capture17.CaptureFloor58Movie`; then run `py -3.13 ArtPipeline/TF-ART-58/labels.py` (existing Pillow); use ffmpeg at 20fps with label_side.png for t<4 and label_rts.png for t>=4. Encode H.264 yuv420p, 160 frames, no audio. Existing local Segoe UI font is rendered into labels and not shipped.

The Unity batch render incidentally reserialized `Game/ProjectSettings/QualitySettings.asset`; the unrelated working-tree diff is intentionally left untouched and excluded from this art commit. No OS settings, package, engine version, or production integration changed. Prototype requires user review; the original rejected draft was not accepted or published as an animation.
