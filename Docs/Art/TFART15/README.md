# TF-ART-15 - original ambient locomotion presentation

Isolated graphics-only scene cloned from ART14. No production gameplay, movement speed, navigation, parkour, collision, equipment functionality, tactical motion, actual tools or weapon behavior changes. Reuses the actual fitted Ethan/Claire artifacts, original 22-bone rig and original existing idle/walk/run clips. Four human actors have phase-offset ambient gestures and two have continuous strolling/jogging test routes. Five infected, original static scene, lighting, camera, ART08 batching and ART09 distance mesh definitions unchanged.

AmbientMotionPreview samples the existing authored skeletal clips and blends local transforms with a continuous eased cadence; head/neck/spine apply small original independent idle gestures (casual look and breathing/weight shift), no new combat action. The foot in the current contact interval is held in world space by bounded root correction, with airborne movement preserved. This is an isolated low-count presentation experiment, not an optimized production animation controller, pathfinding implementation or movement acceleration rule. Previous existing Animator clip/rig and cosmetic/face slot assets aren't replaced.

## Deterministic 60 Hz two-pilot measurements

| Metric | Ethan (stroll) | Claire (jog) |
|---|---:|---:|
| Travel during 8s fixture | 1.956 m | 3.080 m |
| Support foot samples / new anchors | 298 / 9 | 298 / 10 |
| Max selected planted ankle anchor residual | 0.000000015 m | 0.000000954 m |
| Max other foot horizontal frame delta in double contact | 0.02466 m | 0.02615 m |
| Max root frame delta | 0.01322 m | 0.02824 m |
| Max relative bone rotation change per 60Hz step | 6.92 degrees | 13.42 degrees |
| Max longitudinal ankle separation | 0.3477 m | 0.5175 m |
| Max ankle lift relative to rest | 0.0862 m | 0.1280 m |
| Lowest ankle relative to reference | -0.0043 m | -0.0101 m |
| Minimum hand to torso-bone distance | 0.3320 m | 0.3122 m |

The foot-anchor residual measures only selected supported ankle horizontal lock, not both feet or the complete boot surface. Double-contact foot movement and small vertical ankle offsets remain. Hand/torso bone clearance is a proxy, not full triangle intersection; decoded pictures show no major hand/boot/ground clipping in the flat road fixture, but fine cuff/glove geometry is still prototype and arbitrary terrain, dynamic collision, finger animations and all mesh intersections remain unverified. No FPS claim.

## Real Unity rendering

The 8-second silent 1920x1080/24fps H.264 file Unity_Motion_8s.mp4 is 192 actual frames rendered by Unity 6000.3.31f1 URP on Radeon RX 570 D3D11. No audio track and no generated-image or Blender concept video. Camera is lifted and follows the average position of the two pilots on a flat road; diagnostic actor positions and armor/hood are capture-only. The edit-mode Unity direct render request had stale skinning between frames, so the capture uses actual animated SkinnedMeshRenderer.BakeMesh geometry on temporary aligned render proxies, verifies their 1.7-1.8m dimensions, and renders each frame with actual Unity GPU lighting. These render-only proxies are never saved or used at runtime. Visual movement in decoded video contact sheet and 1080p stills verified. Not a live-player performance benchmark.
- Unity_Motion_8s.mp4, Motion_ContactSheet.png (decoded 1 fps thumbnails)
- ART15_Walk.png and ART15_Jog.png (real baked stride poses)
- ART15_Pose_016/060/096/168.png (timed diagnostic views)
- ART14_RTS.png and ART15_RTS.png (same elevated camera and lighting; no new environment or mesh changes, same scene layout).

Open Assets/TaskForce/Art/TFART15/TFART15_Preview.unity in graphics worktree; Enter Play for ambient-motion fixture. Build menu "Task Force/Art/Build TF-ART-15 calm movement"; Capture15.Capture generates real render frames to ignored TestResults/art15-frames and stills. Encode the 192 frames with ffmpeg -framerate 24 -i TestResults/art15-frames/frame_%03d.png -c:v libx264 -pix_fmt yuv420p -an Docs/Art/TFART15/Unity_Motion_8s.mp4.

Unity PlayMode: all 17/17 art tests pass (37.393 s); new scene regression exercises both 60Hz routes, four zero-root-drift idle variants, actual contact/stride/rotation bounds, gear and face style, LOD transitions preserve pose, 29 visible skin and 44 static renderers. Existing geometry and texture licenses unchanged; original user-approved local source only. No actual on-screen GPU frame timing or full-map load testing. For a production implementation, replace per-step multiple clip sampling with an efficient Animator/Playable blend path and profile on the target PC before merge.
