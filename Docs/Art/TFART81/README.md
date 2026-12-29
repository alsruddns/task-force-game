# ART81 — Cloud-only Claire kneel / rise animation candidate

This is an original, isolated character acting study, separate from the paused ART80 two-avatar revival. It uses the existing original ART26 Claire rig/wardrobe FBX (commit 6ab5fda), with an ordinary stationary kneel, brief hold and return to stand. The FBX portable route avoided the Blender 5.3 / 4.3 native blend compatibility issue. No weapons, actual clinical procedure, real-world medical device operation, attacking, Unity component or production integration.

- Source: Game/Assets/TaskForce/Art/TFART26/Models/MPFB_Claire_Comparison.fbx; 6,753,532 bytes; SHA-256 688d38e11d93221e83b6c8515cd5343a653e15ecdb081e13080a210cb5116430.
- Cloud Blender 4.3.2 CPU, 2 threads, 16 samples. This build did not support denoising; disabled it, so a small amount of grain is visible.
- 53-bone rig successfully imported, source action authored at 30fps, frames 1–85; 29 pose samples. The saved Blender project reopened successfully with the same rig/CPU settings; pelvis rest head positions at frames 1 and 85 identical, frame 35 clearly lower.
- At sampled authored poses evaluated visible mesh min clearance was approximately +6 mm, with world-space pelvis range 0.551–0.851 m. This is only a sampled review-floor observation; no guarantee of continuous contact, clipping-free animation, perfect biomechanics or game performance.
- 22 actual 320×320 renders, six representative frames in ART81_Cloud_Kneel_Review.png; visually inspected. Silent H.264 640×500, 8fps, 30 frames (includes title/hold), 3.75 seconds; decode PASS. See checks.json for numeric evidence.
- No Windows rendering, Blender, Unity, GPU or foreground application use. The reviewed results were copied back to this separate art worktree and no production files are changed. ART80 remains paused and separate.
- The raw candidate blend and previews are included as small binary art assets under the usual ArtPipeline and Docs/Art conventions. All files are candidates pending user review, not imported or approved production animations.

## Reproduce (cloud or other compatible environment)

Run Blender 4.3.2 or compatible CPU build in background with arguments: blender -b --threads 2 --python ArtPipeline/TF-ART-81/build.py -- SOURCE_FBX OUTPUT_DIRECTORY. The source and output paths now use explicit arguments for portability; original render content and animation are unchanged. This produces a standalone .blend, individual rendered source frames and checks.json in the selected output directory.

Run compose.py OUTPUT_DIRECTORY [DEJAVU_FONT_DIRECTORY] with local Pillow, ffmpeg and ffprobe to make the silent video, contact sheet and verification report. Do not run on the user's busy PC; this is a cloud previsualization workflow, not runtime animation.

The motion still needs art direction for natural timing, foot contact, weight shift and wardrobe interactions. Integrating this candidate with the two-avatar ART80 scene, final skill timing, gameplay and runtime performance remain unverified.
