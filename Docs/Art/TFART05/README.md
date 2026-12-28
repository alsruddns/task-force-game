# TF-ART-05 - Map01-inspired environment vignette

Original visual proof for high-quarter RTS presentation, not a complete Map01 and not a copy of the reference game. The environment depicts an invented quarantine district: distressed asphalt, concrete curbs, ruined industrial warehouse, utility structures, containers, canvas shelters, vegetation, small civilian carts, rubble and street lamps. Existing GNM character equipment and face style meshes have been reused. Six human operators and five non-gory infected figures provide scale; this is a staged art scene, no encounter simulation.

The owner requested a dark cloth hood rather than a simple lower-face mask. This stage adds a continuous smooth fitted cloth shell with opaque goggles, independent of the equipment slot. Original GNM-based head dimensions used to fit; no technical protective function. The previous shades/goggles/cover variants remain available.

Actual 1920x1080 Blender renders: Map01_Daylight.png and Map01_Dusk.png. Hood_Close.png is the actual head mesh close-up. These are rendered from the actual editable scene meshes, not concept art or a screenshot from the playable survival game. The visual style is still a prototype; the reference-level production quality, vegetation richness, skyline, cloth and animation polish, terrain blends, decals and performance for thousands of enemies remain later work.

## Unity entry point
Open Game/Assets/TaskForce/Art/TFART05/TFART05_Preview.unity in the graphics feature checkout. Play Mode displays the original environment, actual imported character prefabs, gear and face styles. Daylight/Dusk button switches lighting and noncombat ambient fog. Actual units use the original locomotion animator in place, no new navigation, combat or game rule. All scene objects are independent of the game's Map01 and existing backend. The environment importer reuses established character materials and animation assets; no duplicated inventory logic.

## Reproduction
1. Blender background: ArtPipeline/TF-ART-05/build_hood.py -- <absolute_graphics_repo>.
2. Blender background: ArtPipeline/TF-ART-05/build_environment.py -- <absolute_graphics_repo>.
3. Blender background: ArtPipeline/TF-ART-05/verify_environment.py -- <absolute_graphics_repo>.
4. Copy generated Map01_Vignette.fbx and Rifleman_Ethan_Hood.fbx to Game/Assets/TaskForce/Art/TFART05; preserve .meta; deterministic original textures and Placement.json generated in that folder.
5. Unity 6000.3.31f1 batchmode on graphics-only checkout -executeMethod TaskForce.Art.EnvironmentPreview.TfArt05Import.Build.
6. Unity Play Mode targeted art regression via TaskForce.Art test filter.

No copied external reference game assets, external uploads or paid services. All visual components original; GNM license attribution retained. See Docs/ASSET_LICENSES.md.

Measured static environment: 46 named modular mesh objects, 56,425 triangles; 20 original materials of which 15 use original 512px albedo+normal maps (30 PNG, 11.8 MB source file total). Ground spans 150m square as out-of-frame backdrop; actual composition is 49m orthographic frame width. Each unit retains original skinned hierarchy; only 11 staged units, no large-crowd performance claim. Unity imported exact environment with 46 modules, 15 textured materials, verified geometric orientation and scale; hood 3,792 triangles and 22-bone rigid head skin, drift <=0.000001m across idle/walk/hit. The actual preview has 6 optional dusk lamps and ambient fog; Blender render and Unity lighting are separate implementations. No Unity GUI/manual screenshot validation.

Final art regression PlayMode: 7/7 passed, 6.90 seconds, including actual TFART05 preview scene startup and all prior art tests. Validated 6 human and 5 infected actors, 3 hooded operators, actual Animator speed in locomotion, gear/face styles and fog day/dusk toggle. Not live gameplay or walking path simulation.
