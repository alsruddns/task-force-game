# TF-ART-56 — Automatic presentation Animator culling comparison

This test-only fixture compares Unity's **existing** original settings against native visual culling and ART55. No production scene or code, model, controller, update mode, rig, atlas, LOD asset, game timer or behavior changed. ART55 default remains OFF. The test creates sixteen existing decorative rigs per species, reuses matched phases and cameras, and executes four conditions sequentially, not a 2,500-skinned-model test.

Actual hidden BelowNormal Windows Unity 6000.3.31f1 PlayMode, Radeon RX570 D3D11, Ryzen 5 5600. 1920×1080 offscreen target. Native original setting inspected as AlwaysAnimate/Normal. Four warm automatic frames at the near and ultra tiers, sixty automatic far frames (fixed visual elapsed 1.0s), then automatic camera zoom return and three frames before capture. All conditions had sixteen ultra pictures, zero visible skinned renderers at far, and sixteen visible skins at near. Original/Hound Walk and Runner Ambient clips unchanged. Each matched condition starts at the same loop phase. Only initial Play/Update(0) setup is explicit; subsequent frame sampling uses automatic engine evaluation. Original root motion is disabled only on fixture clones; no gameplay objects.

The real available Unity ProfilerRecorder marker **Animators.Update** yielded 60 positive samples for each native condition. ART55 returned no positive samples with sixteen automatically disabled visual Animators; zero numeric values in JSON for those rows are absent measurement placeholders, **not measured zero frame or total CPU cost**. The marker excludes other animation work, scripts, rendering and resume cost; short sequential editor samples are illustrative, not production FPS. Initial diagnostic tried legacy Animation.Update and had no samples; it was rerun once using the actual plural marker. No GPU or live FPS measurement.

| Model | Mode | Animator enabled at far | Animators.Update mean / p95 ms | hidden max bone angle change |
|---|---|---:|---:|---:|
| Runner | Original | 16 | .06580 / .08500 | 2.95554° |
| Runner | CullUpdateTransforms | 16 | .05625 / .06540 | 2.95554° |
| Runner | CullCompletely | 16 | .06498 / .09360 | 2.95554° |
| Runner | ART55 | 0 | N/A (0 positive samples) | 0° |
| Hound | Original | 16 | .07903 / .11310 | 52.47195° |
| Hound | CullUpdateTransforms | 16 | .06299 / .07310 | 52.47195° |
| Hound | CullCompletely | 16 | .05827 / .06600 | 52.47195° |
| Hound | ART55 | 0 | N/A (0 positive samples) | 0° |

All restored first-actor bone rotations agree with baseline to measured precision, and phase differences are 0 or below .00000119 cycles. Actual 1080p restored screenshots all pixel-identical to original for Runner and native Hound; ART55 Hound differs at 19 of 2,073,600 pixels. Visually inspected. No new geometry or materials; original near/far/ultra tiers unchanged.

**Recommendation:** keep ART55 opt-in/default OFF, not automatic integration. Native culling did not suppress hidden bone evaluation in these specific visible-billboard hierarchies; the picture renderer likely keeps the hierarchy considered visible, but that cause was not directly isolated. Native modes were simple and preserved phases but showed no bone-freeze evidence in this fixture, so cannot claim equivalent reduction. The custom fixed-loop clock demonstrated suspension and restoration, but its broader state/event handling, transition overhead and actual game performance remain unverified. If reconsidered later, also consider separating the visual billboard hierarchy from native skinned visibility before deciding. Do not change actual game Animator or gameplay behavior here.

Reproduce: TFART56_DIAGNOSTIC=1, hidden D3D11 PlayMode filter TaskForce.Art.DistancePreview.Tests.Art56PlayMode. Normal nographics regression intentionally skips this optional GPU-only diagnostic. Diagnostic pass 1/1.

Existing art regression: 57 passed, 0 failed, 1 intentional GPU-only skip; separate diagnostic passed.
