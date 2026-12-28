# TF-ART-15B - actual human mocap ordinary locomotion rework

The owner rejected ART15 as rigid, unnatural walking with arms tight to the body. This is the scoped replacement art proof; original ART15 remains unchanged for comparison, ART16 monster work was paused before any file change. Existing ART14 Ethan/Claire body, garments, appearance slots, lighting, batching, LOD and 22-bone skeleton stay in use. No gameplay movement logic/acceleration, pathfinding, combat action, weapons or production integration changes.

## Source and technical approach

Actual ordinary human walking and running captures, not simulated sinusoidal gait: Carnegie Mellon University Graphics Lab source motions 08_01 and 09_01. CMU permits motion in commercial products but prohibits direct resale even converted. The original binary server timed out, so the project used the documented CodePawl skeleton-only GLB conversion that keeps original CMU joint rotations at 60Hz, explicitly LicenseRef-CMU-Mocap. The local retarget uses only those captured joint rotations and positions, **not** the Quaternius character or external model textures. Full URLs, SHA256 hashes, source frames and terms in mocap_provenance.json. Raw GLBs are outside this repository.
- Source matching gait-cycle boundaries (walk frames 42..103 at 60Hz, 1.0167s; jog frames 5..49, 0.7333s) chosen for matching rotations; source translation detrending and seam easing, natural source shoulder/pelvis/torso/head motion, observed arm and elbow rotation, foot roll, toe trajectories.
- Retarget to existing GNM skeleton with arm direction/rest pose alignment, 9.7/13.2deg modest shoulder abduction correction for bulky garments, limit excessive elbow flex and prevent knee-plane polarity flipping at extension. Source lower leg IK with raised neutral pelvis and reach-adaptive correction. Retargeted target source project-specific clips NaturalWalk and NaturalJog. No captured finger motion; current static fingers still an art limitation.
- Original Blender source ArtPipeline/TF-ART-15B/Ethan_Mocap_Walk.blend contains the project-specific derived animations and original clothed GNM mesh. retarget_mocap.py reproducibly generates them from already provided local inputs. Animation-only FBX RetargetedLocomotion.fbx, copied Unity animation bindings matched by exact bone names onto existing ART14 models: 220 curves, 22 bones each. Unity tested actual original skinned garment deformation, .808/.729m maximum vertex displacement across samples.
- Isolated scene Game/Assets/TaskForce/Art/TFART15B/TFART15B_Preview.unity. Same existing Art15 scene, two new presentation locomotion actors, four earlier ambient and five infected unchanged. Existing visual equipment and distant mesh definitions preserved. Phase-offset actors, actual source stride-coupled ground speed and smooth start/stop. Support correction bounded rather than constant ankle lock. Source fast run slowed to 70% for jogging. This runtime art fixture samples multiple clips; use an optimized Animator/Playable solution and profile before production integration.

## Actual body motion metrics (60Hz deterministic art-only)

| Measure | Ethan walk | Claire walk/jog |
|---|---:|---:|
| Max stride, ankle longitudinal separation | 0.667m | 0.723m |
| Max upper-arm forward/back displacement | 0.141m | 0.178m |
| Min hand lateral distance from spine center | 0.227m | 0.141m |
| Max elbow flex | 66.5deg | 96.1deg |
| Max joint-angle delta per 60Hz sample | 12.42deg | 13.08deg |
| Max root step | 0.02985m | 0.04829m |
| Max supporting toe movement per sample | 0.03398m | 0.04183m |
| Lowest toe vs reference | -0.02505m | -0.01814m |
| Total art route progress over 8s | 7.207m | 8.812m |
| Ground contact samples | 326 | 284 |

Older ART15 stride measured 0.348/0.517m; new actual measured movement has materially larger alternating stride and arm swing, and much clearer elbow motion. Knee flips in early mocap retarget pass (35.5deg/frame) corrected (12-13deg/frame final). This is not a full mesh-intersection or gait-science result. Residual contact sliding still exists; shoulders/wrists/knee garments, both foot roll and human motion need artist/user review. The model remains low-poly and some flexed passing poses remain slightly crouched. We do not claim perfectly realistic human movement or actual game frame timing. User acceptance of the improved visual is the next gate.

## Actual Unity visual artifacts

Real Unity URP D3D11, RX570. Captured direct offscreen RenderTexture, -batchmode, hidden window. Actual skin-deformation BakeMesh on temporary capture-only proxies (never persisted) avoids stale edit-mode draw skinning between frames. Close side and three-quarter camera matched same Ethan, same garment/hood, environment and lighting; normalized phase 0.28 for each old/new clip (not exact same foot-contact target). New video shows Ethan and Claire with staggered natural walk, Claire transitioned to jog, gradual camera from side to elevated three-quarter, then settle. The recording route is capture-only flat road and does not change the art-only scene or gameplay.
- Mocap_Motion_8s.mp4 (8.000s H.264, 1080p24, 192 frames, no audio; contact sheet decoded and inspected)
- Old_Walk_Side.png / Mocap_Walk_Side.png, Old_Walk_Quarter.png / Mocap_Walk_Quarter.png
- Mocap_Pose_054/083/110/130/170.png; Motion_ContactSheet.png; ART15_RTS.png / ART15B_RTS.png for same elevated lighting/camera.
- Actual visible silhouette improvement and separation of the arms in captured stride poses, not just numeric anchors. No foreground GUI, visible player, real hardware frame timing or production playtest.

Reproduction: locally fetch only the two permitted skeleton-only inputs described in mocap_provenance.json; use Blender -b retarget script with repository root and local input folder. Unity menu Task Force/Art/Build TF-ART-15B mocap locomotion creates new animation-only bindings and scene, Capture15B.Capture produces actual offscreen frames in ignored TestResults/art15b-frames and stills. Encode frames 000..191 at 24fps as H.264 yuv420p no audio; see video_metadata.json.
Final regression: 18/18 Unity PlayMode pass (41.560s), including actual clip binding, skin deformation, LOD transitions, gear and hood switching, stride/joint/hand/foot metrics and unchanged static renderer count. All final executions use hidden background processes; no player/desktop interaction or FPS claim.
