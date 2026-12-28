# TF-ART-47 — low-cost decorative water surface movement

Two separate fixtures `Game/Assets/TaskForce/Art/TFART47/TFART47_Harbor.unity` (ART36's detailed harbor) and `TFART47_River.unity` (ART38 visual district river/port ribbon). No original scene edited. Existing opaque water shapes/edges, shore fascia, riverbank, bridge/port geometry, static meshes/material slots, actor rigs and LOD remain unchanged. No real hydrology, fluid simulation, physics, displacement, reflection camera, navigation, game state, weather or other functional behavior.

Original ART31/36 authored albedo and normal maps are reused. Standard existing URP Lit transient material copies the exact source, scrolls source albedo/normal with a second independently offset existing normal sample, neutral built-in detail albedo, modest fixed smoothness/normal strength. No new shader/package or external texture. One temporary material object per scene shared by all water slots, no material duplicated per renderer. Static/lower switch restores exact previous original material per slot and destroys temporary material; source texture offsets never mutated. First capture with changing smoothness had over-large uniform brightness change and was deliberately rejected. Final smoothness fixed; local water surface motion remains quiet/subtle without global pulsing, blinking or conspicuous stripes. No new shoreline foam, spray particles or actual reflection; existing boundary remains visible.

| Fixture | existing water slots | existing water triangles | total static renderer count | added geometry/renderers |
| --- | ---: | ---: | ---: | ---: |
| Harbor | 1 | 2 | 44 | 0 |
| River | 2 | 22 | 17 | 0 |

Standard animated mode adds one shared transient material instance and a detail-normal sample; no extra draw submissions are intended by topology, no actual drawcall/GPU timings assessed. Static mode restores all original refs (zero extra material/geometry). ART38 lower-detail geography and ART36 eleven actors remain as before. More expensive future shimmer, detailed shoreline and final camera composition are not claimed.

## Real capture and check
12 actual Unity RX570 D3D11 offscreen 1920×1080 matched-camera static/moving at high RTS day/night and near daytime (6 each). `Harbor_Comparison.jpg` and `River_Comparison.jpg` compose these exact captures. `Water_Motion.mp4` 100 actual 1280×720 frames, 20fps, 5s silent, 2.5 seconds harbor then 2.5 seconds river, fixed cameras with real 1× visual clock; labels only added after capture. Surface animation intentionally subtle (much less visible at far zoom). `Motion_Samples.jpg` enlarges selected unmodified water pixels at 0 and 2 seconds for inspection.
Sample metric from actual local water-only RGB pixels: harbor mean channel delta -0.0443 (absolute pixel-channel mean 1.6455/255; 11.5% channels change more than 3); river mean delta -0.2003 (absolute 1.4398/255; 9.25% channels change more than 3). Means across actual regions barely change while local pixels move; not a fluid physics, visual fidelity or frame-rate test. See `sample_metrics.json`. No verified live FPS or production integration.

Full art PlayMode 50/50 passed (TestResults/TFART47.xml). New test verifies both scenes, one transient material, independent UV offsets, 2/22 original water triangles, unchanged mesh refs/texture source offsets and exact static material restoration. FFprobe 5.0s/20fps/720p video-only and complete decode passed.
