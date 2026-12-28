# TF-ART-10 — Unity URP lighting / readability polish

This is an isolated ART09-derived preview on the graphics branch. Actual ART09 Unity camera image was flat and gray; the prior fog began at 55m and the active URP shadow range ended at 50m, while the high-quarter art camera was around 75m from its subject. As a result cast shadows were practically absent and the entire visible stage was fogged. The art correction retains the original Map01-inspired environment, 11 existing GNM-derived clothed actors, modular equipment, camera, textures, LOD0 and LOD1, previous batching and rig. No game vision, weather, range, mechanics, art assets, game project settings or source material changes.

## Visual settings

- Day: balanced warm directional key (3.05 intensity), cool non-shadow directional fill (.80), graded sky/equator/ground ambient, solar angle 49 degrees; fog begins at 125m, ends 220m. Restores shaded form and daylight surface colors without adding visual effects or oversaturating.
- Dusk: warmer lower-angle key (1.75, 21 degrees), cooler fill (1.0), reduced shadow strength, 6 existing unshadowed point lamps enabled, fog begins 102m and ends 190m. Deliberately darker but discernible actors, trees and roads, not the gameplay nighttime visibility implementation.
- Standard separate URP asset uses existing renderer, 115m shadow distance, 2048 shadow atlas, 2 cascades instead of original 4, split .75, lower soft-shadow quality, no secondary light shadows. Low-spec variant uses 1024 atlas, hard shadows, 2 additional lights per object versus standard 4. The atlas pixel count is 75% lower (1024² vs 2048²); this is not measured memory use. The scene uses one key shadow light and an unshadowed directional fill. Existing SSAO renderer unchanged, no new post effects. The longer range and extra fill can increase cost relative to ART09 despite reduced cascades. Low-spec is a reversible visual option, not guaranteed performance.
- Scene component sets its own temporary pipeline override when opened in Play and restores the prior pipeline on disable or explicit restoration. No global preset changes staged. Original ART09 scene remains available.

## Actual visual proof

RX570 D3D11 URP offscreen GPU renders at identical 1920x1080 camera and actor idle pose, shader warm-up to avoid async shader artifacts; no Blender mockups or AI image. Visually inspected all final outputs. ART10 day restores clear cast shadows around characters, streetlamp, vegetation, buildings and roof edges; dusk shadowed areas remain distinguishable, cooler fill avoids very dark orange wash. Low spec retains same palette with coarser shadow edges. Original models still show simplified roofs, road surfaces and building geometry; not final reference-quality art.

- ART09_Day.png / ART09_Dusk.png, matched previous lighting
- ART10_Day.png / ART10_Dusk.png, revised standard
- ART10_LowSpec_Day.png, actual low-spec sample

Whole-frame display-luma standard deviation (a pixel contrast metric, not perceptual quality validation): day .0595 -> .1158, dusk .0310 -> .0538; revised luma distribution has <1.3% pixels under .05, no meaningful bright clipping. Low-spec day .1156 contrast. Metrics in lighting_image_metrics.json. Mean luma day .3757 and dusk .2209, giving a differentiated but readable visual mood.

## Testing and use

Open Assets/TaskForce/Art/TFART10/TFART10_Preview.unity in the isolated graphics checkout and enter Play. Toggle Daylight/Dusk and Standard/Low-spec on the preview controls. Builder menu Task Force/Art/Build TF-ART-10 lighting preview; Capture10.Capture reproduces matched hardware images. No paid services, new external art resources or license changes. Existing CC0/Apache provenance retained.

ART08/09 optimization structural baseline unchanged: 44 static environment mesh renderers / 61,958 triangles, 29 enabled skinned renderers / 170,283 triangles near, 74,669 distant triangles (same LOD asset). All twelve art PlayMode tests passed (25.57s), including actual preview lighting switch and restoration, 11 actors, exact baseline triangles and renderer counts, gear/hood/LOD independence. See test log. No fresh full-screen hardware frame timing attempted. Previous hidden player exposed zero GPU samples; cannot claim FPS, memory, 2,500 enemies or actual production map performance. Next direction: refine terrain/structure textures and geometry quality when approved, then hardware player profiling with visible desktop available.
