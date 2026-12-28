# TF-ART-06 - realism upgrade, matched camera

An original Map01-inspired industrial/quarantine visual proof, using the exact ART-05 49m-wide high-quarter orthographic frame, eleven actual GNM-derived animated figures and original structures/layout. No reference-game assets, UI, designs or map layout copied.

## Actual reviewed render evidence
- Previous: Docs/Art/TFART05/Map01_Daylight.png and Map01_Dusk.png.
- New: Map01_Realism_Daylight.png and Map01_Realism_Dusk.png, each 1920x1080 from real Blender meshes/materials, not concept art or Unity screenshots.
- Genuine photoscanned asphalt/concrete/metal/soil/grass maps, roughness/normal detail, localized worn road patches, deeper multiple-pane windows/roof details, original weathered civilian van geometry, and actual leaf twig cutouts replacing faceted foliage spheres. Daylight/dusk retained with natural shadow and ambient color. Still a low-cost prototype: final architecture, terrain blending, wear decals, props and animation production quality remain future work.

## Asset provenance and scope
Official Poly Haven CC0 license verified https://polyhaven.com/license (commercial use and redistribution). The exact downloaded files, official CDN URL, MD5, author and page for every retained map are in cc0_provenance.json. Retained 28 source maps (20.03 MB); 1k material maps only. Source role map names and derivatives tracked in MaterialRecipes.json. LeafCard_Albedo.png is the cutout crop of licensed leaf color/alpha; the 2M-triangle upstream tree model was deliberately NOT downloaded or used. Trees/branches/cards and architecture geometry are authored locally. The Unity *_MetalSmooth.png maps are generated from exact roughness source as inverted smoothness alpha with a conservative metallic constant; not additional external files. One downloaded candidate DamagedAsphalt was retained for source reproducibility but not assigned to the final visible road. GNM attribution remains unchanged. No paid service.

## Metrics
ART-05: 46 static modules, 56,425 triangles. ART-06: 104 static module renderers, 61,990 triangles (+9.9%); 18 original branch trees, 8,820 foliage cards/17,640 triangles. More distinct named renderer modules; production static batching, foliage LOD/impostor and crowd optimization still needed. 27 environment materials, 16 textured URP materials imported; alpha-tested double-sided foliage and roughness-derived metallic/smoothness verified. Exact FBX roundtrip counts and UV, all Unity import validations passed. Actual small scene only; no FPS/minimum-spec claim.

## Unity entry point
Open Game/Assets/TaskForce/Art/TFART06/TFART06_Preview.unity in the graphics worktree, Play. Existing art-only actor prefab, face slots and hood unchanged, with real scene day/dusk/fog control. Two actors walk a short pre-validated clear stretch of road, other figures idle; PreviewWalkDriver uses the existing walk clip and adjusts root against the selected backward-sweeping foot's horizontal anchor, stops at approximately 1.25m. This is solely visual proof, no navigation/gameplay AI/tactics or Map01 logic.
- Actual headless Play Mode 8/8 passed, 9.68s, including all prior ART02-05 regression tests and this actual ART06 scene.
- Both actors traveled 1.251m, 2,115 valid plant samples per actor, measured max selected-foot horizontal anchor residual 0.000000m at log precision. This tests the horizontal lock only, not full foot-height/contact quality or a subjective natural-walk claim. Full animation and production floor/contact/retargeting refinement remain.
- GUI render, animation video, FPS/large crowd stress test and live Map01 integration not performed; actual images are Blender render and runtime behavior verified separately in Unity batchmode.

## Local reproducibility
1. In the graphics repo, python ArtPipeline/TF-ART-06/fetch_cc0.py (verified official URLs and checksums; retained source files are already in repo).
2. Blender 5.3.1 background --python ArtPipeline/TF-ART-06/build_realism.py -- <absolute_graphics_repo>. ART05 source scene reused. Generates texture recipe, foliage atlas crop, FBX, Blender source and day/dusk render.
3. Blender --python ArtPipeline/TF-ART-06/verify_realism.py -- <absolute_graphics_repo>.
4. Copy Map01_Realism.fbx into Game/Assets/TaskForce/Art/TFART06, retaining .meta.
5. Unity 6000.3.31f1 graphics-only project: -batchmode -nographics -executeMethod TaskForce.Art.RealismPreview.TfArt06Import.Build -quit.
6. PlayMode test filter TaskForce.Art.

No gameplay changes or develop edits.
