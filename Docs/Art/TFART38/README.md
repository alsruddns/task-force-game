# ART38 — Map01 district composition, isolated art study

This visual-only Unity scene places previously developed original art into a schematic 300 x 300 study corresponding to the approved 3,000 x 3,000 m map. Geography is read-only from origin/develop commit 06572ee9a44192b05a47171c14c65b192e6309ad, Game/Assets/TaskForce/Data/Map01Layout.asset. This is not the production Map01 scene.

## Matched geography

Seven region centres, the six main-river points, five branch points, five crossing endpoint pairs (three internal and two outer) and ring-road inset are exactly scaled by 1:10 from the layout. The ring inset is 8 study units = 80 map metres. All widths, riverbank styling, local street links, lot shapes, building positions/size, grove placement, and decorative harbor basin are art composition candidates, not approved terrain edits or a navigation network. The research district art footprint is offset within its unmodified region centre marker to avoid the river. Its buildings and military district blocks are generic architectural silhouettes without functional design.

The city composes the existing ART30 clinic mesh surface and all six ART37 original annex module meshes/materials. The harbor uses cropped ART31 quay, gantry, container and pier artwork. Cropped vegetation fragments were omitted and replaced with original low-poly scenic trees. ART36 material/grade assets are retained. New landscape macro texture is original procedural artwork, with no additional external source. Local lots and generic buildings are original low-detail proxies rather than final map architecture.

## Cost and presentation

All scene geometry: 17 static renderers; 15 manually switchable near/far pairs, 2 fixed scenic meshes.
- All-near: 28,036 + 294 geography + 4,752 grove = 33,082 triangles.
- Overview reduced: 10,512 + 294 + 4,752 = 15,558 triangles (53.0% fewer than all-near).
- Selecting a district upgrades only that district to near; the other six retain reduced art. All-near capture is diagnostic only. Actual city-selected geometry: 22,504 + 5,046 fixed = 27,550 triangles. The 15 switched renderers use 144/110 material slots and 37/25 unique material assets (all-near/overview, excluding the 2 fixed landscape renderers).

The scene is a noninteractive composition study: no inhabitants, colliders, pathfinding, gameplay systems, actual terrain integration or production camera. Material/LOD counts describe geometry, not live FPS, CPU/GPU throughput or full map load. The distant geography is intentionally sparse, and the harbor basin, lot edges and low-poly trees remain provisional.

Build: TaskForce.Art.SurfacePolish.TfArt38Build.Build. Capture: TaskForce.Art.CompareBodies.Capture17.CaptureDistrict38. Actual Unity RX570 D3D11 offscreen captures are Overview.png, City_Hospital.png, Port.png, and Overview_Near.png. The labeled comparison is annotated from the actual renders, with no generated image substitutions.
