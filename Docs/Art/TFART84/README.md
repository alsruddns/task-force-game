# ART84 — Focused two-avatar contact and rise refinement

Separate cloud-only visual candidate derived from the saved ART83 scene. Existing original character geometry, abstract closed pouch and brief gold confirmation animation are retained; the refinements affect only decorative posing, pouch placement and timing. No clinical procedure, real-world device operation, weapons/combat/tactics, gameplay or Unity implementation.

## Matched-camera evidence and sampled metrics

The near camera, frame numbers, 320×320 review resolution, original studio floor and source assets match ART83. ART84_Matched_Contact_Review.png compares actual before/after render frames 25, 59 and 81. All are visually inspected. These are sample measurements of the visual scene, not clinical or physical simulation data.

| Measure | ART83 | ART84 |
|---|---:|---:|
| Seated trousers surface marker (pelvis-weighted vertices), min Z at frame 25 | 0.2407 m | 0.1075 m |
| Palm to pouch handle marker distance at placement frame 59 | 0.7144 m | 0.0260 m |
| Palm to pouch handle marker distance at pickup frame 99 | 0.7838 m | 0.0698 m |
| Rising pelvis proxy maximum vertical speed, frames 55–113, 15Hz | 0.8201 m/s | 0.5795 m/s |
| Rising pelvis proxy maximum absolute finite-difference vertical acceleration | 5.7620 m/s² | 1.1501 m/s² |

No claim of actual center-of-mass or physically accurate forces. The revised seat sits visibly lower; the closed pouch is on the same side as the reaching hand with a forward body lean instead of moving away from the hand. Source sample mesh minima +2 mm relative to origin for both avatars; display floor is -12 mm. Pouch bottom -10 mm when placed, approximately 2 mm above the floor. Full hand/foot/hip exact contact locks are not verified: seated trousers/hips and bent legs are still imperfect, wrist marker distance is not finger grasp, transient foot sliding/wardrobe intersections may remain. Final texture design is unchanged from ART83's explicit missing-map diffuse fallback. No new source assets or renderer installed.

## Output verification

- Original ART83 scene used directly; ART84 .blend reopened in cloud Blender 4.3.2, two animated 53-bone original rigs, source range 1–141, 30fps, CPU, no missing image references. Original style of gold strokes after the stand is unchanged.
- 29 new actual high-view and five same-camera near-view renders, Cycles CPU 2 threads, 12 samples; output grain expected (denoiser unsupported). High-view video is intentionally low-resolution and low-frame-rate for motion review.
- ART84_TwoAvatar_Refinement.mp4: silent 640×530 H.264, 35 frames, 6fps, 5.833 seconds, ffprobe and complete decode PASS. SHA256 02b1cb5a863eb53084af7e4a30a5801224e968c46821f59ee9cef9ac93e8b680.
- ART84_Matched_Contact_Review.png: actual ART83 vs ART84 near-camera frames, not synthetic illustrations.
- checks.json includes 71 before/after pose samples and computed marker/timing summary. No Unity integration, performance, or player controls are verified. ART82 Unity replay remains a separate prerequisite.

## Reproduce in the compatible cloud art environment

1. Blender background: blender -b --threads 2 --python ArtPipeline/TF-ART-84/refine.py -- ART83_BLEND OUTPUT_DIR. Writes separate revised .blend, 5 near review frames and before/after samples. Original source remains unchanged.
2. Blender background: blender -b --threads 2 --python ArtPipeline/TF-ART-84/render_motion.py -- ART84_BLEND OUTPUT_DIR.
3. Python: compose.py ART83_RENDER_DIRECTORY OUTPUT_DIR [DEJAVU_FONT_DIRECTORY] with Pillow and ffmpeg/ffprobe. ART83_RENDER_DIRECTORY must contain the five original near-camera frames from ART83 source/reproduction.

Only rendered candidate files and Git metadata were copied back to the graphics worktree. No Windows Blender/Unity/GPU or foreground access. Preserve prior ART80/81/82/83 and all existing dirty files.
