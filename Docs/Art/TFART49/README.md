# TF-ART-49 — optional ultra-distance Hound pose samples

Independent visual-only fixture cloned from approved ART29. Same original Mutant Hound near/far meshes (11,096/5,816 triangles), 17 bones, original ordinary ContactWalk animation and model surfaces remain intact. No change to ART48 or production, actual object positions, gameplay, visibility or simulation.

## Original atlas

Actual Unity RX570 D3D11 paired black/white matte renders at eight high-quarter directions, sampled at 12.5% and 62.5% of the existing ordinary walk clip. 32 matte images, 192², processed by original Python source into 16 distinct padded 96² interiors in 512² RGBA atlas (128² cells, 16px padding). All 16 alpha bounds inside interiors; unique hashes recorded. Base RGBA32 1 MiB, full mip chain ~1.33 MiB before Unity overhead, PNG 82,533 bytes. Original same-direction static alternative could use 512×256/~512 KiB base atlas; two poses double atlas footprint rather than per-actor memory. One shared material and 16 shared quad meshes, exactly one active renderer/4 vertices/2 triangles. 5,816 to 2 triangles is 99.966% reduction in submitted geometry for this visual tier only, not measured performance.

Display-only camera-projected art height hysteresis (<14px entry, >17px exit); eight nearest angles, optional 0.8-second held samples from 1.6-second existing clip. Default static (animation option OFF). Existing animator keeps running; no CPU savings or true dynamic pose response claimed. Exact original enabled state restored on exit/disable. No colliders. Separate art test fixture only.

## Proof and decision

Actual same 1920×1080 camera/actor positions, original far versus ultra on two source poses, half-size 48 intended ultra and 6 diagnostic enlargement. 64px crop at intended distance (unscaled insert in comparison) has 73 pixels with max-channel pose delta >8 for far and 36 for optional silhouette. Pose change is visibly modest; coarsely sampled two-pose silhouette looks like alternating side shapes, not convincing walking. Quantized yaw and missing cast shadow differ from original; the larger diagnostic clearly exposes those differences. Consequently keep static default, do not adopt the animated option for production without a later visual evidence/cost review. Even static ultra needs wider visual acceptance; far remains the higher quality source.

Hound_Comparison.jpg and Directions_Two_Poses.jpg use actual original renders. Pose_Comparison.mp4 is a silent 3.2-second 1280×720 comparison of fixed camera samples held 0.8s; not a new continuous animation recording, simulated motion or gameplay footage. Decoded successfully, video-only. Sources in ArtPipeline/TF-ART-49; actual 8 matched full FHD images retained. No production integration or measured live GPU/FPS, CPU, 2,500/10,693 population result.

Target test verifies original mesh/rig and animation controller, all 16 shared quad selections, static default, thresholds, restoration of both enabled and disabled original renderer state, unchanged bones/position, no collider.

Full art PlayMode 52/52 passed (TFART49.xml).
