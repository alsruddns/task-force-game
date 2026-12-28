# TF-ART-42 — original weather-only visual comparison

Standalone: Assets/TaskForce/Art/TFART42/TFART42_Preview.unity.
Uses ART36's approved city vignette and look presets (also reused as the ART38 district visual vocabulary), not the full ART38 schematic or production Map01.
The original 44 static renderers, 67,775 static triangles, 192 submeshes, 48 materials, 11 visible actor instances and their rigs/LOD are unchanged.

Clear restores the ART36 atmosphere. Fog adds only conventional render fog and subdued lighting. Snow and rain use a single camera-facing unlit transparent mesh with deterministic original soft flakes/streaks; neither uses collision, physics or actual world weather. No lightning/strobe (deliberately omitted), precipitation accumulation, water/wetness simulation, sound, gameplay visibility, movement, timing, damage or equipment state. The high RTS rendering shows moderate illustrative weather, not simulated blizzard intensity. Low FX removes the additional mesh entirely (0 rendering triangles) while retaining the respective atmospheric tint and using the existing cheap ART36 look.

| effect | active additional renderer | visible quads | visible triangles | added material |
| --- | ---: | ---: | ---: | ---: |
| Clear/fog | 0 | 0 | 0 | 0 |
| Snow | 1 | 320 | 640 | 1 |
| Rain | 1 | 420 | 840 | 1 |
| Low FX | 0 | 0 | 0 | 0 |

The single reusable transient vertex buffer has 1,680 slots; the index count is 1,920/2,520 for snow/rain. No particle GameObjects, additional scene lights or new textures. The extra layer is screen-relative, not world depth-occluded; indoor coverage and final camera/UI layering need integration approval and separate testing. Visual settings are fixture-only. The capture does not represent a live frame-time/FPS benchmark.

Actual Radeon RX 570 D3D11 Unity offscreen 1920x1080 matched-camera Clear/Fog/Snow/Snow_Low/Clear_Night/Rain/Rain_Low. Initial over-dense fog reduced after reviewing images. Fixed dynamic mesh count-resize error, re-captured all frames without that error. Motion: 80 actual 1280x720 frames, 20fps, 4 seconds, first two seconds snow/day and latter two rain/night. Silent H.264; no added music or audio. Captured frames stored temporarily outside Git; JPEG comparison and MP4 are derived from actual frame captures. All new shader/mesh code is original. Existing license ledger remains applicable to inherited assets.

Manual fixture: use the right-hand ART42 panel for mode, day/night and low FX. No production scene or settings changed.

Full art PlayMode regression: 45 passed, 0 failed (TestResults/TFART42.xml). New weather test verifies actual transient triangle counts, motion, low-layer disable, clear restoration, unchanged static meshes/actor count and no collision.
