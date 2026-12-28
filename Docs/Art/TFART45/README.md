# TF-ART-45 — original noncombat feedback visual motifs

Standalone art-only fixture `Game/Assets/TaskForce/Art/TFART45/TFART45_Preview.unity` clones ART36 city composition. Same 44 static renderers / 67,775 environment triangles and 11 visible actors. No production scene, inventory, healing, level, HP, visibility or placement implementation. No physical point lights, collision, fire/medical simulation, actual equipment, sound or other gameplay effects. The four effects are intentionally displayed simultaneously only to compare shape and visibility.

- Recovery: mint filled heart, one expanding ring, optional floating small diamond accents.
- Acquisition: pale-blue outlined diamond, two separated ground arcs, optional floating accents.
- Level: warm gold twin upward chevrons with a ground ring, optional second ring and accents.
- Warm ambience: low amber ring and tapered animated graphic wisps at an empty preview marker; illustration only, not simulated light or actual combustion. The first version's diamond profile was revised after the close-up review to distinguish from acquisition.

All motifs use an original unlit vertex-alpha shader, four transient reusable meshes, one material, no textures or spawned particle GameObjects. Ring segments and billboard glyphs maintain distinguishable outlines independently of palette; transparent, depth-tested; intended as a high RTS readability candidate, not a final production UX standard. No flashing.

| Motif | Standard triangles | Low triangles |
|---|---:|---:|
| Recovery | 90 | 48 |
| Acquisition | 128 | 72 |
| Level | 148 | 48 |
| Warm ambience | 134 | 38 |
| Total | 500 | 206 |

Low mode keeps the main shapes, reduces ring subdivision and removes secondary accents; 58.8% fewer submitted effect triangles by geometry count. Both modes use four active renderers, same one material; hide all disables the four artists' meshes (0 visible effect triangles). No particle physics, no new lights, no runtime draw-call/FPS estimates. No production scheduling, pooling strategy, accessibility or overlap/occlusion in all world locations validated. Final warm marker is stylized (not actual campfire prop art).

Actual Unity RX570 D3D11 offscreen: 1920×1080 baseline/standard/low high RTS and standard/low closer camera. 120 actual 1280×720 frames, 20fps, 6 seconds (3 seconds standard, next matched 3 seconds low, fixed camera and matching visual clock). Original motion via analytic opacity/shape changes; presentation labels added after capture; no audio/music. Comparison JPEG and silent H264 motion video derived from the real frames. Visual checks show three character-centered motifs and separate ambient marker; the closer camera includes foreground building edges and some ring occlusion behind figures by design.

Full art PlayMode 48/48 passed (TestResults/TFART45.xml). New test verifies 500/206 per-motif triangle counts, one shared material, four active renderers, hide 0, motion, original actor positions and unchanged environment counts, no added light/collider. Video ffprobe 6.0 s/20fps/1280×720 video-only, complete decode passed and decoded frame visually checked.
