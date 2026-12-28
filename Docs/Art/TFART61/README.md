# TF-ART-61 - Integrated original art presentation (actual Unity, not gameplay)

A 14-second silent art reel from the existing independent ART60 fixture, compared with the earlier ART50 fixture. The approved ART51 original Ethan cloth, ART52 clinic facade/window/roof, ART53 ordinary static van and wooden prop appearance, ART59 original road and concrete surfaces, ART60 Claire/Raven cosmetic garment surfaces, and ART58 validated stationary generic seated / low-pose and rise are shown where visible. The existing eight original actors keep their ordinary idle/walk motion and 53-bone rigs. This is capture-only presentation code, no new scene or different production asset, no production map change, real gameplay, combat, weapons, tool functions or simulation. The prior ART50 illustrative feedback and data bars are deliberately omitted; only fixed VISUAL STUDY - NOT GAMEPLAY and day/night SAMPLE labels are shown. No music or audio.

## Actual Unity deliverables

| File | Format / size | Bytes |
|---|---|---:|
| `TaskForce_ART61_Visual_Demo.mp4` | H264, 1280x720, 20fps, 280 frames, 14.000s, silent | 1,108,192 |
| `ART61_Urban_Day.png` | 1920x1080 image, urban / clinic | 2,528,766 |
| `ART61_Low_Pose_Day.png` | 1920x1080 image, closer elevated group pose | 1,395,100 |
| `ART61_Harbor_Night.png` | 1920x1080 image, harbor at night | 1,995,053 |
| `ART50_vs_ART61_Same_Angle.jpg` | 1920x640 labelled split comparison from two FHD renders | 435,149 |
| `ART50_Before_Same_Angle.png` | 1920x1080 original ART50 matched source | 2,941,113 |

The 14s video uses four literal edit-only camera views: 0-4.5s urban high day with existing ordinary walk; 4.5-9.25s elevated closer view with Claire's stationary low pose and rise after ordinary gait settles; 9.25-11.5s urban high night; 11.5-14s harbor high night. No new animation controller, scene input or production actor behavior. The reference and current comparison use exactly the same high camera angle, orthographic size 15.5 and 2.15s pedestrian visual timeline; HUD roster hidden for both. The differences most apparent at high view are the muted asphalt/concrete contrast, clinic roof/window changes and van silhouette; individual fabric fold improvements are modest at this scale. The closer view makes the original character distinctions and generic silhouette change clearer. Remaining assets and overall composition are stylized prototypes, not final commercial visual fidelity or footage from the actual gameplay build.

## Verification and cost

Actual Unity 6000.3.31f1 URP D3D11 Radeon RX 570 batch capture, 2 job workers, BelowNormal hidden. 280 actual individually rendered 1280x720 frames, deterministic 60Hz decorative pose updates, 20fps output. ffprobe confirms 280 H264 frames and no audio stream; full decode exit 0. Decoded samples at 1.5s, 6.5s, 8.8s, 10.5s and 12.5s inspected. Both matched high-view stills and the three current representative stills were inspected.

| Metric | ART50 | ART61 |
|---|---:|---:|
| Environment renderers | 44 | 44 |
| Environment triangles | 67,775 | 72,483 |
| Environment submeshes | 192 | 196 |
| Environment shared materials | 48 | 53 |
| Visible actor skins | 20 | 20 |
| Near actor triangles | 160,362 | 160,474 |
| Actor submeshes | 212 | 213 |
| Actor shared materials | 76 | 78 |

Render pipeline wall-clock per captured frame (presentation pose update, BakeMesh, offscreen rendering, readback and PNG encode/write): mean 71.977ms, p95 90.158ms, max 117.543ms. Timeline capture wall 20.698 seconds including three FHD stills; excludes earlier scene setup, old comparison still and MP4 encode. Per-frame stats exclude FHD stills. Not actual player FPS, isolated GPU times, runtime culling/LOD threshold or performance at full Map01 scale. Near detail was deliberate for the reel.

Full art PlayMode regression **62 passed, 0 failed, 1 skipped** (65.5143372s); ART61 integration test passed (1.127165s). Test verifies external illustrative roots for all eight actors, no cosmetic feedback, exact return to original idle, original Claire 53-bone rig, 44 background renderers / 72,483 triangles. Low-pose 60Hz marker minima ball 0.01031631m and knee 0.3229721m relative to original actor root, max joint step 6.052031 degrees. The prior ART58 floor-mesh verification remains separate; this test does not purport to verify every cloth intersection. GPU-only diagnostic intentionally skipped under nographics.

## Reproduce

Unity hidden executeMethod `TaskForce.Art.SlicePreview.CaptureArt61.Capture`; no source scene changes. `py -3.13 ArtPipeline/TF-ART-61/compare.py` builds the split still. Encode `TestResults/TFART61Frames/frame_%03d.png` at 20fps, 280 frames, `libx264 -preset medium -crf 18 -pix_fmt yuv420p -threads 2 -an -movflags +faststart`. Existing separately authored visual assets unchanged. Source logs: `art61-render.log`, `art61-tests.log`, `TestResults/TFART61.xml`. Earlier unrelated QualitySettings automatic serialization remains excluded and untouched. No paid tools, package/engine/OS change, production scene or desktop manipulation.
