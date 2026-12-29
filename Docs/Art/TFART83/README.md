# ART83 — Cloud two-avatar support-motion previsualization candidate

A bounded, isolated art scene for ordinary character acting. It reuses the original ART26 Claire and Ethan portable FBX rigs (53 bones each) and the ART81 cloud kneel/rise study. Claire makes a short approach from the existing approved visual walk source, settles onto one knee, carries/places a closed abstract pouch beside herself and stands again. Ethan is seated low, shifts his weight, and rises. Three tiny gold graphic strokes appear only after the standing pose, in the understated ART78 visual style. No clinical procedure, medical-device operation, weapon/combat animation, gore, real-world tactics, gameplay, Unity integration or game timing is depicted.

## Actual checks

- Existing portable source meshes: Claire 53 selected components and Ethan 39, both original 53-bone rigs. Original asset hashes are in checks.json. The previous ART80/81/82 originals are untouched.
- Native .blend reopened on Blender 4.3.2: both animated 53-bone rigs, frame interval 1–141 at 30fps, CPU, no missing external image references.
- 36 high-view and 5 near-view actual renders (320×320, CPU two threads, 12 samples). No denoiser available; image grain is expected. Missing external FBX map references caused a pink initial draft, so the final candidate uses original material diffuse colors / original jacket color fallback on 13 affected preview-only materials. Final art textures are **not** verified.
- 71 authored source samples: both visible mesh minima approximately +6 mm relative to studio origin. Pouch bottom when placed +7 mm; display floor -12 mm. While carried, sampled left-hand marker-to-handle gap up to ~4 cm. Ethan pelvis already reaches standing plateau by frame 113; gold scale first visible at frame 121. These are marker/sample checks, not physical contact simulation.
- High/near review sheets visually inspected. The near view reveals initial seated Ethan still appears slightly lifted at the hip; pouch deliberately only approximate hand contact, feet may slide, and exact hand/foot/hip contact and clothing intersection checks are pending. This is not a finished natural-motion animation; refine articulation/contact and final art presentation before approval.
- Silent H.264 MP4: 640×530, 44 frames, 8fps, 5.5s including preview/end holds; ffprobe and full decode PASS. Video SHA256 9994e4fb0740b8c8912099d59daf0a8c070038df66d8688411067c6005777682.

## Outputs and reproduction

ArtPipeline/TF-ART-83/ART83_TwoAvatar_Candidate.blend is the portable original cloud scene with no production dependencies. Docs/Art/TFART83 contains review video, separate high/near sheets and checks. Sources/scripts preserved in this art branch only. No Windows renderer, GPU, Unity, or foreground application touched; the user PC received only the already rendered files and Git metadata.

On cloud with compatible Blender: blender -b --threads 2 --python ArtPipeline/TF-ART-83/build_scene.py -- CLAIRE_FBX ETHAN_FBX ART81_BLEND OUTPUT_DIR. Run compose.py OUTPUT_DIR [DEJAVU_FONT_DIR] using Pillow, ffmpeg/ffprobe to generate media/checks. Keep all output files separate from the production project.

The user-facing visual style remains a candidate. ART82 Unity handoff validation is still a separate prerequisite before engine animation use. No actual game FPS, interaction, skill implementation, production animation or final UI/effects is claimed.
