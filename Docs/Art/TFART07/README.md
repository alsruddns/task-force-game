# TF-ART-07 - original grounded character locomotion

## Art and animation
Existing original GNM-derived 22-bone Ethan and non-gory infected rigs, clothed models, materials and gear retained, including face hood/goggles and swappable slots. No new geometry, external asset, music/audio, or game mechanics. Authored three new original non-tactical motions using a two-bone leg solve and baked pose curves:
- Idle 4.0 s: modest weight shift, restrained torso breathing, feet held stationary.
- Walk 1.1 s: steady stance sweep, swing ankle lift, shoulder/torso counter rotation and restrained arms.
- Run 0.767 s: faster cycle, stronger arm and leg swing, brief aerial phase, upper-body lean. Existing original Attack and Hit visual gestures retained (5 clips total).
All cycles loop; this is a procedural art prototype, not motion capture, not actual tactical movement guidance or gameplay movement rules.

## Actual render deliverables
RTS_Motion_Preview.png: actual 1920x1080 art render in the existing ART06 environment at the same high-quarter camera, using the new clips. Rifleman_Ethan_Idle/Walk/Run.png and Infected_Grunt_Idle/Walk/Run.png are actual diagnostic Blender poses. Motion_Proof_6s.mp4: actual 90 rendered frames, 720x480 at 15 FPS, silent H.264, 6.0 s. Separate studio camera and floor marks reveal actor translation; staged idle -> walk -> run -> idle with short pose blends. Visually inspected four representative source frames and actual encoded duration. Studio shadow/brightness changes as actor traverses the scene; character shape/lower limbs remain visible. No AI concept or live Map01/Unity GUI video.

## Geometry and FBX results
Human: 67 mesh parts, 25,913 triangles over all alternate cosmetic groups; heavy/hood visible config 44 parts, 20,001 triangles. Infected: 23 parts/13,009 triangles. Same geometry as prior ART05/03, 22 bones each; imported skin deformation and prior gear/material unchanged. New FBX models are approx 3.3 MB and 2.0 MB respectively; no new textures. Actual Blender FBX roundtrip (fbx_roundtrip.json) verifies five clips per rig, nonzero deforming vertices, cycle closure 0 at sample precision. Idle ankle drift <0.000001 m, walk/run stance ankle height variation about 0.000001 m in baked samples; walk swing about .085 m and run about .134 m. Leg-target fit in authored clips <=0.001902 m. These are ankle trajectory metrics, not contact-surface or biomechanical certification. Rig/model limits remain visible near boot cuffs/knee panels, fingers/held prop. Full foot sole contact, toe roll, garment motion, authentic run weight/timing, retargeted capture and final production animations need further art work.

## Actual Unity preview and tests
Open Game/Assets/TaskForce/Art/TFART07/TFART07_Preview.unity in the separate graphics worktree. Scene is a copy of the actual ART06 preview with unchanged environment, lighting/CC0 textures and 11 existing character instances regenerated with the new clips. No gameplay scene changes. Preview Animator has visual Speed parameter thresholds Idle 0/Walk 1/Run 2; no game movement stats or root motion. A presentation-only short straight route for three actors transitions with damping, small yaw interpolation (not a bespoke turn clip) and selected horizontal planted-foot anchor correction; other eight actors idle. Actor stops at bounded distance; no navigation, combat simulation or gameplay state changes.
- Unity headless import verified actual 22-bone rigs, all 5 clips, three loop closures 0, nonzero skinned deformation, preserved hood and armor.
- Art Play Mode regression 9/9 passed, 15.47s, actual ART07 scene and prior ART02-06. Two walkers each 1.450 m and runner 2.250 m, peak visual blend 1/2, 20-degree smooth yaw, stopped, selected horizontal plant residual 0.000000 m at log precision in 5,045/3,196 samples. This quantifies the selected ankle-lock behavior only, not both-foot or whole gait naturalness. Tests also verify gear/hood and retained visual reaction transition.
- No actual GUI screenshot or hardware FPS benchmark, crowded movement/LOD or live Map01 integration tested. Existing 104 environment modules and 61,990 environment triangles unchanged.

## Reproduction
Blender 5.3.1 background scripts: build_motion.py, verify_motion.py, measure_geometry.py, render_rts_motion.py with repository path after --. Copy generated *_Motion.fbx into Game/Assets/TaskForce/Art/TFART07 (keep .meta). Unity 6000.3.31f1 -batchmode -nographics -executeMethod TaskForce.Art.MotionPreview.TfArt07Import.Build, graphics-only project. Test filter TaskForce.Art. For video use render_motion_video.py with absolute repo and empty temp output directory; ffmpeg -framerate 15 -i frame_%03d.png -c:v libx264 -crf 19 -pix_fmt yuv420p -movflags +faststart -an Motion_Proof_6s.mp4. No temporary frames committed.

Existing GNM Apache 2.0 and Poly Haven CC0 provenance retained; no new third-party assets.
