# TF-ART-55 — Opt-in visual animation clock

Isolated art-only candidate for a stable looping presentation Animator on ART48/49 silhouette previews. Default OFF. Nothing in actual game or any existing art scene, controller, rig, mesh, atlas or LOD is edited. This is not an NPC, combat behavior or gameplay timing change. It is intentionally not a general Animator optimization.

When the ART48/49 picture tier is active and its picture renderer visible, an explicitly configured visual-only animator can be temporarily disabled. It stores the current state hash, normalized loop phase, rate and a supplied visual-time stamp. On return the original controller state is played at the phase corresponding to elapsed visual time; Update(0) evaluates that pose before rendering. The normal Animator remains unchanged with the feature off. It rejects invalid, disabled, nonloop, transition, multilayer, root-motion and unsupported update-mode sources. Only stable single-clip loop animation was evaluated; it does not support arbitrary state transitions, events, root motion, runtime speed changes, gameplay logic, or layered animation. Original ART48/49 picture visibility restoration and direction selection are unmodified. There is still an existing image-to-model appearance discontinuity; this change addresses phase, not that silhouette pop.

## Actual Windows Unity test

Unity 6000.3.31f1, Radeon RX570 D3D11, Ryzen 5 5600. Hidden BelowNormal PlayMode test with 16 display-only clones per species, 8 baseline/8 gated. Each pair starts at an identical loop phase. All 16 show the existing ultra card and none show skin during the hidden tier. Eight original baseline Animators are deliberately AlwaysAnimate and explicitly updated; eight gated are disabled. Ninety 1/60s manual steps, same 1.5s elapsed, then explicit ART48/49 pixel-height threshold restoration. This is an isolated manual CPU microbenchmark, not Unity automatic scheduling, render thread, game FPS or 2,500-character extrapolation. The baseline represents explicit always-animated updates; Unity's own Animator culling may reduce real baseline cost and was not compared. No dedicated warmup separate from initialization, so short-sample CPU measurements are illustrative. Source poses and root positions are compared after restoration. Four actual 1920x1080 screenshots show ultra and restored models (top two rows resumed, bottom two continuously evaluated), using a fixed render camera per tier. Far images are intentionally tiny due to distance. D3D11 diagnostic 1/1 passed.

| Model | 8 baseline Update mean/p95 ms | 8 gated Tick mean/p95 ms | max phase delta (cycles) | max bone angle / position delta |
|---|---:|---:|---:|---:|
| Runner | .07410 / .11350 | .00138 / .00270 | .00000042 | .000000° / .00000000m |
| Hound | .09625 / .13170 | .00164 / .00220 | .00000102 | .000000° / .00000000m |

Both pairs restore original skin visibility and near mesh, unchanged root positions and controller. LOD geometry unchanged: Runner 10,821/4,492/2 triangles; Hound 11,096/5,816/2 triangles. Original bones 22/17; atlas and materials unchanged. Candidate adds only per-instance component and saved state fields; incremental memory and automatic frame timing not measured, GPU time/FPS N/A. Actual transition animation and real camera zoom are not a continuous recording; canonical threshold entry/exit and resulting poses verified. Explicitly test opt-out returning to original enabled Animator behavior. No production changes or integration.

Reproduce diagnostic with TFART55_DIAGNOSTIC=1, hidden D3D11 PlayMode filter TaskForce.Art.DistancePreview.Tests.Art55PlayMode. The normal regression runs without diagnostic captures.

Existing TaskForce.Art PlayMode regression: 57/57 passed. Entry/exit reactivation cost is not included in the steady suspended-tick comparison.
