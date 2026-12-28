# TF-ART-54 — Static silhouette rendering diagnostic

A bounded editor offscreen diagnostic, **not a live game or NPC performance test**. No production scene, combat, navigation, animation or game logic is involved. The camera faces a 50×50 grid of static visual cards (not a world/ground simulation), with reproducible shuffled occupancy (seed 54001). Each card reuses the original ART48 Runner or ART49 Hound opaque alpha-clipped atlas and a direction mesh; Hound uses the first pose. No asset modification, instancing optimization, skinned bodies, lights/shadows, ground, HUD, overdraw between cards or post-processing added. All 2,500 allocated GameObjects remain resident; active subsets are 300/500/1000/2500. Six warm requests and 24 measured requests per condition. A one-pixel synchronous readback after each request bounds queued rendering; measured separately. Full-image readback and PNG encoding occur out of timing. Frustum AABB check plus distinct non-background pixel in each disjoint projected cell verifies visible cards. The tiny cards are deliberately far-view sized.

Actual Windows Unity 6000.3.31f1, Radeon RX 570 4074 MB D3D11, Ryzen 5 5600, hidden BelowNormal batch, no user desktop. Same 16 meshes/2 shared materials, 2 triangles/visual card. Combined atlas raw base mip 1.5 MiB (about 2 MiB all mips). These are renderer components, not measured draw-call counts.

| Resolution | Visible | CPU submission mean / p95 / p99 (ms) | One-pixel readback mean (ms) |
|---|---:|---:|---:|
|1920×1080|300|0.757 / 0.992 / 0.999|0.916|
|1920×1080|500|0.844 / 0.910 / 0.932|0.947|
|1920×1080|1000|1.439 / 1.970 / 2.157|0.966|
|1920×1080|2500|2.367 / 2.713 / 2.980|0.978|
|2560×1440|300|1.047 / 1.471 / 1.815|1.199|
|2560×1440|500|0.998 / 1.247 / 1.326|1.139|
|2560×1440|1000|1.240 / 1.367 / 1.475|0.998|
|2560×1440|2500|2.572 / 3.690 / 4.504|0.922|

All eight conditions had exact active/frustum/pixel-cell agreement. All samples measured zero current managed-thread allocated bytes and zero collections in these windows; this does not prove zero allocations on other threads or outside the sample. Unity Profiler total allocated ~191.5–196.7 MiB, reserved ~478.9 MiB, and Mono used ~575–654 MiB across conditions; those are editor-wide reported metrics with different accounting, not per-card allocation or VRAM. GPU standalone timing and FPS **N/A**: no valid live player frame sample. CPU measurements are request wall-clock submission timing, not GPU or end-to-end gameplay. P99 with 24 observations is effectively the maximum and is not a robust long-running percentile. Small non-monotonic results reflect ordinary short-run variation. No near/far skinned mix was included to preserve a controlled, bounded test; no production performance capacity inferred.

Reproduce using hidden Unity batch D3D11 executeMethod TaskForce.Art.CompareBodies.Capture17.CaptureBillboards54. Full measured data in measurements.json, original actual FHD/QHD captures in Grid_*.png.

Existing TaskForce.Art PlayMode regression: 56/56 passed.
