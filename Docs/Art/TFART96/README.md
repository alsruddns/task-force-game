# ART96 — Matched normal / fictional altered tree art candidates

ART46 already has normal forest models and ART65 optional decorative foliage movement. CORE tree-variant site (commit 15e6d05) already exposes separate normal/altered visual renderer slots; this task does not edit or register any gameplay site. No separate named infected-tree art source was found. Instead use the existing portable ART06 Map01_Realism.fbx (commit bc91346516b30dadc864e308aef2ed6552993a02), exact Env_RealTree_00_Bark + Env_RealTree_00_Leaves geometry, and the existing Bark_Albedo.jpg, Bark_Normal.jpg, LeafCard_Albedo.png project textures. Original source and existing texture licenses unchanged; no new external asset. Three source image bytes packed in the independent study; SHA all match. All tree vertices recentered into a common ground-based artistic origin; normal tree ordered vertex-coordinate error versus independent FBX reimport = 0.0 for bark and leaves. Altered and normal bark geometry identical.

| Candidate | Meshes | Triangles | Material slots |
|---|---:|---:|---:|
| Normal source | 2 | 1,704 | 2 |
| Altered full | 3 | 2,446 | 5 |
| Altered reduced | 2 | 1,438 | 3 |

Fictional alteration: locally reduced 133 original leaf faces, muted violet foliage with scattered original-tone groups, darkened bark material and six stylized purple organic surface-fold motifs. Both forms share X extents and ground minimum Z 0, height 4.844 art units; Y span slightly differs by ~0.079 due to asymmetric leaf selection. No actual plant disease/pathogen or real biological process. The altered full close-range surface motifs are still simple sculptural shapes; at high view their difference is minimal and the color/readability contrast is primarily in the original canopy. Therefore recommend the reduced visual candidate for high-view consideration (hide optional 1,008 triangles of surface forms; 41.2% reduction vs full altered and 15.6% fewer than normal source). No automatic runtime LOD or engine behavior.

Eight actual Blender 4.3.2 CPU 2-thread 20-sample renders: each normal/full/reduced 480² high RTS/close matched camera, plus two actual 96² transparent tiny normal/altered captures. Both are still recognizably trees, while purple foliage gives an intentionally legible fictional cue. This is an isolated studio, not actual forest or full Map01. Source reopened with counts, exact original normal geometry, matching altered bark, original packed texture hashes and fallback triangles verified. No Unity URP shader/alpha-overdraw/LOD, actual random placement, collider, game functionality or FPS tested.

Source SHA-256 68866a53fc6f54837ead5d4fafa91dbfd8f80932f7cd581b298080f07369797a. Existing project FBX and three maps are referenced by checks, not modified; .blend includes only extracted tree copies and original review material mappings. All artwork cloud CPU; no local renderer, GUI, install, or production integration.
