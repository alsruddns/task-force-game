# TF-ART-04 - cosmetic face style

The same original GNM-derived Ethan character and TF-ART-03 body, clothing, texture, 22-bone rig and four clips are retained. Three separate, purely visual accessories fit the head; these are not functional equipment:
- Shades: opaque small dark lenses and restrained frame; 848 triangles, 2 materials.
- Goggles: wider opaque lenses and wrap band; 912 triangles, 2 materials.
- Cover: narrow dark visor and angular fitted lower-face cover; 1,192 triangles, 5 materials.

Six original materials across the three styles, one skinned mesh/renderer per style, only one visible at a time. All vertices attach to the head bone. The three styles use the same body and do not duplicate it. No game protection/stat effect, item ID, new weapon behavior, or class assignment is inferred. Mask geometry is decorative only. The actual rendered PNGs (not concept images) are Shades_Close.png, Goggles_Close.png, FaceCover_Close.png and their corresponding *_RTS.png high quarter views. Front/quarter view fit was visually checked, including revised mask coverage after initial clipping. Final head/helmet and garment art, facial details, side/back fit through every future animation and performance/LOD still need work.

## Unity entry point
Open Game/Assets/TaskForce/Art/TFART04/TFART04_Preview.unity in the graphics checkout and Play. Left controls still use the real TF-ART-03 F7/F8 inventory fixture. Right controls select the cosmetic style or remove it; independent from equipped armor/held items. FaceAccessoryPreview owns only Face_ renderers; ArtEquipmentPreview excludes those from its equipment renderer list. No gameplay scene or inventory rule is changed. Old skin materials use the actual TF-ART-03 assets by reference.

## Reproduction
Blender: ArtPipeline/TF-ART-04/build_faces.py and verify_faces.py, args after -- are absolute graphics checkout path. Copy *_Face.fbx to Game/Assets/TaskForce/Art/TFART04 and preserve .meta.
Unity 6000.3.31f1 batch import -executeMethod TaskForce.Art.FacePreview.TfArt04Import.Build. Tests: TaskForce.Art.FacePreview.Tests.Art04PlayMode. Proof: metrics.json, fbx_roundtrip.json, unity_import_result.txt, unity_playmode_result.txt.

No external assets, no raw weights, no paid service. GNM provenance and upstream Apache 2.0 LICENSE retained; see Docs/ASSET_LICENSES.md.

Validation: Blender FBX roundtrip all three head-rigid styles (0.000001 m max rounded drift); Unity similarly <=0.000001 m across idle/walk/hit. Entire art PlayMode suite: 6/6 passed, 6.53s (previous ART02/03 regression and new actual ART04 scene). Graphical Unity GUI and Map01 integration not tested.
