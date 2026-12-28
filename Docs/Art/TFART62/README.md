# TF-ART-62 - Original ordinary idle / stationary turn / walk visual study

Standalone capture-only visual comparison using the existing approved ART60 Ethan51 and Claire26 characters. No new body, clothing, gear, model, rig, animation controller, world-movement rule, weapon, combat, tactical movement, or gameplay integration. The turn is original hand-authored decorative pose interpolation; existing licensed ordinary idle and walk clips are unchanged. No new motion reference, third-party assets or providers. The existing jog clip is retained but not used in this reel.

## A/B comparison

The artificial control group rotates its original idle pose rigidly under an externally supplied model-root orientation. The candidate follows **the exact same external root position and orientation** (a smooth illustrative 70-degree rotation while stationary), but introduces a small weight shift, two sequential ordinary foot lifts/placements, planted-foot anchor preservation, and mild head/pelvis variation. It ends at the exact original idle joint pose. Both then use the **same** pre-existing phase-aware ordinary walk transition and illustrative path, with the same original walk and stop timing. This is not footage of a gameplay controller, not a new locomotion system, and not real-world movement instruction.

Actual pose sampling at 60Hz. During each nominal planted interval (before and after each foot lift), compare the original foot-ball bone marker to the anchor at that foot's corresponding starting/final orientation. The time windows are **identical** for the baseline and candidate. Maximum marker error measures decorative foot-ball anchor drift only, not the whole physical foot or friction. Baked visible mesh heights were sampled at 20Hz plus keyframes across both views, on a neutral presentation floor at Y=-0.012m.

| Metric | Ethan rigid | Ethan planted | Claire rigid | Claire planted |
|---|---:|---:|---:|---:|
| Max plant marker error (m) | 0.12212279 | 0.000000612 | 0.11154052 | 0.000000466 |
| Minimum foot-ball marker Y (m, turn) | 0.01377938 | 0.01377882 | 0.01611415 | 0.01611375 |
| Minimum baked mesh Y (m, turn) | -0.00260195 | -0.00260220 | -0.00207312 | -0.00207354 |
| Peak local joint step (turn, degrees per 60Hz sample) | 0.0 | 3.7444 | 0.0 | 4.0765 |
| Peak local joint step (original walk/stop portion) | 14.5681 | 14.5681 | 15.0653 | 15.0653 |
| External root transform error (position / angle) | 0 / 0 | 0 / 0 | 0 / 0 | 0 / 0 |

The chosen planted marker error drops from about 12.2/11.2 cm to sub-micrometre numerical error by construction of the decorative solve; this is not a biomechanical accuracy claim. Candidate visible meshes remain above the display floor at all sampled turn bake points. The rigid local-angle peak is zero because the control poses do not move relative to their rotating roots; this is not a naturalness advantage. Candidate controlled bend/settle is more visible at the closer view; at high RTS size the change is subtle but the feet no longer merely swivel around the center with the rigid idle. The existing walking blend peak and path remain unchanged, so this does not improve walk foot planting or prove full-body collision, balance, other rotation angles, interrupted turn, slope, reverse turning or real gameplay locomotion. No production testing or human-movement fidelity claim.

## Geometry and actual render

Same 53-bone original rigs in both A/B variants, Ethan near/far 20,538 / 9,844 triangles, 3 visible skins, 25 unique visible materials; Claire 21,665 / 10,950 triangles, 3 visible skins, 27 materials. No geometry or material change. Only visible active skin renderers included through temporary capture-only BakeMesh proxies. Both variants share the same original material resources in each character comparison.

Hidden BelowNormal Unity 6000.3.31f1 URP D3D11 Radeon RX 570, two job workers. `Turn_Pose_Comparison.mp4`: 144 individually rendered frames, 1280x720, 20fps, 7.2s H264, silent, 3.6s high view then 3.6s closer view, four side-by-side actors. Full decode exit 0, ffprobe confirms frame count, dimensions and duration; no audio stream. Actual rendered stills Close_051/079/150 and RTS_051/079/150 are 1920x1080. Labeled decoded video frames at 0.85s, 4.45s, 4.92s and 6.1s inspected; same root, body, floor and camera per comparison, with visible lifted step / flex. Per-render sample capture time mean 71.1174ms, p95 84.7850ms, including one presentation sample, BakeMesh, offscreen readback and PNG write (the other two intermediate 60Hz pose samples are outside these per-frame timings). No live player FPS or isolated GPU time claim.

Full art PlayMode regression **63 passed, 0 failed, 1 skipped** (64.3191804s); ART62 dedicated test passed (0.554407s), checks same externally owned root transform, original 53 bones, exact source idle return, original walk/jog clips, contact improvement, positive marker height and <15-degree peak joint changes. Separate GPU-only diagnostic skipped in nographics. First render attempt exposed an absent legacy ComparisonGaitPreview component on one newer actor; optional component guard fixed, no source actor change. Final successful capture uses only the approved visible active skins.

Reproduce with hidden Unity `TaskForce.Art.CompareBodies.Capture17.CaptureTurn62`, then `py -3.13 ArtPipeline/TF-ART-62/labels.py` using existing Pillow. Encode 144 frames at 20fps, overlay RTS label for first 3.6sec and close label thereafter, H264 yuv420p, no audio. Original files preserved. Evidence: `TestResults/TFART62.xml`, `art62-tests.log`, `art62-movie.log` (local). The unrelated earlier Unity-generated `QualitySettings.asset` difference remains excluded and untouched. No OS/engine/package changes, no active desktop interaction.
